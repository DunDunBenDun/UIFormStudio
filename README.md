# UIForm Studio

在 Unity 中把分层 PSD 生成为 uGUI Prefab。图层名称和类型决定 Image、TMP 文本、Button、Slider 等控件。2.0 使用源码形式的独立读取器，无需安装或激活原版 PSD2UIForm。

## 通过 Unity Package Manager 安装

在 Unity 2022.3 或更高版本打开 `Window → Package Manager → + → Add package from git URL`，粘贴下面的地址。

```text
https://github.com/DunDunBenDun/UIFormStudio.git#v2.0.0
```

1. 安装完成后，通过 `Tools → UIForm Studio → 解析配置` 打开配置。首次使用会创建 `Assets/UIFormStudio/Psd2UIFormConfig.asset`，更新 UPM 包会保留这个项目副本。
2. 使用 TMP 文本时，通过 `Window → TextMeshPro → Import TMP Essential Resources` 导入 TMP 默认资源。
3. 将分层 PSD 的工作副本放入 `Assets`，右键选择 `UIForm Studio → 打开 PSD 编辑器`。检查图层和控件类型，再点击根节点的 `生成 / 更新 UIForm…`。
4. 可选的 Photoshop 脚本导出到 `Assets/UIFormStudio/PSScript`。AI 自动识别默认使用已安装并登录的 Codex CLI，也可在解析配置中选择其他 CLI。

从旧版升级时，先备份自定义配置并移除旧 UIFormStudio 源码，再安装 UPM 包，避免同一工具加载两份。原有编辑 Prefab、模板和脚本 GUID 沿用。原版 PSD2UIForm 可供其他工作流使用，独立版使用自己的命名空间和程序集引用。

## 独立读取器与兼容范围

PSD 基础解析使用 Ntreev PSD Parser 的 MIT 许可源码，AI JSON 解析使用 Full Serializer 的 MIT 许可源码。包内包含来源和许可证。读取器代码位于 `Scripts/Reader`，提供图层树、稳定图层 ID、文字样式、像素合成和图片导出。2.0 已移除商业 `PSDReader.dll` 和相应的激活、订单及授权管理入口。

- 支持 RGB 和灰度 PSD 的 8、16、32 位通道，以及 Raw、RLE、ZIP、ZIP Prediction 压缩。32 位浮点图像导出为 16 位 PNG，HDR 范围会被截取到 0–1。CMYK、Lab 和索引色需先在 Photoshop 中转换为 RGB。
- 支持普通图层、组、像素蒙版、剪贴蒙版、不透明度和常见混合模式。读取智能对象在 PSD 内保存的像素。溶解、深色、浅色、色相、饱和度、颜色、明度模式会提示并按普通模式预览，可改用 Photoshop 局部切图。
- 文字读取覆盖内容、字体、字号、样式段、段落、变换以及描边、投影、渐变、发光和斜面元数据，现有 uGUI/TMP 转换流程继续处理可映射的文字效果。
- 独立合成器使用 PSD 保存的图层像素。Photoshop 的图层样式、调整层、滤镜、色彩管理以及复杂混合效果可能产生视觉差异。解析时会提示包含图层样式的节点，需要保持 Photoshop 外观的装饰内容请使用工具中的 Photoshop 局部切图。此功能需要本机 Photoshop。

独立读取器不要求原版激活。工具沿用的上游编辑器源码和素材保留原作者版权声明，其分发和商用条款继续适用。第三方 MIT 授权仅适用于相应第三方源码。具体来源见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 原版同步：2026-12-03

已同步项目内当前 `PSD2UIForm` 的字体匹配和图片导入更新。同名字体族的正文优先 `NewTxt.ttf`，纯数字、金额和进度等内容优先 `NewNum.ttf`。PSD 字体匹配失败时，沿用原版的 `Assets/Package/Font/NewTxt.ttf` / `NewNum.ttf` 作为默认字体；其他项目没有这两个文件时保留模板字体，不要求复制本项目的业务资源。

普通图片导入采用 2048 最大尺寸、压缩、Bilinear、Clamp；Sprite 使用 100 PPU 和 Tight 网格。高位深导出继续采用原有精度设置。超过 2048 的图片会缩小，应检查大背景的清晰度；需要更高分辨率时可在图片 Inspector 中调整 Max Size。此设置用于后续导出，不批量重导入已有素材。

多选合图、按 PSD 源层拆图、Photoshop 局部切图、撤销及还原、独立输出目录、Codex CLI 默认选项和可选转风格入口均保留。配置、模板及脚本 GUID 保持原样。同步后的安装包使用 `UpstreamSync` 后缀，与以前的包分别保留。

## PSD 到手绘风格的完整操作

