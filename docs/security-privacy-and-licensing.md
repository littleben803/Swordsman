# 安全、隐私与授权边界

- 更新日期：2026-11-26
- 状态：用户已确认游戏改编授权、发行规划及 macOS 与 iOS Release 的 Firebase Analytics 接入；授权文件范围、第三方许可及正式发行配置仍待核对

## 总体原则

当前主要目标平台是 macOS，移动端规划为海外发行。旧 iOS 激活与 IAP、Android 激活、调试战斗存档传输和错误日志上传均已按用户决定从源码和场景移除，尚待新构建验证。云存档已于2026-11-12移除。用户已授权 macOS 官网和 iOS Release 接入 Firebase Analytics；Crashlytics 尚未接入。

未经用户明确授权：

- 不新增或启用网络请求。
- 不连接历史生产服务试探。
- 不新增账号、登录、分析、广告、支付、云同步或在线 AI。
- 不申请新的系统权限。
- 不输出、保存或提交凭据和用户数据。

Development Build 当前启用了 `AllowDebugging`，运行时会打开托管调试监听并发送 Unity Player discovery 组播。这只允许用于受控的本地开发环境；发布构建必须关闭 Development Build/Script Debugging 并重新检查网络行为。

## iOS 加密出口声明（2026-12-01）

当前 iOS 导出在主 App 的 Info.plist 写入布尔值 `ITSAppUsesNonExemptEncryption = NO`。判断依据为当前游戏功能、Unity 对基础 iOS 运行时的豁免说明、Firebase Analytics 的 HTTPS 传输，以及游戏存档的 GZip 压缩和 SHA-256 完整性校验。Release 二进制含 UnityTLS/mbedTLS，不能将该字段解释为二进制不含加密代码。后续引入新的加密用途或第三方 SDK 时按实际构建重新评估。已上传的构建沿用原声明。

## Firebase Analytics（macOS 官网与 iOS Release）

2026-11-26 用户授权使用 Firebase Apple 原生 `FirebaseAnalyticsCore` 13.2.0，通过本机动态库 Bridge 接入 macOS 官网 Release。Unity Editor 和章节测试 Development 构建不启用。配置文件保存在被 Git 忽略的 `Builds/Tools/Firebase/GoogleService-Info.plist`，构建时复制进应用；仓库只保存桥接源码和 SwiftPM 版本锁，不提交配置、SDK 二进制或用户数据。`FirebaseAnalyticsCore` 不包含广告标识符支持；没有设置用户 ID，也没有把存档、输入文本、设备序列号作为自定义事件参数。SDK 自身仍会采集用于分析的安装/应用实例标识、设备及应用信息、会话等数据，并向 Firebase/Google 发送；地区统计以 SDK 的地理推断为准。隐私政策及适用平台的隐私申报应覆盖实际 SDK 自动采集和网络传输，不能只列下表自定义事件。

2026-12-01 起，iOS Release 导出复用同一 Apple 应用注册与配置，将 `FirebaseAnalyticsCore` 13.2.0 链入 UnityFramework。两端的原生桥在初始化时设置默认事件参数 `client_platform`，原生 macOS 为 `macos`，iOS 构建为 `ios`。因此可在共用的 `game_launch` 上统计各客户端的启动次数。GA4 管理 → 自定义定义中，将 `client_platform` 注册为事件范围自定义维度；在探索中用该维度分行，将事件名称筛选为 `game_launch`，指标选事件数。旧版 macOS 没有该参数。用 Xcode 的 Run 参数 `-FIRDebugEnabled` 在 Firebase Analytics DebugView 展开启动事件可核验参数，验证后用 `-FIRDebugDisabled` 关闭。iOS 隐私披露需包括此版本启用的分析采集。

