#import <AppKit/AppKit.h>
#import <QuartzCore/QuartzCore.h>
#if defined(SWORDSMAN_RELEASE_UPDATER)
#import <Sparkle/Sparkle.h>
#endif
#if defined(SWORDSMAN_FIREBASE_ANALYTICS)
extern "C" void SwordsmanAnalyticsLogEvent(const char *name);
extern "C" void SwordsmanAnalyticsLogEventWithValue(const char *name, const char *key, const char *value);
#endif
#include <atomic>
#include <mach/mach.h>
#include <objc/runtime.h>
#include <sys/sysctl.h>
#include <stdlib.h>

static std::atomic<int> swordsmanWindowHidden{0};
typedef void (*SwordsmanVisibilityCallback)(int);
static SwordsmanVisibilityCallback swordsmanVisibilityCallback = nullptr;
@class SwordsmanMenuController;
static SwordsmanMenuController *controller;
static IMP originalDockReopen = nullptr;
static BOOL dockReopenHookInstalled = NO;

static BOOL SwordsmanHandleDockReopen(id delegate, SEL selector, NSApplication *application, BOOL hasVisibleWindows);

#if defined(SWORDSMAN_RELEASE_UPDATER)
@interface SwordsmanUpdaterDriver : SPUStandardUserDriver
@end

@implementation SwordsmanUpdaterDriver
- (void)showUserInitiatedUpdateCheckWithCancellation:(void (^)(void))cancellation {
    // The menu bar button owns the check progress UI. Sparkle still owns the result and installation UI.
}

- (void)showUpdateNotFoundWithError:(NSError *)error acknowledgement:(void (^)(void))acknowledgement {
    acknowledgement();
}
@end
#endif

@interface SwordsmanMenuIconButton : NSButton
@property(nonatomic, strong) NSTrackingArea *hoverTracking;
@end

@implementation SwordsmanMenuIconButton
- (void)updateTrackingAreas {
    [super updateTrackingAreas];
    if (self.hoverTracking) [self removeTrackingArea:self.hoverTracking];
    self.hoverTracking = [[NSTrackingArea alloc] initWithRect:NSZeroRect
        options:NSTrackingMouseEnteredAndExited | NSTrackingActiveAlways | NSTrackingInVisibleRect
        owner:self userInfo:nil];
    [self addTrackingArea:self.hoverTracking];
}

- (void)setHoverScale:(CGFloat)scale {
    CALayer *layer = self.layer;
    CGFloat current = [[layer.presentationLayer valueForKeyPath:@"transform.scale"] doubleValue];
    if (current <= 0) current = 1;
    CABasicAnimation *animation = [CABasicAnimation animationWithKeyPath:@"transform.scale"];
    animation.fromValue = @(current);
    animation.toValue = @(scale);
    animation.duration = 0.16;
    animation.timingFunction = [CAMediaTimingFunction functionWithName:kCAMediaTimingFunctionEaseOut];
    layer.transform = CATransform3DMakeScale(scale, scale, 1);
    [layer addAnimation:animation forKey:@"hoverScale"];
}

- (void)mouseEntered:(NSEvent *)event { [self setHoverScale:1.08]; }
- (void)mouseExited:(NSEvent *)event { [self setHoverScale:1]; }
@end

#if defined(SWORDSMAN_RELEASE_UPDATER)
@interface SwordsmanMenuBadgeView : NSView
@end

@implementation SwordsmanMenuBadgeView
- (NSView *)hitTest:(NSPoint)point { return nil; }
@end
#endif

#if defined(SWORDSMAN_RELEASE_UPDATER)
@interface SwordsmanMenuController : NSObject <SPUUpdaterDelegate, SPUStandardUserDriverDelegate, SUVersionDisplay>
#else
@interface SwordsmanMenuController : NSObject
#endif
@property(nonatomic, strong) NSStatusItem *item;
@property(nonatomic, strong) NSMenu *quitMenu;
@property(nonatomic, strong) NSPanel *panel;
@property(nonatomic, strong) NSWindow *gameWindow;
@property(nonatomic, assign) BOOL restoringGame;
@property(nonatomic, strong) NSImageView *background;
@property(nonatomic, strong) NSImageView *notch;
@property(nonatomic, strong) NSImageView *character;
@property(nonatomic, strong) NSImageView *bubble;
@property(nonatomic, strong) NSTextField *chapter;
@property(nonatomic, strong) NSTextField *detail;
@property(nonatomic, strong) NSTextField *memoryTotal;
@property(nonatomic, strong) NSTextField *memoryUsed;
@property(nonatomic, strong) NSTextField *memoryAvailable;
@property(nonatomic, strong) NSTextField *cpuHeadline;
@property(nonatomic, strong) NSTextField *cpuTotal;
@property(nonatomic, strong) NSTextField *systemLoad;
@property(nonatomic, strong) NSTimer *systemStatsTimer;
@property(nonatomic, assign) host_cpu_load_info_data_t lastCpuTicks;
@property(nonatomic, assign) BOOL hasCpuSample;
@property(nonatomic, copy) NSString *assetRoot;
@property(nonatomic, assign) int scene;
@property(nonatomic, assign) BOOL loading;
@property(nonatomic, copy) NSString *currentBackgroundName;
@property(nonatomic, copy) NSString *currentCardName;
@property(nonatomic, strong) NSTimer *appearanceTimer;
#if defined(SWORDSMAN_RELEASE_UPDATER)
@property(nonatomic, strong) SPUUpdater *updater;
@property(nonatomic, strong) SwordsmanUpdaterDriver *userDriver;
@property(nonatomic, strong) CALayer *updateBadge;
@property(nonatomic, strong) NSButton *updateButton;
@property(nonatomic, strong) NSImage *updateButtonImage;
@property(nonatomic, strong) NSView *updateSpinner;
@property(nonatomic, strong) CALayer *updateSpinnerWheel;
@property(nonatomic, strong) NSTextField *updateLabel;
@property(nonatomic, assign) BOOL updateUIActive;
@property(nonatomic, assign) BOOL autoUpdateCheckStarted;
@property(nonatomic, assign) BOOL updateCheckInProgress;
@property(nonatomic, assign) BOOL cachedUpdateAvailable;
- (void)setUpdateCheckInProgress:(BOOL)inProgress;
- (void)beginUpdateUI;
#endif
- (void)restore:(id)sender;
- (void)restoreButton:(id)sender;
@end

