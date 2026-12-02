#import <Foundation/Foundation.h>
#import <TargetConditionals.h>
@import FirebaseCore;
@import FirebaseAnalytics;

static void SwordsmanOnMain(dispatch_block_t block) {
    if ([NSThread isMainThread]) block();
    else dispatch_async(dispatch_get_main_queue(), block);
}

extern "C" void SwordsmanAnalyticsInitialize(void) {
    SwordsmanOnMain(^{
        if (![FIRApp defaultApp]) [FIRApp configure];
#if TARGET_OS_OSX
        NSString *platform = @"macos";
#elif TARGET_OS_IOS
        NSString *platform = @"ios";
#else
#error Unsupported Swordsman Analytics platform
#endif
        [FIRAnalytics setDefaultEventParameters:@{@"client_platform": platform}];
    });
}

extern "C" void SwordsmanAnalyticsLogEvent(const char *name) {
    if (!name) return;
    NSString *eventName = [NSString stringWithUTF8String:name];
    if (!eventName.length) return;
    SwordsmanOnMain(^{
        if ([FIRApp defaultApp]) [FIRAnalytics logEventWithName:eventName parameters:nil];
    });
}

extern "C" void SwordsmanAnalyticsLogEventWithValue(const char *name, const char *key, const char *value) {
    if (!name || !key || !value) return;
    NSString *eventName = [NSString stringWithUTF8String:name];
    NSString *parameterName = [NSString stringWithUTF8String:key];
    NSString *parameterValue = [NSString stringWithUTF8String:value];
    if (!eventName.length || !parameterName.length || !parameterValue.length) return;
    SwordsmanOnMain(^{
        if ([FIRApp defaultApp])
            [FIRAnalytics logEventWithName:eventName parameters:@{parameterName: parameterValue}];
    });
}
