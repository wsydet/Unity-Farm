# P4 正式 EUI 制作清单

版本 v1.2 · 2026-09-11 · 归属：仅 UnityFarm。正式资源、Binding与用户逻辑均已落盘，P4按用户手动验收收口；本文保留为后续美术与绑定维护的结构契约。见[最终记录](validation/P4/manual-gate-20260911.md)。

## 1. 制作顺序与现有资源

1. 最新分工：程序使用项目 skill `.agents/skills/ember-eui-build/` 自动创建、调整并生成正式 EUI，用户只在美术不满意时手动修改。下文是资源结构契约，不再是要求用户逐项完成的工作清单。
2. 已安装一次性 Editor 制作请求，菜单为 `Ember/UnityFarm/MVP1/P4/Create UI From UI Center`。它调用 UI 中心创建7个业务Item，先制作单元，再制作Workspace并接入Gameplay。
3. 制作脚本通过现有工具正常生成，不手写 `.Binding.cs`、不手改 EmberManaged；首次创建会拒绝覆盖已有同名资源，并备份现有Gameplay。
4. 程序读取实际生成文件再写逻辑；现已完成资源生成、接线和手动验收，制作过程以[自动制作记录](validation/P4/ui-automation-status.md)和生成报告为准。
5. 后续仅在绑定结构变化时使用 `Regenerate Item Bindings (Keep Art)` 重新生成绑定，保留布局与用户代码；单纯美术调整无需重新创建资源。

现有 `Assets/GameResource/Resources/UI/Common/Prefabs/EUIGamePlayPanel.prefab` 保持 Page/MainPage、类 `Game.UI.EUIGamePlayPage`、现有生成模式、输出子目录 `GamePlayScene`。现有 `Btn_Back`、`Btn_Settings` 都是 Button。`BgImage` 已停用，请保持；CanvasScaler 已是 2560×1440 / Match 0.5。

保留 P3 的 `EUIFarmMarkerItem`、真实 `TMP_Text Txt_Status`、Catalog 1002 以及用户字体、图片、位置和尺寸。工作台不通过 SceneUI 承载。

## 2. 资源总表

下表全部使用 **Item、Business（用户）模式、输出子目录 `Module/FarmM1`**，类命名空间由现有生成配置保持 `Game.UI`。不勾“仅复制不写文件”，不需要 Settings 生成。Item 不登记 GamePages，不带 Canvas、CanvasScaler、GraphicRaycaster、EventSystem、SafeArea 或页面 Animator。

统一资源目录：`Assets/GameResource/Resources/UI/Module/FarmM1/Prefabs/`。
统一代码目录：`Assets/Game/UI/Runtime/Module/FarmM1/`；每个生成同名 `.cs` 与 `.Binding.cs`。

| Prefab 文件 / 类名 | 用途 | 使用方式 |
|---|---|---|
| EUIFarmWorkspaceItem | HUD、主控、上下文、日志的整体视图 | Gameplay Page 持有 1 个 |
| EUIFarmReferenceItem | drones 数组槽 | 同一 Item 生成 3 个实例 |
| EUIFarmMethodItem | 方法卡 | 同一 Item 生成 5 个实例 |
| EUIFarmInstructionItem | 指令文本与行操作 | Start/Update 动态列表共用 |
| EUIFarmParameterItem | 参数模态层 | Workspace 持有 1 个，默认隐藏 |
| EUIFarmDragGhostItem | 两类拖拽的视觉影子 | Workspace 持有 1 个，默认隐藏 |
| EUIFarmLogItem | 编辑事件日志行 | 有界滚动列表共用 |

每个 Item 根必须有 RectTransform、CanvasGroup、EUIBinding。所有 Text 节点使用项目已有 TMP 字体。本文的 `Txt_*` 期望生成 `TMP_Text`；按钮为 `UnityEngine.UI.Button`；滚动区为 `ScrollRect`。