static BOOL SwordsmanHandleDockReopen(id delegate, SEL selector, NSApplication *application, BOOL hasVisibleWindows) {
#if defined(SWORDSMAN_RELEASE_UPDATER)
    if (controller.updateUIActive) {
        return YES;
    }
#endif
    if (controller && (swordsmanWindowHidden.load() != 0 || !controller.gameWindow.isVisible)) {
        [controller restore:nil];
        return YES;
    }
    if (originalDockReopen) {
        return ((BOOL (*)(id, SEL, NSApplication *, BOOL))originalDockReopen)(delegate, selector, application, hasVisibleWindows);
    }
    return YES;
}

@implementation SwordsmanMenuController

- (void)installDockReopenHandler {
    if (dockReopenHookInstalled || !NSApp.delegate) return;
    Class delegateClass = object_getClass(NSApp.delegate);
    SEL selector = @selector(applicationShouldHandleReopen:hasVisibleWindows:);
    Method existing = class_getInstanceMethod(delegateClass, selector);
    NSString *encoding = [NSString stringWithFormat:@"%s@:@%s", @encode(BOOL), @encode(BOOL)];
    originalDockReopen = existing ? class_getMethodImplementation(delegateClass, selector) : nullptr;
    if (!class_addMethod(delegateClass, selector, (IMP)SwordsmanHandleDockReopen,
        existing ? method_getTypeEncoding(existing) : encoding.UTF8String)) {
        if (!existing) return;
        originalDockReopen = method_setImplementation(existing, (IMP)SwordsmanHandleDockReopen);
    }
    dockReopenHookInstalled = YES;
}

- (NSImage *)image:(NSString *)name {
    return [[NSImage alloc] initWithContentsOfFile:[self.assetRoot stringByAppendingPathComponent:name]];
}

- (NSImageView *)imageView:(NSString *)name frame:(NSRect)frame parent:(NSView *)parent {
    NSImageView *view = [[NSImageView alloc] initWithFrame:frame];
    view.image = [self image:name];
    view.imageScaling = NSImageScaleProportionallyUpOrDown;
    [parent addSubview:view];
    return view;
}

- (NSImageView *)symbolView:(NSString *)name frame:(NSRect)frame parent:(NSView *)parent {
    NSImageView *view = [[NSImageView alloc] initWithFrame:frame];
    view.image = [[NSImage imageWithSystemSymbolName:name accessibilityDescription:name]
        imageWithSymbolConfiguration:[NSImageSymbolConfiguration configurationWithPointSize:22 weight:NSFontWeightMedium]];
    view.imageScaling = NSImageScaleProportionallyDown;
    view.contentTintColor = [NSColor colorWithCalibratedWhite:0.76 alpha:1];
    [parent addSubview:view];
    return view;
}

- (NSTextField *)label:(NSString *)value frame:(NSRect)frame size:(CGFloat)size color:(NSColor *)color parent:(NSView *)parent {
    NSTextField *label = [NSTextField labelWithString:value];
    label.frame = frame;
    label.font = [NSFont systemFontOfSize:size weight:NSFontWeightSemibold];
    label.textColor = color;
    [parent addSubview:label];
    return label;
}

- (NSButton *)iconButton:(NSImage *)image title:(NSString *)title frame:(NSRect)frame action:(SEL)action parent:(NSView *)parent {
    SwordsmanMenuIconButton *button = [[SwordsmanMenuIconButton alloc] initWithFrame:frame];
    button.bordered = NO;
    button.title = @"";
    button.image = image;
    button.imagePosition = NSImageOnly;
    button.imageScaling = NSImageScaleProportionallyDown;
    button.contentTintColor = [NSColor colorWithCalibratedRed:1 green:0.88 blue:0.68 alpha:1];
    button.accessibilityLabel = title;
    button.target = self;
    button.action = action;
    button.wantsLayer = YES;
    button.layer.cornerRadius = 8;
    button.layer.backgroundColor = [NSColor colorWithCalibratedRed:0.08 green:0.12 blue:0.21 alpha:0.72].CGColor;
    button.layer.borderColor = [NSColor colorWithCalibratedWhite:1 alpha:0.22].CGColor;
    button.layer.borderWidth = 1;
    [parent addSubview:button];
    return button;
}

- (NSView *)statCard:(NSRect)frame parent:(NSView *)parent {
    NSView *card = [[NSView alloc] initWithFrame:frame];
    card.wantsLayer = YES;
    card.layer.cornerRadius = 12;
    card.layer.backgroundColor = [NSColor colorWithCalibratedRed:0.07 green:0.11 blue:0.20 alpha:0.78].CGColor;
    card.layer.borderColor = [NSColor colorWithCalibratedWhite:1 alpha:0.23].CGColor;
    card.layer.borderWidth = 1;
    [parent addSubview:card];
    NSView *divider = [[NSView alloc] initWithFrame:NSMakeRect(12, 47, frame.size.width - 24, 1)];
    divider.wantsLayer = YES;
    divider.layer.backgroundColor = [NSColor colorWithCalibratedWhite:1 alpha:0.28].CGColor;
    [card addSubview:divider];
    return card;
}

