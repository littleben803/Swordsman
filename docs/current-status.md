# 项目当前状态

## 2026-11-27 多语言文案改造首要任务（待实施）

产品确认的文案必须与最终构建中实际显示的文案一致。当前 `GameStringData.cs` 的默认字符串与 `Assets/Scenes/level0.unity` 序列化的 `GameStringData.data` 独立保存；标题场景优先读取场景值，只改源码会导致出包后仍显示旧文案。`1.0.5 (2)` 已同步“新章初始”“游戏设置”和通关邀请文案的场景值，并做四场景校验，但这仅修复本轮已知条目。

未来增加英文等语言时，优先建设一份以稳定 ID 管理的多语言文案源，由构建前工具同步所有实际读取位置，并校验缺失翻译、源码与场景差异及最终构建内容；有不一致即阻止正式出包。实施前先盘点全部文案来源、序列化引用与语言切换机制，保持既有 ID、场景引用和存档兼容。此项为多语言开发的最高优先级验收门槛。

## 2026-11-25 洞窟剧情镜头2×顿挫复核（菜单栏周期更新已定位并修复）

用户要求保留敌人出场停镜，修复同一段平移中的周期性顿挫。Player日志的`scene_loaded_3`证明该片段使用战斗场景镜头，而非先前误判的RPG镜头。诊断确认约每0.5秒出现60–67毫秒长帧；macOS菜单栏旧实现同频轮询游戏状态，并在原生层每次重读图片。同一测试包临时禁用菜单栏后用户确认卡顿消失。菜单栏现改为窗口隐藏／应用退后台时单次Bridge更新，时间换图由原生通知与一次性计时器驱动。默认启用菜单栏的Development包已实测：用户确认2×镜头顺畅，关闭与唤回正常；四段主要平移最长帧分别为17.6、15.8、9.3、9.4毫秒，无超过33毫秒的帧。逐动画资源卸载也已移除，以消除偶发的更严重长帧；仅对战斗自动镜头保留长帧位移上限。临时诊断代码已清理；整合新版浮窗布局的Development包已重建成功，待用户复核新布局。详见[诊断记录](verification.md#2026-11-25-洞窟剧情镜头2倍速顿挫诊断)。

## 2026-11-25 RPG剧情镜头地图边界（Development 包已重建，实机手感待验收）

剧情事件目标以格坐标转为镜头目标，实际镜头位置会被地图边界裁住；目标若在可到达范围外，旧实现与上一轮剩余时间实现都可能无法触发移动完成回调。本轮仅在`GameRPGSceneMovement.Update`将实际移动终点裁到可到达镜头边界，到达后仍保留原事件格坐标并触发原回调。脚本编译及四场景Missing Script检查通过，唯一Development包已在原路径重建并通过签名校验。后续复核确认用户提供的洞窟片段实际进入战斗场景，故该RPG修正不作为此片段顿挫已解决的证据。详见[验证记录](verification.md#2026-11-25-rpg剧情镜头地图边界)。

## 2026-11-25 战斗提示与剧情镜头（Development 包已重建，视觉手感待验收）

战斗技能／物品使用标题及获得物品提示已改为与对话文字相同的RGB(169,105,38)，并关闭文字节点的Shadow。非战斗RPG剧情事件镜头平移与角色跟随镜头跨格移动已改为保留本帧剩余时间，避免衔接时空等下一帧；未修改剧情目标、地图或场景资产。Unity脚本编译与四场景Missing Script检查通过，唯一Development应用已在原路径重建成功。GIF可见间歇性的静止帧和较大位移，仍需运行时确认是否另有渲染掉帧；最终视觉与手感待人工验收。详见[验证记录](verification.md#2026-11-25-战斗提示与剧情镜头)。

## 2026-11-25 光标、标题可读性与游戏速度（Development 包已构建，视觉手感待验收）

手动方向键连续移动时，光标跨格保留本帧未用完的位移，避免每格末尾短步；单次移动和非手动剧情／AI光标仍保留原路径。战斗中的技能及物品使用标题、获得物品提示统一使用对话框棕色。设置页在“对话速度”下新增“游戏速度”1×／1.25×／1.5×／2×，默认1×，使用新独立PlayerPrefs键，不修改游戏存档；倍率通过`Time.timeScale`影响使用游戏时间的剧情、战斗、动画、光标及等待，视频在平台支持时同步设置播放倍率。macOS隐藏窗口暂停和移动端剧情长按加速仍按各自原路径恢复时间倍率。

Unity脚本编译及四场景Missing Script检查通过；用户退出旧应用后，唯一Development应用在原路径重建成功并通过严格签名校验。新包设置页简繁截图已核看，运行时设置／对话／奖励提示检查44项通过。实际战斗中的光标手感、技能标题颜色和非1×视频音频仍待人工验收。详见[本次验证记录](verification.md#2026-11-25-光标与游戏速度)。

## 2026-11-24 macOS 官网 Release DMG（已公证，待发行验收）

新增独立 Release 输出，不覆盖原有 Development 应用。Unity Player 构建成功，包内 `CFBundleIdentifier=com.ideaboxapps.swordsman`、`1.0.0 (1)`、Universal `x86_64 arm64`；既有高清资源后处理通过，固定 Release 路径已纳入 LZFSE 校验白名单。`.app` 已用本机 Developer ID Application 与 Hardened Runtime 签名并通过严格校验；Development 应用退出后，Release 应用已在本机实际启动，进程和英文窗口标题通过检查，并正常退出。官网 DMG 已获 Apple 公证 `Accepted`、装订票据，并通过本机 Gatekeeper、签名与镜像校验；正式文件位于 `Builds/macOS/Release/`。尚需干净环境安装、玩法/音视频/存读档、Intel 真机与授权许可验收，未上传官网。详细过程见 [发布记录](macos-release.md)。

## 2026-11-24 macOS 窗口标题与应用图标（Development 包已实测）

按用户最新要求，Unity `productName` 保持 `Swordsman`，仅由 macOS 构建入口把包内 `CFBundleName` 设为 `Swordsman: Heaven’s Fall`。此前直接把 `.icns` 原图设为 Dock 图标会显示方角；现改为读取系统处理后的应用图标，唯一 Development 应用已重建，实际窗口标题与 Dock 水墨人物／剑圆角图标均通过截图核对。此结果覆盖下方 2026-11-19 “productName 已改英文名”的历史描述。当前测试包仍是 Development、ad-hoc 签名；其后的独立 Release 候选包状态见上节。证据见[本轮验证](verification.md#2026-11-24-macos-窗口标题与图标复验)。

## 2026-11-24 iOS 真机 Xcode 工程已刷新（待真机安装验收）

`SwordsmanIosBuild.BuildDeviceChapterTestsAllChapters` 已重新导出唯一真机工程 `Builds/iOS/Device/Swordsman-ChapterTests-AllChapters/Unity-iPhone.xcodeproj`，包含当前报幕画框与其他已接入修改。Unity 四场景校验 `missingScripts=0`、Device 导出 `Succeeded`（0 错误、9 条既有警告）；Xcode `iphoneos` Debug 无签名编译 `BUILD SUCCEEDED`，arm64、Bundle ID `com.ideaboxapps.swordsman`。当前设备在 CoreDevice 中显示可用，但本轮尚未签名、安装或运行；真机画面待用户在 Xcode 部署后确认。`Builds/iOS/Device/Swordsman-ChapterTests-AllChapters-Device-Debug.ipa` 仍是 2026-11-20 的旧文件，不能用它验收本轮代码。证据见[验证记录](verification.md#2026-11-24-ios-真机工程刷新)。

## 2026-11-20 iOS 真机开发包（已构建，待设备验收）

已新增独立的真机构建入口 `SwordsmanIosBuild.BuildDeviceChapterTestsAllChapters`，使用 iOS Device SDK、arm64 和独立的 `Builds/iOS/Device/` 输出，不复用模拟器宏。Unity 四场景校验 `missingScripts=0`，真机 Xcode 工程导出成功；Xcode `iphoneos` Debug 编译与现有开发描述文件签名成功，产物为 `Builds/iOS/Device/Swordsman-ChapterTests-AllChapters-Device-Debug.ipa` 和 `DerivedData/Build/Products/Debug-iphoneos/Swordsman.app`。App 的 Bundle ID 为 `com.ideaboxapps.swordsman`，arm64、严格签名校验和内嵌描述文件设备登记均通过。

本轮未能安装或运行：构建完成时手机在 CoreDevice 中显示 `unavailable`，安装请求无法取得设备连接状态。用户重新连接并解锁手机后，还需完成安装、启动、触控、剧情及资源显示实机验收。详情见[真机验证记录](verification.md#2026-11-20-ios-真机开发包构建)。以下较早章节记录当时的阶段状态。

## 2026-11-20 MVP 历史网络能力退役（源码与场景已修改，构建待验证）

按用户决定，历史错误日志上传、调试战斗存档传输和 Android 激活已从运行源码及标题场景中移除；旧 iOS 激活与 IAP 已在前一阶段删除。历史网络类及激活 UI/回调脚本和对应 meta 已物理删除，Android 本地存读档不再读取 `Active` 偏好；普通档与战斗档的字节格式、槽位和路径未改。当前源码中的 `GameSetting` 仍使用 `UnityWebRequest` 读取资源，设置页官网链接仍由用户点击打开；因此“删除历史服务端通信”不等于“完全没有网络能力”。本阶段尚未完成 Unity 场景编译或 Player 构建，不把历史模拟器包视为新代码的验证结果。详见[验证记录](verification.md#2026-11-20-mvp-历史网络能力退役)。

## 2026-11-20 iOS 真机前置清理（源码已修改，构建待验证）

用户决定移除旧 iOS 激活校验和 IAP。已删除场景切换时的 iOS 原生校验调用、对应原生声明、IAP 脚本及标题场景中的独立对象，并从历史网络类移除这两项专属请求。模拟器宏仍留在当前模拟器导出入口作构建标识，业务源码不再依赖该宏。Android 激活、错误日志上传和调试存档传输各有独立调用，本阶段未删除；因此不能宣称应用完全离线。当前 Xcode 导出仍只支持模拟器，真机导出、签名、运行和触摸验收尚未完成。macOS 和 iOS 均使用旧 Input API；iOS 暂存场景使用的 `StandaloneInputModule` 也属于旧输入体系，输入统一待专项处理。Unity 场景验证因全库资源重导入而在进入场景检查前终止，本轮仅完成静态检查，详见[验证记录](verification.md#2026-11-20-ios-旧激活与-iap-物理删除)。下方模拟器记录保留当时的历史状态，不代表此次清理已完成构建验证。

## 2026-11-20 移动端剧情操作与开发构建空间

iOS/Android Player 已接入虚拟键盘隐藏时的剧情轻触续页、长按 3 倍展示和视频安全区域“跳过”按钮；选项框出现时禁用全屏手势。iOS 模拟器已验证按钮可见、位置与完成回调，真实触控／长按及 Android 包仍待验收。iOS 构建现在每次先替换旧 Xcode 工程、DerivedData 和当前 iOS Bundle，失败时清理半成品暂存 Bundle；不再因一次复制失败遗留数 GiB 文件。详见[移动端剧情操作与构建清理验证](verification.md#2026-11-20-移动端剧情手势与-ios-构建清理)。

## 2026-11-20 iOS 引擎启动页关闭

iOS 模拟器构建入口现与 macOS 一样，在导出期间用 Unity 官方 Splash API 关闭“Made with Unity”页，结束时恢复工程原设置。iPhone 模拟器新 Debug 包冷启动录像确认：短暂黑屏后为工作室 Logo→原片头→菜单，未见 Unity 标识。真机和后续独立 Release 构建入口仍需单独验证。证据见[启动流程记录](startup-logo-prototype.md#2026-11-20-ios-关闭-unity-引擎启动页模拟器已验证)。

## 2026-11-20 移动端工作室 Logo 与片头恢复

已从源码确认 iOS 标题场景原本直接跳过片头，启动 Logo 也只允许 macOS。现让 iOS/Android 图形 Player 沿用 macOS 已有的 Logo→`Movie/Title`→菜单路径。该次 iOS 模拟器构建和冷启动录像已确认三个画面依次出现，阶段日志确认视频首帧后撤 Logo、结束后进菜单；素材、场景及 macOS 应用未修改。原生 Splash 当时未改，现已由上节所述后续构建关闭。Android 因缺 Build Support 尚未构建，真机和音频听感待验收。证据见[移动端启动流程记录](startup-logo-prototype.md#2026-11-20-移动端启动流程恢复ios-模拟器已验证)。

## 2026-11-20 iOS 模拟器构建与移动端横屏

各平台自动分页不再沿用 5 秒停顿，续页等待降至 0.4 秒并立即显示首字；macOS Editor Play Mode 与 iOS 模拟器已通过共享路径计时检查，Android 尚缺 Build Support。左右虚拟控制区仅在 iOS 按 `Screen.safeArea` 内移；QA 模拟器自动检查确认触控矩形均在安全区域内，长对话与显式换行检查继续通过。真实手指触控与阅读节奏待人工验收。隐藏虚拟键盘时的剧情操作已按上节实现。详见[全平台续页节奏](verification.md#2026-11-20-全平台对话续页节奏修正)及[iOS 安全区域验证](verification.md#2026-11-20-ios-分页节奏与虚拟键盘安全区域)。

iOS 对话已按实际字体高度和自动换行分页，QA 模拟器自动检查确认中英文长段落及显式换行文本不漏字、不越界，英文单词不跨页拆开。iOS 战斗光标区分实体按键单次触发与虚拟方向键持续按压，并收紧取消键来源；输入行为尚需人工在战斗场景复现验收。详情见[对话分页与输入验证](verification.md#2026-11-20-ios-对话分页与战斗光标输入)。

2026-11-22 用户 GIF 实际复现 iOS 模拟器战斗移动范围在快速连点后消失、光标回到人物；慢点正常。首次排除模拟器手柄按钮 0 的候选经用户重测仍复现，已撤回。Development 输入日志记录快速点击附近的 `KeyCode.C` 取消；临时 iOS 原生探针进一步确认同操作期间 UIKit 收到无修饰键 `c` 命令，工程内无双击转 C 业务回调。现仅从模拟器取消映射移除 `C`，用户按原操作重测确认红框保持、光标不回跳；真机输入分支未改。临时探针已移除，干净 Debug 构建成功并安装到 iPhone 17 Pro 模拟器，标题启动与包内 SHA 已核对；用户人工确认屏幕/实体 Esc 均正常取消选择。见[本轮排查记录](verification.md#2026-11-22-ios-模拟器战斗取消误触排查)。

Unity `6000.3.28f1` 已安装同版本 iOS Build Support；唯一模拟器 Xcode 工程在 `Builds/iOS/Simulator/Swordsman-ChapterTests-AllChapters/`，Xcode Debug 模拟器应用在 `Builds/iOS/Simulator/DerivedData/Build/Products/Debug-iphonesimulator/Swordsman.app`。iOS 高清 Bundle 单独按 `BuildTarget.iOS` 生成，不复用 macOS Bundle。iOS 主屏幕和 App Store 图标的现代平台槽位均配置选定水墨图，导出的 AppIcon 及 iPhone 模拟器主屏幕已目视确认。Unity 移动端方向只允许左右横屏，iOS Xcode `Info.plist` 与最终应用均只声明这两个方向；该 Unity 设置由 iOS/Android 共用，Android 包尚未构建。

模拟器构建专用宏排除缺失的历史 iOS 激活与 IAP 原生函数，并避免测试时调用旧激活网络接口；真实设备路径未修改，设备构建尚未验证。旧 `Unity.InputSystem.dll` 仅从 iOS 排除；iOS 构建对四场景生成临时副本，移除旧输入模块并配置 `StandaloneInputModule`，原 `InputActionReference` 序列化告警和标题页 Development Console 遮挡均已消失。经用户批准加入 OFL 授权的 Noto Sans SC，仅暂存到 iOS 构建；原 UGUI 文本框高度小于该字体行高且设置为截断，导致标题文字网格为零。iOS 运行时允许文本按实际行高绘制并扩高标题文本框后，标题四项和章节测试入口已在模拟器截图中可见。Device Hub 的 `Capture Keyboard` 原为关闭；开启后实体 Down 键进入 Unity，菜单连续两次从索引 0→1→2。其他场景文字、完整玩法/触摸输入与真实设备发行仍待验收。详见[输入与字体验证记录](verification.md#2026-11-20-ios-输入与字体修复验证)。

## 2026-11-19 应用图标

用户选定 `/Users/ideabox/Desktop/天地劫/Logo_水墨风.jpg` 作为应用图标。原图为1408×1408正方形；因剑柄和剑尖接近上下边缘，未裁切，仅等比转为1024×1024 RGB PNG `Assets/Icon/SwordsmanAppIcon.png`。Unity Standalone 8个和iOS旧版API的9个应用图标槽均指向该资源，导入时关闭mipmap和纹理压缩。唯一macOS Development应用已重建，包内 `PlayerIcon.icns` 实际包含1024、512、256、128、48、32、16像素图；核看1024/128/32像素均无额外裁切。首次启动时Dock仍显示占位图；已在macOS Player加载场景后使用包内同一图像刷新NSApplication图标，并再次重建唯一应用，实际Dock截图确认水墨图标显示。当前Unity安装缺少iOS平台扩展，现代iOS平台图标槽及iOS包尚未验证；Editor旧版槽位读回不等于iOS发行验收。证据见[应用图标验证](verification.md#2026-11-19-应用图标接入与包内验证)。

## 2026-11-19 发行标识与 macOS 窗口名称

用户提供的 Apple Developer Identifiers 截图显示显式 Bundle ID `com.ideaboxapps.swordsman` 已注册；工程已将 macOS/iOS 标识统一为该值。当时曾将 `productName` 与 macOS 窗口标题一并改为 `Swordsman: Heaven’s Fall`；2026-11-24 用户要求 `productName` 恢复为 `Swordsman`，当前状态见本页首节。游戏中文标题美术、玩法和存档代码未改；用户确认不存在已分发旧版，旧本地测试存档不做迁移。Mac 官网分发所需 Developer ID 正式签名和公证尚未执行，详情见[授权与发行记录](security-privacy-and-licensing.md#2026-11-19-发行规划与标识)及[本轮验证](verification.md#2026-11-24-macos-窗口标题与图标复验)。

## 2026-11-19 Unity 6.3 LTS 当前基线

工程已迁移至 Unity `6000.3.28f1`，内置 UGUI `2.0.0`。PC（macOS/Windows）默认窗口改为 `2560×1600`，macOS 唯一 Development 应用按此尺寸和 Universal 双架构构建；无损共享/HC/LZFSE、四场景 Missing Script=0、arm64 与 Rosetta x86_64 高清资源检查及 36 幕章节测试台通过。真 Intel Mac、正常游玩画质和音效仍待用户验收。最新命令、变更和证据见[验证指南](verification.md#2026-11-19-unity-63-lts-升级与唯一应用验证)。以下章节是历史阶段记录。

2026-11-19 公司启动图已更新为原彩色标志加“碧游村工作室 / Biyou Village Studio”，沿用原 PNG 路径和 GUID。唯一 Development 应用重新构建成功、0 错误/0 警告；实际启动截图及片头撤层报告通过，新稿仍待用户视觉验收。见[启动记录](startup-logo-prototype.md#2026-11-19-公司启动图文字更新已构建待用户新稿实机验收)。

用户曾在初次 Unity 6 Player 看到 `trial version` 与 `Development Build`。2026-11-19 再次以 Unity `6000.3.28f1` 构建唯一应用时，授权日志识别 Unity Personal、有效期 `Unlimited`；新包图形启动后标题页与“章节测试台”可见，右下角 `trial version` 已消失。`Development Build` 仍显示，符合当前 Debug 构建选项。未改许可文件、构建许可标志或引擎二进制；完整剧情、真 Intel Mac 和主观画质仍待用户验收。

## 2026-11-16 最新测试包：剧情对话速度与奖励提示

唯一AllChapters应用已加入难度下方“对话速度：正常/快速”，默认正常且保存偏好，快速仅对城镇/战斗剧情文字及自动翻页使用1.5倍率；经验提示/选择框/动画不加速。奖励金币/物品提示改为停留2秒后0.3秒淡出，仍可Ent/Esc关闭。构建0错误/9既有警告，实际Player159项专项/回归通过，签名及603项保护文件校验通过。当前证据Logs/dialogue-speed-20261116/delivery.json；既有难度、统一重试熟练度规则及方案二按键保持。完整剧情手感待用户实机验收。


## 2026-11-15 最新测试包：方案二按键与统一重试惩罚

当前唯一AllChapters应用已更新Ent/Esc和带横线翻页箭头；简单经验110%、承伤90%，其他参数保持；所有难度重试后均不获得本关熟练度，既有总值保留。构建0错误/9既有警告，新包67项难度/结算、61项键盘/界面检查通过，现有存档和工程保护校验通过。当前证据Logs/keyboard-labels-build-20261115/delivery.json；本段覆盖下方旧参数及未打包阶段，完整平衡待用户实机验收。


## 2026-11-15 简单档收敛与翻页控件更新

唯一AllChapters测试应用已合并温和简单档（输出1.1/承伤0.8/经验1.2/回合HP10%与MP5%）、简单/中等/困难名称，以及X/Y按需显示和半透明金属样式。67项难度与59项Player键盘/翻页检查通过，构建0错误/9既有警告，现有存档和工程保护检查通过。参数与边界以[difficulty-mode-proposal.md](difficulty-mode-proposal.md)为准，运行证据见[verification.md](verification.md)最新条目；全程平衡待用户实机验收。


## 2026-11-13 地图修订已归档并统一更新唯一测试包

上方全部修订已获用户美术GO，本次Map13/Map20/Map20-1/Map21/Map22-1归档完成，并与此前Map01/02/03/04/12/13-1及Map18四组8帧一起入包。唯一AllChapters应用直接更新，没有中间或历史应用副本。Unity脚本与4场景Missing Script=0；Development构建成功，0错误、9既有警告，670.311秒。高清缓存1819项仅19项改变，1800项复用；整包更新并验证约586.104秒，不等同于全部图片重导入。

签名深度严格校验通过，应用身份未变；包内Bundle与构建输出及缓存SHA一致。实际新应用静态检查1819项、472探针、2005个图集Sprite通过；18/21/22幕实际场景检查通过且saveWrites=0，108份既有存档哈希保持。原资源/场景/业务/工程设置保护检查通过，Git路径状态与开始一致。运行加载检查不代替用户整体视觉/剧情验收，用户实机待确认。

证据：`Builds/HD4X/static-mvp/work/map-revisions-final-archive-20261113/delivery.json`、`build-verification.json`及`run-context.json`定位日志。本段覆盖此前“其余地图完成后再构建”的延期状态。

## 2026-11-13 Map13-1原色调版已美术GO并归档

用户确认“验收GO，归档吧”。仅当前Map13-1按OLD原色调校准版 `4513b5455550f427` 获整图美术GO；已原样替换approved PNG及同名元数据，保留11份原生高清重绘来源/几何，更新构建器一处批准SHA、唯一机器清单与原评审条目GO标记。月夜版继续已撤回，Map13/Map20/Map20-1其他候选状态不扩展为GO。

候选/批准稿/评审PNG逐字节一致，原版/Sprite/Meta/GUID、其他批准稿及待验收候选、11份原生分块哈希保持；应用/Bundle/导入缓存目录指纹前后相同。未启动Unity，Debug/Bundle/Player未运行，当前为“美术已验收、新版待入包”，继续等用户其余地图完成后统一构建，不宣称本版实机通过。证据 `Builds/HD4X/static-mvp/work/map13-1-old-tone-revision-20261113/approved-resource-verification.json`。下方待确认描述为此前制作阶段历史。

## 2026-11-13 Map13-1撤回月夜版，按OLD原色调修订候选待确认

用户纠正“不应该是晚上，就按照old的图高清优化重绘”。此前“OLD应为月夜”的定性撤回，不作为原图事实；月夜候选1b1dc72205d7d9bc已退役，禁止归档/入包。本轮保留已有原生高清重绘的11份分块/完整物件细节，按OLD实际材质色调和明暗校准，不从低清放大充当新纹理、不新增昼夜效果。内置ImageGen一次生成原色调参考（1400×1123，仅取平滑色调关系），最终384×308局部RGB校准场以75%OLD、25%本轮参考构成，作用于原HD原坐标，不重采样或扭曲纹理。保留灰蓝瓦、暗红木构、灰白花、绿色及橙色植被、山石土黄与冷灰的区别，无整体月夜蓝色偏色。

候选4096×4096，版本 `4513b5455550f427`。Alpha及全透明像素差异0；原版/Sprite/Meta、approved/元数据、11份既有原生分块、其他已GO图、Map13/Map20/Map20-1候选和构建器哈希保持。原尺寸屋瓦、亭内、山石、花树/栈道四组当前侧直接来自最终PNG。统一原条目 `6c42123903077dc1` 已更新完整图/局部/缩略图与入口缓存，HTTP及隔离Chrome版本/加载/100%尺寸通过。RGB广域色调误差数值降低只作为校准检查，不代替用户美术确认。

仅新增候选、更新统一评审及验收记录；未改运行代码/场景/配置、原资源、GUID、Bundle/导入缓存或应用。Debug/Bundle/Player未运行，approved未替换，继续等用户验收GO及全部地图完成后统一构建。证据 `Builds/HD4X/static-mvp/work/map13-1-old-tone-revision-20261113/verification.json`、`browser-check.json`与`report.md`。下文月夜内容仅为已撤回制作历史。

## 2026-11-13 Map13-1恢复OLD月夜光照候选待确认

用户指出Map13-1应为OLD中的月色夜景。对照确认原屋瓦/石阶/山石冷色、亭内和树下暗部，与当前HD偏亮暖色的日景感不同。本次内置ImageGen一次生成月夜照明参考（实际1400×1123，仅用光照参考，不充当4096高清纹理），提取384×308平滑局部RGB增益场，80%参考本次照明、20%参考OLD低频亮暗/色调；逐像素乘于现有HD原坐标，未重采样原HD、未迁移生成稿几何或细节。没有新增月亮、灯具、光束、雾或其他物件。

候选4096×4096，版本 `1b1dc72205d7d9bc`。Alpha与全透明像素差异0，源图/Meta/Sprite、approved/元数据、其他已GO地图、Map13/Map20/Map20-1候选和构建器哈希保持。原尺寸屋瓦、亭内、山石、花树/栈道四组当前侧直接裁切最终PNG；另有OLD／修前HD／月夜候选整图布局对照。已更新统一原ID `6c42123903077dc1` 完整PNG、局部、缩略图和41入口缓存；HTTP字节一致，隔离Chrome从总入口核对版本、加载和100%4096×4096尺寸及待验收/待入包状态通过。照明改变不宣称像素RGB整体不变，几何保持来自原图无位移的逐像素光照运算。

本阶段仅离线候选和评审/验收记录；未改业务/场景/配置、原资源、GUID、Bundle/导入缓存或应用，Debug/Bundle/Player未运行。当前done=false，等待用户整图美术确认后再归档，地图全部修完再统一构建。证据 `Builds/HD4X/static-mvp/work/map13-1-moonlight-repair-20261113/verification.json`、`browser-check.json`和`report.md`。

## 2026-11-13 Map13局部衔接修订候选待确认

用户指出牌匾上方横梁中央花纹、上下金线与两侧木质不一致。内置ImageGen一次生成连续木梁供体（1961×802），只装配中央梁面，去掉异材质矩形和金线。使用上一版清晰九曜玄明候选作底图，牌匾及梁下所有区域完全保持。变化30258像素；牌匾、梁下区域、范围外及Alpha差异0。 当前版本 `5f148957f6c600ee`，4096×4096。本版继续包含此前牌匾清晰修复；Map20-1候选保持不变。已更新统一原条目完整PNG、原尺寸局部、缩略图及入口缓存，HTTP字节一致，隔离Chrome从总入口核对版本、加载、100%尺寸及待验收/待入包状态通过。原版/Sprite/Meta、approved及元数据、已GO地图、构建器哈希均保持；未改运行代码/工程配置/Bundle/缓存/应用，Debug/Bundle/Player未运行。当前done=false，待用户美术确认后再归档，不提前构建。证据 `Builds/HD4X/static-mvp/work/map13-beam-material-repair-20261113/verification.json`、`browser-check.json`和`report.md`。前轮候选制作记录保留为历史，本版PNG为最新评审对象。

## 2026-11-13 Map20局部衔接修订候选待确认

用户确认蛇头造型正确，但四处周围出现黑色蒙层。本版保留上一版蛇头，内置ImageGen四次只生成背景连续修复供体，重新按原高清背景照明装配栏杆、门框、柱面和地砖。首轮保护范围夹带头后暗色像素，已根据原尺寸坐标收紧到蛇头/颈部实际轮廓后复核；不再保护宽背景黑团。变化30639像素；蛇头/颈部保护区、牌匾、范围外及Alpha差异0，无新增实体灯。 当前版本 `11472a93a1a62e65`，4096×4096。本版继续包含此前牌匾清晰修复；Map20-1候选保持不变。已更新统一原条目完整PNG、原尺寸局部、缩略图及入口缓存，HTTP字节一致，隔离Chrome从总入口核对版本、加载、100%尺寸及待验收/待入包状态通过。原版/Sprite/Meta、approved及元数据、已GO地图、构建器哈希均保持；未改运行代码/工程配置/Bundle/缓存/应用，Debug/Bundle/Player未运行。当前done=false，待用户美术确认后再归档，不提前构建。证据 `Builds/HD4X/static-mvp/work/map20-snake-background-repair-20261113/verification.json`、`browser-check.json`和`report.md`。前轮候选制作记录保留为历史，本版PNG为最新评审对象。

## 2026-11-13 Map13／Map20／Map20-1牌匾与蛇头候选待确认

用户指出三处牌匾「九曜玄明」模糊、Map20下方四处蛇头被画成灯、Map20-1左侧蛇嘴误带实体灯。内置ImageGen共8次局部编辑：三张牌匾独立重绘清晰九／曜／玄／明，保留各自原框与明暗；Map20四处完整蛇头以Map13对应位置作设计参考，去除灯笼玻璃/笼框/吊挂；Map20-1左侧蛇嘴保留口内暖光、完成下颌，去掉实体矩形灯。仅新供体局部一次等比缩小取样和窄边缘拼接；没有旧模糊字回贴、全图调色、网格/光流变形。

三张均4096×4096，版本依次 `fdf96bd8c1d4a61c`／`543c556b42778ae8`／`8b42bc7c6ddbf469`。修改27568／69220／35696像素，三图范围外和Alpha差异均0；原版图/Meta、Sprite/Meta、approved PNG/元数据、已GO Map01/02/03/04/12和构建器哈希保持。统一原条目保留ID并更新完整PNG、缩略图、8组原尺寸局部及41个入口缓存；最终PNG/HTTP一致，隔离Chrome从总入口核对版本、加载、100%4096×4096尺寸及待验收/待入包状态通过。助手已观察原尺寸全部局部、整图修前/修后布局及浏览器页面，未宣称用户本版美术GO或实机验收。

只更新离线候选和评审/验收记录，approved、代码、工程配置、Bundle/导入缓存和应用未改；Debug/Bundle/Player未运行，继续等用户全部地图修完统一构建。任务 `Builds/HD4X/static-mvp/work/jiuyao-plaque-snake-repair-20261113/` 内含baseline、原生输入/提示词/供体、generation-index、verification、review-publication、各图browser-check和report；当前done=false，待用户确认后再归档。

## 2026-11-13 Map04修复已美术GO并归档

用户确认“验收GO，归档吧”。已将验收版本 `a3974f4b6c3b85f0` 原样替换至原approved路径，更新同名PNG JSON、构建器仅此资源批准SHA、唯一清单和统一评审美术GO标记。完成范围为离线美术验收及approved替换，继续显示“新版待入包”；不是本版实机验收。原版图/Sprite/Meta/GUID、其他地图批准资源、Bundle/增量缓存和唯一应用保持，本次应用/Bundle/缓存目录指纹前后相同。未启动Unity，Debug/Bundle/Player均未运行，遵照用户要求等待其他地图修完后统一构建。证据 `Builds/HD4X/static-mvp/work/map04-edge-seam-repair-20261113/approved-resource-verification.json`。下文待确认描述仅对应此前候选制作阶段。

## 2026-11-13 Map12修复已美术GO并归档

用户确认“验收GO，归档吧”。已将验收版本 `57c8fcf0981c2859` 原样替换至原approved路径，更新同名PNG JSON、构建器仅此资源批准SHA、唯一清单和统一评审美术GO标记。完成范围为离线美术验收及approved替换，继续显示“新版待入包”；不是本版实机验收。原版图/Sprite/Meta/GUID、其他地图批准资源、Bundle/增量缓存和唯一应用保持，本次应用/Bundle/缓存目录指纹前后相同。未启动Unity，Debug/Bundle/Player均未运行，遵照用户要求等待其他地图修完后统一构建。证据 `Builds/HD4X/static-mvp/work/map12-pillar-assembly-20261113/approved-resource-verification.json`。下文待确认描述仅对应此前候选制作阶段。

## 2026-11-13 Map12完整石柱拼接修复候选待确认

用户红框的上下错位来自既有去多余灯补片右边界x800穿过完整石柱，柱帽和石缝两半高度不同。本次内置ImageGen一次完整柱体局部编辑，753×2087原生稿一次等比取样，以完整柱体跨缝合成，不恢复带额外灯具的旧分块。底部原灯具按完整轮廓保护，没有回贴低清字形、非刚性形变或整图调色。

候选4096×8192，版本 `57c8fcf0981c2859`。变化147666像素；掩码外、Alpha、底部灯具保护区及相邻黑色空区差异0；原版、原Sprite、approved PNG及元数据哈希保持。统一原条目 `e074ec4b5f764539` 已更新完整PNG、整根石柱原尺寸对照、缩略图和缓存，HTTP与隔离Chrome从总入口核对版本/自然尺寸/100%尺寸通过。助手观察原尺寸整柱及用户完整区域，尚不代表用户美术GO或实机验收。任务证据 `Builds/HD4X/static-mvp/work/map12-pillar-assembly-20261113/verification.json`、`browser-check.json`、`report.md`。

本阶段仅新增离线候选及评审/验收记录；未改其他地图批准资源、业务代码、场景、配置、Sprite/GUID、Bundle、导入缓存或应用。Debug/Bundle/Player未运行，遵照用户所有地图修完后统一构建。Map04候选仍待用户确认；Map03此前已按GO归档，均未由本阶段入包。

## 2026-11-13 map04 外缘黑底与树叶地面竖缝候选待确认

用户指出左上岩体外缘黑色像素和右侧竖向宫格色差。核对黑边是原Alpha轮廓内生成RGB未铺满，不是透明度不足；本次保留Alpha及轮廓，内置ImageGen两次局部编辑，边缘仅补匹配新岩面RGB，不以侵蚀Alpha削掉岩体。少量生成边界未到原轮廓的像素，只延展本次生成的相邻有效岩色，不回贴旧低清RGB。竖缝仅在x1260附近做连续叶片/土面局部装配，树干/树根核心保护。

候选4096×4096，版本 `a3974f4b6c3b85f0`。左缘15730个选定黑底像素已补齐，检查掩码内剩余0；Alpha、全透明区域、树干/树根核心、修改范围外差异均0。灰/白底边缘及竖缝三组原尺寸对照直接来自最终PNG。已更新原ID `a67d95dbe9ee452b` 的完整对照、局部、缩略图及缓存版本，实际隔离Chrome核对加载和尺寸。原版/approved/Sprite/GUID、其他地图、代码、Bundle/缓存和应用未改；Debug/Bundle/Player未运行，待用户本版确认后再归档，全部地图修完再统一构建。证据 `Builds/HD4X/static-mvp/work/map04-edge-seam-repair-20261113/verification.json` 与 `browser-check.json`。

## 2026-11-13 最新状态：map03接缝修复已美术GO并归档

用户确认“验收ok，GO”。已将版本 `dfcc8ada7e2c1fc0` 原样替换至approved map03，更新同名JSON、构建器一处批准SHA、唯一清单和评审美术GO标记；保留待入包状态。原版/Sprite/GUID、map01/02已批准稿、RPG-map02、Bundle、导入缓存与应用均未变。未启动Unity，未运行Debug/Bundle/Player；继续等其余地图修完再统一构建。证据 `Builds/HD4X/static-mvp/work/map03-seam-repair-20261113/approved-resource-verification.json`。下文待确认/approved未改描述仅对应制作阶段历史。

## 2026-11-13 map03 接缝修复候选待确认

用户红框对应横竖分块接缝已制作离线候选，版本 `dfcc8ada7e2c1fc0`，统一原条目完整对照与七组原尺寸局部已更新。7份局部供体来自9次内置生成（2次退回），只合成接缝邻域，洞口/完整道具保护区、Alpha和范围外保持。原版、approved及现有应用未改；当前待用户完整美术确认。map01、map02已美术GO并归档，但均尚未构建本轮修订；继续按用户要求全部地图修完再统一打包。证据 `Builds/HD4X/static-mvp/work/map03-seam-repair-20261113/verification.json`。

## 2026-11-13 最新状态：map02 汾陽道已美术GO并归档

用户确认“验收ok，GO”。已将版本 `94c0e0cc0baf1e84` 原样替换至approved map02，更新同名JSON、构建器一处批准SHA、唯一清单和评审美术GO标记；保留待入包状态。原版/Sprite/GUID、map01已批准稿、RPG-map02、Bundle、导入缓存与应用均未变。未启动Unity，未运行Debug/Bundle/Player；继续等其余地图修完再统一构建。证据 `Builds/HD4X/static-mvp/work/map02-fenyang-inscription-20261113/approved-resource-verification.json`。下文待确认/approved未改描述仅对应制作阶段历史。

## 2026-11-13 map02 繁体石碑字候选待确认

已局部重绘竖排「汾陽道」，版本 `94c0e0cc0baf1e84`，统一原条目完整对照已更新。仅碑面掩码内12304像素变化，周围与前景草木、Alpha均未变；原版、approved、构建器和应用保持。尚未美术GO，不归档或打包；等待本版确认，其他地图继续按用户后续指令处理。证据 `Builds/HD4X/static-mvp/work/map02-fenyang-inscription-20261113/verification.json`。

## 2026-11-13 map01 美术GO，资源已替换，构建延期

用户已确认本版 `a1e0c6a583917a08` 整图美术GO。已用同一批准PNG替换高清正式资源approved、更新几何元数据中的版本/验收记录及构建器map01的校验值，后续统一打包将读取本版。对照页美术GO、待入包同时标记。原版、15张原生分块、Sprite/GUID、现有Bundle、导入缓存与唯一应用未改；本轮未启动Unity或执行Debug/Bundle/Player构建。待其他地图按用户后续指令修完后，再统一构建，当前不推定本版实机通过。证据 `Builds/HD4X/static-mvp/work/map01-full-geometry-redraw-20261113/approved-resource-verification.json`。下方待确认描述为制作阶段历史状态。

## 2026-11-13 map01 拼接修复待确认

首版 `b870167405759958` 因后处理覆盖楼梯/桌椅、回贴旧字和跨窗框接缝被退回。已按用户授权保留15张原生分块，只修离线拼接；取消地砖覆盖与旧字回贴，调整完整区域与背景接缝。当前4096×4096候选版本 `a1e0c6a583917a08`，统一原条目完整对照及十组原尺寸局部已更新。14处完整区域像素检查、源/批准稿/原生分块哈希、Alpha/黑区、评审HTTP与隔离Chrome渲染检查通过；不等于用户美术确认。原版、approved、Unity资源及唯一应用未改，Debug未运行。待用户整图确认后再入包。详见[静态美术MVP](static-art-mvp.md)及 `Builds/HD4X/static-mvp/work/map01-full-geometry-redraw-20261113/report.md`。

## 当前安装包规则（2026-11-12，覆盖下文历史产物说明）

用户明确只保留 `Builds/macOS/Swordsman-ChapterTests-AllChapters.app`。历史、实验、普通/高清预览、独立测试及CacheBenchmark应用已全部退役并清理，不保留整包回退副本。唯一构建入口为 `SwordsmanMacBuild.BuildDevelopmentPlayerChapterTestsAllChapters`，Unity直接输出到该路径；不得先生成另一份应用再复制覆盖，不再创建其他 `.app` 名称。旧入口及 `-swordsman-cache-benchmark` 参数已移除/拒绝。

资源Bundle、稳定导入缓存、原版资源、批准稿/原始生成输入、评审和最小验证证据继续保留。下文旧应用名、独立输出及保留说明仅是历史记录，不是当前保留清单或后续打包指令。本轮清理未改变资源、美术或用户实机验收状态。


## 公司 Logo 启动页（2026-11-13）

用户已批准透明公司终稿并授权替换、去除额外文字/Loading动画、验证并更新唯一应用。启动层改为只显示公司PNG，英文粗体、中文较小细体，保留原片头与无固定等待衔接。批准PNG逐字节接入、原GUID不变；Unity实际2560×1600 RGBA32与四场景检查通过，Editor衔接/跳过/缺片检查通过；唯一应用已更新，最终Development构建0错误/9既有警告，1819项高清缓存复用、0重导入。最终实际Player报告passed=true，公司页无Loading/额外文字，启动时隐藏全局HD标记；原片头结束回调、签名及2044项保护文件检查通过。引擎Development水印保留，2026-11-13用户明确反馈“验收没问题，就用这版”，本项实机验收完成。当前机制、证据及结论以[启动记录](startup-logo-prototype.md)和唯一清单 `startupStaticLogo` 为准，不计入1819项HD Bundle。

正式非Development包不显示Development Build水印；当前唯一应用仍保持已验收的开发包。2026-11-13后续授权已解除公司Logo对开发包/章节测试标志/启用参数的依赖，源码在macOS图形运行默认显示，批处理和其他平台不启用。正式条件脚本编译及新程序集启用检查已通过，Editor无启用参数的默认启动、首内容帧撤层、跳过及缺片回归均通过；未构建Player、未重建或停止现有游戏。详见[启动记录](startup-logo-prototype.md)。

- 更新日期：2026-11-03
- 技术基线：Unity `6000.3.28f1`（2026-11-19 升级；旧基线见历史验证）
- 目标平台：macOS
- 状态：基于当前本地代码、配置和既有日志完成初次盘点

## 已确认事实

最新交付：2026-11-04 索引31至35制作、148项完整OLD/高清对照及376纹理AllChapters隔离Debug包完成；用户逐幕美术和最后正常剧情实机待确认。详细范围与证据见本文末尾，历史记录按各自日期保留。

2026-11-02当前收尾：用户在原版/高清对照评审后确认“没问题，收尾吧”，第零～第二幕18张美术确认与归档/接入阶段已关闭，三个固定地形工作包完成。当前64项静态纹理美术均已确认，第零～第四幕30固定地形已接入；本轮不额外声明新一轮整幕剧情实机通过。64项PNG、当前测试应用和代码均未修改，后续幕未启动。收尾记录`Builds/HD4X/static-mvp/evidence/chapter0002-floor-closeout.json`。

本轮检查64组PNG/元数据、145重点保护文件及两套当前对照页链接通过；新18元数据仅追加用户确认。清理80个已验证重复输入/过程脚本文件，约71.86 MiB，完整inputs、提示词/来源、当前最终图、原尺寸对照、实际运行证据及已有应用/存档保留。修改5个相关文档及本批索引/元数据，未重建Debug包；沿用上轮0错误/9警告构建结果。Git无新增异常，未提交/推送。自动检查曾一次退出-11、独立重跑退出0的未定位原因及原Camp34读取限制仍在记录中；不影响本次按用户指令关闭美术归档阶段。以下为历史交付过程。

2026-11-02最新交付：用户已确认第三、四幕及石拱本批实机通过；第零～第二幕18张固定地形已按“完成后直接替换”授权制作、归档并接入同名AllChapters。当前64纹理：46单图含30固定地形、14头像图集54表情、3UI和1道具；原46项PNG/元数据保持。内置ImageGen18次逐张重绘，保留原Alpha、几何、选帧和账册/石牌原字迹；新18张用户逐张美术与实机确认尚待验收。评审`Builds/HD4X/static-mvp/work/chapter-00-02-fixed-terrains/index.html`，当前报告`Builds/HD4X/static-mvp/evidence/chapter0002-floor-integration-validation.json`。

本次实时构建0错误/9警告，四场景Missing Script=0；85探针/28排除/3几何回退、30项资源与回退、五幕90次真实攻击/技能UI选帧检查通过；测试台36幕/隔离存档及36包内战斗起点回归通过。18张实际截图已生成，助手观察新增三幕9张，高清与尺寸正常。第一幕旧资源检查首次内容通过后退出-11，单独重跑内容通过且退出0，根因未定位、日志保留；原Camp34普通读取限制仍保留。196723保护文件未变；仅改3个HD接入/显式检查C#、5份文档并新增本批资源/证据，原版人物动作、玩法、存档、场景/Prefab/Shader及配置未改。正常AllChapters已打开第零幕剧情，交用户复验第零～第二幕18张，未开始第五、六幕。以下46项及离线返工记录为历史阶段。

2026-11-02当前交付：完整石拱连续重绘已获用户确认并替换进同名AllChapters，构建Succeeded、0错误/0警告。46项纹理仅更新map03，其他45项批准PNG/元数据保持；六项资源/真实入口/缺包坏包检查、第三幕18特写UI选帧和70原版进场帧通过。6张实际渲染截图已生成，助手查看10/15/18进场帧未见原黑凸块和灰地缝，用户正常剧情尚待复验。当前报告`Builds/HD4X/static-mvp/evidence/chapter03-arch-continuous-integration-validation.json`。196725保护文件未变，代码只改构建器一处哈希；新增归档来源/检查证据、修改5份相关文档，无玩法/存档/人物动作/原版资源/配置改动。正常测试包已打开，观察到第三幕正常剧情在运行，保留当前状态供用户验证，第零～第二幕18张继续等待用户实机GO；以下离线返工/旧包记录为历史阶段。

2026-11-02最新返工：第三幕石拱旧修复在用户实机中发现两个黑色凸块及下沿粗糙，未通过。本次完整石拱连续重绘候选已完成，待用户美术确认，评审页`Builds/HD4X/static-mvp/work/chapter-03-arch-continuous-redraw/index.html`。本次仅离线生产，现役46项AllChapters/approved均未覆盖；无Debug构建。具体来源、原尺寸对照、70帧原人物离线合成和69重点保护哈希见同目录delivery/verification；离线结果不等于实机通过。只新增本批work产物并更新MVP/唯一清单/本文，未改代码或原版资源；第零～第二幕18张继续等待最终复验GO。下文为上一轮接入记录。

2026-11-02当前阶段：用户已确认第三、四幕12张固定地形与第三幕石拱修复的完整离线美术，已统一归档并接入同名AllChapters Development包。当前46张静态纹理：28单图（含12固定地形）、14头像图集/54表情、3UI及1桌面片；修复map03替换已有条目，不重复计数。全部36幕216张Floor固定地形已纳入唯一清单（索引32为8张、35为4张复用6帧，原选帧共218），378源记录/171工作包不变。第零～第二幕18张仍未制作，等待用户本批正常剧情实机复验通过。

实时重新构建Succeeded、0错误/9警告，四场景Missing Script=0。67资源探针/28排除/3错误几何回退、21项正常及缺包/坏包检查通过；第三、四幕各3个真实攻击/技能入口×6地形选帧共36项UI检查保持512×256尺寸，第三幕70原版入场帧运行检查通过。生成并核看9张1280×800实际渲染截图，地形已高清、洞口第10/15/18帧灰地缝未见；均为受控检查入口，用户正常剧情验收仍未通过。36幕测试台/隔离存档及包内战斗起点回归通过；原索引34缺失Camp34造成的普通营地读取限制保留。唯一当前接入证据：`Builds/HD4X/static-mvp/evidence/chapter0304-floor-integration-validation.json`；旧34项及更早报告仅证明各自历史范围。

196723个保护文件路径/数量/哈希不变，原版资源、人物动作、业务/存档、场景/Prefab/Shader、工程配置和其他应用未改。当前仅改高清构建器、解析器及显式Development检查3个C#和5个相关文档；固定地形仅精确12路径准入，UI采用1/HD_PPU，并补齐单图缓存命中时几何校验。新增12张approved地形及其来源归档，替换批准map03，保留旧map03回滚副本至用户确认；普通默认路径不启用替换。接入阶段无新增ImageGen调用；之前25次离线生成来源保留。临时导入/回退克隆已清理，Git无本轮新增异常文件，未提交/推送。测试台已正常打开选中第三幕「狂剑客」等级11，Enter开始剧情；F9返回后选第四幕「隐者」等级9。等待用户复验后才进入18张补制阶段。

以下2026-11-01诊断/34项交付为历史阶段记录，后续处理与当前状态以上文及唯一清单为准。

2026-11-01最新实机反馈尚未通过：用户前三张截图对应原版战斗特写Floor_03_t2/t1/t5，是之前`texture/stage`整体排除造成的高清覆盖范围缺口；第三/四幕12张固定地形变体已补盘点，尚未授权制作。第四张洞口遮头定位到原版Eanm_08预裁切帧，原版/高清底图Alpha均全255，不能认定为透明通道丢失；进一步同坐标对照已确认：高清石拱局部下沿向上收缩，使原版石面位置露出灰地，与人物预裁切线之间出现缝隙；待局部修复，不能直接挖透明洞或改人物动作。当前只读诊断见`Builds/HD4X/static-mvp/work/chapter-03-04-runtime-diagnosis/diagnosis.json`及MVP对应记录。本阶段仅更新诊断证据与3文档，未改代码、原版资源、工程配置或运行包，Debug构建未运行；下述既有接入通过不包含攻击特写高清验收，也不代表第三/四幕用户正常剧情已通过。

2026-11-01 静态美术当前交付：仅执行[静态美术MVP](static-art-mvp.md)及唯一机器清单。类型样板、第一/二幕用户正常剧情实机验收已通过；第三/四幕27单元离线美术及7张图集均获用户确认，已统一归档。当前AllChapters包包含34项静态纹理：16单图、14头像图集/54表情、3UI图集及1桌面片。未选切片、角色、动作、连续帧和特效继续用原版，正式默认替换未启用。

本轮按用户指定重建`Builds/macOS/Swordsman-ChapterTests-AllChapters.app`，Development构建Succeeded、0错误/9警告；四场景Missing Script=0。当前唯一接入报告为`Builds/HD4X/static-mvp/evidence/chapter0304-integration-validation.json`。旧8/14/19/22项报告保留历史阶段含义，普通包、旧HD预览包和旧ChapterTests包未重建。

55个资源探针、24排除项、2几何回退、两幕真实资源入口（第三幕地图/标题/17表情/26原版初始化单位，第四幕地图/云层/标题/21表情/22原版初始化单位）、RPG02、第一/二幕及RPG00回归、缺包/坏包回退共15项检查通过。测试台36幕入口/隔离存档回归和新包36个合成战斗起点重载通过。索引34原版Camp34缺失：仅冻结战斗重载通过，普通营地读取仍单列阻塞；其余35幕普通读取通过。

助手已观察1280×800实际两幕地图/新头像检查帧、第三幕原版两主角/营火同屏、第四幕楼梯/云层及部分屏幕下缘单位。这些属于暂停剧情的资源入口检查，未显示全部初始化单位，不代表正常剧情或所有分支已验收。当前第三、四幕待用户正常剧情实机确认；测试台已打开并选中第三幕，Enter剧情开场，F9返回后选择第四幕，推荐等级分别11/9。交付实例使用正常测试目录，未携带自动检查参数。CUA坐标点击的本机坐标映射限制已记录，选幕使用键盘完成，本轮未修改测试台交互。

196717个保护文件路径、数量和哈希不变；装配冻结1335文件中仅获授权替换的FACE02批准PNG/JSON更新，其余1333保持。临时导入、StreamingAssets、回退克隆、旧目标应用临时克隆均已清理，已确认FACE02旧图/元数据留本批rollback供待实机确认期间回滚。当前视觉评审work保留至用户实机验收，不提前删原版/来源。代码仅调整高清构建规格、精确解析白名单及Development显式资源检查；业务、存档格式、原版资产、场景/Prefab、工程配置、签名、其他应用和已有手动/正式存档未改，无新依赖/网络/权限。Git检查无本轮新增异常文件，未提交/推送。

角色身份库48族、14族已有确认身份；当前54获准表情的原生输入及必要来源按唯一清单维护。第三/四幕13张最终纹理进入approved（6单图、6新头像图集、1扩展FACE02），头像/地图来源进入inputs，6新人身份母版继续保留。共用FACE04_t4/t6仅生产一次，已有头像及RPG00复用；第四幕结束后的RPG03/04与Camp04归第五幕前置，本轮未扩围。后续顺序以当前用户要求为准：第三、四幕复验通过后先补第零～第二幕18张，再安排后续幕。

Swordsman 是《天地劫：神魔至尊传》的 Unity 重制工程，包含标题、RPG 探索、营地和战斗四个主要场景。当前架构以场景和多个全局单例驱动，UI 使用 UGUI，资源主要通过 `Resources.Load` 按字符串路径加载。

| 索引 | 场景 | 枚举 | 职责 |
| --- | --- | --- | --- |
| 0 | `Assets/Scenes/level0.unity` | `Title` | 标题、开始和读档入口 |
| 1 | `Assets/Scenes/level1.unity` | `Rpg` | 地图探索与剧情事件 |
| 2 | `Assets/Scenes/level2.unity` | `Camp` | 营地、整备和商店 |
| 3 | `Assets/Scenes/level3.unity` | `Battle` | 战斗、回合和结算 |

`ProjectSettings/EditorBuildSettings.asset` 当前场景列表为空。macOS 构建脚本通过固定数组传入上述场景，因此顺序不能随意调整。

玩家设置使用 `PlayerPrefs`；游戏进度由 `GameUserData` 写入 `Application.persistentDataPath`。工程保留 EasyTouch、旧 Input API、本地插件 DLL、iOS 原生桥接和历史网络实现。

## 本地资源策略

以下大体积运行资源只保留在项目所有者本地，不由 Git 管理：

- `Assets/Resources/`
- `Assets/Sprite/`
- `Assets/Texture2D/`

这是既定策略，不属于待修复问题。单独克隆 Git 仓库不能得到完整可运行工程；新机器必须由项目所有者另行提供资源。不得擅自修改 `.gitignore`、引入 Git LFS 或强制提交这些目录。

本次盘点时本地 `Assets/` 约 3.6 GB；该数字仅描述 2026-10-26 的工作副本快照。

## 已有验证证据

本地历史日志及 2026-10-26 基线验证显示：

- 四个主场景均曾成功打开，`missingScripts=0`。
- 2026-10-26 已重新验证四个场景与 macOS Development Build，结果通过；详见 `baseline-verification.md`。
- 一次成功构建产物约 6.28 GB。
- 较旧日志中存在 `UnityWebRequest.isNetworkError`、`isHttpError` 弃用警告。

基线只证明验证时的状态。修改代码、场景、资源或配置后必须重新验证，不能将旧结果当成本轮实时结果。

## 主要技术债与风险

- **资源路径耦合**：大量字符串形式的 `Resources.Load`，改名、移动或大小写变化可能只在运行时失败。
- **动画与地图 Shader 已恢复**：2026-10-26 已从同级 `Sword` 原始工程恢复 Type0～Type7 及 `Game/Map` 的透明混合逻辑；动画 Shader 已通过构建与战斗画面验证，地图 Shader 已通过场景与构建验证，第 0 幕末尾森林叠加层待人工复测。
- **Unity 序列化耦合**：场景和 Prefab 依赖脚本 GUID、类名、字段名与类型；代码能编译不等于引用完整。
- **全局状态较多**：多个单例的初始化顺序和激活状态形成隐含依赖。
- **存档兼容风险**：`GameUserData` 包含固定尺寸、槽位和战斗临时档；云存档逻辑于2026-11-12移除，本地格式不变。
- **历史平台代码**：仍有 iOS、Android、激活、日志上传和支付实现，不能直接认定无用并删除。云存档已按产品决定移除。
- **发布配置未确定**：当前 `companyName`、Bundle Identifier、正式版本、签名和公证流程尚未确定。
- **授权待核查**：Apache 2.0 根许可证不能自动覆盖原游戏内容和第三方素材。

## 待确认事项

- macOS 最终发行范围与渠道。
- 历史激活、日志上传和支付功能的去留；云同步明确不做，已移除。
- 旧存档需要兼容到什么版本。
- 本地大资源在新机器间的交接和版本标识方式。
- 第三方 DLL、EasyTouch 和原游戏内容授权清单。
- 正式 Bundle Identifier、版本、签名与公证方案。

以上事项在用户确认前只能调查和记录，不能由维护者自行作产品决定。

## 章节测试台（2026-11-01）

独立 Development 测试台已获用户确认，本轮补齐推荐等级的逐幕战斗快照，采用显式合成分支及 v2 测试存档目录。原始索引34存在营地 Prefab 缺失，战斗入口与营地读取分项记录。使用、逐幕验证结果及限制见 [章节测试台](chapter-test-desk.md)。完整通关、所有分支及装备平衡不属于本轮验证结论。


### 2026-11-02 剩余幕连续静态生产（进行中）

用户已授权资源索引05至35按幕连续完成静态MVP，中途不等待确认；每幕提供原版/当前高清完整对照，全部完成后统一AllChapters测试包，用户最终一次检查及实机验证。最新排期以静态MVP和唯一机器清单为准，旧“两幕一批/第五幕未授权”等描述只保留历史范围。

第五幕已离线归档11张新纹理（地图/标题/6地形/2头像图集/1固定地形覆盖片），共24项新制及复用资源对照就绪，原生生成43次；评审与检查证据在`Builds/HD4X/static-mvp/work/chapter-05-35-production/stage05/`。原64项批准PNG与运行包保持，新增11项仅按用户明确直接归档授权保存，用户美术/实机GO未置true。当前应用仍64纹理，未构建新包；最终全幕完成后统一更新。196726原版/代码/配置/普通及旧预览包/已有存档保护文件本阶段路径、数量和SHA256不变。第六幕制作已开始。原Camp34限制和旧自动检查一次退出异常不在本批修复范围。

第六幕离线归档与独立核验完成：12项纹理变更（含已批准FACE04图集的单表情扩展，旧图集和元数据先行备份、非新增切片区域RGBA逐通道保持），18项完整原尺寸对照，29次内置ImageGen生成含修正来源全部保留。地图/地形原Alpha与世界几何、当前PNG及对照右侧回读、源与输出SHA核对通过；对整幅地图每个像素的美术审查、用户美术GO及正常剧情实机GO不作通过声明。批准归档共86纹理，当前运行包仍64纹理，最终统一构建前不变；第七幕已按连续授权开始竹林、关联城镇/客栈与新增对话表情制作。Debug构建未运行，代码和原版资源保持。

第七幕离线制作与对照就绪：14项纹理变更、38项完整对照、54份成功原生生成来源；其中2个共享头像图集新增表情前已备份旧图集/元数据，非新增区域RGBA保持。新增竹林战场、城镇、客栈及6固定地形，房屋/楼梯使用完整物件补片；城镇牌匾与酒旗另有无字高清底板和原字迹层，不能分离的窄字迹邻域局部保留。地图最低原生密度分别2.212/2.008/2.525倍。批准归档共98纹理，运行包仍64；新批用户美术/实机GO均false。最新全量保护after仍196726文件路径/数量/SHA不变。第八幕已开始，Debug构建仍未运行（最后统一构建），未修改C#、原版资源/人物动作、工程/业务/存档或旧应用。


### 2026-11-02 本阶段范围调整为第五～第十幕

用户在客户端升级中断后明确缩小当前步长：继续收尾第八幕，连续完成第九、十幕；第十幕完成后整理逐幕原版/当前高清对照，统一更新覆盖已完成幕的AllChapters测试包，随后暂停等待用户验证。此最新授权覆盖此前05..35连续执行排期；11..35本阶段不开始生产或接入，既有标题母版装配候选/只读盘点保留，不视为这些幕已完成。允许修改文件及原版资源、业务/存档、工程/签名保护边界不变。


### 2026-11-02 第五至第十幕统一交付，等待用户验证

第五至第十幕的静态MVP重绘、逐幕OLD/当前HD对照与AllChapters接入已完成，按最新用户指示暂停在第十幕。当前应用 `Builds/macOS/Swordsman-ChapterTests-AllChapters.app` 含130静态纹理（第零至第十幕66固定特写地形、85对话表情）；第五至第十幕173项完整对照入口 `Builds/HD4X/static-mvp/work/chapter-05-35-production/index.html`。用户美术与正常剧情实机GO仍待确认，不勾选完成，不启动11..35。

最终Development构建0错误/9旧警告，59项正常及回退检查、36幕战斗起点、四场景检查通过；196726保护文件未变。27张受控运行截图已归档。原Camp34缺失与旧一次退出异常记录保留；本轮第二幕检查内容通过后曾退出-11，之后串行整套59项均退出0，原因待定位，原日志保留。具体生产限制见[静态MVP](static-art-mvp.md)，验证命令及明确范围见[验证记录](verification.md)，用户使用见[章节测试台](chapter-test-desk.md)。证据汇总 `Builds/HD4X/static-mvp/evidence/chapter0510-integration-validation.json`。


### 2026-11-03 第九幕地图返工完成，等待复验

已按用户最新反馈完整重绘MAP09的8名烘焙人物、人物周边旧地面，并统一地面材质/光照、修复宫格色差；两张已准入单帧剧情覆盖片同步新绘。当前同名AllChapters已更新，仅3项纹理及元数据变更，其他127项保持；第九幕Floor09、头像、标题和动态角色/动作原资产不改。评审入口 `Builds/HD4X/static-mvp/work/chapter-09-map-redraw/index.html` 含原版/当前、被退回版/当前、8人原尺寸细节和10张实际运行视口；第五～第十幕173项评审已同步当前三图。

本次Development构建0错误/9旧警告、四场景Missing Script=0，9项限定资源入口/回退检查通过；36幕包内起点回归首轮第23幕内容通过后退出崩溃，独立重跑正常。该退出异常根因未定位，原Camp34普通营地缺失限制仍在。当前证据为 `Builds/HD4X/static-mvp/evidence/chapter09-map-redraw-validation.json`，之前chapter0510报告为旧包历史快照。用户美术/正常剧情实机GO保持false；仍停在第十幕，不自动开始后续幕。


### 2026-11-03 第九幕8人按原版配色与动作重绘交付

当前同名AllChapters已更新MAP09及EANM_01对应人物区域，8人以原像素衣服配色、体型/朝向/大致姿势为准；不改年龄、不做旧、不换装。闭眼/遮脸和肢体数量逐人检查，2/5/8另做针对性修正，拼合旧鞋残影已清除。其他128张批准PNG及元数据保持。当前评审 `Builds/HD4X/static-mvp/work/chapter-09-people-original/index.html`，含8人完整原尺寸对照和实际截图；第九幕31项及05～10共173项总入口已同步。

本次Development构建0错误/0警告，9项限定实际资源/回退检查退出0，10张1280×800地图截图生成，助手核看覆盖8人的左/右/后方视口。用户美术及正常剧情GO仍false；当前证据 `Builds/HD4X/static-mvp/evidence/chapter09-people-original-validation.json`。原stage23退出异常和Camp34缺失限制未处理，本次未重复36幕起点回归。停在第十幕等待复验。


### 2026-11-03 第十一至第十五幕统一交付

按用户明确授权，第十一「故人」、十二「密道」、十三「真相」、十四「萤火」、十五「魔骸」在同一任务连续完成，中间不等待确认。制作、逐幕完整对照、归档、AllChapters预览接入及机器检查完成；用户逐幕美术和最后统一正常剧情实机验收待确认，相关done及用户GO仍false，不扩到16..35。

当前包183纹理，190项逐幕对照；最终Development构建0错误/9警告、77项运行/回退、36幕战斗起点与四场景检查通过，196744保护文件保持。完整数量/范围见[静态MVP](static-art-mvp.md)，命令和限制见[验证记录](verification.md)。当前报告 `Builds/HD4X/static-mvp/evidence/chapter1115-integration-validation.json`。


### 2026-11-03 静态背景人形准则与第十五幕8处补绘

第十一至十五幕已完成背景人形专项核查，第十五幕Map15的8处棺内人物/遗骸已逐处重新绘制、归档并接入183纹理统一AllChapters；用户美术及正常剧情实机仍待最终确认。专项三方对照 `Builds/HD4X/static-mvp/work/chapter-11-15-background-people/index.html`，五幕190项总对照已刷新。

本轮Development构建0错误/0警告，7项定向运行/回退、四场景、196744保护文件及codesign通过；1张GPU帧未覆盖修改的人形区域，不能代替用户最终实机。第九幕两张同期更新已保留；本任务只改Map15。完整范围与来源见[静态MVP](static-art-mvp.md)，当前验证见[验证记录](verification.md)，证据 `Builds/HD4X/static-mvp/evidence/chapter1115-background-people-validation.json`。


### 2026-11-03 第九幕8人周围地面统一（当前版本）

第九幕8人周围局部地面已统一为地图连续的棕灰细碎土石，原偏紫大块石面/环状补丁已清理，现有人物不再生成新设计。当前同名AllChapters已更新，评审Builds/HD4X/static-mvp/work/chapter-09-ground-unify/index.html，含修改前/当前原尺寸与实际左/右/后视口；用户复验待确认。本次0错误/0警告、9项限定入口/回退检查通过。




### 2026-11-03 第十六至第二十幕统一交付

第十六「战阵」、十七「祭天塔」、十八「千魔啸夜」、十九「飞天」、二十「埋伏」按本次授权连续完成，中间不等待确认。新增50纹理、扩展3个既有头像图集，共53纹理变化；新增8个战场地图/前景、2个共享RPG地图、5标题、30固定地形、11张表情及1张固定屏风/台座覆盖片。独立Sprite、动作/光影/环境循环继续复用，未启用正式默认替换。

当前233纹理固定验收副本、164项逐幕对照；副本源构建0错误/0警告（本批原重建0错误/9旧警告），105项运行/回退、36幕战斗起点及四场景验证通过。第十七幕特殊PPU已等比保持，用户美术和正常剧情实机待确认；完整证据 `Builds/HD4X/static-mvp/evidence/chapter1620-integration-validation.json`。详见[静态MVP](static-art-mvp.md)及[验证记录](verification.md)。


### 2026-11-03 第九幕8人与地图一体绘景（最新）

第九幕8人与相邻地形已按3个完整绘景组一体重绘，并同步完整固定剧情帧；取消人物抠贴与旧边缘回贴。当前评审Builds/HD4X/static-mvp/work/chapter-09-joint-paint/index.html，提供上一版/当前、原版/当前完整原尺寸对照及实际截图。同名AllChapters已更新本轮2项纹理；本次包内233项，工作区其他任务新增的后续候选不等于已进入本次包。构建0错误/0警告、9项限定资源/回退检查通过，用户8人美术及整幕正常剧情复验待确认。当前证据Builds/HD4X/static-mvp/evidence/chapter09-joint-paint-validation.json。


### 2026-11-03 第二十一至第二十五幕统一交付

本批覆盖神兵、突围、焚炎劫火、黄泉幽径、无还之道、宿命六个资源章节（序列化索引21..26）。新增55纹理：12地图/前景、6标题、36固定地形及1固定门覆盖片；扩展2个既有头像图集、新增2表情，其他39项实际引用表情复用。背景内人物/NPC/遗骸随背景重绘，独立角色Sprite/动作原样复用。第二十一幕固定门保持独立显隐和原地图层偏移[780,360]。

逐幕完整OLD/当前高清对照155项（25/37/20/24/16/33），入口 `Builds/HD4X/static-mvp/work/chapter-21-25-production/index.html`；每幕提供总览、完整原尺寸对照、当前PNG及4张受控1280×800运行截图。总览只看布局，原尺寸图以100%检查清晰度；高清侧逐RGBA回读并匹配当前归档/图集切片。242份内置ImageGen原生输出、实际提示词和输入哈希保留。地图/地形2倍、头像4倍。

修正第二十一幕凭空祭台/画上新增字迹，第二十二幕牌面新增内容、第二十三幕原石刻、黄泉幽径地图黑色尖刺及无还之道凭空遗骸/蓝色圆盘。嵌字采用新生成无字材质和原字形窄掩码分层；画中原有橙衣女子及黄泉幽径/无还之道原有遗骸保留本人位置并新绘。不能把整图“有骸骨”的说明机械复制给每个切块或Floor，须按本张原图逐处确认；极暗洞穴合法阴影不能一律视为未用区，Map24仅恢复已核实的纯黑外界及未绘制极暗存储边缘。被退回原生图作为编辑输入保留，当前对照仅引用修正后的最终图。

当前AllChapters共288纹理：243单图（162固定地形）、36头像图集/126表情、3UI和6道具图集。229项旧纹理/元数据保持，2旧图集仅新增表情区域变化；第九幕MAP09/EANM_01_20同期外部更新保留并单列，不算本任务改动。原有196744保护文件无修改/缺失；扫描发现章节测试隔离目录新增10组快照（20文件），不把路径集合完全相等误写成通过，也不删除同期测试数据。原版资源、独立人物动作、业务/数值、原有存档、场景/Prefab/Shader、工程配置及普通/旧预览应用保持。

生产/归档/预览阶段完成；用户美术、正常剧情实机GO及相关done仍false。当前证据 `Builds/HD4X/static-mvp/evidence/chapter2125-integration-validation.json`。不自动开始后续幕。


### 2026-11-03 第十幕离线地图待确认

岩壁接缝重绘完整候选与原尺寸对照已输出；详情见[静态美术记录](static-art-mvp.md#2026-11-03-第十幕岩壁接缝离线候选未接入)。入口 `Builds/HD4X/static-mvp/work/chapter-10-cliff-offline/index.html`。本轮未替换、未调用Unity；Debug构建未运行，遵照用户先看图要求。用户美术/几何及实机验收待确认。


### 2026-11-03 第十幕岩壁重绘测试包

已按用户整图确认替换MAP10并重新构建 `Builds/macOS/Swordsman-ChapterTests-AllChapters.app`，Succeeded，0错误/0警告。日志 `Logs/chapter10-cliff-approved-build.log`。按用户要求未启动游戏或执行额外运行验证，用户自行选择第十幕实机检查。变更范围及交付证据见[静态美术记录](static-art-mvp.md#2026-11-03-第十幕整图确认后接入与打包)。


### 2026-11-03 索引27至30统一交付

本批制作、归档、逐幕完整对照和AllChapters隔离预览接入验证完成。生产范围、重绘方法、原生来源和素材统计以[静态美术MVP](static-art-mvp.md)本批交付节为准，实时构建/运行/保护证据见[验证记录](verification.md)。当前审图入口 `Builds/HD4X/static-mvp/work/chapter-27-30-production/index.html`，综合证据 `Builds/HD4X/static-mvp/evidence/chapter2730-integration-validation.json`。用户逐幕美术及最后正常剧情实机验收待确认，相关done仍false；不自动开始索引31至35。


### 2026-11-03 RPG-Map02修正版测试包

已按用户确认替换RPG-map02并重新编译AllChapters应用，Succeeded，0错误/0警告。日志 `Logs/rpg-map02-continuous-fix-build.log`。按用户要求未启动游戏、未执行额外运行验证，实机由用户稍后统一检查。固定OLD/重绘对比图路径不变；范围与交付记录见[静态美术记录](static-art-mvp.md#2026-11-03-rpg-map02确认后替换与打包)。


### 2026-11-04 索引31至35统一交付

本批制作、逐幕对照、归档及隔离Debug包完成，用户逐幕美术和最后正常剧情实机待确认。制作范围与方法见[静态美术MVP](static-art-mvp.md)本批交付节；当前审图入口 `Builds/HD4X/static-mvp/work/chapter-31-35-production/index.html`，验证证据见[验证记录](verification.md)。未启用普通应用正式默认替换。


### 2026-11-04 Map11-1 云层单图返工候选

用户退回此前云层效果。本轮仅离线重绘Map11-1，采用更柔和、疏密变化的蓝紫夜云，减少重复卷曲云团与硬边。内置ImageGen生成1份整体方向参考及4份达到原生2倍密度的细节区域；整图方向参考密度不足2倍，仅作构图输入，不作为最终高清像素。候选2048×2048，完整原Alpha/未使用区RGBA保持，原尺寸三方对照右侧逐RGBA回读一致。助手检查完整布局及中央原尺寸细节，用户美术待确认。

评审 `Builds/HD4X/static-mvp/work/chapter11-cloud-redraw-20261104/index.html`，提示词、精确输入、原生图和校验在同目录。原版PNG/Sprite、现役approved PNG/元数据、运行包与代码均未改。执行assemble.py、来源/现役哈希及对照回读检查、git diff --check；Debug构建未运行，本阶段只交离线候选。待用户确认云层效果后再接入。


### 2026-11-04 RPG-map11 两处繁体字修正候选

用户确认RPG-map11其余画面OK，仅指定上方旗字为「鐵」、下方店铺招牌为「華佗藥鋪」。确认范围仅为这张地图除两处文字外的美术，不推定整幕/剧情实机通过。本次内置ImageGen分别生成两份文字修正原生图，局部合成回4096×4096候选；两掩码外RGBA与原Alpha完全不变。原尺寸对照高清侧从本次候选直接复制并回读一致。

评审 `Builds/HD4X/static-mvp/work/rpg-map11-lettering-20261104/index.html`，实际提示词、输入、原生图、掩码与校验在同目录。仅新增离线候选及更新相关清单/文档/评审链接；原版资源、现役approved与运行包、代码和工程配置未改。执行assemble.py、现役哈希及局部范围/对照回读检查、git diff --check。Debug构建未运行，本阶段仅供文字美术核查，待确认后接入。


### 2026-11-04 修字确认、原对照更新与云层选择

用户确认RPG-map11「鐵／華佗藥鋪」修字版，已替换该高清归档PNG/元数据、同步构建器一个批准SHA，并刷新第十一、十二、十四幕实际引用此共享地图的OLD/高清原尺寸对照、总览和细节。用户明确不采用本次柔和云层候选，Map11-1继续保留最初第一版高清；该PNG/元数据未变，候选仅保留历史并标记未采用。原版资源、业务/解析/检查代码与工程配置未改，现有运行包未重建。

本阶段执行accept-and-refresh.py、review-stage.py、map-art-review.py、对照RGBA回读/现役云层哈希及git diff --check。Debug构建未运行：本次只更新归档和评审，后续统一更新包再实机验证。RPG-map11美术确认不扩展为整幕或正常剧情通过。


### 2026-11-04 FACE02_t0愠色反馈与评审同步

用户指出原图面带愠色。核对当前批准图集发现已归档收眉、收平嘴角的愠色版，但11..15评审中的同名切片仍显示旧微笑版。本轮只同步实际引用该切片的第十二至十五幕PNG预览、独立原尺寸对照、总览与索引，图集/元数据、其他表情、代码和应用未改，无新增ImageGen。190项当前对照回读通过；Debug未运行，因为只是评审资料同步。当前效果待用户核查，不记作本轮美术通过。三方对照 `Builds/HD4X/static-mvp/work/face02-t0-annoyed-20261104/index.html`。


### 2026-11-04 FACE02_t0愠色确认与统一包替换

用户确认“没问题，go吧，归档并替换吧”。本轮确认范围是FACE02_t0当前归档愠色表情，原图愠色、当前收眉且收平嘴角，采用已归档版本，不新增生成或重绘其他表情。同次把此前已确认的RPG-map11「鐵／華佗藥鋪」修字版同步进包。Map11-1仍保留最初第一版高清，柔和云层候选不采用；现役云PNG及元数据SHA不变。

沿用最新已扩展到376纹理的白名单和AllChapters，不回退其他批次成果。本次376组PNG/元数据与构建前锁定值一致，FACE02_t0切片与用户确认PNG逐RGBA一致，RPG-map11与确认修字图SHA一致；190项11..15评审对照回读通过。

当前 `Builds/macOS/Swordsman-ChapterTests-AllChapters.app` 已更新；本轮实时Development构建Succeeded、0错误/0警告，日志 `Logs/face02-t0-approved-development-build.log`，四场景Missing Script=0。9项资源/实际场景/回退检查通过，覆盖472资源探针、15排除、3错误几何回退、第十一至十五幕真实入口中的头像、共享map11 RPG入口、缺包及坏包回退；codesign深度严格校验通过。196767个原版资源/配置/其他代码/已有存档及普通与旧预览应用保护文件未变。本轮未做用户正常剧情或目标表情的GPU逐帧视觉验收，最终实机待用户；索引34原Camp34缺失限制不变。

仅补充FACE02图集元数据中的本轮确认记录，更新5份相关文档/清单与评审状态，并替换统一包；本轮图集PNG、其他图像、业务/解析/显式检查代码、工程配置、签名版本均未改。运行protect.py before/after、run-checks.py、归档哈希/切片/对照回读检查、SwordsmanMacBuild.BuildDevelopmentPlayerChapterTestsAllChapters、SwordsmanSceneValidation.ValidateScenes、codesign --verify --deep --strict、git diff --check。已有工作区修改保留，无新增异常Git路径，未提交/推送。证据 `Builds/HD4X/static-mvp/evidence/face02-t0-approved-integration-20261104.json`。


### 2026-11-04 Map13中央地面与两下角蛇头候选

用户指出中央地面色差/错位，以及入口左右下角蛇头被误读为蛇尾。本轮确认中央完整法阵补片把不匹配的地面底色一起覆盖：从原生生成的既有高清网格恢复地面RGB，仅移除补片的背景贡献，冻结法阵/四鼎等刚性核心像素，不全图调色、不回填原版低清地面。两个下角用内置ImageGen分别补清金色蛇头的眼、吻部与张口轮廓，只合成头部及必要衔接邻域，保持原朝向、红柱、木框与其他区域。

候选4096×4096，Alpha、三处修正掩码外RGBA及法阵/四鼎核心RGBA精确保持，完整及局部三方对照右侧由当前候选复制并回读一致。助手核看中央完整布局与两蛇头，用户美术尚待确认。评审 `Builds/HD4X/static-mvp/work/map13-ground-snakes-20261104/index.html`，原生来源、精确输入、提示词及检查在同目录。原版资源、现役approved PNG/元数据、代码/配置和运行包未改。执行recover-ground.py、assemble-floor.py、finish.py与git diff --check；Debug未运行，因本阶段仅离线美术核查。


### 2026-11-04 Face22_t2眼部修正候选

用户指出原图并非眯眼，要求眼睛稍睁开，眼珠从极左收回，整体自然偏左而非斜眼。本轮仅对双眼及必要眼窝生成一次局部修正，合回852×784原切片；眼部掩码外RGBA及当前自身Alpha逐像素保持，未改眉毛、帽子、嘴部、胡须、服饰或其他表情。已生成完整/眼部原尺寸三方对照并核对候选侧回读，助手核查局部；字面描述不替代用户对视线和开合幅度的判断。

评审 `Builds/HD4X/static-mvp/work/face22-t2-eyes-20261104/index.html`；精确输入、内置ImageGen原生输出、提示词、掩码及校验保留。原版资源、现役Face22图集/元数据、代码、工程配置和运行包未修改。执行assemble.py、图集哈希/局部范围/Alpha/对照回读检查、git diff --check；Debug未运行，本阶段仅离线候选，待用户美术确认后归档接入。


### 2026-11-04 Face22_t2与Map13用户GO归档

用户确认Face22_t2眼部和Map13地面／下角蛇头修正。本轮将两项候选归档到正式高清成果，Face22仅替换t2切片，其他表情与几何、全Alpha保持原样；原版资源、游戏逻辑、工程配置及应用未改。同步预览构建器两条PNG哈希、第十三幕当前HD、原尺寸OLD／HD对照、关键局部与总览；历史三方对照保留。未运行Debug构建，本轮仅归档与评审更新，新应用待后续构建；不得把此前应用接入检查视为本轮资源验证。证据：`Builds/HD4X/static-mvp/work/face22-map13-archive-20261104/verification.json`。


### 2026-11-04 Face23_t1露齿与瞳位修正候选

按用户原图反馈，完成Face23_t1露出咬紧牙齿、轻微怒意、双眼瞳位从极左收回的局部修正候选。仅眼口掩码内改变，其他RGBA及Alpha精确保持；原版、正式图集及元数据、其他表情、代码和应用未改。1次ImageGen，保留原生输出与输入／prompt／哈希；提供完整和眼口局部原尺寸三方对照。用户美术确认待定；Debug未运行，因为本轮仅离线候选。核查页：`Builds/HD4X/static-mvp/work/face23-t1-expression-20261104/index.html`。

2026-11-04补充：Face23_t1按用户反馈制作v2，仅调整嘴部为上下牙咬紧并露出少量下牙；v1已修正眼神保持精确不变。当前核查页已切换v2，`verification-v2.json`记录眼口范围、Alpha与归档未改校验；仍为待用户确认的离线候选。


### 2026-11-04 Face23_t1咬牙版用户GO归档

用户确认v2上下牙咬紧并露出少量下牙。已将候选精确替换正式Face23图集t1切片，其他切片、几何与整图Alpha保持；同步元数据、唯一清单、预览构建器一条哈希、第十三幕OLD／当前HD原尺寸对照及总览。新增归档记录与替换前回滚备份。原版、游戏逻辑、其他表情和应用不改；未运行Debug，本轮仅归档与评审更新，Face22／Map13／Face23新归档待统一构建。证据：`Builds/HD4X/static-mvp/work/face23-t1-expression-20261104/archive-verification.json`。


### 2026-11-04 Map14上段桥边矩形色差修正候选

用户指出上段木桥周围宫格色差。定位为upper-bridge补片携带不同色调的岩岸／水面背景，本轮从既有12块原生高清网格恢复该补片的背景贡献，保护木桥、桥柱与紧邻植被／接触区域，不新增生成、不整体调色、不回填原版低清RGB。提供完整和桥边原尺寸三方对照；修正范围外RGBA、桥梁保护核心和Alpha精确保持。原版、正式高清及元数据、代码和应用未改；Debug未运行，本轮仅离线装配修正，用户确认待定。核查页：`Builds/HD4X/static-mvp/work/map14-bridge-seam-20261104/index.html`。


### 2026-11-04 Map14桥边色差修正用户GO归档

用户确认Map14桥边背景修正。已归档正式高清PNG并更新元数据、唯一清单、预览构建器一条哈希、第十四幕OLD／当前高清完整原尺寸对照、关键局部、总览与核查索引；新增归档记录及替换前回滚备份。原版、桥梁保护核心、Alpha、其他地图、游戏逻辑和应用保持。本轮未运行Debug，仅归档与评审更新；新资源待统一构建实机。证据：`Builds/HD4X/static-mvp/work/map14-bridge-seam-20261104/archive-verification.json`。


### 2026-11-04 Map14补充多处接缝反馈及全范围修正候选

用户指出此前Map14仍有多处中下段色差、错位。此前只修上段背景范围不足；本轮覆盖upper-bridge、bridge-middle-joint、lower-bridge三块补片，恢复补片范围内既有原生高清网格背景，保护完整木桥、桥柱、水下支撑及接触区域。未新增生成、未整图调色、未回填原版RGB。助手复核整幅有效场景、5条水平网格交界及x=1022纵向交界；提供7处反馈区域、全部交界原尺寸三方对照和完整画布对照。完整木桥保护核心、全Alpha、修正范围外RGBA及原版／正式成果未改校验通过。正式图仍是上轮归档，资源整图美术GO撤回为待确认，历史局部GO记录保留。代码、应用不改，Debug未运行（离线候选）。核查页：`Builds/HD4X/static-mvp/work/map14-all-seams-20261104/index.html`。


### 2026-11-04 Map14桥边残留水色色带再修正

用户指出全补片接缝候选仍在桥边保留不同色调水带。原因是此前桥梁多边形保护区过宽，把水面当结构冻结；本轮改为木质物件／桥板横截面贴边保护，桥侧与转弯外侧水面使用周围同一套原生高清网格背景。整图Alpha、木质物件保护核心及修正范围外RGBA保持；未全域调色、未回填旧RGB，无新增生成。最新候选替代all-seams评审对象，提供OLD／此前归档／最新候选完整及河流原尺寸三方对照、上一候选／本轮候选桥两侧及转弯细节。正式资源、代码和应用均未改；未运行Debug，仅离线修正，待用户核查。入口：`Builds/HD4X/static-mvp/work/map14-water-continuity-20261104/index.html`。


### 2026-11-04 Map14全接缝与桥边水色修正用户GO归档

用户确认Map14全部补片接缝及桥旁水色连续性修正。已归档正式高清PNG并更新元数据、唯一清单、预览构建器一条哈希、第十四幕OLD／当前高清完整原尺寸对照、关键局部、总览与核查索引；新增归档记录及替换前回滚备份。原版、木质物件保护核心、Alpha、其他地图、游戏逻辑和应用保持。本轮未运行Debug，仅归档与评审更新；新资源待统一构建实机。证据：`Builds/HD4X/static-mvp/work/map14-water-continuity-20261104/archive-verification.json`。


### 2026-11-04 Map14夜间木桥暗色候选

用户指出夜间木桥应参考OLD更暗。本轮只调整桥板／桥柱木质区域的曝光与偏暖色；ImageGen产生1张夜间色调参考，最终沿用现有高清RGB逐像素曝光映射（R/G/B分别0.67/0.7328/0.7793），没有以生成图替换木纹、裂缝、钉子或结构。木质掩码之外RGBA、青色水面及全Alpha精确保持；原版、正式高清及元数据、代码和应用未改。提供完整OLD／当前归档／暗木候选原尺寸三方对照、上中下木桥细节和场景缩览。未运行Debug，仅离线候选；用户确认待定，先前水色归档保留。入口：`Builds/HD4X/static-mvp/work/map14-night-bridge-20261104/index.html`。


### 2026-11-04 Map14夜间木桥暗色用户GO归档

用户确认Map14夜间木桥暗色调整，先前水色及接缝修正保持。已归档正式高清PNG并更新元数据、唯一清单、预览构建器一条哈希、第十四幕OLD／当前高清完整原尺寸对照、关键局部、总览与核查索引；新增归档记录及替换前回滚备份。原版、木质掩码之外RGBA、水面、Alpha、木纹与几何、其他地图、游戏逻辑和应用保持。本轮未运行Debug，仅归档与评审更新；新资源待统一构建实机。证据：`Builds/HD4X/static-mvp/work/map14-night-bridge-20261104/archive-verification.json`。


### 2026-11-04 Map15红漆木棺与中央台面修正候选

用户指出红棺盖像布匹、棺身透视不对，中央台面多了OLD没有的八卦纹样。以原图为布局参考分别生成2张局部编辑：硬质红漆木棺／盖和去除大红圆阵／细金纹的石台面。局部掩码装配；棺内尸身及棺沿符纸保护像素、另一棺内主体、Alpha与修正范围外RGBA精确保持。原版、正式高清及元数据、上方原有大红法阵、代码和应用不改。保留生成原生图、prompt、输入、哈希，提供整图／平台／红棺原尺寸三方对照及场景缩览；材质和透视等待用户核查，机器检查不代替美术确认。未运行Debug，本轮仅离线候选。入口：`Builds/HD4X/static-mvp/work/map15-coffin-platform-20261104/index.html`。


### 2026-11-04 Map15红漆木棺与中央台面修正用户GO归档

用户确认本轮红棺／棺盖实木材质和透视、中央台面去除虚构法阵修正。已将确认候选精确归档至正式Map15，更新元数据、统一清单、预览构建器一条哈希、第十五幕完整OLD／当前高清原尺寸对照、台面与红棺局部、单图细节、总览及索引；新增归档记录和替换前回滚备份。原版、范围外RGBA、Alpha、尸身及棺沿符纸保护区、上方原有大红法阵、其他资源、游戏逻辑和应用保持。未运行Debug，本轮仅归档；新资源待统一构建实机，本轮GO不代表整幕或全图其他区域验收。证据：`Builds/HD4X/static-mvp/work/map15-coffin-platform-20261104/archive-verification.json`。


### 2026-11-04 Face33_t0视线及Face33_t2闭嘴修正候选

按用户OLD反馈，t0仅眼局部调整双眼瞳位，从画面极右收回至居中略偏左，恢复向前看；t2仅口局部改为闭嘴抿紧、嘴角略下压，保留怒意。2次ImageGen局部编辑，保留原生输入／输出／prompt及哈希；其余RGBA、各自Alpha、其他表情、原版及正式图集／元数据精确保持。提供每个完整切片和局部原尺寸OLD／此前HD／候选三方对照。代码与应用未改，Debug未运行（离线候选）；眼神与表情效果待用户核查。入口：`Builds/HD4X/static-mvp/work/face33-t0-t2-expression-20261104/index.html`。

2026-11-04补充：用户指出Face33_t2闭嘴候选有双下巴观感。v2新增1次ImageGen局部编辑，去除唇下额外弧形褶皱并合并成自然单一下巴平面；仅唇下掩码内调整，v1闭嘴唇形、t0候选、范围外RGBA与Alpha精确保持。最新核查页及原尺寸对照已切换t2 v2，正式图集／代码／应用未改，Debug未运行（离线修图），等待用户核查。


### 2026-11-04 Face33_t0／t2用户GO归档

用户确认后，将t0居中略偏左的前视修正版、t2闭嘴抿紧且去除多余唇下弧形褶皱的v2分别写入正式Face33图集原有切片。未选区域及其他表情RGBA、全Alpha、精确切片几何保持，原版、代码业务与应用不改。更新元数据、唯一清单、预览构建器一条图集哈希，第十五幕两表情当前HD／OLD原尺寸对照、局部、总览和核查索引；新增归档记录及替换前备份。未运行Debug，本轮仅归档与评审同步，新资源待统一构建实机；用户GO仅限本轮两表情修正。证据：`Builds/HD4X/static-mvp/work/face33-t0-t2-expression-20261104/archive-verification.json`。


### 2026-11-05 Map16最终合成用户GO归档与原OLD对照更新

用户确认“可以，归档并更新和old的对照吧”。已将确认候选精确替换正式Map16 PNG，保持4096×8192、原Alpha／未使用区及Sprite几何；记录美术GO，更新元数据、唯一清单和预览构建器唯一一条批准SHA。原第十六幕完整OLD／当前高清对照、18处原尺寸细节、单图及本幕总览、七具尸体／21人整排／长枪专项和既有青铜器侧局部均从实际approved PNG刷新并回读。其他资源与其他31项评审文件保持；新增最小回滚备份及归档验证记录。原版PNG／Sprite／.meta、场景／工程配置／业务代码与应用不改。

本轮未运行Debug或启动Player，仅归档与评审更新；现役应用仍是此前资源，新图待统一构建实机。Map16美术确认不等于整幕其他资源或正常剧情验收。执行archive.py、候选／正式PNG哈希、Alpha／未使用区／几何、原版／其他批准资源保护和32项评审高清侧回读、链接检查、git diff --check及git status。证据 `Builds/HD4X/static-mvp/work/map16-people-weapons-20261104/unified-character-scale-20261105/archive-verification.json`。


### 2026-11-05 四张Floor16兵器修正确认归档

用户确认t1/t2/t4/t5完整修正并授权归档，按确认候选精确替换四张正式PNG，同步元数据、唯一清单和构建器四条批准SHA。原第十六幕完整OLD／当前高清对照、灰白黑底、原尺寸细节、36处兵器局部和本幕总览均已刷新；保留原版、其他正式资源及其他评审文件，具备四张原归档备份。尖端/护手坐标依据OLD，区分大刀、长枪、剑，几何、Alpha与未使用区保持。

本轮为归档与评审更新，Debug构建未运行，应用尚未包含这四张更新；不等同整幕或正常剧情实机验收。已执行归档哈希/几何/Alpha/原版及其他资源保护、全部32项原对照回读与链接检查，git diff --check和git status。证据：`Builds/HD4X/static-mvp/work/floor16-weapons-20261105/archive-verification.json`。


2026-11-05：Floor16 t1～t5旧版已被用户退回，已从OLD重新生成五张完整候选及对照，待美术检查，尚未替换正式归档或应用。详见[静态MVP最新记录](static-art-mvp.md)。


2026-11-05最新：Floor16 t1～t5从OLD整图重绘已获用户确认并正式归档，原OLD对照已更新，最新资源尚未构建应用；详见[静态MVP最新记录](static-art-mvp.md)。


2026-11-05：Face27_t2上下牙咬合嘴部修正已获用户确认并归档，第十八/十九幕OLD对照已更新；其他Face27表情不据此通过，最新资源尚未构建应用。详见[静态MVP最新记录](static-art-mvp.md)。


### 2026-11-05 Face34_t1 / Face37_t2眼部修正确认归档

用户确认Face34_t1恢复睁眼、Face37_t2眼珠居中两项眼部修正。批准图集、元数据、唯一清单、构建器对应批准哈希及既有逐幕OLD原尺寸对照/总览已同步。仅这两个表情记录美术确认；其他切片、原版资源、Alpha和几何不变。旧归档备份保留于本任务before-archive。未运行Debug构建，应用尚不包含本轮修正。核验证据：`Builds/HD4X/static-mvp/work/face34-face37-eye-fixes-20261105/archive-verification.json`。


### 2026-11-05 九仪天尊之剑局部确认归档

用户确认Map27、Floor_27_t5九仪天尊之剑局部重绘，批准PNG、元数据、唯一清单、构建器两条批准哈希及第27幕完整OLD对照/总览同步。仅剑局部记录美术确认；原版资源、剑区域外像素和其他批准图保持。Floor透明边缘仅随剑轮廓局部变化。备份位于任务before-archive，未运行Debug构建，应用尚未重建。证据：`Builds/HD4X/static-mvp/work/map27-jiuyi-sword-20261105/archive-verification.json`。


### 2026-11-05 Face37_t2用户指定居中眼神版替换归档

用户指出前一Face37_t2归档眼珠偏右，并指定附件居中版本。已直接采用附件眼部替换，未重新生成。批准图集、元数据、唯一清单、构建器对应批准哈希及既有逐幕OLD原尺寸对照/总览已同步。仅Face37_t2该指定版本记录美术确认；其他切片、原版资源、Alpha和几何不变。旧归档备份保留于本任务before-archive。未运行Debug构建，应用尚不包含本轮修正。核验证据：`Builds/HD4X/static-mvp/work/face37-t2-user-selected-20261105/archive-verification.json`。


### 2026-11-05 FACE02_t4双眼绿光夺舍确认归档

用户确认FACE02_t4整片浅绿发光双眼与深绿眼眶的夺舍表情。批准图集、元数据、唯一清单、构建器对应批准哈希及既有逐幕OLD原尺寸对照/总览已同步。仅FACE02_t4该表情记录美术确认；其他切片、原版资源、Alpha和几何不变。旧归档备份保留于本任务before-archive。未运行Debug构建，应用尚不包含本轮修正。核验证据：`Builds/HD4X/static-mvp/work/face02-t4-possessed-eyes-20261105/archive-verification.json`。


### 2026-11-05 Face10_t0服装修正确认归档

用户确认Face10_t0服装修正：按OLD原有结构及Face10_t2高清服装的浅棕底布、粗深棕格纹和褐色领口/袖子统一。批准图集、元数据、唯一清单、构建器对应批准哈希及既有逐幕OLD原尺寸对照/总览已同步。仅Face10_t0服装修正记录美术确认；其他切片、原版资源、Alpha和几何不变。旧归档备份保留于本任务before-archive。未运行Debug构建，应用尚不包含本轮修正。核验证据：`Builds/HD4X/static-mvp/work/face10-t0-clothing-20261105/archive-verification.json`。


### 2026-11-05 第31索引陇夜与Face32嘴型确认归档

用户确认四项修正并授权一起归档、更新OLD对照。Map31／Floor_31_t3采用用户确认的陇夜参考版；Face32_t0采用闭嘴抿紧版，Face32_t2采用微张嘴自然露出少量上齿版。三张批准PNG、元数据、唯一清单、构建器三条批准哈希及原有第31索引评审入口、完整OLD原尺寸对照、人物专项对照和本幕总览已同步。仅本轮四处局部修改记录美术确认，不扩大至其他表情、整幕或实机。原版资源与Sprite文件、Alpha和切片几何、Face32非嘴部区域及地图修改掩码外像素均保持；746个其他批准文件未变，7张原尺寸对照高清侧回读差异0。旧批准PNG/元数据与构建器备份在本任务before-archive。未运行Debug构建：仅确认归档与对照同步，现役应用尚不包含本轮修正。证据：`Builds/HD4X/static-mvp/work/chapter31-confirmed-fixes-archive-20261105/archive-verification.json`。


### 2026-11-05 Face11_t2克制眯眼笑确认归档

用户确认按OLD收敛笑幅的第二版并授权归档。批准Face11图集、元数据、唯一清单、构建器对应批准哈希、第34索引原OLD对照入口及本幕总览已同步。仅Face11_t2本轮表情修正记录美术确认；其他切片、几何、Alpha和修改掩码外像素保持。750个其他批准文件未变，3张完整原尺寸对照高清侧回读差异0，旧版及构建器备份位于本任务before-archive。Debug未构建：仅归档与评审同步，游戏应用尚未更新。证据：`Builds/HD4X/static-mvp/work/face11-t2-restrained-smile-20261105/archive-verification.json`。


### 2026-11-05 Face34_t4指定表情与五指手部确认归档

用户确认指定附件表情及补齐四根非拇指的最终候选，并授权归档更新。批准Face34 PNG、元数据、唯一清单、构建器单条批准哈希、第13/22索引原OLD完整对照、缩略图与各幕总览已同步。Face34_t4切片逐RGBA等同确认候选；用户指定表情区域差异0，手部之外保持相对用户指定附件的像素关系，不声称与旧批准切片全域相同。未选表情和切片几何不变，原版资源保持，750个其他批准文件未变。4张原尺寸对照高清侧回读差异0。旧批准图集/元数据及构建器备份位于本任务before-archive。Debug未运行：仅归档与评审同步，游戏应用未重建。证据：`Builds/HD4X/static-mvp/work/face34-t4-five-fingers-20261105/archive-verification.json`。


### 2026-11-11 Map11雪地与牌楼背景修订交付

当前完整Map11修订71b44d485093已获美术GO并归档，已替换Builds/macOS/Swordsman-ChapterTests-AllChapters.app。实时Development构建0错误/0警告，资源自检及第十一幕加载检查通过，存档写入0；其余保护资源/配置不变。用户本次实机待验证，不扩展为整幕或正常剧情GO。证据与日志见[验证记录](verification.md#2026-11-11-map11美术go归档与统一包替换)。


### 2026-11-11 Map11用户实机验证GO

用户确认“真机验证了，没问题”。记录当前Map11完整修订`71b44d485093`在已交付全章节测试包中的实机美术与资源替换验证GO；仅限本次Map11，不扩展为整幕/全剧情验收。已同步归档元数据、唯一资源清单、统一评审及原交付证据。此轮只收尾记录，PNG及应用可执行文件哈希与交付值一致，未重新构建或重跑游戏；此前构建/机器检查结果仍为历史证据，本次实机GO来自用户明确确认。证据：`Builds/HD4X/static-mvp/work/map11-two-junctions-20261111/archive-integration.json`。

## 2026-11-11 测试辅助、技能分页与宝物闪光接入

已更新AllChapters测试包：三列选幕、七个默认关闭的分组Mock开关及12张已获GO的宝物闪光切片。正式代码同时支持技能数组扩展、战斗技能菜单分页（Tab/按钮）及普通/战斗档可选技能扩展；旧10槽核心与文件长度不变，旧版本覆盖新档会丢弃额外技能，详见[架构](architecture.md)与[测试台](chapter-test-desk.md)。旧档此前已丢失且未记录的技能不会自动补发。

实时Development构建Succeeded、0错误/9警告，日志 `Logs/test-desk-mocks-treasure-20261111-final-package-build.log`。执行构建入口 `SwordsmanMacBuild.BuildDevelopmentPlayerChapterTestsAllChapters`、`-swordsman-static-mvp-check`、`-swordsman-chapter-tests-check`、`-swordsman-chapter-tests-mock-check`、`python3 scripts/verify-chapter-tests.py --package --stages 0-35 --jobs 3`、`SwordsmanSceneValidation.ValidateScenes`、`codesign --verify --deep --strict`及保护文件哈希检查：12项Mock、36幕包内快照、旧档/损坏快照回归、472资源/650图集探针、四场景Missing Script=0均通过。Bundle464纹理，与包内SHA一致。证据 `Builds/HD4X/static-mvp/work/test-desk-mocks-20261111/delivery-verification.json`。

新增Mock实现/专项检查与技能扩展保存辅助；修改测试台、会话隔离、战斗技能UI/单位保护、宝物显示及高清构建解析。原图集/Sprite/Prefab/Shader、场景/预设、ProjectSettings/Packages、签名版本和正式原存档目录未改，未新增依赖/网络功能，未提交或推送。窗口三列及分组已观察；鼠标操作、最终美术及完整剧情待用户验收，原camp34缺失问题保留。


### 2026-11-11 透明底全系列GO、漏接入彻查与补包

用户确认之前透明底修订全系列美术GO，要求先核查再入包。已核对882评审项、464构建资产及实际包基线，查出25帧透明底实际漏接入、12项宝物闪光状态落后、27项离线说明未更新，另修复当前运行包汇总停留386输入的过期记录。只将缺失25帧合入最新MSG_BOX图集，保留已接入14帧箭头及底板。全章节Development新包成功，0错误/0警告；包内SHA、464资源自检、第一幕资源场景、四场景及198449保护文件检查通过，存档写入0；透明纸面合成检查通过，用户最终实机视觉待确认。明确仅离线的174项及后续制作/延期资源未扩围入包。详细范围、逐项证据及日志见[修订与运行包复核](revision-runtime-audit-20261111.md)。


### 2026-11-11 透明底全系列用户实机GO

用户确认“可以，实机验证GO”。MSG_BOX_t1～t39透明底修订（本次补入25帧、保留14帧）完成美术、归档、接入及用户实机验收。验收范围仅限本次透明底系列，不扩展其他候选或全剧情；本轮仅同步状态和证据，PNG与应用未改、未构建、未重跑游戏。本次实机结果来自用户明确确认。详细证据见[修订与运行包复核](revision-runtime-audit-20261111.md)。

## 2026-11-12 启动 Logo 隔离原型

新增可选启动计时与文字Logo承接层，保留原开场动画；实际Editor Play Mode覆盖视频准备、首内容帧揭示、提前跳过和缺片回调。默认启动不启用。独立应用冷启动/黑屏削减量和Unity Logo零闪现尚未验证，未执行现有许可标记后处理，未构建或覆盖验收包。详情与证据口径见[启动原型](startup-logo-prototype.md)。

## 2026-11-12 人物巨剑启动效果包

用户确认的抠像人物巨剑动画已接入独立 `Builds/macOS/Swordsman-StartupPreview.app`，1280×800。副标题保持文字，加载点态每0.4秒循环且固定起点；先展示约6.4秒，再完整播放原开场。Development构建0错误/9警告，实际Player检查通过人物循环、三种点态、原开场首内容帧和结束回调，签名校验通过。现有AllChapters、原视频、场景和工程配置未改；使用官方构建，不调用许可标记改写后处理，故可能显示Unity自带启动标识。已知抠像白晕保留，待用户视觉验收。当前权威说明及文件范围见[启动原型](startup-logo-prototype.md)，本轮证据 `Logs/startup-artwork-integration-20261112/delivery.json`。
