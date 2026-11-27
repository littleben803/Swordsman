# iOS 宽屏营地背景与确认框排查（2026-11-23）

适用版本：Unity 6000.3.28f1、iPhone 17 Pro 横屏模拟器。本文记录代码、资源检查与补绘候选；候选未逐场景通过运行验收前不得替换正式资源。

## 背景根因与范围

`GameCampUI.show` 按 `GameCampScript.Camp` 加载 `Prefab/Camp/Image/campXX`，令 `GameAnimation.UI=true`，使用原始坐标播放。它没有缩放或重定位营地背景。`Camp00` 另行插入 `Camp10_t0` 房间背景层。大多数营地背景主图的原版 Sprite Rect 是 642×402 像素、2 PPU，即约 321×201 逻辑单位；`camp23`、`camp24` 是 640×402；`camp02_t0` 是 900×720，即 450×360。iPhone 17 Pro 横屏显示约 434×200 逻辑单位，原宽 320 的背景无法覆盖两侧。`camp02` 较宽但仍从原始 x 坐标摆放，因此可能只在左侧露黑。截图中的两种现象与此一致。

`Assets/Resources/prefab/camp/image` 有 `Camp00` 至 `camp33` 共 34 个营地 Prefab。部分首帧引用其他动画或复用底图，不能按文件名直接认定为 34 张独立新图。已批准的营地高清背景切片目录包含 20 张独立底图；逐帧复用、透明边缘和可见覆盖仍需在 Unity 中检查。不能只按 Rect 宽度批量替换。

## 补绘规则

- 逐营地、逐帧确认可见底图的左、右边界；露黑哪侧就补哪侧，必要时双侧补绘。目标覆盖 iPhone 17 Pro 横屏两种刘海朝向并留少量余量。
- 原高清图的非透明中央像素、人物/火堆/物品等独立动画层、原始坐标、PPU 与播放时序保持不变。扩边做成独立背景侧片或经过几何校验的宽图；不整体拉伸、平移或裁切原图。
- `Camp00` 这类含透明房间轮廓的背景需要单独画环境外延，不能把透明黑区直接镜像成假墙壁。每张需检查接缝、透视、光照和动画帧边界，并提交全图与 100% 接缝对照供人工验收。
- 内置 ImageGen 对 `camp01_t4` 的两次试稿均重画了原图中央，因此改用用户授权的 API 遮罩补绘，并将中央原图按原像素与坐标复合回候选。用户已确认 `camp01-feather-v1.png` 的左右接缝可作为后续营地样板。API 草稿不能直接替换原图。

## 候选与预览（2026-11-23）

34 个营地 Prefab 复用 20 张独立背景。候选位于 `Builds/HD4X/static-mvp/work/ios-widescreen/camp-masked/`，命名为 `<底图名>-candidate.png`。用户查看客栈室内截图后明确要求室内休息地图恢复原样，因此 `Camp10_t0`、`camp03_t0`、`camp06_t0`、`camp11_t0`、`camp15_t0`、`camp19_t0` 六张室内底图不再进入宽屏预览包，原图与黑色外侧保持原样。其余 14 张户外底图继续补绘候选：`camp02_t0` 只补左侧，其余补双侧。联系表仅用于概览，不能代替逐图原生尺寸验收。

模拟器开发包在 `SWORDSMAN_IOS_CAMP_PREVIEW=1` 时仅临时导入 14 张户外候选，作为原营地底图与动画前景之间的独立层；原动画的场景坐标、PPU、帧序与前景资源不改。构建后删除暂存导入资源，正式批准图和机器清单暂不替换。运行时需逐营地检查两种横屏方向、所有动画帧的边缘和接缝，再决定正式资源接入。

本次合并预览：`SWORDSMAN_IOS_WIDESCREEN_PREVIEW=1 SWORDSMAN_IOS_CAMP_PREVIEW=1` 导出的 Unity 日志为 `Logs/ios-camp-combined-preview-build-20261123.log`，`Succeeded`、0 错误、9 条既有警告，暂存目录已删除；Xcode 无签名 Debug 日志为 `Logs/ios-camp-combined-preview-xcodebuild-20261123.log`，`BUILD SUCCEEDED`。应用已安装并启动于独立 QA 模拟器与用户的 iPhone 17 Pro 模拟器。仅确认可启动；营地画面仍待用户逐场景验收。

## 确认框

`level2.unity` 的营地退出确认文字有效宽度约 115 逻辑单位，原文“确定要返回标题界面吗？”被自动换行，末尾问号单独成行。当前中文文案缩短为“返回标题界面？”。未来英语可用 “Return to title screen?”。通用确认框应按本地化文案测量文本：1–3 行在安全区内扩展框体；超过 3 行时正文限制高度并滚动，确认/取消按钮保持固定、可见、可触达。背景边框需使用可扩展九宫格或分段素材，不能简单拉伸当前动画帧。