- (NSString *)gigabytes:(uint64_t)bytes {
    return [NSString stringWithFormat:@"%.2f GB", (double)bytes / 1000000000.0];
}

- (NSColor *)levelColor:(double)value amberAt:(double)amber redAt:(double)red {
    if (value >= red) return [NSColor colorWithCalibratedRed:1 green:0.39 blue:0.39 alpha:1];
    if (value >= amber) return [NSColor colorWithCalibratedRed:1 green:0.75 blue:0.34 alpha:1];
    return [NSColor colorWithCalibratedRed:0.25 green:0.87 blue:0.62 alpha:1];
}

- (void)refreshSystemStats {
    uint64_t total = 0;
    size_t size = sizeof(total);
    if (sysctlbyname("hw.memsize", &total, &size, nullptr, 0) == 0 && total > 0) {
        self.memoryTotal.stringValue = [self gigabytes:total];
        vm_statistics64_data_t vm = {};
        mach_msg_type_number_t count = HOST_VM_INFO64_COUNT;
        vm_size_t pageSize = 0;
        if (host_statistics64(mach_host_self(), HOST_VM_INFO64, (host_info64_t)&vm, &count) == KERN_SUCCESS
            && host_page_size(mach_host_self(), &pageSize) == KERN_SUCCESS) {
            uint64_t available = MIN(total, ((uint64_t)vm.free_count + vm.inactive_count) * pageSize);
            self.memoryUsed.stringValue = [self gigabytes:total - available];
            self.memoryAvailable.stringValue = [self gigabytes:available];
            self.memoryAvailable.textColor = [self levelColor:1.0 - (double)available / total amberAt:0.75 redAt:0.90];
        }
    }
    double load[3];
    if (getloadavg(load, 3) > 0) {
        self.systemLoad.stringValue = [NSString stringWithFormat:@"%.2f", load[0]];
        NSUInteger cores = MAX(1, NSProcessInfo.processInfo.activeProcessorCount);
        self.systemLoad.textColor = [self levelColor:load[0] / cores amberAt:0.70 redAt:1.0];
    }

    host_cpu_load_info_data_t current = {};
    mach_msg_type_number_t count = HOST_CPU_LOAD_INFO_COUNT;
    if (host_statistics(mach_host_self(), HOST_CPU_LOAD_INFO, (host_info_t)&current, &count) != KERN_SUCCESS) return;
    if (self.hasCpuSample) {
        uint64_t busy = 0, all = 0;
        for (int state = 0; state < CPU_STATE_MAX; ++state) {
            uint32_t ticks = current.cpu_ticks[state] - self.lastCpuTicks.cpu_ticks[state];
            all += ticks;
            if (state != CPU_STATE_IDLE) busy += ticks;
        }
        NSString *usage = all ? [NSString stringWithFormat:@"%.0f%%", 100.0 * busy / all] : @"—";
        self.cpuHeadline.stringValue = usage;
        self.cpuTotal.stringValue = usage;
        if (all) {
            NSColor *color = [self levelColor:(double)busy / all amberAt:0.60 redAt:0.85];
            self.cpuHeadline.textColor = color;
            self.cpuTotal.textColor = color;
        }
    }
    self.lastCpuTicks = current;
    self.hasCpuSample = YES;
}

