# macOS 官网 Release 流程

- 更新：2026-11-26
- Unity：`6000.3.28f1`
- 状态：2026-11-26，同版本修复版 `1.0.2 (2)` 已完成 Unity 构建、Developer ID 签名、Apple 公证、R2 直连上传及公开 DMG/appcast 校验；Sparkle 内部版本为 `100.2.2`。Cloudflare `latest.dmg` 已改为跳转到 b2。用户从 b1 测试时发现 Sparkle 更新提示偶尔被菜单栏浮窗遮挡，Skip 后主窗口不能正常恢复，弹窗还显示难懂的内部版本号；工作区原生代码已针对窗口焦点、会话收尾和版本显示修改，尚未进入发行包。旧 b1 DMG 待新版本完成升级验收后删除；旧 b3 DMG 已由用户删除。

## 版本号规则（2026-11-26 用户确认）

无特殊大功能更新时，每轮新的官网 Release 将 `major.minor.patch` 的 `patch` 加 1，面向用户显示的 Build 重置为 `1`；同一 `patch` 版本内的 Bug 修复或重发只增加显示 Build。Sparkle 使用 `CFBundleVersion` 比较更新，构建脚本依据版本和 Build 自动编码为 `(major × 100 + minor).patch.build`，按三位版本号优先、Build 次之排序。例如 `1.0.2 (1)` 编码为 `100.2.1`，大于 `1.0.1 (3)` 的 `100.1.3`，也大于此前已发布的旧序号 `3`。适用范围：major 为 1–99，minor、patch 为 0–99，Build 为 1–99；超出范围前须调整编码方案。构建入口只需 `-swordsman-release-version` 与 `-swordsman-release-build`；设置页及 DMG 文件名显示原始值，appcast 的 `sparkle:version` 使用编码后的 `CFBundleVersion`。发布前核对应用 Info.plist、设置页、DMG 文件名和 appcast 的对应关系，且新内部版本大于线上版本。

## Firebase Analytics 重建边界（2026-11-26）

Firebase Apple 原生 SDK 由 `scripts/firebase-analytics/Package.swift` 锁定版本，`scripts/prepare_macos_firebase.sh` 在固定 `SwordsmanMacBuild.BuildReleasePlayer` 入口构建双架构 Bridge。该入口为 Release 设置编译宏，并在 Unity 输出应用后复制动态库、SwiftPM 资源包及 `GoogleService-Info.plist`，重新编译 `scripts/macos_menu_bar.mm`。菜单栏小窗本来也是这个构建入口从仓库源码和本地美术素材重新生成，因此正常通过此入口重建 macOS Release 不会冲掉这两项能力。若直接使用 Unity 的普通 Build 按钮或其他构建入口，不能据此认定产物带有 Firebase、Sparkle 和小窗，应按包内文件与实际运行重新核对。

配置文件与 SDK 缓存放在被 Git 忽略的 `Builds/Tools/Firebase/`。换机器或清理 `Builds/` 后，需将同一 macOS Firebase Apple 应用的配置文件重新放到此目录，首次构建需要联网获取锁定的 SDK 依赖；缺少配置时固定入口会在 Player 构建前失败，不静默产出无埋点 Release。`scripts/firebase-analytics/` 中的桥接源码与版本锁随仓库保留。2026-12-01 起，iOS Release 通过 Unity 导出脚本复用该配置和原生桥；两端以事件参数 `client_platform` 区分。手工改导出的 Xcode 工程会在下次重新导出时丢失。

事件口径及隐私边界见 [安全与隐私文档](security-privacy-and-licensing.md)。`1.0.2 (1)` 已完成 Unity Release 构建、包内组件核对、公证与 R2 发布；实际启动、Firebase DebugView/控制台事件及旧客户端升级仍待人工验收。此前 b3 的测试结果不能代替本版运行验收。

## 官网整包更新

2026-11-25 接入 Sparkle 2.10.1 的官网 Release 更新路径。用户已创建 `swordsman-updates` R2 桶，并将活动 DNS 站点的 `updates.swordsmen.ai` 绑定为自定义域名，最低 TLS 为 1.2。接入时曾以小文件验证 R2 写入和自定义域名读取；正式更新对象的上传及跨版本升级验收见下方 2026-11-26 记录。