用户首次运行截图证明两处预览问题：补绘层最初位于整个原动画下方，原图不透明左边界覆盖候选过渡，形成明显硬线；`camp02_t0` 候选自身在左侧仍有可见接缝，已把过渡带扩大并保存为新候选。退出确认仍取 `level2.unity` 中序列化的旧 `GameStringData` 文案，`GameStringData.load()` 默认值修改并未刷新运行中的场景数据。已改为在每帧把户外候选层放在原底图之上、动态前景之下，并在 `GameCampQuitUI.showAskUI` 显示时设置本地化短文案，同时停用该专用文本节点原有的 `GameLocalization` 组件。两项修正需重新安装模拟器包验收。

用户进一步要求客栈室内休息图全部恢复原样。原有 20 张候选的导出流程已中止，最终预览仅暂存 14 张户外候选，6 张室内图不进入预览包。`camp02_t0` 修订候选为 2048×1440，与原图 1800×1440 等高，原图从候选 x=248 开始；左侧 220 像素为接缝过渡，之后原图 RGB 逐像素一致。逐张验收页为 [iOS 户外营地宽屏补绘](../Builds/HD4X/static-mvp/design-final-review-20261106/ios-camp-outdoor-20261123.html)，包含 14 张原图、当前候选及原像素接缝裁切，统一验收入口增加链接。`Logs/ios-camp-outdoor-dialog-fix-build-20261123.log` 记录 Unity 导出 `Succeeded`、0 错误、9 条旧代码警告、户外暂存数 14、暂存目录已清理；`Logs/ios-camp-outdoor-dialog-fix-xcodebuild-20261123.log` 记录 `BUILD SUCCEEDED`。构建包尚未覆盖用户模拟器，待逐张美术验收后再安装和运行验收。

验收页首版使用目录外相对图片路径，但本地 8876 验收服务只允许访问 `design-final-review-20261106` 目录，浏览器图片请求全部返回 404。已将 55 张展示图片用 APFS 克隆放入该目录的 `ios-camp-outdoor-assets-20261123`，页面改为目录内链接；逐项 HTTP HEAD 检查 55/55 返回 200，14 张候选展示副本与当前候选逐字节一致。此修复仅影响离线评审页面，不影响游戏资源和构建包。

用户逐张审阅后确认其余 13 张户外候选没有问题，仅 `camp08_t0` 左右补边不自然，且中央主体应是麒麟。此图按过场背景专项允许完整重绘、不要求锁定原中央像素。已用内置 ImageGen 以原批准图作风格参照，生成整幅古铜金浮雕麒麟候选；原始输出、生成提示词及缩放至 1744×804 的 `camp08_t0-qilin-redraw-v1.png` 保留在 `work/ios-widescreen/camp-masked/`。统一验收页的 `camp08_t0` 卡片已单独切换到新图和新边缘裁切，其他 13 张卡片不变；HTTP 检查 55/55 图片可访问。此图仍待用户美术确认，正式批准资源、现有 iOS 构建源候选及安装包均未替换。

用户明确不要求为比当前目标更宽的特殊 Android 画幅预留额外图宽；正式方案仍是一套宽图，Mac/Win 以 320×200 逻辑视口裁切、当前目标移动宽屏显示更多左右画面。用户指出 `camp08_t0` 麒麟候选 v1 的菱形边框歪斜，已用内置 ImageGen 针对边框生成 v2：保留麒麟主体和古铜浮雕风格，重画四边与角点。原始输出、提示词和 1744×804 候选 `camp08_t0-qilin-redraw-v2.png` 均保留；验收页仅更新该卡片及边缘细节图，v1 保留作对照。v2 尚待用户确认，未进入正式资源或任何构建。

## 2026-11-23 统一宽图接入

用户对 14 张户外候选逐项验收，最后确认 `camp08_t0-qilin-redraw-v2.png` GO。正式唯一宽图来源为 `Builds/HD4X/static-mvp/approved/CampWidescreen-20261123/`，含 14 张 PNG 及记录尺寸、SHA256、原始候选路径的 manifest；旧批准图是不可变的原工程背景基线，不作为另一套可维护宽图。构建工具逐图校验清单后临时导入同一个 `Resources/SwordsmanWideCamp` 路径，Mac、iOS 均使用此路径。营地运行时把宽图置于原静态底层与动画前景之间；320×200 Mac/Win 逻辑窗口自然只显示图中央，目标移动宽屏显示左右补绘。六张室内图仍走原背景。`camp02_t0` 仅在左侧扩充，其余 13 张按中心对齐。运行时显示、接缝与退出确认框待用户在新包中验收。