- (void)start {
    if (self.item) return;
    self.assetRoot = [[[NSBundle mainBundle] resourcePath] stringByAppendingPathComponent:@"SwordsmanMenuBar"];
    self.item = [[NSStatusBar systemStatusBar] statusItemWithLength:NSSquareStatusItemLength];
    NSStatusBarButton *button = self.item.button;
    button.image = [NSImage imageWithSystemSymbolName:@"gamecontroller.fill" accessibilityDescription:@"Swordsman"];
    button.toolTip = @"Swordsman: Heaven’s Fall";
    button.target = self;
    button.action = @selector(toggle:);
    NSClickGestureRecognizer *secondaryClick = [[NSClickGestureRecognizer alloc]
        initWithTarget:self action:@selector(showQuitMenu:)];
    secondaryClick.buttonMask = 0x2;
    [button addGestureRecognizer:secondaryClick];
    self.quitMenu = [[NSMenu alloc] initWithTitle:@"Swordsman"];
    NSMenuItem *quitItem = [[NSMenuItem alloc] initWithTitle:@"退出游戏"
        action:@selector(quitGame:) keyEquivalent:@""];
    quitItem.target = self;
    [self.quitMenu addItem:quitItem];

    self.panel = [[NSPanel alloc] initWithContentRect:NSMakeRect(0, 0, 430, 663)
        styleMask:NSWindowStyleMaskBorderless | NSWindowStyleMaskNonactivatingPanel
        backing:NSBackingStoreBuffered defer:NO];
    self.panel.backgroundColor = [NSColor clearColor];
    self.panel.opaque = NO;
    self.panel.hasShadow = NO;
    self.panel.hidesOnDeactivate = NO;
    self.panel.level = NSStatusWindowLevel;
    NSView *root = self.panel.contentView;
    root.wantsLayer = YES;
    root.layer.backgroundColor = NSColor.clearColor.CGColor;
    root.layer.shadowOpacity = 0;
    NSView *content = [[NSView alloc] initWithFrame:NSMakeRect(0, 0, 430, 650)];
    [root addSubview:content];
    content.wantsLayer = YES;
    content.layer.cornerRadius = 24;
    content.layer.masksToBounds = YES;
    content.layer.shadowOpacity = 0;
    content.layer.borderColor = [NSColor colorWithCalibratedRed:0.82 green:0.72 blue:0.54 alpha:0.55].CGColor;
    content.layer.borderWidth = 1;
    self.notch = [self imageView:@"notch-night.png" frame:NSMakeRect(177, 647, 76, 16) parent:root];
    self.notch.imageScaling = NSImageScaleAxesIndependently;
    self.background = [self imageView:@"background-night.png" frame:NSMakeRect(0, 0, 430, 650) parent:content];
    self.background.imageScaling = NSImageScaleAxesIndependently;
    self.currentBackgroundName = @"background-night.png";
    NSView *shade = [[NSView alloc] initWithFrame:NSMakeRect(0, 0, 430, 650)];
    shade.wantsLayer = YES;
    shade.layer.backgroundColor = [NSColor colorWithCalibratedRed:0.03 green:0.07 blue:0.13 alpha:0.21].CGColor;
    [content addSubview:shade];
    self.character = [self imageView:@"../cards/01-title/character.png" frame:NSMakeRect(8, 128, 295, 420) parent:content];
    self.bubble = [self imageView:@"../cards/01-title/bubble.png" frame:NSMakeRect(206, 396, 213, 167) parent:content];
    self.currentCardName = @"01-title";
    [self imageView:@"chapter-frame.png" frame:NSMakeRect(17, 504, 396, 170) parent:content];
    SwordsmanMenuIconButton *appIcon = [[SwordsmanMenuIconButton alloc]
        initWithFrame:NSMakeRect(52, 564, 52, 52)];
    appIcon.bordered = NO;
    appIcon.title = @"";
    appIcon.image = [self image:@"app-icon.png"];
    appIcon.imagePosition = NSImageOnly;
    appIcon.imageScaling = NSImageScaleAxesIndependently;
    appIcon.accessibilityLabel = @"打开游戏官网产品介绍";
    appIcon.toolTip = @"查看游戏官网";
    appIcon.target = self;
    appIcon.action = @selector(openProductPage:);
    appIcon.wantsLayer = YES;
    appIcon.layer.cornerRadius = 11;
    appIcon.layer.masksToBounds = YES;
    [content addSubview:appIcon];
    self.chapter = [self label:@"尚未开始冒险" frame:NSMakeRect(115, 589, 214, 32) size:24 color:[NSColor colorWithCalibratedRed:1 green:0.88 blue:0.68 alpha:1] parent:content];
    self.chapter.lineBreakMode = NSLineBreakByTruncatingTail;
    self.detail = [self label:@"标题界面" frame:NSMakeRect(115, 559, 214, 25) size:15 color:NSColor.whiteColor parent:content];
    [self imageView:@"sword.png" frame:NSMakeRect(337, 555, 40, 60) parent:content];
    NSColor *muted = [NSColor colorWithCalibratedWhite:0.76 alpha:1];
    NSView *memoryCard = [self statCard:NSMakeRect(18, 61, 192, 82) parent:content];
    [self symbolView:@"memorychip" frame:NSMakeRect(12, 53, 24, 24) parent:memoryCard];
    [self label:@"内存" frame:NSMakeRect(46, 53, 48, 20) size:13.5 color:NSColor.whiteColor parent:memoryCard];
    self.memoryTotal = [self label:@"—" frame:NSMakeRect(102, 52, 78, 20) size:11.5 color:muted parent:memoryCard];
    self.memoryTotal.alignment = NSTextAlignmentRight;
    [self label:@"已用" frame:NSMakeRect(12, 26, 54, 16) size:10.5 color:muted parent:memoryCard];
    self.memoryUsed = [self label:@"—" frame:NSMakeRect(80, 26, 100, 16) size:10.5 color:muted parent:memoryCard];
    self.memoryUsed.alignment = NSTextAlignmentRight;
    [self label:@"可用" frame:NSMakeRect(12, 7, 54, 16) size:10.5 color:muted parent:memoryCard];
    self.memoryAvailable = [self label:@"—" frame:NSMakeRect(80, 7, 100, 16) size:10.5 color:muted parent:memoryCard];
    self.memoryAvailable.alignment = NSTextAlignmentRight;

    NSView *cpuCard = [self statCard:NSMakeRect(220, 61, 192, 82) parent:content];
    [self symbolView:@"cpu" frame:NSMakeRect(12, 53, 24, 24) parent:cpuCard];
    [self label:@"CPU" frame:NSMakeRect(46, 53, 48, 20) size:13.5 color:NSColor.whiteColor parent:cpuCard];
    self.cpuHeadline = [self label:@"—" frame:NSMakeRect(102, 52, 78, 20) size:11.5 color:muted parent:cpuCard];
    self.cpuHeadline.alignment = NSTextAlignmentRight;
    [self label:@"总占用" frame:NSMakeRect(12, 26, 65, 16) size:10.5 color:muted parent:cpuCard];
    self.cpuTotal = [self label:@"—" frame:NSMakeRect(80, 26, 100, 16) size:10.5 color:muted parent:cpuCard];
    self.cpuTotal.alignment = NSTextAlignmentRight;
    [self label:@"系统负载" frame:NSMakeRect(12, 7, 65, 16) size:10.5 color:muted parent:cpuCard];
    self.systemLoad = [self label:@"—" frame:NSMakeRect(80, 7, 100, 16) size:10.5 color:muted parent:cpuCard];
    self.systemLoad.alignment = NSTextAlignmentRight;
    self.systemLoad.toolTip = @"近 1 分钟平均等待运行的任务数；颜色按逻辑核心数估算负载。";

    NSView *dividerHost = [[NSView alloc] initWithFrame:NSMakeRect(18, 52, 394, 1)];
    dividerHost.wantsLayer = YES;
    [content addSubview:dividerHost];
    CAGradientLayer *footerDivider = [CAGradientLayer layer];
    footerDivider.frame = CGRectMake(0, 0, 394, 1);
    footerDivider.colors = @[(id)[NSColor colorWithCalibratedWhite:1 alpha:0].CGColor,
        (id)[NSColor colorWithCalibratedWhite:1 alpha:0.50].CGColor,
        (id)[NSColor colorWithCalibratedWhite:1 alpha:0.50].CGColor,
        (id)[NSColor colorWithCalibratedWhite:1 alpha:0].CGColor];
    footerDivider.locations = @[@0, @0.22, @0.78, @1];
    footerDivider.startPoint = CGPointMake(0, 0.5);
    footerDivider.endPoint = CGPointMake(1, 0.5);
    [dividerHost.layer addSublayer:footerDivider];

    NSColor *gold = [NSColor colorWithCalibratedRed:1 green:0.88 blue:0.68 alpha:1];
    NSImage *gameIcon = [[NSImage imageWithSystemSymbolName:@"gamecontroller.fill" accessibilityDescription:@"回到游戏"]
        imageWithSymbolConfiguration:[NSImageSymbolConfiguration configurationWithPointSize:15 weight:NSFontWeightSemibold]];
    [self iconButton:gameIcon title:@"回到游戏" frame:NSMakeRect(18, 10, 34, 34)
        action:@selector(restoreButton:) parent:content];
    [self label:@"回到游戏" frame:NSMakeRect(60, 17, 54, 20) size:12 color:NSColor.whiteColor parent:content];
    NSTextField *footerTitle = [self label:@"天地劫 · 神魔至尊傳" frame:NSMakeRect(120, 16, 190, 22)
        size:15 color:gold parent:content];
    footerTitle.font = [NSFont fontWithName:@"STXingkai-SC-Bold" size:15] ?: [NSFont systemFontOfSize:14 weight:NSFontWeightSemibold];
    footerTitle.alignment = NSTextAlignmentCenter;
    NSImage *updateIcon = [[NSImage imageWithSystemSymbolName:@"arrow.triangle.2.circlepath" accessibilityDescription:@"检查更新"]
        imageWithSymbolConfiguration:[NSImageSymbolConfiguration configurationWithPointSize:15 weight:NSFontWeightSemibold]];
    NSButton *updateButton = [self iconButton:updateIcon title:@"检查更新"
        frame:NSMakeRect(322, 10, 34, 34) action:@selector(checkUpdate:) parent:content];
#if defined(SWORDSMAN_RELEASE_UPDATER)
    self.updateButton = updateButton;
    self.updateButtonImage = updateIcon;
    self.updateSpinner = [[NSView alloc] initWithFrame:NSMakeRect(330, 18, 18, 18)];
    self.updateSpinner.wantsLayer = YES;
    self.updateSpinner.hidden = YES;
    self.updateSpinnerWheel = [CALayer layer];
    self.updateSpinnerWheel.bounds = CGRectMake(0, 0, 18, 18);
    self.updateSpinnerWheel.position = CGPointMake(9, 9);
    self.updateSpinnerWheel.anchorPoint = CGPointMake(0.5, 0.5);
    [self.updateSpinner.layer addSublayer:self.updateSpinnerWheel];
    for (int index = 0; index < 12; ++index) {
        CGFloat angle = index * M_PI / 6.0;
        CALayer *spoke = [CALayer layer];
        spoke.bounds = CGRectMake(0, 0, 2, 5);
        spoke.position = CGPointMake(9 + sin(angle) * 6, 9 + cos(angle) * 6);
        spoke.cornerRadius = 1;
        spoke.backgroundColor = [NSColor colorWithCalibratedWhite:1 alpha:0.35 + index * 0.055].CGColor;
        spoke.affineTransform = CGAffineTransformMakeRotation(-angle);
        [self.updateSpinnerWheel addSublayer:spoke];
    }
    [content addSubview:self.updateSpinner positioned:NSWindowAbove relativeTo:self.updateButton];
    SwordsmanMenuBadgeView *badgeHost = [[SwordsmanMenuBadgeView alloc] initWithFrame:NSMakeRect(322, 38, 8, 8)];
    badgeHost.wantsLayer = YES;
    self.updateBadge = [CALayer layer];
    self.updateBadge.frame = CGRectMake(0, 0, 8, 8);
    self.updateBadge.cornerRadius = 4;
    self.updateBadge.backgroundColor = [NSColor colorWithCalibratedRed:0.94 green:0.19 blue:0.20 alpha:1].CGColor;
    self.updateBadge.borderColor = NSColor.whiteColor.CGColor;
    self.updateBadge.borderWidth = 1;
    self.updateBadge.hidden = YES;
    [badgeHost.layer addSublayer:self.updateBadge];
#endif
    NSTextField *updateLabel = [self label:@"检查更新" frame:NSMakeRect(358, 17, 54, 20)
        size:12 color:NSColor.whiteColor parent:content];
    updateLabel.alignment = NSTextAlignmentRight;
#if defined(SWORDSMAN_RELEASE_UPDATER)
    self.updateLabel = updateLabel;
#endif
#if defined(SWORDSMAN_RELEASE_UPDATER)
    // Keep the dot above the button background while leaving the button itself clickable.
    [content addSubview:badgeHost positioned:NSWindowAbove relativeTo:nil];
#endif
    [[NSNotificationCenter defaultCenter] addObserver:self selector:@selector(gameWindowBecameMain:)
        name:NSWindowDidBecomeMainNotification object:nil];
    [[NSNotificationCenter defaultCenter] addObserver:self selector:@selector(systemTimeChanged:)
        name:NSSystemClockDidChangeNotification object:nil];
    [[NSNotificationCenter defaultCenter] addObserver:self selector:@selector(systemTimeChanged:)
        name:NSSystemTimeZoneDidChangeNotification object:nil];
    [[NSNotificationCenter defaultCenter] addObserver:self selector:@selector(applicationBecameActive:)
        name:NSApplicationDidBecomeActiveNotification object:NSApp];
    [[NSNotificationCenter defaultCenter] addObserver:self selector:@selector(applicationBecameActive:)
        name:NSApplicationDidUnhideNotification object:NSApp];
    [self findGameWindow];
    [self installDockReopenHandler];
    [self refreshArtwork];
    [self scheduleNextAppearanceUpdate];
}

