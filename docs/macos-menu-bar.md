# macOS 菜单栏浮窗

日期：2026-11-26。适用版本：Unity 6000.3.28f1 macOS Development／官网 Release。状态：Development构建、主体顶边截图与Dock唤回实测通过；更新流程已在本地诊断包复测，正式版待构建验收。

## 行为

- macOS Player 启动后建立菜单栏入口。点击游戏窗口红色关闭按钮时隐藏游戏窗口，显示菜单栏下方的浮窗；“回到游戏”恢复原窗口。进程保留，Unity 保持后台运行以接收唤回事件；隐藏期间游戏时间速度设为 0、音频暂停，唤回时恢复关闭前的值。
- 状态栏手柄左击保持打开／关闭浮窗；右击显示原生菜单“退出游戏”，选择后调用`NSApplication.terminate:`走应用正常终止流程，与Dock的“退出”语义一致，不强制结束进程，也不经Unity Bridge。
- 游戏窗口隐藏后，从Dock重新激活或再次点按Dock图标都应关闭浮窗并恢复游戏窗口；原生层监听应用激活／取消隐藏通知，并拦截应用委托的重开回调，非隐藏状态仍转交Unity原回调，复用“回到游戏”入口。2026-11-25用Development包在标题界面经辅助功能点击红色关闭按钮，再点击Dock图标，实测主窗口恢复、浮窗消失。
- 浮窗显示当前幕、主角等级、标题／行走／营地／战斗／场景切换状态。幕数标题来自 `GameBattleData`；等级来自 `GameUserData.getUnitBase(0)`，没有游戏进度时显示“尚未开始冒险”。
- 顶部幕信息框内的应用图标为独立按钮，沿用浮窗图标按钮的轻微悬停缩放；点击后交由 macOS 默认浏览器打开 `https://www.ideaboxapps.com/products/swordsman/`。2026-11-25 配置时页面尚未上线，目标地址可用性需在官网上线后复核。
- 卡片优先级：场景切换 → 战斗 → 营地 → 标题 → RPG 时段问候 → 普通 RPG。这里的 RPG 指整个 `GameSceneType.Rpg`（场景索引 1），包括地图移动、对话及商店等同场景 UI；当前卡片选择不判断商店是否打开。背景独立按本机时间切换：06:00–10:59 上午、11:00–13:59 中午、14:00–18:59 下午、19:00–05:59 夜晚。九类卡片时段仍按先前约定的精确范围。
- 官网 Release 使用 Sparkle 2.10.1 从 `https://updates.swordsmen.ai/macOS/direct/appcast.xml` 检查经 EdDSA 签名的 DMG；Development 仍提示仅正式版支持更新。小窗首次显示时只自动检查一次，进程存续期间不再自动检查，Sparkle 定时检查由 `SUEnableAutomaticChecks=NO` 关闭。检查在后台异步执行；按钮置灰、图标换成菊花，结果返回前不允许再发检查请求。首次自动检查发现更新时只显示红点；用户点击按钮会聚焦 Sparkle 已缓存的更新提示，不再请求 appcast。没有待展示结果时，手动检查仍由 Sparkle 完整流程执行，但自定义用户界面驱动抑制其“检查中”窗口，只在发现更新后显示标准更新提示。手动检查仍可找到用户跳过的版本。
- Sparkle 管理 Skip、左上角 X、下载和安装窗口；Skip 记录跳过版本，Skip/X 只关闭更新提示，不自动恢复游戏。用户之后点 Dock 或小窗“回到游戏”才恢复 Unity 游戏窗口。原生层只把 Unity `PlayerWindow` 识别为游戏窗口，避免把 Sparkle 提示误记为游戏窗口。红点从发现更新开始保留；Skip、X、取消下载或失败均不清除，仅在 `didDownloadUpdate:` 确认下载成功时清除。下载／安装状态窗禁用最小化。更新提示使用 `SUVersionDisplay` 显示三段版本和用户 Build；Release 打包时仅定制复制后的 Sparkle 英文文案，内部 `CFBundleVersion` 仍用于版本比较。
- 浮窗顶部用同一幅幕信息边框显示当前幕、主角等级和场景状态；边框内剑图不压边。主体贴住菜单栏下缘；四张时段圆角尖角PNG切图在同一个透明面板的顶部区域伸入菜单栏并指向游戏图标，随面板一起显示和收起。底部直接保留时段背景，两张紧凑的内存／CPU半透明卡片位于按钮栏上方；按钮栏上沿是两端淡出的1pt细线。左侧手柄、右侧双箭头更新图标各为独立方形按钮，金色图标仅在悬停时放大，右侧静态文案分别为“回到游戏”“检查更新”；两组与浮窗左右边缘各留18pt。中间以与顶部幕标题相同的金色、可用时以系统华文行楷显示“天地劫 · 神魔至尊傳”，不显示版本号。
- 运行参数 `-swordsman-disable-menu-bar` 可关闭浮窗初始化，用于排查问题。