- 官网 Release 菜单栏浮窗的“检查更新”读取 `https://updates.swordsmen.ai/macOS/direct/appcast.xml`。游戏窗口隐藏时，Release 额外发起一次 Sparkle 异步检查；有新版只显示按钮红点，点击后展示该次检查已发现的更新。无红点时按钮执行手动检查。Sparkle 的定时自动检查和静默下载／安装仍关闭；Development 测试应用不接入更新。更新档为完整公证 DMG，Sparkle 验证 EdDSA 签名及应用代码签名后替换应用。存档位于应用外，仍需用真实升级流程验证兼容性。
- Sparkle 发行包固定为 2.10.1，SHA-256 为 `1a856d2a9edb8e628de88121d7be04cf0e2167f8641650b78fca00b14244cf27`。`scripts/prepare_macos_sparkle.sh` 下载并校验到被 Git 忽略的 `Builds/Tools/`，不提交框架二进制。EdDSA 私钥只存在本机 Keychain 的 `com.ideaboxapps.swordsman` 项；源码和应用 Info.plist 只含公钥。换机器发布前需由所有者安全迁移私钥，不能重新生成另一把密钥覆盖现有渠道。
- 每个正式版本保持 `CFBundleIdentifier=com.ideaboxapps.swordsman`，`CFBundleVersion` 必须严格递增，`CFBundleShortVersionString` 使用三段数字。Unity 命令行构建可用 `-swordsman-release-version 1.0.0 -swordsman-release-build 2` 设置一次输出的版本，构建器恢复原工程设置；`scripts/package_macos_release.sh` 从最终应用 Info.plist 读取版本，按本文既有文件命名规则生成 DMG，已存在的同名包会阻止覆盖。版本和构建号须在正式构建前明确记录。
- 设置弹窗的 `Current Version: V<版本号>(<构建号>)` 在每次打开时读取当前应用包 `Info.plist` 的 `CFBundleShortVersionString` 和 `CFBundleVersion`；不维护单独的显示常量。每次正式更新必须在构建时设置并核对这两个字段，同时核对弹窗显示、DMG 文件名和 appcast 版本一致。Unity Editor 中仅显示 `Application.version`，不代表最终发行构建号。
- 签名脚本从里到外签 Sparkle 辅助程序、Framework、菜单栏动态库及应用，再签 DMG、公证和装订。`scripts/create_macos_appcast.py <正式公证 DMG 绝对路径>` 从同版本应用读取版本，确认 DMG 公证票据，用 Keychain 中的 EdDSA 私钥签名并回验，输出 `Builds/macOS/Release/appcast.xml`。发布时先上传带版本号的新 DMG，确认 HTTPS 可下载，再上传 `appcast.xml`；清单中的 `sparkle:version`、显示版本、下载 URL、长度和签名共同确定最新版本。确认新清单生效后删除旧 DMG，远端平时仅保留最新一份；切换时短暂保留新旧两份以避免签名与文件不同步。2026-11-25 用户明确要求 b2 只用于本地升级起点，不上传 R2。官网固定下载入口需在每次发布时指向清单对应的新 DMG，或由后续单独配置的重定向实现。

### Cloudflare 配置与首次测试

1. 在当前 Cloudflare 账号创建 R2 Standard 存储桶，例如 `swordsman-updates`；位置使用截图中的自动选择即可。不要将 R2 管理 API Token 放入仓库或游戏应用。
2. 先在 Cloudflare“域名 → 概览”确认 `swordsmen.ai` 已作为同账号的活动 DNS 站点；注册列表中的“活动”仅证明域名注册状态。若站点尚不存在，先把域名加入 Cloudflare 并完成站点激活。再在存储桶设置中绑定自定义域名 `updates.swordsmen.ai`，最低 TLS 版本设为 1.2，核对 Cloudflare 将新增的 DNS 记录后连接，等待证书和 DNS 生效。生产入口使用自定义域名；`r2.dev` 测试域名可保持关闭。先以小文本对象验证 HTTPS 访问，再上传大文件。
3. 约 4 GB 的 DMG 使用 R2 S3 兼容工具的分片上传。Cloudflare 文档说明 Wrangler 单对象上限为 315 MB，不适合本项目 DMG；可用 `rclone` 或其他支持 multipart 的 S3 工具。对象键固定为 `macOS/direct/<正式 DMG 文件名>`；检查远端大小、下载链接及响应后，再上传 `macOS/direct/appcast.xml`。不要用 R2 访问密钥作为公开下载凭据。