- (void)dealloc {
    [self.appearanceTimer invalidate];
    [self.systemStatsTimer invalidate];
    [[NSNotificationCenter defaultCenter] removeObserver:self];
}

- (void)scheduleNextAppearanceUpdate {
    [self.appearanceTimer invalidate];
    NSDateComponents *time = [NSCalendar.currentCalendar components:NSCalendarUnitMinute | NSCalendarUnitSecond fromDate:NSDate.date];
    NSTimeInterval delay = MAX(1.0, 3600.1 - time.minute * 60 - time.second);
    self.appearanceTimer = [NSTimer scheduledTimerWithTimeInterval:delay
        target:self selector:@selector(appearanceHourChanged:) userInfo:nil repeats:NO];
}

- (void)appearanceHourChanged:(NSTimer *)timer {
    [self refreshArtwork];
    [self scheduleNextAppearanceUpdate];
}

- (void)systemTimeChanged:(NSNotification *)notification {
    [self refreshArtwork];
    [self scheduleNextAppearanceUpdate];
}

- (void)refreshArtwork {
    NSInteger hour = [NSCalendar.currentCalendar component:NSCalendarUnitHour fromDate:NSDate.date];
    NSString *time = hour >= 6 && hour < 11 ? @"morning" : hour >= 11 && hour < 14 ? @"noon" : hour >= 14 && hour < 19 ? @"afternoon" : @"night";
    NSString *backgroundName = [NSString stringWithFormat:@"background-%@.png", time];
    if (![self.currentBackgroundName isEqualToString:backgroundName]) {
        self.background.image = [self image:backgroundName];
        self.notch.image = [self image:[NSString stringWithFormat:@"notch-%@.png", time]];
        self.currentBackgroundName = backgroundName;
    }
    NSString *card = self.loading ? @"09-loading" : self.scene == 3 ? @"03-battle" : self.scene == 2 ? @"02-camp" : self.scene == 0 ? @"01-title" : @"04-journey";
    if (!self.loading && self.scene == 1 && hour >= 7 && hour < 10) card = @"05-morning";
    else if (!self.loading && self.scene == 1 && hour >= 11 && hour < 13) card = @"07-lunch";
    else if (!self.loading && self.scene == 1 && hour >= 14 && hour < 16) card = @"08-afternoon";
    else if (!self.loading && self.scene == 1 && (hour >= 22 || hour < 6)) card = @"06-night";
    if (![self.currentCardName isEqualToString:card]) {
        self.character.image = [self image:[NSString stringWithFormat:@"../cards/%@/character.png", card]];
        self.bubble.image = [self image:[NSString stringWithFormat:@"../cards/%@/bubble.png", card]];
        self.currentCardName = card;
    }
}