本轮两个构建均完成：Mac 唯一应用 `Builds/macOS/Swordsman-ChapterTests-AllChapters.app` 通过 `SwordsmanMacBuild.BuildDevelopmentPlayerChapterTestsAllChapters` 构建，Unity 进程退出码 0，14 张宽图导入记录见 `Logs/wide-camp-mac-build-20261123.log`，`codesign --verify --deep --strict` 通过。iOS 模拟器通过 `SwordsmanIosBuild.BuildSimulatorChapterTestsAllChapters` 导出，Unity 记录 `Succeeded`、0 错误、9 条既有警告，Xcode 无签名 Debug 编译 `BUILD SUCCEEDED`，日志分别是 `Logs/wide-camp-ios-simulator-unity-20261123.log` 与 `Logs/wide-camp-ios-simulator-xcode-20261123.log`。两次构建的宽图暂存目录均已清理。新模拟器包已安装并启动于 iPhone 17 Pro（iOS 26.5），已截取标题页启动证据 `Logs/wide-camp-ios-launch-20261123.png`；户外/室内营地实机画面仍待用户逐项验收。

## 2026-11-23 运行验收入口修正

章节测试台原“客栈休息 [I]”仅由原战斗事件中的旅店入口决定，14 张户外营地多数没有这个入口，所以此前无法从测试台逐图运行验收。现于 Development/Editor 测试台增加“营地画面 [C]”：按当前选中的原始章节索引建立隔离测试会话，直接加载 Camp 场景，以 F9 返回选幕。对应 14 张户外图的选幕索引是 1、2、5、8、23、25、26、27、28、29、30、31、32、33；其中 `camp08_t0` 选第八幕（索引 8），也可用复用它的其他章节。原版缺 `camp34` Prefab，索引 34 的营地画面按钮禁用并直接标示原因。修正了测试台选择章节和 F9 返回后的旧状态提示，避免误把上次客栈入口状态当成当前章节结果。此入口只存在于章节测试 Development 构建；画面验收待新包安装后确认。

新入口构建结果：`Logs/wide-camp-review-entry-ios-unity-20261123.log` 记录 Unity `Succeeded`、0 错误、9 条既有警告及 14 张宽图暂存成功；`Logs/wide-camp-review-entry-ios-xcode-20261123.log` 记录 Xcode `BUILD SUCCEEDED`，已安装启动至 iPhone 17 Pro 模拟器。Mac 唯一应用通过 `Logs/wide-camp-review-entry-mac-build-20261123.log` 构建，退出码 0、宽图暂存 14 张、`codesign --verify --deep --strict` 通过。两平台构建暂存目录已清理。新入口的实际点击、营地每张画面和 F9 返回仍待用户人工验收。

## 2026-11-23 正式资源替换

用户确认此前所有重绘图 GO，并要求直接替换原资源槽位，不维护额外宽图。前述 `CampWidescreen-20261123` 叠加方案从本节起废止：14 张户外图覆盖现有 `approved/Slices/camp-background-redraw-20261110-v1/` 中相应 PNG，独立宽图目录和 `Resources/SwordsmanWideCamp` 暂存/运行时叠加入口已删除。高清 Bundle 继续沿用原有 camp Sprite 地址；宽图只为首层背景增加左侧绘制偏移，旧动画层及其坐标保持不变。七个复用 `camp08_t0` 或 `camp23_t0` 的章节 Sprite 也使用完整宽图 Rect；同章节其他动画帧仍保持原几何。桌面 320×200 视口显示同一张图的中央区域，移动宽屏显示两侧补绘。`camp08_t0` 使用用户批准的麒麟 v2；六张室内图未替换。原版源纹理仍按工程约束留作序列化和几何输入，不作为第二套可维护的高清背景。正式构建和运行验证结果另记于本节后续记录。

正式高清 Bundle 校验记录为 `Logs/wide-art-single-bundle-cache-fix-20261123.log`：1819 项输入完成导入，批准地址、Sprite Rect、PPU、pivot 和 border 校验通过，Unity 退出码 0；缓存指纹新增输出 Rect，防止复用章节沿用旧裁切范围。14 个批准 PNG 对应 21 个运行时营地 Sprite 记录，哈希、尺寸与 Rect 的离线核对一致。Mac 唯一 Development 应用在 `Logs/wide-art-single-mac-final-20261123.log` 记录 `Succeeded`、0 错误、9 条旧警告，`codesign --verify --deep --strict` 通过；包内存在正式高清 Bundle，暂存目录已清理。iOS Unity 导出在 `Logs/wide-art-single-ios-unity-20261123.log` 记录 `Succeeded`、0 错误、9 条旧警告；`Logs/wide-art-single-ios-xcode-20261123.log` 记录 Xcode `BUILD SUCCEEDED`。新 Debug 包已安装并启动于 iPhone 17 Pro 模拟器，安装目录中的高清 Bundle 与正式 iOS Bundle 逐字节一致。正式资源目录没有额外宽图，临时回滚用旧副本已清理；用户对直接替换后的营地运行画面抽查仍待确认。