后续正式包完成签名、公证和贴票后，在已配置好 `rclone` 的本机终端运行 `zsh scripts/upload_macos_release_r2.sh`。脚本根据当前 Release 应用的版本找到唯一正式 DMG，分阶段显示公证校验、appcast 签名、线上版本、网络状态、上传、文件核对及清单发布；上传阶段显示 `rclone` 百分比，实际连接直达 Cloudflare 时显示绿色端点，发现本地代理端口或无法确认直连时以红色停止。远端及公开 URL 的字节数匹配后，才覆盖 `appcast.xml` 并校验公开内容。上传前脚本检查 Clash TUN 模式未开启，暂时关闭 Wi-Fi 的 HTTP/HTTPS/SOCKS 系统代理，并清除 `rclone` 进程代理环境变量；退出时恢复原代理状态。官网固定下载链接为 `https://updates.swordsmen.ai/macOS/direct/latest.dmg`，由 Cloudflare Single Redirect 以 302 指向当前带版本号的 DMG；**每次上传新版后，还须手动将该规则的目标 URL 改为脚本以黄色提示、青色显示的完整新地址**。脚本不会自动修改 Cloudflare 规则，也不会自动删除旧 DMG；先完成旧客户端升级验收，再从 R2 删除上一版对象。脚本不会读取或保存凭据文件之外的密钥。2026-11-26 已验证该固定链接返回 302，目标为 `1.0.2 (1)` 的 DMG，最终返回 200、`Content-Length: 3585325237`。
4. 真正验证整包升级需要两个版本：先从本机公证后的 DMG 安装带更新器的 `1.0.0 (2)`，此 b2 不上传；再制作、签名、公证并上传构建号更高的完整 DMG，例如 `1.0.1 (3)`。将 b3 的 `appcast.xml` 最后上传，用本地 b2 点击“检查更新”，检查提示、下载、退出替换、重启后版本、高清资源加载与原存档。现有 `1.0.0 (1)` DMG 无更新器，不能自行升级。以后每次发布完成并核对新清单后，删除旧远端 DMG；R2 只长期存放最新包。