- (void)attachGameWindow:(NSWindow *)window {
    Class playerWindowClass = NSClassFromString(@"PlayerWindow");
    if (!playerWindowClass || ![window isKindOfClass:playerWindowClass] || !window.isVisible) return;
    if (window == self.gameWindow) return;
    self.gameWindow = window;
    NSButton *close = [window standardWindowButton:NSWindowCloseButton];
    close.target = self;
    close.action = @selector(hideGame:);
}

- (void)gameWindowBecameMain:(NSNotification *)notification {
    [self attachGameWindow:notification.object];
}

- (void)applicationBecameActive:(NSNotification *)notification {
    [self installDockReopenHandler];
}

- (void)findGameWindow {
    for (NSWindow *window in NSApp.windows) {
        [self attachGameWindow:window];
        if (self.gameWindow) break;
    }
}

- (void)hideGame:(id)sender {
    swordsmanWindowHidden.store(1);
    [self.gameWindow orderOut:nil];
    if (swordsmanVisibilityCallback) swordsmanVisibilityCallback(1);
    [self showPanel];
    [NSApp deactivate];
}

- (void)showPanel {
#if defined(SWORDSMAN_RELEASE_UPDATER)
    if (self.updateUIActive) return;
#endif
    BOOL wasVisible = self.panel.isVisible;
    NSRect buttonInWindow = [self.item.button convertRect:self.item.button.bounds toView:nil];
    NSRect buttonRect = [self.item.button.window convertRectToScreen:buttonInWindow];
    NSScreen *screen = self.item.button.window.screen ?: NSScreen.mainScreen;
    CGFloat x = MIN(MAX(NSMidX(buttonRect) - 215, NSMinX(screen.visibleFrame)), NSMaxX(screen.visibleFrame) - 430);
    CGFloat menuBarBottom = NSMinY(self.item.button.window.frame) - 7;
    CGFloat notchX = MIN(MAX(NSMidX(buttonRect) - x, 38), 392);
    [self.panel setFrameOrigin:NSMakePoint(x, menuBarBottom - 650)];
    [self.notch setFrameOrigin:NSMakePoint(notchX - 38, 647)];
    [self.panel orderFront:nil];
#if defined(SWORDSMAN_FIREBASE_ANALYTICS)
    if (!wasVisible) SwordsmanAnalyticsLogEvent("mac_popover_open");
#endif
    [self.systemStatsTimer invalidate];
    self.hasCpuSample = NO;
    self.cpuHeadline.stringValue = @"—";
    self.cpuTotal.stringValue = @"—";
    [self refreshSystemStats];
    self.systemStatsTimer = [NSTimer scheduledTimerWithTimeInterval:2.0 target:self
        selector:@selector(systemStatsTick:) userInfo:nil repeats:YES];
#if defined(SWORDSMAN_RELEASE_UPDATER)
    if (!self.autoUpdateCheckStarted) {
        self.autoUpdateCheckStarted = YES;
        [self ensureUpdater];
        if (!self.updater.sessionInProgress) {
            [self setUpdateCheckInProgress:YES];
            [self.updater checkForUpdatesInBackground];
        }
    }
#endif
}