**类型登记规则**：RectTransform、TMP_Dropdown、自定义拖拽组件用 EUIBinding 的 **Extension + 完整类型名** 明确登记，避免自动扫描选错同节点组件。RectTransform 使用 `UnityEngine.RectTransform`，Dropdown 使用 `TMPro.TMP_Dropdown`，拖拽组件使用 `Game.FarmM1.FarmM1DropTarget` / `Game.FarmM1.FarmM1MethodDragSource`。如工具显示的是其它名称，以运行时完整类型核对后生成。

嵌套 Item 由宿主通过 EUIItemFactory 管理。父 Binding 只登记嵌套根的 **Extension/RectTransform**，不要登记为 UILogic；否则会自动创建第二份子 Logic。模板克隆后再创建 EUIItem，不在同一实例同时使用自动子 Logic 和 Factory。

## 3. Gameplay Page 与 Workspace

在现有 `Animator/EUISafeArea/Center` 下放入 Workspace Prefab 实例，根名 `FarmWorkspace`。在 Page Binding 中新增：`FarmWorkspaceRoot : RectTransform`，精确指向这个根，用 Extension 登记。现有Page是模板Framework模式，消费端保留原`.Binding.cs`；用户partial从真实`ControlMap["FarmWorkspaceRoot"]`取得宿主。新增Item仍全部正常生成Binding。保持返回/设置按钮，必要时仅由你调整其位置，避免与 HUD 重叠。现有 TitleText 是否保留及视觉由你决定；不能挡住农场。

Workspace 根全屏拉伸，offset=0，pivot=(0.5,0.5)，scale=1，**根无全屏可射线 Image**。只有实际面板背景接收 UI 射线，中央场景空白必须可点击。

建议 Hierarchy（`m_` 表示要收集绑定的节点；下面表给出完整绑定清单）：

```text
FarmWorkspace [RectTransform, CanvasGroup, EUIBinding]
  HUD [背景 Image，仅覆盖顶部条]
    m_Txt_Coins / m_Txt_WheatTotal / m_Txt_CarrotTotal / m_Txt_RunState
    m_Btn_Run / m_Btn_Stop / m_Btn_Reset
    m_Btn_SpeedHalf / m_Btn_SpeedNormal / m_Btn_SpeedDouble
  Workbench [背景 Image，仅右侧面板]
    ReferenceSection
      m_ReferenceContent [HorizontalLayoutGroup]
    StartSection
      标题 Start() / 一次性准备
      m_StartDrop [Image, FarmM1DropTarget]
        m_Scroll_Start [ScrollRect]
          Viewport [Image, RectMask2D]
            m_StartContent [VerticalLayoutGroup, ContentSizeFitter]
      m_Btn_ClearStart
      m_Cg_StartAccept / m_Cg_StartReject [CanvasGroup + Image，初始透明]
    UpdateSection [与 Start 同结构]
      m_UpdateDrop / m_Scroll_Update / m_UpdateContent / m_Btn_ClearUpdate
      m_Cg_UpdateAccept / m_Cg_UpdateReject [CanvasGroup + Image，初始透明]
      提示：教学慢速，1 秒/遍；真实 Unity Update 每帧执行
    ContextSection
      m_Cg_Drone [CanvasGroup]
        m_Txt_DroneName / m_Txt_DroneState / m_Txt_DronePosition
        只读：电量恒定 100%；外驱；自驱 M2 解锁
        m_MethodContent [GridLayoutGroup]
      m_Cg_Plot [CanvasGroup]
        m_Txt_PlotName / m_Txt_PlotState / m_Txt_PlotCrop
        m_Txt_PlotGrowth / m_Txt_PlotYield / m_Txt_PlotPrice
      m_Cg_Well [CanvasGroup]
        m_Txt_WellInfo
      m_Cg_LockedPlot [CanvasGroup]
        m_Txt_LockedPlotInfo
      m_Btn_CloseContext
    m_Txt_EditHint
  LogPanel [底部，默认折叠]
    m_Btn_ToggleLog / m_Txt_LogSummary
    m_Scroll_Log [ScrollRect]
      Viewport [Image, RectMask2D]
        m_LogContent [VerticalLayoutGroup, ContentSizeFitter]
  Templates [默认隐藏]
    ReferenceTemplate [EUIFarmReferenceItem 实例]
    MethodTemplate [EUIFarmMethodItem 实例]
    InstructionTemplate [EUIFarmInstructionItem 实例]
    LogTemplate [EUIFarmLogItem 实例]
  ParameterRoot [EUIFarmParameterItem 实例，默认隐藏]
  GhostRoot [EUIFarmDragGhostItem 实例，默认隐藏，最后一个 sibling]
```