| 事件名 | 触发条件 |
| --- | --- |
| `game_launch` | 游戏进程启动，单次启动记录一次；Events 的事件次数对应启动 PV，触发用户数对应 SDK 口径的 UV |
| `title_new_game_click` | 标题菜单点击“初章初始”并通过启动保护 |
| `title_continue_game_click` | 标题菜单点击“前历再续” |
| `title_battle_replay_click` | 标题菜单点击“战阵重现”且存在可回放战斗 |
| `title_settings_help_click` | 标题菜单点击“设定帮助” |
| `settings_studio_website_click` | 设置页点击访问工作室网站，调用系统浏览器前 |
| `mac_popover_open` | 菜单栏小窗由隐藏转为显示；重复激活已显示小窗不重复记 |
| `mac_popover_product_page_click` | 点击小窗上方产品图标 |
| `mac_popover_return_to_game_click` | 点击小窗底部“回到游戏”按钮 |
| `mac_popover_check_update_click` | 点击小窗底部“检查更新”按钮 |
| `mac_update_install_confirmed` | 用户在 Sparkle 更新提示中选择安装，附 `target_version`；不代表下载或安装成功 |

Firebase 控制台的事件次数和触发用户数分别用于各事件 PV/UV；UV 是 SDK 识别到的应用实例或用户口径，并非真实人数或跨设备去重人数。`target_version` 如需在标准报表中筛选，应在 GA4 管理界面登记为事件级自定义维度。Crashlytics 尚未接入，控制台的崩溃数据不能据此认为可用。

## 已发现的历史能力

### 网络访问

历史 `GamePHP.cs` 曾通过 `UnityWebRequest` 向旧项目服务端传输错误日志、调试战斗存档和激活请求；该类及其调用现已物理删除。源码中的 `GameSetting` 仍用 `UnityWebRequest` 读取资源，设置页官网链接由用户点击后交给系统浏览器；不能把它们等同于旧服务端上传。文档和日志中不得复制历史服务地址、参数或用户标识。

### 2026-11-14 设置页外链与评价退役

按产品授权删除6个帮助/攻略/QQ群入口及其外链、加群调用，删除评价入口、商店评价跳转和评价状态读写。Stage=31相关事件统一按熟练度25点判断，不再以评价状态给予优惠。其他历史网络/激活/支付接口未扩围修改，不能据此宣称项目完全离线。新增虚拟键盘开关只保存本机PlayerPrefs，不增加网络、账号、权限或存档字段。

### 云存档

2026-11-12按产品决定移除云同步：标题/营地入口、云面板及脚本、云文案、云槽位缓存、上传下载回调和 `SWORD_CLOUD` 分支全部删除。存读档仅保留本地文件，槽位、3000字节普通档格式及战斗临时档不变。其他历史调试上传、激活、日志和支付不属于云同步，本轮未启用；这不代表项目已完全离线。

### 日志上传

旧错误回调曾把堆栈及设备标识交给历史网络层，并触发战斗调试存档传输；本轮已移除这些运行路径。未来若使用 Crashlytics，应独立确定采集字段、用户告知及上传策略，不恢复旧传输代码。

### 激活与支付

2026-11-20 用户决定删除旧 iOS 激活与 IAP，并进一步决定 MVP 不做 Android 激活。相应原生声明、支付/激活脚本、UI、`Active` 存档门禁及旧服务端方法已移除；本地存档格式不变。

## 本地数据

玩家设置通过 `PlayerPrefs` 保存，进度和战斗状态主要位于 `Application.persistentDataPath`。

- 不在日志中打印完整存档或用户输入。
- 处理损坏存档时保留原文件，避免静默覆盖。
- 迁移必须支持失败回退并说明备份位置。
- 不把真实用户存档加入 Git、测试夹具或问题附件。
- 未来引入沙盒、签名或公证流程时，验证持久化目录迁移行为。

## 密钥与签名资产

不得写入仓库、文档、日志或汇报：Apple Developer 凭据、Developer ID/Distribution 私钥、`.p12`、描述文件、证书私钥、公证凭据、API key、token、密码、真实账号、云存档标识和支付凭据。

正式签名应使用本机 Keychain 或受控 CI Secret，并另建不含秘密值的发布清单。

## 内容与第三方授权

2026-11-19，用户确认已取得相关游戏改编授权。此项为用户提供的授权状态，仓库尚未归档授权文件；正式发行前由负责人核对许可主体、游戏名称和商标、改编与分发权、地域、平台、期限、语言及宣传素材的具体范围。根目录 `LICENSE` 为 Apache License 2.0，但不能据此认定所有内容均适用该许可证。仍需逐项核查：