- (void)systemStatsTick:(NSTimer *)timer {
    if (self.panel.isVisible) [self refreshSystemStats];
    else {
        [self.systemStatsTimer invalidate];
        self.systemStatsTimer = nil;
    }
}

- (void)toggle:(id)sender {
#if defined(SWORDSMAN_RELEASE_UPDATER)
    if (self.updateUIActive) return;
#endif
    if (self.panel.isVisible) {
        [self.panel orderOut:nil];
        [self.systemStatsTimer invalidate];
        self.systemStatsTimer = nil;
    }
    else [self showPanel];
}

- (void)showQuitMenu:(NSClickGestureRecognizer *)recognizer {
    if (recognizer.state != NSGestureRecognizerStateEnded) return;
#if defined(SWORDSMAN_RELEASE_UPDATER)
    if (self.updateUIActive) return;
#endif
    [self.quitMenu popUpMenuPositioningItem:nil atLocation:NSZeroPoint inView:self.item.button];
}

- (void)quitGame:(id)sender {
    [NSApp terminate:sender];
}

- (void)restore:(id)sender {
#if defined(SWORDSMAN_RELEASE_UPDATER)
    if (self.updateUIActive) return;
#endif
    if (self.restoringGame || !self.gameWindow) return;
    self.restoringGame = YES;
    [self.panel orderOut:nil];
    [self.systemStatsTimer invalidate];
    self.systemStatsTimer = nil;
    [NSApp activateIgnoringOtherApps:YES];
    [self.gameWindow makeKeyAndOrderFront:nil];
    swordsmanWindowHidden.store(0);
    if (swordsmanVisibilityCallback) swordsmanVisibilityCallback(0);
    self.restoringGame = NO;
}

- (void)restoreButton:(id)sender {
    if (self.restoringGame || !self.gameWindow) return;
#if defined(SWORDSMAN_FIREBASE_ANALYTICS)
    SwordsmanAnalyticsLogEvent("mac_popover_return_to_game_click");
#endif
    [self restore:sender];
}

- (void)checkUpdate:(id)sender {
#if defined(SWORDSMAN_RELEASE_UPDATER)
    if (self.updateUIActive || self.updateCheckInProgress) return;
#if defined(SWORDSMAN_FIREBASE_ANALYTICS)
    SwordsmanAnalyticsLogEvent("mac_popover_check_update_click");
#endif
    [self ensureUpdater];
    if (self.cachedUpdateAvailable && self.updater.sessionInProgress) {
        [self beginUpdateUI];
        [NSApp activateIgnoringOtherApps:YES];
        [self.updater checkForUpdates];
        return;
    }
    if (self.updater.sessionInProgress) return;
    [self setUpdateCheckInProgress:YES];
    self.cachedUpdateAvailable = NO;
    [self.updater checkForUpdates];
#else
    NSAlert *alert = [NSAlert new];
    alert.messageText = @"仅官网正式版支持检查更新";
    alert.informativeText = @"当前为开发测试版。";
    [alert runModal];
#endif
}

- (void)openProductPage:(id)sender {
#if defined(SWORDSMAN_FIREBASE_ANALYTICS)
    SwordsmanAnalyticsLogEvent("mac_popover_product_page_click");
#endif
    NSURL *url = [NSURL URLWithString:@"https://www.ideaboxapps.com/products/swordsman/"];
    [NSWorkspace.sharedWorkspace openURL:url];
}

#if defined(SWORDSMAN_RELEASE_UPDATER)
- (void)setUpdateCheckInProgress:(BOOL)inProgress {
    _updateCheckInProgress = inProgress;
    self.updateButton.enabled = !inProgress;
    self.updateButton.image = inProgress ? nil : self.updateButtonImage;
    self.updateSpinner.hidden = !inProgress;
    if (inProgress) {
        CABasicAnimation *rotation = [CABasicAnimation animationWithKeyPath:@"transform.rotation.z"];
        rotation.fromValue = @0;
        rotation.toValue = @(2 * M_PI);
        rotation.duration = 0.9;
        rotation.repeatCount = HUGE_VALF;
        [self.updateSpinnerWheel addAnimation:rotation forKey:@"checkingUpdate"];
    } else [self.updateSpinnerWheel removeAnimationForKey:@"checkingUpdate"];
    self.updateLabel.textColor = NSColor.whiteColor;
}

static NSString *SwordsmanSparkleDisplayVersion(NSString *displayVersion, NSString *internalVersion) {
    NSString *build = [internalVersion componentsSeparatedByString:@"."].lastObject;
    if (build.length == 0 || [build rangeOfCharacterFromSet:NSCharacterSet.decimalDigitCharacterSet.invertedSet].location != NSNotFound)
        return displayVersion;
    return [NSString stringWithFormat:@"%@ (%@)", displayVersion, build];
}

- (id<SUVersionDisplay>)standardUserDriverRequestsVersionDisplayer { return self; }