Workspace 必须生成的绑定：

| 类型 | 名称（每个名称独立登记） |
|---|---|
| TMP_Text | Txt_Coins、Txt_WheatTotal、Txt_CarrotTotal、Txt_RunState、Txt_DroneName、Txt_DroneState、Txt_DronePosition、Txt_PlotName、Txt_PlotState、Txt_PlotCrop、Txt_PlotGrowth、Txt_PlotYield、Txt_PlotPrice、Txt_WellInfo、Txt_LockedPlotInfo、Txt_EditHint、Txt_LogSummary |
| Button | Btn_Run、Btn_Stop、Btn_Reset、Btn_SpeedHalf、Btn_SpeedNormal、Btn_SpeedDouble、Btn_ClearStart、Btn_ClearUpdate、Btn_CloseContext、Btn_ToggleLog |
| CanvasGroup | Cg_Drone、Cg_Plot、Cg_Well、Cg_LockedPlot、Cg_StartAccept、Cg_StartReject、Cg_UpdateAccept、Cg_UpdateReject |
| ScrollRect | Scroll_Start、Scroll_Update、Scroll_Log |
| RectTransform（Extension） | ReferenceContent、StartContent、UpdateContent、MethodContent、LogContent、ReferenceTemplate、MethodTemplate、InstructionTemplate、LogTemplate、ParameterRoot、GhostRoot |
| Game.FarmM1.FarmM1DropTarget（Extension） | StartDrop、UpdateDrop |

Templates 中的根不加 `m_` 自动子 Logic 标记；手动登记上表模板名与 Extension 类型。Start/UpdateContent pivot=(0.5,1)，顶端横向拉伸；ContentSizeFitter 只开启垂直 PreferredSize，横向 Unconstrained；ScrollRect 只垂直滚动，Content/Viewport 引用在 Prefab 中设置。

默认主控常驻，drones 都为空，只有 0 可赋值；上下文区初始提示“点击无人机查看方法”，四组只读对象内容默认隐藏。点对象显示相应组、其它组隐藏；点空地或再次点击取消选择。点击引用槽查看无人机使用已有对象选择，不创建第二个选择状态。方法卡组与两代码槽同时可见。

HUD 的作物标签写“累计小麦”“累计胡萝卜”，不写库存。运行/停止/重置/倍速按钮本阶段保持 disabled，状态文案“编排就绪 · 执行功能待接入”；不得点击后假运行或产生奖励。运行能力接入 P5 后才启用这些控件。P4 编辑锁从执行状态契约读取，测试替身只存在测试程序集。

## 4. 可复用引用槽 Item

根建议 236×96，根 Image 为投放区域，挂 `FarmM1DropTarget`，默认不设置业务槽索引，程序根据实例 0/1/2 注入。

| 节点 / 绑定名 | 组件及生成类型 | 交互 |
|---|---|---|
| 根 / DropTarget | FarmM1DropTarget，Extension | 接收 Drone；1/2 槽拒绝 |
| m_Txt_Slot | TMP_Text | drones[0..2] |
| m_Txt_Value | TMP_Text | 空 / 无人机 A / M2 锁定 |
| m_Btn_Inspect | Image + Button | 已赋值时查看无人机，不编辑 |
| m_Btn_Clear | Image + Button | 清空引用；有引用它的指令时拒绝并提示先删相关指令 |
| m_Cg_Accept / m_Cg_Reject | CanvasGroup + 子 Image | 绿/红反馈，初始 alpha=0，不拦截射线 |