- 《天地劫：神魔至尊传》名称、商标、角色、剧情和关卡内容
- 图片、Sprite、贴图、字体和 UI 素材
- 音乐、音效和视频
- EasyTouch
- `ICSharpCode.SharpZipLib.dll`
- `System.Runtime.CompilerServices.Unsafe.dll`
- Input System、Unity UI 本地 DLL
- 其他插件、Shader 和导入工具

每项记录来源、版本、许可证、修改情况、署名要求、再分发条件和发行范围。缺乏证据时标记“待确认”，不能推断为可商用。

## 2026-11-19 发行规划与标识

- 海外市场英文名及 macOS 窗口标题：`Swordsman: Heaven’s Fall`（按用户指定保留弯引号）。2026-11-24 用户要求 Unity `productName` 保持 `Swordsman`，仅 macOS 构建时设置 `CFBundleName`；唯一 Development 应用已重建并实测窗口标题。中文标题画面美术不变。
- 移动端：仅面向海外应用市场；中国大陆应用市场不上架。iOS App Store 的国家或地区可用范围需在 App Store Connect 单独配置并核对；Android 各市场另行配置。此规划不等于任何市场已经上架。
- macOS：计划通过官网直接分发，使用本机杭州灵感盒子科技的 `Developer ID Application` 签名身份。2026-11-24 独立 Release DMG 已通过 Developer ID 签名、Apple 公证、装订和本机 Gatekeeper 验证，尚未完成全部发行验收或上传官网；状态见 [macOS 发布流程](macos-release.md)。`Apple Distribution` 身份不用于官网直发包的公证签名。
- 标识：用户提供的 Apple Developer Identifiers 列表截图显示 `Swordsman Heaven Fall` 对应显式 Bundle ID `com.ideaboxapps.swordsman` 已注册。Unity 工程的 Standalone（含 macOS）与 iOS `applicationIdentifier` 已统一设置为该值；Android 标识未调整。此前测试包的 `CFBundleIdentifier` 为 `com.DefaultCompany.Swordsman`，仅属本地未分发版本。iOS 上架仍需在 App Store Connect 创建应用记录并配置海外可用地区；Mac 官网直发不因这一分发方式而必须创建 Mac App Store 应用记录。
- 用户确认不存在已分发版本的旧存档，本次不做旧测试包存档迁移。旧本地测试数据不作为正式版本兼容承诺。
- 本轮不修改签名设置、版本号、商店配置或正式分发流程。

## 发布前检查

1. 核对改编授权文件的发行范围、正式产品名、Bundle Identifier、版本和发行主体。
2. 确认网络能力保留、替换或关闭。
3. 记录实际域名、传输字段和失败行为。
4. 完成隐私清单与隐私政策核对。
5. 完成内容和第三方许可证清单。
6. 确认本地存档路径、升级和卸载行为。
7. 使用正式签名、公证和干净环境验证。
8. 确认发布构建没有 Development Build、调试接口或敏感日志。

本文件是工程协作约束，不构成法律意见；商业发行应由权利人和合规负责人最终判断。
## 2026-11-15 用户授权的官网访问入口

本次按用户明确要求，设置页第一行点击调用系统URL打开功能访问固定HTTPS官网首页`https://www.ideaboxapps.com/`。不在启动或展示设置页时访问，不传游戏存档、设备标识或账号数据，不新增WebView、网络SDK、登录或敏感权限；网站由系统浏览器或系统关联应用按其自身规则处理。第二三行仅为用户提供的工作室欢迎语和公开联系方式，不触发链接。Mac已通过Editor Button回调实际打开系统浏览器；独立Player及其他平台仍待后续验证。其他历史网络、激活、支付实现未改或启用。
2026-11-15后续合并构建已在最终Mac Development Player验证固定官网URL的系统浏览器分发，页面核对为官网首页。测试通过显式专项开关触发真实Button指针点击处理器，正常启动没有自动网页访问。Windows/iOS/Android仍未进行本次设备验证；用户原生鼠标和视觉验收独立于此自动检查。证据`Logs/settings-combined-20261115/delivery.json`。