1. 在其他项目使用时导入组合包 `UIFormStudio-StyleSuite-20261203-UpstreamSync.unitypackage`；当前项目已装好两个工具。准备一份分层 PSD 工作副本并放进 `Assets`。标题、背景、按钮文字和需要动态变化的内容应尽量分组；已压平的 PNG 无法自动恢复原来的 PSD 层。
2. Project 中选中 PSD，右键 **UIForm Studio → 打开 PSD 编辑器**。打开生成的 `<PSD名>_StudioEditor.prefab`，选根节点核对画布尺寸和界面名。需要 AI 判断类型时，先在全局配置的 **AI 识别 → CLI 工具** 中选择本机已安装并登录的 CLI，再点击 **AI自动识别UI类型**，完成后检查节点类型。
3. 在编辑 Prefab 中整理出图。标题有很多碎片时选中标题父组，点 **合图为一张 Image**；只合其中几层时按住 Ctrl 多选同级节点，点 **将选中的 N 个节点合为一张 Image**。按钮、数字、倒计时等要独立变化的内容保留为单独节点。
4. 背景要分成底板与风景时，选背景节点，点 **按 PSD 源层拆图…**，确认对应源层，使用 **底层 + 其余合图**，按需要勾选可拉伸底板。若工作 PSD 已压平，先选择分层原稿；要拆的内容必须在原稿中有独立图层。Photoshop 局部切图完成后先点 **应用切图和坐标**。
5. 保存编辑 Prefab，在根节点点 **生成 / 更新 UIForm…**。打开 `Assets/UIFormStudioOutput/<界面名>/Prefab/<界面名>.prefab`，检查图片、文字、按钮、层级和缩放。这个文件才是后续转风格的输入。
6. 回到根节点 Inspector，点 **将生成结果转为手绘风格…**；也可以在 Project 中右键生成后的 Prefab，选择 **UI Style Studio → 转手绘风格**。填写手绘要求、添加参考图，点 **导出转风格任务**，再勾选需要重绘的图片。文字和业务数据继续由原节点显示。
7. 点 **复制 AI 指令**，将指令及任务交给具有生图能力的 AI。它需要按任务逐张读取原图，将同尺寸、保留透明通道的 PNG 写到 `UIStyleStudioJobs/<任务号>/artwork/`。只导出任务还没有生成手绘素材，插件不会自行调用 AI 画图。
8. 回到窗口刷新预览，逐图检查；点 **应用重绘图，另存手绘 Prefab**。结果在 `Assets/UIStyleStudioOutput/<任务号>/`。未提供重绘图的图片保持原样，源 Prefab 和源图保留。将新 Prefab 放进项目原有界面入口后验证交互和运行时换图。

两个工具都可独立打开：只有 PSD 需求用 **UIForm Studio**；已有其他来源的 uGUI Prefab 时直接用 **UI Style Studio**。PSD 结构有改动时先更新 UIForm，再从更新后的结果新建转风格任务，避免使用旧任务的图片映射。

## 从 PSD 到 Prefab

组合安装 UI Style Studio 后，生成结果可通过根节点 Inspector 的 **将生成结果转为手绘风格…** 交给独立转风格窗口。先生成 / 更新 UIForm，再做逐资源重绘；手绘结果另存到 `Assets/UIStyleStudioOutput/`，不会覆盖 PSD 编辑预制体、原 UIForm 或业务代码。仅安装 UIFormStudio 时不显示该入口，PSD 流程不受影响。组合包通过 **Tools → UI Tool Suite → 导出两工具安装包** 导出，两个工具仍支持独立安装。

1. 将 PSD 的工作副本放入 `Assets`。可先在 Photoshop 里使用随附的 `UIFormStudio-导出PSD.jsx` 生成适合解析的副本。在 Project 窗口右键该 PSD，选择 `UIForm Studio → 打开 PSD 编辑器`。
2. 在生成的 `_StudioEditor.prefab` 中检查文本、图片和控件类型。需要保留 Photoshop 外观时，在层级中选中一个或多个独立的装饰图片节点，点击 Inspector 的 **Photoshop 局部切图（所选图片层）**。剪贴效果选择基底层，相邻的可见剪贴层会合并。装饰组可指定为 Image，含文本或独立控件的组请选其中的装饰层。
3. 在编辑 Prefab 的层级中选中节点，在 Inspector 的 **PSD 节点合图 / 拆图** 中设置出图方式。如果使用了 Photoshop 局部切图，先点击 **应用切图和坐标**。保存编辑 Prefab，再从根节点点击 **生成 / 更新 UIForm…**。
4. 默认产物位于 `Assets/UIFormStudioOutput/<界面名>/` 下的 `UI`、`Spine` 和 `Prefab`。Photoshop 切图保存在 `UI/Photoshop`。`Spine` 为预留目录。多个页面可分别使用不同的 PSD 工作副本和界面名生成。新建屏幕 Canvas 使用 PSD 的设计尺寸缩放，已配置的模板 CanvasScaler 优先。贴边控件可在生成后调整锚点。业务事件和数据源需在目标项目绑定。