## Bridge 更新规则

2026-11-26 本地诊断：单实例 1.0.3 (2) 连续三次“检查更新 → Skip → Dock 返回”及一次“检查更新 → X → Dock 返回”均恢复 Unity 游戏窗口。旧实现的根因是按“可见且有关闭按钮”绑定游戏窗口，Sparkle 更新窗因此覆盖了 `gameWindow` 引用。首次自动检查发现更新后的红点和点击后直接显示已缓存提示也经本地诊断包验证；下载成功清红点、取消下载及正式签发包仍待验收。

- 游戏状态在窗口隐藏或应用退到后台时读取并经 Unity→原生 Bridge 发送一次；恢复前台只恢复游戏时间和音频，不重新读取或发送状态。窗口绑定、隐藏和恢复使用原生通知及事件回调，不使用按帧或定时轮询。
- 原生层自行安排下一整点的一次性回调，并监听系统时间／时区变化；背景和角色卡片仅在图片路径变化时加载。时间变化不经过 Unity Bridge。
- 内存用量、CPU总占用和系统负载由macOS原生API读取，不经过Unity Bridge。系统没有逐次变化通知可提供这些数值；浮窗可见时每2秒采样一次，隐藏时停止。CPU总占用根据相邻两次系统CPU计数求差，首次打开先显示占位符。内存数值按物理内存与空闲／不活跃页面估算，与活动监视器口径可能不同。系统内存压力通知只表示压力等级，不能提供这些数值。
- 数值颜色为浮窗提示规则：可用内存占物理内存≥25%为绿、10%～<25%为橙黄、<10%为红；CPU总占用<60%为绿、60%～<85%为橙黄、≥85%为红；近1分钟系统负载除以当前逻辑核心数，<0.70为绿、0.70～<1.00为橙黄、≥1.00为红。颜色是简化水位提示，不等同macOS内存压力判断。系统负载是最近1分钟运行队列任务数的平均值，单位不是百分比；浮窗提供悬停解释。
- 禁止为菜单状态或图片重新引入周期性 Bridge 调用。2026-11-25 的2×洞窟镜头排查确认，旧实现每0.5秒重复加载三张图片时出现约60–67毫秒周期长帧；同包禁用菜单栏后，用户确认镜头卡顿消失。

## 平台和文件

- `Assets/Scripts/SwordsmanMacMenuBar.cs` 整个文件由 `UNITY_STANDALONE_OSX && !UNITY_EDITOR` 包裹；其他平台的 Player 不编译该逻辑。
- `scripts/macos_menu_bar.mm` 在 macOS 构建后由 `SwordsmanMacBuild.StageMacMenuBar` 编译成双架构动态库，放到 `.app/Contents/Plugins/`。`Assets/` 中没有菜单栏 PNG 或原生二进制。
- 本地 PNG 原稿位于 `Builds/HD4X/static-mvp/work/menu-bar-popover-20261125/`。只有 macOS 构建入口会把四张背景、四张对应尖角切图、状态框、宝剑和九组角色／气泡复制到 `.app/Contents/Resources/`。iOS、Android 和 Windows 的构建不会执行该步骤，也不会把这些图片打入包。
- 四张背景共用一个浮窗排版，角色、气泡、状态框、宝剑按层叠加；动态数值由原生文本控件绘制。参考评审页：`Builds/HD4X/static-mvp/work/menu-bar-popover-20261125/layers/review.html`。