0 槽没有重复累积语义，同一无人机重复放入保持同一引用；1/2 锁定文字常驻。运行时 Btn_Clear 禁用，DropTarget 仍可显示拒绝反馈，模型也会拒绝所有修改。

## 5. 方法卡 Item

根建议 360×72，Image 接收射线，挂 `FarmM1MethodDragSource`。相同 Prefab 创建 5 个实例，不创建五份资源。

绑定：`DragSource : Game.FarmM1.FarmM1MethodDragSource`（根，Extension），`Txt_Name : TMP_Text`、`Txt_Signature : TMP_Text`、`Txt_Hint : TMP_Text`、`Cg_Locked : CanvasGroup`。后三个文本是对应 `m_` 子节点；锁定组初始隐藏、射线关闭。

| 方法 | 签名 | 投放结果 |
|---|---|---|
| ReportStatus | ReportStatus() | 立即生成 |
| MoveTo | MoveTo(string targetName) | 选 field_1 / field_2 |
| Harvest | Harvest(string plotName, string cropType) | 选有效田 + 已解锁作物 |
| Plant | Plant(string plotName, string cropType) | 同上 |
| Water | Water(string plotName) | 选有效田 |

空 drones[0] 时五卡可见但不允许起拖/添加，提示先建立引用。场景对象失效后重查候选。作物数值从 Table 配置显示，不写死在 Prefab 文案；Water 可选，M1 不消耗水。

## 6. 指令行 Item

根建议 752×104（允许文本换行），背景 Image；拖拽只放在独立 Handle 节点，避免按钮点击启动行拖拽。

绑定：`Txt_Order : TMP_Text`、`Txt_Code : TMP_Text`、`Btn_Delete : Button`、`Btn_Up : Button`、`Btn_Down : Button`、`Btn_MovePhase : Button`、`Btn_EditParameters : Button`、`DragSource : Game.FarmM1.FarmM1MethodDragSource`（Handle）、`Cg_Locked : CanvasGroup`。不用 InputField。

显示代码由 FarmInstructionFormatter 计算，行号由数据 Order+1 得到。按钮分别删除、向上/下、移到另一生命周期末尾、修改接收者/参数；拖行可排序或跨槽移动。第一/末行相应排序按钮禁用。运行中上述全部入口禁用且业务层拒绝；滚动查看保留。P4 不创建当前执行行高亮与执行计数。

## 7. 参数 Item

根为全屏 RectTransform + CanvasGroup + 透明 Image（RaycastTarget=true），用作工作台内部模态遮挡，**仍是 Item，不登记 Popup Page**。这样不会因参数窗自身打开触发父 Page.OnPause 而误取消草稿。真正 Settings/页面隐藏会取消它。

Window 子节点建议 720×420，位置见布局表。绑定：`Txt_Title : TMP_Text`、`Txt_Error : TMP_Text`、`Dropdown_Receiver : TMP_Dropdown`、`Dropdown_Target : TMP_Dropdown`、`Dropdown_Crop : TMP_Dropdown`（均 Extension）、`Cg_Target : CanvasGroup`、`Cg_Crop : CanvasGroup`、`Btn_Confirm : Button`、`Btn_Cancel : Button`。

每个 TMP_Dropdown 用 Unity 标准 TMP 下拉模板，保留 CaptionText、Arrow、Template/Viewport/Content/Item/Label、ScrollRect 和 Toggle 引用；Template 默认停用。无文本自由输入。接收者只含实际有效已赋值槽；目标只含实际有效核心 Plot；作物只含配置中已解锁作物。无候选时禁用确认并给出原因，不显示空占位为合法值。

Confirm 一次性提交完整结构；取消按钮、Esc、失焦、页面暂停/隐藏/关闭、场景卸载和进入运行态取消草稿，原列表保持不变。编辑现有行取消也保留原行。不要先在列表追加空行。打开时目标/作物组按方法显示；ReportStatus 编辑时仅显示接收者。