用户抽查第 8、12 幕时均触发 `HD_REQUIRED: Reference Sprite is missing or its geometry differs`。根因是这两幕及同组复用章节的 `camp08_t0` 使用已迁移的 Sprite 引用，`ResolveReference` 在运行时仍用旧 321×201 世界尺寸校验，拒绝了新的完整宽图；Bundle 导入校验本身未覆盖此引用路径。已在 `ResolveReference` 中仅对映射的获准营地背景接受指定宽图 Rect，同时继续严格校验 PPU、高度、pivot 和 border。修复版 iOS Unity 导出记录于 `Logs/wide-art-single-ios-reference-fix-20261123.log`（`Succeeded`、0 错误、9 条旧警告），Xcode Debug 编译见 `Logs/wide-art-single-ios-reference-fix-xcode-20261123.log`（`BUILD SUCCEEDED`），已重新安装并启动于 iPhone 17 Pro 模拟器。用户随后确认第 8、12 幕均能正常进入并显示完整麒麟背景。同步更新的 Mac 唯一应用由 `Logs/wide-art-single-mac-reference-fix-20261123.log` 证明 `Succeeded`、0 错误、9 条旧警告，`codesign --verify --deep --strict` 通过；两端暂存目录均已清理。

## 标题、存档与章节过场底图（2026-11-23）

iPhone 横屏截图显示标题、存档列表与章节过场的静态底图仍按原 321×201 左右逻辑尺寸居中，视频却由 `GameMovieManager.FillMovieScreen` 铺满 Canvas。标题底图使用 `Title_t0`，章节过场使用各幕 `Tanm_*_t0`。标题场景与营地场景的存档背景原绑定 `Sfman_t0`，现共用已验收的宽屏 `camp08_t0`，未复制图片。Mac/Win 保持原 321×201 背景视口，并从宽图中央裁切出相同比例的区域，避免把整张宽图压窄。

首轮版本把根 Canvas 的完整宽高直接换算到游戏的 320×200 逻辑 UI 中，导致标题和存档背景同时被纵横放大。虽无黑边，主体被裁掉，用户截图明确判定失败；因此 `simulator-after-launch.png` 不作为通过证据。返工版保留背景原逻辑高度，只按 `Screen.width / Screen.height` 扩宽，不改前景文字与按钮。返工版 iOS Unity 构建见 `Logs/mobile-backdrop-rework-20261123/unity-simulator.log`（Succeeded，0 错误），Xcode Debug 构建见同目录 `xcodebuild-simulator.log`（BUILD SUCCEEDED），四场景检查见 `scene-validation.log`（missingScripts=0）。iPhone 17 Pro 实际标题截图 `live-title.png` 显示主体完整；用户随后确认存档页与章节过场页背景均正常。此前首轮 Mac 构建及 iOS 构建、场景检查记录保留为历史构建证据，不代表返工版验证结果。

同轮虚拟方向键返工：原实现从整张 DPad PNG 取五个矩形，四个方向键的边界框在中心四角交叠，把邻键一小块像素重复绘出。现把原 PNG 的五个独立不透明区域精确分离为五张局部 Sprite；按原坐标合成时 Alpha 与原图逐像素一致，普通及左键按下离线预览见 `Logs/mobile-backdrop-20261123/dpad-masked-review.png`。`live-title.png` 确认静止状态无重复三角；用户随后确认按住方向键时四角小三角也已消失。

用户于 2026-11-23 对标题、存档、章节过场背景及方向键静止/按下状态确认通过，本轮宽屏与方向键返工归档为已验收。后续设置页微调：移除运行时及标题场景简繁序列化文案中的微信联系方式；iOS 左右虚拟按钮可见边缘横向间距由 14 改为 22 逻辑单位，与底边一致。四场景检查见 `Logs/ios-settings-padding-20261123/scene-validation.log`（missingScripts=0）；新 iOS Unity 导出与 Xcode Debug 编译分别见同目录 `unity-simulator.log`（Succeeded，0 错误）和 `xcodebuild-simulator.log`（BUILD SUCCEEDED）。新包已覆盖安装并启动，用户确认设置页无微信联系方式且左右按钮边距正常。同目录 `unity-mac.log` 记录唯一 Mac Development 应用构建 Succeeded、0 错误、9 条既有警告；`codesign --verify --deep --strict` 通过。Mac 本轮未做 Player 内设置页人工操作。