## 已验证及后续

- Unity batchmode 脚本编译退出码 0；Development Player 构建退出码 0；动态库包含 arm64 和 x86_64；`codesign --verify --deep --strict` 通过。
- 2026-11-25整合构建日志：`Logs/battle-camera-boundary-20261125/scene-validation-clean.log`四场景`missingScripts=0`；`mac-build-clean.log`记录Succeeded、0错误、9条既有警告。新版顶部信息框、图标按钮及悬停提示待实机视觉验收。
- 后续菜单布局构建日志：`Logs/battle-camera-boundary-20261125/mac-build-stats-popover.log`记录Succeeded、0错误、0警告；签名校验通过。内存／CPU卡片、菜单栏指向尖角和按钮放大动效待用户实机验收。
- 细化布局后的最终Development构建日志：`Logs/battle-camera-boundary-20261125/mac-build-rounded-notch.log`记录Succeeded、0错误、0警告；`codesign --verify --deep --strict`通过。四张时段尖角切图与包内资源SHA-256逐一一致。紧凑卡片、数值分级色、渐隐分隔线与切图尖角待用户实机验收。
- 双窗口与顶边贴合最终Development构建日志：`Logs/battle-camera-boundary-20261125/mac-build-split-notch-flush.log`记录Succeeded、0错误、0警告；签名校验通过。实机截图`Logs/battle-camera-boundary-20261125/menu-popover-top-flush.png`显示主体顶边贴住菜单栏下沿，只有圆角尖角伸入菜单栏，无跨全宽暗带及额外空隙。标题界面经辅助功能点击红色关闭按钮，再点击Dock图标，实测浮窗消失、游戏主窗口恢复。用户视觉验收仍待确认。
- 用户随后指出主体上下边缘仍有细色带。四张背景均为1024×1536，主体为430×650；原等比缩放只填满430×645，上下各留约2.5pt。改为背景图独立按宽高铺满。首次Development构建`Logs/battle-camera-boundary-20261125/mac-build-background-fill.log`成功、0错误、0警告，签名验证通过；后续按用户要求加入底栏常驻文案与金色图标，待合并构建截图复核。
- 同批UI细化：顶部状态框左侧展示应用图标并作圆角裁切，主副标题向右、向下移至图标旁；九种卡片共用气泡位置上移10pt。底栏双按钮保留悬停放大，移除系统Tooltip，改为按钮内常驻文字和金色图标。`Logs/battle-camera-boundary-20261125/mac-build-popover-polish.log`记录Development构建成功、0错误、0警告，签名验证通过；实机截图`Logs/battle-camera-boundary-20261125/menu-popover-polish.png`显示背景上下铺满且上述布局已生效。通过合成鼠标点击“回到游戏”后，游戏窗口恢复。待用户观感确认。
- 后续视觉反馈指出浮窗相对菜单栏偏高、尖角过窄过尖且未对准状态图标、应用图标模糊、顶栏和卡片标题未光学居中、底栏图标贴边且悬停溢出。主体下移7pt，状态图标坐标改用按钮本地坐标转换为屏幕坐标；四张尖角切图重制为152×32像素、显示76×16pt的宽低圆角形并带细描边；主体圆角外沿加1pt描边；浮窗图标改用1024×1024原始PNG；顶部图文上移6pt、气泡再上移8pt；卡片标题行作1pt光学校正；底栏改为108pt宽的自排版按钮，图标、文字间距固定，悬停缩放上限1.04。`Logs/battle-camera-boundary-20261125/mac-build-popover-outline.log`记录Development构建成功、0错误、0警告，签名验证通过；包内高清图标与尖角PNG的SHA-256与源文件一致。实机截图`Logs/battle-camera-boundary-20261125/menu-popover-outline.png`显示主体从状态栏下沿开始、尖角居中、外描边连续；`menu-popover-outline-hover.png`显示按钮悬停时未越界，合成鼠标点击“回到游戏”后主窗口恢复。用户观感仍待确认。
- 用户再次指出尖角底边上浮约1–2像素、卡片图标偏低、底栏应只有方形图标按钮和独立文案，并要求气泡更高、卡片更矮。待验修改：尖角窗口下移1pt；两张卡片各由92pt压到82pt，压缩上下内边距并按截图光学校正标题行；底栏去掉包裹整组的按钮边框，改为34pt独立图标按钮加静态文字，悬停只放大图标按钮；气泡再上移8pt。待Development构建及实机截图核对。
- `Logs/battle-camera-boundary-20261125/mac-build-popover-compact-footer.log`记录上述布局Development构建成功、0错误、0警告，签名通过；截图`menu-popover-compact-footer.png`显示卡片压缩、独立按钮与气泡位置，`menu-popover-compact-footer-hover.png`显示只有图标按钮放大。点击回归未通过，发现旧的子视图`hitTest`覆盖已不适用于独立按钮，移除后待重建复测。用户同时要求底栏两组按浮窗左右各18pt对齐、中间标题用繁体“天地劫 · 神魔至尊傳”；尖角切图去掉与主体顶边重叠的水平描边，只保留凸起曲线，待新包截图核对。
- `Logs/battle-camera-boundary-20261125/mac-build-popover-footer-align.log`记录修正后的Development构建成功、0错误、0警告，签名验证通过；包内尖角PNG与更新后的源文件SHA-256一致。`menu-popover-footer-align.png`截图显示左右两组各留18pt、中间繁体标题以及尖角单层曲线描边。合成鼠标点击左侧独立图标按钮后，游戏主窗口恢复；上版点击问题已复测消除。用户视觉验收仍待确认。
- 用户指出尖角两侧仍有约1像素高低错位。以`menu-popover-footer-align.png`逐像素核对，主体顶边在物理像素第80–81行，而尖角端点的半透明描边在第79行，叠在菜单栏蓝色背景上形成可见断点；临时将运行中尖角窗口下移1pt会使线条落到第81行，仍有高低差。仅修正四张尖角PNG内部描边端点：从素材底部6px调整至5px并让端点落在不透明底色内，保持窗口位置不变；尚待Development包实机截图验证。
- `Logs/battle-camera-boundary-20261125/mac-build-notch-pixel-align.log`记录修正切图后的Development构建成功、0错误、0警告，签名校验通过；包内夜间尖角与源文件SHA-256一致。`menu-notch-pixel-align.png`实机截图逐像素复核：左端第79行与菜单栏背景接近，描边从主体顶边所在的第80行连续接入，右端同样消除了先前高一行的半透明亮边。当前构建已完成机器与实机截图验收，用户观感仍待确认。
- 状态栏右击退出入口：`Logs/battle-camera-boundary-20261125/mac-build-status-quit-menu.log`记录Development构建成功、0错误、0警告；`codesign --verify --deep --strict`通过。标题界面实测右击手柄弹出唯一“退出游戏”菜单项（截图`status-right-click.png`），左击仍能关闭及重新打开浮窗（`status-left-click-2.png`、`status-left-click-open.png`）；点击菜单项后Player进程正常退出，未使用强制结束。
- 应用启动后用 `lsof` 确认加载动态库和背景。通过 macOS 辅助功能点击红色关闭按钮，进程保持，浮窗出现；点击“回到游戏”，主窗口恢复。未进行剧情各幕的人工状态抽查。
- 更新源、版本协议与签名发布步骤见 [macOS 发布流程](macos-release.md#官网整包更新)。

2026-11-26：用户录屏显示主体收起后尖角仍独立留在菜单栏下方，重新展开后恢复。原因是尖角和主体原先分别由两个 `NSPanel` 管理，关闭时不能保证同一帧一起退场。现将尖角移入主体面板顶部透明区域，保持主体在菜单栏下缘的位置、尖角切图和横向跟随位置；一个面板负责显示与收起。原生代码语法检查通过。修复后的 `1.0.3 (2)` Release 实机截图为 `Logs/macos-release-20261126/notch-normal-1.0.3-b2.png`：尖角与主体顶边连续。使用 Fn+F11 触发 macOS“显示桌面”后，主体和尖角一同隐藏（`notch-show-desktop-fn.png`），再次触发后一同恢复（`notch-after-show-desktop.png`）；该验证发生在标题界面，其他空间和全屏模式未覆盖。相同代码另构建为 `1.0.3 (3)` 用于升级测试。
