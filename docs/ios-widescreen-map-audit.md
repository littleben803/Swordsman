# iOS 宽屏地图与客栈安全区排查（2026-11-23）

适用版本：Unity 6000.3.28f1、iPhone 17 Pro iOS 26.5 模拟器开发包。本文区分实机画面、资源检查和待验证项。

## 已确认

- 用户提供的洞窟实时截图中，右侧出现灰色过渡与大块黑色，左下出现深灰。对应 `stage00/map00-1` 的当前高清纹理：这些区域位于纹理本身；原版与高清对照也都有留黑。其精灵画布为 2048×2048、4 PPU，与原版 1024×1024、2 PPU 世界几何一致。
- 用户提供的森林剧情截图没有同样露黑。对应 `stage00/map00-2` 的绘景覆盖范围比洞窟宽。两张截图不能证明相机或整个平台渲染异常。
- 客栈菜单 `GameCampSelectUI` 在 `level2.unity` 中固定锚定左上角，原始 x 偏移为 20 画布单位；此前只有虚拟键盘和跳过按钮读取 `Screen.safeArea`。用户截图显示菜单框与横屏左侧刘海重叠。

## 静态资源盘点

已检查 `Builds/HD4X/static-mvp/approved/Resources/texture/map` 下 63 张章节地图 PNG 的尺寸和低亮度边缘，并生成 `Logs/ios-map-all-contact-20261122.jpg`。大量地图在矩形纹理内留有黑色填充，其中不少是非矩形地形、远景或分层素材。仅凭黑边比例无法判断玩家镜头是否会露出黑边，不能批量补绘或替换。

2026-11-23 进一步读取 `level0.unity` 中 `GameBattleData` 的 36 幕 `DTL` 与 `Layer.L0` 序列化宽高。按 iPhone 17 Pro 约 434×200 的逻辑镜头宽度与图层宽度比较，只有以下四个 `L0` 绘景层的名义宽度小于镜头：

| 图层 | 名义宽度 | 当前高清图有效绘景宽度（约） | 状态 |
| --- | ---: | ---: | --- |
| `stage00/map00-1` | 420 | 392 | 用户运行截图确认露黑 |
| `stage00/map00-3` | 390 | 392 | 静态风险，待运行验证 |
| `stage04/map04-1` | 390 | 392 | 静态风险，待运行验证 |
| `stage06/Map06-1` | 300 | 302 | 静态风险，待运行验证 |

上一轮列出的其他窄图或黑边图不满足“图层名义宽度小于镜头”这一条件，暂不据此补绘；它们仍可能在特定镜头位露边，需运行画面排查。分层关系也不能单独证明四张图都会在游戏里露黑。

## 补绘与验收边界

保持已批准地图的原有纹理尺寸、PPU、精灵原点和人物/格子坐标；只对镜头可见的空白边缘补绘。地图补绘不得把非矩形关卡外部误画成可行走区域，也不得改变现有地形、事件与角色位置。首张 `map00-1` 的早期 AI 补绘试稿接缝与布局不合格，已淘汰。现有四张 2048×2048 的边缘补绘候选位于 `Builds/HD4X/static-mvp/work/ios-widescreen/`：`map00-1-candidate-v5.png`、`stage00-map00-3-candidate.png`、`stage04-map04-1-candidate.png`、`stage06-Map06-1-candidate.png`。机器检查确认每张候选的尺寸与原图一致，中央锁定区域逐像素一致。候选尚未取得用户美术 GO，不写入正式批准目录或机器清单。

iOS 模拟器开发构建仅在 `SWORDSMAN_IOS_WIDESCREEN_PREVIEW=1` 时把这四张候选临时导入 AssetBundle；构建结束删除临时导入资源。正式已批准资源、哈希与缓存不替换。需逐张提供原图与补绘图对照，并以 iPhone 宽屏运行截图确认；美术 GO 与运行验收分别记录。

客栈安全区修改只移动菜单根节点，保留菜单大小、选项坐标和交互；需在 iPhone 左刘海横屏方向，以及另一侧刘海方向验证所有选项完整可读、可点。

## 2026-11-23 开发构建与验收

- Unity iOS 模拟器导出：`Logs/ios-widescreen-preview-build-20261123.log`，`Succeeded`、0 错误、9 条旧代码警告；日志记录四张预览图的 SHA256 和 `preview=True`。导出后四个临时导入目录均已清理。
- Xcode 无签名 Debug 编译：`Logs/ios-widescreen-preview-xcodebuild-20261123.log`，`BUILD SUCCEEDED`。应用位于 `Builds/iOS/Simulator/DerivedData/Build/Products/Debug-iphonesimulator/Swordsman.app`，Bundle ID 为 `com.ideaboxapps.swordsman`。
- 同一应用已安装到 iPhone 17 Pro QA 模拟器及用户使用的 iPhone 17 Pro 模拟器并启动；QA 标题页截图为 `Logs/ios-widescreen-preview-qa-title-20261123.png`。用户模拟器安装包内 `swordsman-hd4x` 与本次 Bundle 逐字节一致。
- 用户于 2026-11-23 在当前会话确认四张地图补绘候选和客栈菜单的模拟器画面均无问题。此为用户对候选运行效果的确认；资源尚未从预览候选替换到正式批准目录，待与营地补绘资源一起处理。
- 客栈休息背景的独立排查见 [iOS 宽屏营地背景与确认框](ios-widescreen-camp-audit.md)。

## 2026-11-23 正式资源替换

用户已确认四张补绘地图 GO。前述 `SWORDSMAN_IOS_WIDESCREEN_PREVIEW` 临时导入路径从本节起废止：四张图覆盖原有 `approved/Resources/texture/map/` 中对应 PNG，Mac 和 iOS 的高清 Bundle 均从同一批准路径打包。地图纹理尺寸与中心坐标保持原样；候选文件只作为制作证据，不再作为 Player 构建输入。正式构建及运行验证结果另记于本节后续记录。

正式高清 Bundle 校验、Mac Development 构建和 iOS Unity/Xcode Debug 构建均通过，日志与安装验证路径见 [营地宽屏正式替换记录](ios-widescreen-camp-audit.md#2026-11-23-正式资源替换)。四张地图的批准 PNG SHA256、配套元数据 SHA256 与机器清单核对一致；直接替换后的战斗场景画面仍待用户抽查。