## 8. Ghost 与日志 Item

Ghost 根建议 280×64，CanvasGroup.alpha 由用户确定，`blocksRaycasts=false`、`interactable=false`；根及全部子 Image/TMP RaycastTarget=false。绑定 `Txt_Label : TMP_Text`、`Cg_Ghost : CanvasGroup`（根）。只移动 Ghost 的 RectTransform，不移动无人机或源卡片。初始隐藏；结束/取消立即隐藏并清空所有目标高亮，非法投放允许后续加淡出，但不能残留可交互实例。

日志行建议 1640×40，绑定 `Txt_Entry : TMP_Text`，所有图文不接收射线。Workspace 日志只保留最近 80 条编辑事件，初始一条欢迎提示，显示引用建立/指令添加/改动。P4 不输出虚构执行结果、奖励与生命周期计数。列表可展开、滚动，追加时滚到末尾。日志合并与执行结果分层在 P5。

## 9. 布局与美术自由度

以下为 2560×1440 设计坐标，1920×1080 按 0.75 等比缩放。必须保持 scale=1，由 CanvasScaler 缩放。单位为 UI 设计像素，原点左下。

| 区域 | 建议位置/尺寸 | 锚点 |
|---|---|---|
| HUD | x=24，y=1352，宽=2512，高=64 | 顶部横向 stretch，左右24、顶部24 |
| 右侧 Workbench | x=1728，y=128，宽=800，高=1200 | 右侧竖向 stretch，右32、上112、下128 |
| 引用区 | 高132，三槽横排，间距12，左右16 | 顶部横向 stretch |
| Start | 高268，列表至少184，可滚动 | 引用区下方 |
| Update | 高368，列表至少276，可滚动 | Start 下方 |
| 上下文 | 剩余高度约368 | 右面板底部；5卡两列三行 |
| 日志 | x=24，y=24，宽=1664，折叠高64，展开高280 | 左下；展开只占底部，不能上移盖住物体 |
| 参数 Window | x=976，y=936，宽=720，高=392～420 | 顶部中心区域；不能遮右代码槽 |
| 场景点击保留区 | 至少 x=0～1688，y=320～1320 | 不放透明射线背景 |

上述布局是设计起点，尚未运行验收。最终相机固定 (-20,20,-20)、(35.264,45,0)、Size10、Dutch0。P3 标记几何投影约 x=0.420～0.619、y=0.463～0.622；**完整文字/对象轮廓会比锚点更大**。两档 Game View 必须人工检查整体边界，如遮挡，优先缩小右侧面板/调整其 UI 内距、折行或滚动，不移动相机/场景。

图片、图标、字体、颜色、圆角、阴影、间距细节、文本对齐由你把控。业务必需的是名称/类型/节点职责、真实事件目标、空白不挡场景、模态与运行锁，以及所有五卡和代码槽可同时访问。可按实际排版调整尺寸，但不能把核心对象盖住、让目标槽不可见或靠调相机补救。

## 10. 制作后自检与程序接入

- 保存 7 个 Prefab、Gameplay Prefab 和正式生成结果；检查无 Missing Script、空 Binding、重复类、重复 ControlMap 键。
- 父 Binding 中所有嵌套 Item 根/模板都是 Extension RectTransform，不是 UILogic；子 Item 各自生成自己的字段。
- 新拖拽组件不在 Inspector 绑定模块实例；业务参数由正式视图逻辑注入。按钮 Persistent OnClick 留空，由逻辑对称订阅/释放。
- 本轮没有改相机、两场景、字体、Catalog、P1、P2 或 Table 生成物。
- 程序接入后再验收：0号引用、5方法、参数确认/取消、行删除/排序/跨槽、统一锁、日志、无UI穿透、往返清理；完成前 P4-15/16 与 Gate 不勾选。

运行按钮尚未接 P5，因此不能用它证明真实运行锁闭环；先执行 P4 契约测试，正式运行状态与 UI 联动的最终验证保留为阶段边界记录。