- (NSString *)formatUpdateDisplayVersionFromUpdate:(SUAppcastItem *)update
    andBundleDisplayVersion:(NSString * __autoreleasing *)inOutBundleDisplayVersion
    withBundleVersion:(NSString *)bundleVersion {
    *inOutBundleDisplayVersion = SwordsmanSparkleDisplayVersion(*inOutBundleDisplayVersion, bundleVersion);
    return SwordsmanSparkleDisplayVersion(update.displayVersionString, update.versionString);
}

- (NSString *)formatBundleDisplayVersion:(NSString *)bundleDisplayVersion withBundleVersion:(NSString *)bundleVersion
    matchingUpdate:(SUAppcastItem *)matchingUpdate {
    return SwordsmanSparkleDisplayVersion(bundleDisplayVersion, bundleVersion);
}

- (void)ensureUpdater {
    if (!self.updater) {
        NSBundle *bundle = NSBundle.mainBundle;
        self.userDriver = [[SwordsmanUpdaterDriver alloc] initWithHostBundle:bundle delegate:self];
        self.updater = [[SPUUpdater alloc] initWithHostBundle:bundle applicationBundle:bundle
            userDriver:self.userDriver delegate:self];
        NSError *error = nil;
        if (![self.updater startUpdater:&error]) NSLog(@"Swordsman updater failed to start: %@", error.localizedDescription);
    }
}

- (void)beginUpdateUI {
    self.updateUIActive = YES;
    [self.panel orderOut:nil];
    [self.systemStatsTimer invalidate];
    self.systemStatsTimer = nil;
}

- (BOOL)supportsGentleScheduledUpdateReminders { return YES; }

- (BOOL)standardUserDriverAllowsMinimizableStatusWindow { return NO; }

- (void)standardUserDriverWillShowModalAlert {
    [self beginUpdateUI];
}

- (BOOL)standardUserDriverShouldHandleShowingScheduledUpdate:(SUAppcastItem *)update
    andInImmediateFocus:(BOOL)immediateFocus {
    return NO;
}

- (void)standardUserDriverWillHandleShowingUpdate:(BOOL)handleShowingUpdate
    forUpdate:(SUAppcastItem *)update state:(SPUUserUpdateState *)state {
    if (!handleShowingUpdate) {
        self.updateBadge.hidden = NO;
        return;
    }
    [self beginUpdateUI];
    [NSApp activateIgnoringOtherApps:YES];
}

- (void)updater:(SPUUpdater *)updater userDidMakeChoice:(SPUUserUpdateChoice)choice
    forUpdate:(SUAppcastItem *)updateItem state:(SPUUserUpdateState *)state {
    self.cachedUpdateAvailable = NO;
#if defined(SWORDSMAN_FIREBASE_ANALYTICS)
    if (choice == SPUUserUpdateChoiceInstall)
        SwordsmanAnalyticsLogEventWithValue("mac_update_install_confirmed", "target_version",
            updateItem.displayVersionString.UTF8String);
#endif
}

- (void)updater:(SPUUpdater *)updater didFinishUpdateCycleForUpdateCheck:(SPUUpdateCheck)updateCheck
    error:(NSError *)error {
    [self setUpdateCheckInProgress:NO];
    self.updateUIActive = NO;
    self.cachedUpdateAvailable = NO;
}

- (void)updater:(SPUUpdater *)updater didFindValidUpdate:(SUAppcastItem *)item {
    self.cachedUpdateAvailable = YES;
    [self setUpdateCheckInProgress:NO];
    self.updateBadge.hidden = NO;
}

- (void)updater:(SPUUpdater *)updater didDownloadUpdate:(SUAppcastItem *)item {
    self.updateBadge.hidden = YES;
}
#endif

- (void)updateChapter:(NSString *)chapter level:(int)level scene:(int)scene loading:(BOOL)loading version:(NSString *)version {
    self.scene = scene;
    self.loading = loading;
    [self refreshArtwork];
    NSString *sceneName = loading ? @"场景切换中" : scene == 3 ? @"战斗中" : scene == 2 ? @"营地中" : scene == 1 ? @"行走中" : @"标题界面";
    self.chapter.stringValue = chapter.length ? chapter : @"尚未开始冒险";
    self.detail.stringValue = level > 0 ? [NSString stringWithFormat:@"主角 %d 级  ·  %@", level, sceneName] : sceneName;
}
@end

extern "C" void SwordsmanMenuStart(void) {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (!controller) controller = [SwordsmanMenuController new];
        [controller start];
    });
}

extern "C" const char *SwordsmanMenuVersionString(void) {
    static NSString *displayVersion;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        NSBundle *bundle = NSBundle.mainBundle;
        NSString *version = [bundle objectForInfoDictionaryKey:@"CFBundleShortVersionString"];
        NSString *build = [bundle objectForInfoDictionaryKey:@"SwordsmanDisplayBuild"]
            ?: [bundle objectForInfoDictionaryKey:@"CFBundleVersion"];
        if (version.length && build.length)
            displayVersion = [NSString stringWithFormat:@"V%@(%@)", version, build];
    });
    return displayVersion.UTF8String;
}

extern "C" void SwordsmanMenuUpdate(const char *chapter, int level, int scene, int loading, const char *version) {
    NSString *title = chapter ? [NSString stringWithUTF8String:chapter] : @"";
    NSString *build = version ? [NSString stringWithUTF8String:version] : @"";
    dispatch_async(dispatch_get_main_queue(), ^{ [controller updateChapter:title level:level scene:scene loading:loading != 0 version:build]; });
}

extern "C" int SwordsmanMenuIsHidden(void) { return swordsmanWindowHidden.load(); }

extern "C" void SwordsmanMenuSetVisibilityCallback(SwordsmanVisibilityCallback callback) {
    swordsmanVisibilityCallback = callback;
}