`appcast.xml` 采用固定对象键，每次发布会覆盖。为避免自定义域名的 Cloudflare 缓存继续返回旧 XML 或先前的 404，在 `swordsmen.ai` 的 Cache Rules 为主机名 `updates.swordsmen.ai` 且 URI 路径 `/macOS/direct/appcast.xml` 设置 `Bypass cache`；必要时按 URL 清除此路径的既有缓存。带版本号的 DMG 对象键不复用。Cloudflare 对自定义域名缓存的一致性说明见 [R2 官方文档](https://developers.cloudflare.com/r2/reference/consistency/)。

Cloudflare 存储桶、自定义域名和本机限桶 S3 凭据已由用户配置。`1.0.2 (1)` 的 DMG 已直连上传，公开 URL 返回 200 且 `Content-Length=3585325237`；公开 appcast 的 `sparkle:version=100.2.1`、`shortVersionString=1.0.2`。凭据只保存在本机，不传聊天或写入仓库。有关公开存储桶、大文件上传和凭据，以 [Cloudflare R2 官方文档](https://developers.cloudflare.com/r2/buckets/public-buckets/)、[上传文档](https://developers.cloudflare.com/r2/objects/upload-objects/) 与 [CLI 凭据说明](https://developers.cloudflare.com/r2/get-started/cli/) 为准。

## 高清图压缩接入后的 Release 状态（2026-11-25）

用户已对混合压缩方案及接入后的唯一 Development 包完成真机视觉 GO。正式批准 PNG、构建白名单与运行时几何元数据已更新，Development 应用内高清 Bundle 为 2,340,460,531 B，SHA-256 为 `1c34497bd1e4414bd41c275347f378f53635640a77d9d95fdafa584f07a270a3`。`SwordsmanMacBuild.BuildReleasePlayer` 会重新调用 `SwordsmanHd4xBuild.BuildAndValidateApprovedBundle()`，再把当前批准 Bundle 放入新的 Release 应用。2026-11-25 的 b2 Release 已按此路径成功构建，详情见下文记录。

2026-11-24 的 b1 已公证 DMG 属旧资源版本，包内高清 Bundle 为 2,994,829,541 B，SHA-256 `18d62cd865c42fab452d16b26944e786493ce19b66708424d9501b509546ea72`。2026-11-25 的 b2 仅本地安装，未上传 R2；用户已用它成功升级到已发布的 `1.0.1 (3)`。2026-11-26 的 `1.0.2 (1)` 已替换固定 Release `.app` 并发布到 R2；从 b3 升到本版仍待用户验收。新图的准入压缩规则见 [静态美术 MVP](static-art-mvp.md#后续新高清重绘资源的入包压缩规则)。

## 标识和包名

正式英文名及 macOS 窗口标题为 `Swordsman: Heaven’s Fall`；Unity `productName` 保持 `Swordsman`，避免更动本地存档目录。macOS/iOS Bundle ID 为 `com.ideaboxapps.swordsman`。初版版本号 `1.0.0`，构建号 `1`；后续版本号与构建号须在制作包前明确记录，不从文件名反推。

分发文件统一用 `Swordsman-Heavens-Fall_{platform}_{channel}_v{version}_b{build}_{arch}.{ext}`。文件名使用 ASCII；平台使用 `macOS`、`Windows`、`iOS`、`Android`；渠道使用 `direct`、`AppStore`、`Play`、`Steam` 等实际渠道。Steam 是渠道，仍需保留操作系统平台。架构如 `universal`、`x64`、`arm64`；无意义时写 `any`。例如本次 `Swordsman-Heavens-Fall_macOS_direct_v1.0.0_b1_universal.dmg`。未来 Windows `.zip`、iOS `.ipa`、Android `.aab` 和 Steam depot 按各平台实际发行格式使用同一字段顺序；这些平台尚未因此完成发布配置。

## 构建与签名

1. 确认当前工作区状态、Unity 版本、磁盘空间与高清 Bundle 来源。不要关闭或覆盖正在运行的 Development 应用。
2. 运行 `SwordsmanMacBuild.BuildReleasePlayer`。直接输出 `Builds/macOS/Release/Swordsman-Heavens-Fall.app`，四场景顺序、`2560×1600`、Universal 架构及既有高清资源后处理保持一致；不传章节测试宏，不启用 Development 或 Script Debugging。
3. 检查 `CFBundleIdentifier`、`CFBundleShortVersionString`、`CFBundleVersion`、`CFBundleName`、`lipo -archs`、包内高清 Bundle、签名状态和实际启动。构建器最后的临时签名仅保证后处理后的结构完整，不能作为发行签名。
4. 使用本机 Keychain 中有效的 Developer ID Application 身份，执行 `scripts/package_macos_release.sh sign`，签名内部 dylib、应用及待公证 DMG。之后执行 `scripts/package_macos_release.sh notarize`，默认使用本机已验证的 `swordsman-release` 钥匙串配置，完成公证、装订、Gatekeeper 验证及最终文件命名。不要将公证凭据、私钥或证书文件放进仓库或日志。未公证文件带 `pending-notarization` 名称，不是可发布包。
5. 在干净 macOS 用户环境测试 DMG 安装、启动、音视频、资源加载、存读档和退出；Intel 兼容性需真 Intel Mac 实测。完成授权范围和第三方素材许可核对后才可对外发布。

## 本轮记录

2026-11-24：`SwordsmanMacBuild.BuildReleasePlayer` 的 Unity Player 阶段报告 `Build Finished, Result: Success`，输出 `Builds/macOS/Release/Swordsman-Heavens-Fall.app`。脚本编译无错误；日志 `Logs/macos-release-20261124/unity-build.log`。首次自动后处理在 `validate_lzfse_bundle.py` 的旧单一路径白名单处停止；仅增加固定 Release 路径后，对现有输出续跑该脚本，通过 72,791 个压缩块的完整复读及 1,158 项随机读取，最终包内高清 Bundle SHA-256 为 `18d62cd865c42fab452d16b26944e786493ce19b66708424d9501b509546ea72`。日志及报告位于 `Logs/macos-release-20261124/`。Unity 进程因该后处理拦截以非零状态退出，因此不能把整条自动流水线写为一次成功；已完成的后处理与签名单列验证。

包内 `CFBundleIdentifier=com.ideaboxapps.swordsman`、`CFBundleShortVersionString=1.0.0`、`CFBundleVersion=1`、`CFBundleName=Swordsman: Heaven’s Fall`，主程序 `lipo -archs` 为 `x86_64 arm64`。`scripts/package_macos_release.sh sign` 使用有效 Developer ID Application 身份完成内部 dylib、应用及 DMG 签名，应用含 Hardened Runtime 和 Unity 文档所列必要例外；`codesign --verify --deep --strict` 通过，签名含可信时间戳。候选文件是 `Builds/macOS/Release/Swordsman-Heavens-Fall_macOS_direct_v1.0.0_b1_universal.pending-notarization.dmg`，SHA-256 为 `0dab11b9b2f904efec10ca10c5484b648ebf8752b085a64bc6f1658ab40adc2a`。`diskutil image attach --readOnly --mountOptions nobrowse` 成功挂载并核对内含应用，之后已弹出；旧 `hdiutil verify/attach` 在本机报“资源暂时不可用”，不能据此认定镜像损坏。

本机 Release 图形启动冒烟已执行：在 Development 应用退出后用 `open -n` 启动候选 `.app`，系统进程持续运行，System Events 读取窗口标题为 `Swordsman: Heaven’s Fall`；随后通过 AppleScript 正常退出。未因此认定完整剧情、音视频、存读档、Intel 真机或干净环境已验收。

在首次候选阶段尚缺公证与装订；已试用配置名 `notarytool`，工具明确报告不存在。Development 应用曾在构建期间运行，未被覆盖或强制退出；Release 冒烟时其已退出。

同日用户在本机用 `notarytool store-credentials` 验证并保存 `swordsman-release` 钥匙串配置。此配置名已记录于 `AGENTS.md`，后续官网 macOS 公证默认复用；不保存 App 专用密码。首次提交前预检查因本次 DMG 仍被系统挂载而拒绝，未取得受理编号；只弹出本次 DMG 对应设备后，`hdiutil verify` 校验通过并重新提交。Apple 受理编号为 `8e7e538f-2a53-4c52-a5bb-a6df940be474`，返回 `Accepted`；`Logs/macos-release-20261124/apple-notary-log.json` 为 `Ready for distribution`，`issues=null`。最终 DMG 已装订票据，`stapler validate`、`spctl --assess --type open`、应用的 `spctl --assess --type execute`、`codesign --verify` 及 `hdiutil verify` 均通过。正式文件为 `Builds/macOS/Release/Swordsman-Heavens-Fall_macOS_direct_v1.0.0_b1_universal.dmg`，SHA-256 为 `39c0dd0b38ed4466e9aaa967bba6283b9c892d3072a7d071bc843b9e8190a2c1`。

公证脚本运行期间被同步修改，终端最后额外报告 `command not found` 并返回 127；此前公证、装订、Gatekeeper 与正式命名操作均已完成，且上述独立命令重验通过。当前脚本 `zsh -n` 通过。剩余发行验收：干净 macOS 环境下载/安装、完整剧情与音视频/存读档、Intel 真机，以及改编授权范围和第三方素材许可核对。尚未上传官网。

2026-11-25：为整包更新重新构建 `1.0.0 (2)` 官网 Release。Unity `SwordsmanSceneValidation.ValidateScenes` 对四场景报告 `missingScripts=0`；`SwordsmanMacBuild.BuildReleasePlayer -swordsman-release-version 1.0.0 -swordsman-release-build 2` 返回 `result=Succeeded errors=0 warnings=0`，构建日志为 `Logs/macos-updater-20261125/release-build-b2.log`。包内高清 Bundle SHA-256 为 `1c34497bd1e4414bd41c275347f378f53635640a77d9d95fdafa584f07a270a3`，与批准的 Development 包一致。应用 Info.plist 中版本、构建号、更新源和 EdDSA 公钥均已核对；开发者签名后 `codesign --verify --deep --strict` 通过，图形启动时原生菜单栏动态库和 Sparkle.framework 均已加载。公证受理号 `70d4079f-995c-4bb2-bf39-9741b1d9a5f6`，返回 `Accepted`；最终 DMG 为 `Builds/macOS/Release/Swordsman-Heavens-Fall_macOS_direct_v1.0.0_b2_universal.dmg`，SHA-256 为 `3ca6c8b145fdb4f17e83dadb17d98ee3461b1172972bd921ae72d3505fd5d032`。`stapler validate`、应用与 DMG 的 `spctl --assess` 及 `hdiutil verify` 均通过。本机已从公证 DMG 安装 b2 到 `/Applications/Swordsman-Heavens-Fall.app`，核对 build 2、签名与 Gatekeeper，图形启动后正常退出；该本地安装是后续 b2→b3 升级起点，b2 不上传 R2。Development Debug 构建本轮未运行，因为改动限定于官网 Release，既有 Development 包未覆盖。跨版本升级尚未实测。

2026-11-25：用户验收唯一 Development 包后，构建 b3 官网 Release。`SwordsmanMacBuild.BuildReleasePlayer -swordsman-release-version 1.0.1 -swordsman-release-build 3` 返回 `Succeeded`、0 错误、8 条警告；日志为 `Logs/macos-updater-20261125/release-build-b3-final.log`。最终应用的版本、构建号、更新源、Universal 架构、Sparkle.framework 和原生版本读取符号已核对；包内高清 Bundle SHA-256 为 `1c34497bd1e4414bd41c275347f378f53635640a77d9d95fdafa584f07a270a3`，工程设置构建前后 SHA-256 相同。Developer ID 应用签名及严格验证通过。Apple 公证受理号 `e75e73ad-7cf9-43b9-a1b6-7d6972ef52f4` 返回 `Accepted`；DMG 票据装订、`stapler validate` 和应用、DMG 的 Gatekeeper 检查通过。最终 DMG 为 `Builds/macOS/Release/Swordsman-Heavens-Fall_macOS_direct_v1.0.1_b3_universal.dmg`，3,583,459,243 B，SHA-256 `47c556ad07362c36c4a9d9a2342589f0f80433b6b41135223c159ec72b52a60e`。`scripts/create_macos_appcast.py` 用本机 Keychain 私钥生成并回验 EdDSA 签名，`Builds/macOS/Release/appcast.xml` 指向同一文件、版本 3、显示版本 1.0.1、长度一致。现阶段尚未上传 R2，也尚未从本机 b2 实测跨版本替换；官网路由另行配置。

2026-11-26：用户将 b3 公证 DMG 和对应 `appcast.xml` 上传到 R2。公网 HEAD 返回 DMG HTTP 200、`Content-Length: 3583459243`，appcast HTTP 200、766 B；公网 appcast SHA-256 与本机生成文件一致，指向 `1.0.1 (3)` 并含 Sparkle 签名。用户在已安装的 b2 上通过 Sparkle 执行覆盖升级，截图显示设置页 `Current Version: V1.0.1(3)`，再次检查更新没有新版提示；本机 `/Applications/Swordsman-Heavens-Fall.app/Contents/Info.plist` 读取到短版本 `1.0.1`、构建号 `3`。升级后存档兼容性仍需单独人工确认。用户发现的 Sparkle 提示窗遮挡和菜单栏尖角偶发接缝已在工作区原生代码中修复，但未包含在已发行 b3，待下一版本运行验证。

2026-11-26：修复菜单栏更新红点位置与层级后，构建官网 Release `1.0.2 (2)`。Unity 命令行 `SwordsmanMacBuild.BuildReleasePlayer -swordsman-release-version 1.0.2 -swordsman-release-build 2` 返回 `Succeeded`、0 错误、0 警告；日志为 `Logs/macos-release-20261126/release-build-1.0.2-2.log`。包内版本为 `1.0.2`、显示 Build `2`、内部 `100.2.2`，主程序含 `x86_64 arm64`，Sparkle、Firebase 和菜单栏动态库均在包内。Apple 公证时关闭 Wi-Fi 的 HTTP/HTTPS/SOCKS 系统代理，并清除进程代理环境变量；受理号 `bb9a8c3c-a877-4fef-b51e-9aacab076cb4` 返回 `Accepted`。装订票据后应用与 DMG 的 Gatekeeper 检查均通过；系统代理已恢复原状态。最终 DMG 为 `Builds/macOS/Release/Swordsman-Heavens-Fall_macOS_direct_v1.0.2_b2_universal.dmg`，3,585,265,529 B，SHA-256 `cc4eb4709a08e1415e08e43c7d100dfa6b181beb11c42f9ae61389d812f16941`。本地 `appcast.xml` 已生成并验证 EdDSA 签名，指向同版 DMG。

同日用户在已有凭据的终端运行 R2 上传脚本；上传进程的 TCP 端点直接连接 Cloudflare 443，没有连接本地 Clash 端口，Wi-Fi 系统代理在传输期间关闭并在退出后恢复。公网 b2 DMG 返回 HTTP 200、`Content-Length: 3585265529`；公网 `appcast.xml` 与本地签名文件逐字节相同，含 `sparkle:version 100.2.2`。Cloudflare `latest.dmg` 的 302 目标已由用户改为 b2，最终返回 HTTP 200 且长度一致。随后上传脚本增加七阶段状态、耗时心跳、`rclone` 实际连接端点直连/代理彩色提示，以及醒目的 302 目标 URL 提示；新提示逻辑通过语法检查，尚未以另一份大文件重复上传测试。客户端升级与红点位置仍待用户验收；旧 b1 DMG 暂留 R2。

2026-11-26：按用户要求开始 `1.0.3` 双包本地升级验收。首个本地起点 `1.0.3 (1)`（内部 `100.3.1`）经 Unity Release 构建成功，0 错误、0 警告；最初一次构建因复制后修改 Sparkle 英文资源使框架签名失效而失败，构建入口现已在修改资源后对复制的框架重新执行临时签名，重试成功并通过应用深度签名校验。Apple 公证受理编号 `2ffbe421-a718-4dc3-8884-90685bc4c7c8` 返回 `Accepted`；最终 DMG 已装订票据，`hdiutil verify`、`stapler validate`、应用与 DMG 的 Gatekeeper 检查通过。文件为 `Builds/macOS/Release/Swordsman-Heavens-Fall_macOS_direct_v1.0.3_b1_universal.dmg`，SHA-256 `1ef57982cdb225640f9b2a889218d663dead667368cc9c280c3c8a056bea6b42`。公证期间 Wi-Fi 的 HTTP/HTTPS/SOCKS 系统代理关闭、Clash TUN 关闭；结束后发现自动恢复未执行，已手动将三项系统代理恢复到构建前的开启状态并复查。此包未上传 R2；待用户本机安装 b1 后，再构建 `1.0.3 (2)` 作为升级目标，并仅在用户完成上传时修改线上 appcast。

2026-11-26：DMG 安装窗口改为左侧应用、右侧 `/Applications` 快捷方式的大图标布局。用户最终决定不使用背景和装饰角色，故打包脚本只设置 Finder 窗口和图标位置，不添加背景资源。`scripts/create_macos_installer_dmg.sh` 负责 Finder 布局和镜像压缩，`scripts/package_macos_release.sh sign` 将调用它。此前已公证的 `1.0.3 (1)` DMG 未覆盖；重新打包需重新签名、公证。试验 DMG 与截图已清理。

2026-11-26：因用户本机已有 `1.0.3 (2)`，最终升级目标改为 `1.0.3 (3)`。Unity Release 构建日志 `Logs/macos-release-20261126/release-build-1.0.3-3.log` 记录 `Succeeded`、0 错误、0 警告；Info.plist 为短版本 `1.0.3`、显示 Build `3`、Sparkle 内部版本 `100.3.3`，主程序含 x86_64 和 arm64。签名与 DMG 校验通过；Apple 公证受理号 `b11b7060-abb8-48ca-b13b-99d817686b27` 返回 `Accepted`，票据装订、应用与 DMG 的 Gatekeeper 检查通过。公证期间关闭 Wi-Fi 的 HTTP/HTTPS/SOCKS 系统代理且 Clash TUN 关闭，结束后已核对三项系统代理恢复开启。最终本地 DMG 为 `Builds/macOS/Release/Swordsman-Heavens-Fall_macOS_direct_v1.0.3_b3_universal.dmg`，3,579,203,384 B，SHA-256 `551baafc32ff7c3a8d26b3338471305975b255645c6c821c8fec29a210b6eded`。首次 R2 上传尝试在真正传输前因当前终端缺少 `r2` rclone remote 而停止，未产生大文件上传。随后用户在已有凭据的终端运行 `scripts/upload_macos_release_r2.sh`：上传进程 TCP 直连 Cloudflare 443，经 Wi-Fi `en0`，系统代理在传输期间关闭，退出后 HTTP/HTTPS/SOCKS 三项均恢复开启。公网 DMG 返回 HTTP 200、`Content-Length: 3579203384`；公网 appcast 指向该 DMG，`sparkle:version` 为 `100.3.3`，显示版本为 `1.0.3`，长度一致。`latest.dmg` 的 302 目标仍为 `1.0.2 (2)`，需在 Cloudflare 改到 b3；本机 b2 到 b3 的 Sparkle 升级与异常交互仍待用户实测。

2026-11-26：完成更新检查状态和菜单栏窗口识别修复后，以 `1.0.4 (1)` 构建官网 Release。Unity 构建日志 `Logs/macos-release-20261126/release-build-1.0.4-1.log` 记录 `Succeeded`、0 错误、0 警告；Info.plist 为短版本 `1.0.4`、显示 Build `1`、Sparkle 内部版本 `100.4.1`，包内含 Sparkle、Firebase 和菜单栏原生库。Developer ID 签名及严格校验通过；Apple 公证受理号 `019c1426-7eda-49d7-b587-b8c10fbd629d` 返回 `Accepted`，DMG 票据装订、应用与 DMG 的 Gatekeeper 检查通过。公证时 Wi-Fi 三项系统代理关闭、Clash TUN 关闭，结束后复查三项系统代理均恢复开启。最终文件为 `Builds/macOS/Release/Swordsman-Heavens-Fall_macOS_direct_v1.0.4_b1_universal.dmg`，SHA-256 `786e9065c336bcde10c9b8287164f621d5798d89b544d9b64fdacb81c7662fc0`。此轮未上传 R2；用户将使用签名的本地 `1.0.2 (1)` 验证副本测试多次 Skip/X 等交互。该验证副本未单独公证，不作为发布包。

2026-11-27：按 patch 加 1、显示 Build 重置为 1 的规则构建官网 Release `1.0.5 (1)`。用户明确要求保留原“点击解锁游戏”文案；首次构建在恢复该文案后中断，随后以保留文案的源码重新构建，日志 `Logs/macos-release-20261127/release-build-1.0.5-1-final.log` 记录 `Succeeded`、0 错误、8 条既有插件/旧代码警告。应用 Info.plist 为 `1.0.5`、显示 Build `1`、Sparkle 内部版本 `100.5.1`，含 Sparkle、Firebase 与菜单栏动态库。Developer ID 签名及严格校验通过；Apple 公证受理号 `d52b7347-ec9b-4664-ae93-53d34eff8bb4` 返回 `Accepted`，DMG 票据装订、应用与 DMG Gatekeeper 检查通过。最终文件 `Builds/macOS/Release/Swordsman-Heavens-Fall_macOS_direct_v1.0.5_b1_universal.dmg` 为 3,579,122,534 B，SHA-256 `a168b1ce9a8b975263ef6062669fe97745a4905eff5d179b3a6304da8bed34d9`；本地 appcast 已生成并回验 EdDSA 签名，版本、URL 与长度一致。公证脚本启动时关闭 Wi-Fi 系统代理，但等待期间曾观察到三项代理意外恢复开启；立即再次关闭，后续复查保持关闭，退出时恢复原开启状态。无法仅凭现有日志证明整个公证上传期间都没有经过本地代理；Clash 当前配置存在 Apple 与 S3 加速域名的 DIRECT 规则。此轮未上传 R2，线上升级仍待用户验证。

2026-11-27：修复标题场景序列化文案与源码不一致，`GameStringData.data` 的“新章初始”“游戏设置”和通关邀请文案已同步；通关事件不再追加随机码。重新构建官网 Release `1.0.5 (2)`，四场景校验 `missingScripts=0`，Unity 构建 `Succeeded`、0 错误、0 警告；应用短版本 `1.0.5`、显示 Build `2`、Sparkle 内部版本 `100.5.2`。Developer ID 签名、Apple 公证受理号 `5fa46cfc-e7b2-44ad-9671-d2325661d119` 的 `Accepted`、DMG 贴票、应用及 DMG Gatekeeper 校验均通过。最终文件 `Builds/macOS/Release/Swordsman-Heavens-Fall_macOS_direct_v1.0.5_b2_universal.dmg` 为 3,579,124,364 B，SHA-256 `3e5976206d11671082a0dcd694b3bbe088fac70e3d919c4b2bfe2abb7ba041b7`；本地 appcast 已生成，版本、URL、长度与签名字段核对通过。公证时关闭 Wi-Fi 三项系统代理并清除代理环境变量，监测未发现代理重新开启，结束后恢复原开启状态。本轮未上传 R2；新版文案和线上升级仍待用户实机验证。

2026-11-27：修复菜单栏小窗检查更新时图标、菊花和文字变暗不可见的问题。检查期间保留白色文案，使用固定在按钮中心的白色 Core Animation 菊花；按钮仍禁用以防重复请求。本地 AppKit 底栏预览连续三帧确认菊花位于按钮内，预览不代替正式应用实机验收。重新构建官网 Release `1.0.5 (3)`，Unity 日志 `Logs/macos-release-20261127/release-build-1.0.5-3.log` 为 `Succeeded`、0 错误、0 警告；应用显示 Build `3`、Sparkle 内部版本 `100.5.3`。签名、公证受理号 `b9452343-b31a-4d96-bf52-a5d823dc35a2` 的 `Accepted`、贴票及 Gatekeeper 检查通过。最终文件 `Builds/macOS/Release/Swordsman-Heavens-Fall_macOS_direct_v1.0.5_b3_universal.dmg` 为 3,579,122,167 B，SHA-256 `fba43dcfdded36b1a382a85e6b35302bb36df10b85a7d914ff6adf144c7d6195`。Apple 公证期间 Wi-Fi 三项系统代理关闭，监测未见意外开启，结束后恢复原开启状态。此轮未上传 R2，线上升级与小窗实际显示待用户验收。

## 2026-12-01 官网 Release 1.0.6 (1)

固定 Release 入口构建成功，0 错误、8 条警告。显示 Build 1，Sparkle 内部版本 100.6.1，Universal，最低 macOS 12.0。Apple 已接受公证并装订 DMG 票据。只读挂载后验证了应用版本、签名、Gatekeeper 及高清资源，包内 BC7 容器与已验收 Development 包逐字节一致。最终 DMG 为 2,163,298,127 字节，SHA-256 为 `dfcd18503bdf1735bde3c254341a544f55e954c6e49f2c7578bf9580175dae64`。本地 appcast 已签名并校验。公证连接监测到的出口为 en0，退出后 Wi-Fi 的 HTTP、HTTPS、SOCKS 代理均已核实恢复开启。交付时待用户上传 R2 并更新 latest.dmg 的 302 目标。证据见 `Logs/macos-release-1.0.6-b1/verified.json`。