## 在所选节点上合图或拆图

在「茶会邀请」选中 `1弹窗开始 / 标题 拷贝`（编辑器中可能显示 `biaoti_kaobei`），点击 **合图为一张 Image**。这会把该节点可见的 PSD 源层按 Photoshop 顺序合成一张带透明通道的 Sprite。原节点设置和子层可通过 **恢复节点原设置** 找回，也可以使用 Unity 撤销。

只想合其中几层时，不用选父组。在 `茶会邀请_UGUI_StudioEditor` 的 Hierarchy 中按住 Ctrl（macOS 用 Cmd），同时点选 `zu_4_kaobei` 下的 `kuangti` 和 `juxing_1_kaobei_15`，然后在 Inspector 点击 **将选中的 2 个节点合为一张 Image**。同一父节点下可选两层或更多，已经单独合图的节点也可选。工具只合成所选节点的 PSD 源层，点击顺序不影响叠放。选区内夹着未选的层时，这些层不会合入，但重叠处的前后关系可能改变。

新的 `_Merged` 节点保留原节点，生成或更新 UIForm 时只显示一张 Image。选中它点 **还原合图前的节点**，可在保存重开后恢复原来的节点和顺序；刚合图也可以直接撤销。源 PSD 不会被修改。

点击 **按 PSD 源层拆图…** 会列出所选节点的源层，从底到顶排列。勾选一行会从这里开始新的一张图。可以选 **每层一张**，也可以选 **底层 + 其余合图**。勾选可拉伸底板后，第一张随父节点尺寸拉伸。矩形纯色底板使用 Image 颜色，圆角底板保留透明轮廓并使用九宫格，风景保留自己的图片和尺寸。

「递增礼包」的 `GiftOfferDialog/Background_u7` 绑定了底板和描边。风景位于同级 `BackgroundArtwork`。要拆出风景，选中 `BackgroundArtwork`，点击 **按 PSD 源层拆图… → 读取同名分层原稿**。原稿中的 `矩形 1 拷贝 14` 是底板，`图层 219` 是风景。勾选可拉伸底板，点击 **拆为 2 个子节点**。

工具按 PSD 图层 ID 和画布匹配原稿。单张已经压平的图片需要提供分层原稿或展开智能对象后的 PSD。跨层混合导致拆分与合成画面不一致时，窗口会提示把依赖的层分到同一张图。生成的素材保存在界面输出目录 `UI/NodeArt`。修改源 PSD 后，重新打开节点合图或拆图以更新图片。

## Photoshop 局部切图

需要本机 Photoshop 及 RGB、8 位的 PSD。Windows 通过 Photoshop COM 启动任务。macOS 或 Windows 自动启动失败时，点击 **定位本次 Photoshop 脚本**，在 Photoshop 中选择 `文件 → 脚本 → 浏览` 运行 `export.jsx`，然后回 Unity 应用。无需安装桌面工作台或 Python。

每批共享一次 PSD 读取，按所选单元导出透明 PNG。坐标取 Photoshop 渲染后的像素边界。脚本使用临时文档，保留执行前已打开的文档。源文档有未保存更改时，请先保存一份独立副本。依赖外部背景混合、外层蒙版、调整层的效果，应在包含相关图层的装饰组上切图。

AI 生成的 Image 和 Background 也支持局部切图。一个节点绑定多个 PSD 源层时，会按原 PSD 的层次和顺序导出一张图。给底板切图设置 Sprite Border 后，生成的普通 Image 会使用九宫格。

在 Project 里展开 `_StudioEditor.prefab` 选中图片时，Inspector 的 `UI Type` 下方会提示进入 Prefab 编辑模式。点击 **在图层编辑 Prefab 中打开所选层**，即可在原选区启动切图。底板用 `Background` 时，生成的 Panel 本身承载九宫格 Image，完整插画保留为单独的 Image 子节点。

排查时先看 Inspector 的提示，以及 `Library/UIFormStudio/Photoshop/<任务号>/receipt.json` 内的导出结果和坐标。可用 PNG 头部尺寸、Prefab 中的 Sprite 引用及 RectTransform 尺寸做快速验收。无需打开整页大图。`Library` 是临时目录，其他人使用已生成的 Prefab 只需项目中的图片和 Prefab 资源。
