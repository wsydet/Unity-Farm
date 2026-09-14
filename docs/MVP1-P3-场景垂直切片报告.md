# MVP1 P3：GameplayScene 垂直切片报告

> 历史阶段报告：本文状态、依赖版本与“下一阶段未开始”指该阶段当时。当前P0～P7开发已收口，先做[MVP1验证与调整](MVP1-验证与调整.md)，完成并经用户确认后才进入MVP2；历史验收证据不改写。


> 日期：2026-09-10；最终收口：2026-09-11；本任务变更归属：**仅 UnityFarm 项目**（字体框架修复由独立任务完成）。  
> 当前结论：**P3-01～P3-13 完成，Gate P3 按用户手动验收通过。消费端 com.ember v0.12.5；字体问题解决，用户确认运行和测试通过。不是本会话 MCP 自动验证。**
> 本轮停在 P3；没有开始 P4/P5，也没有重做 P0～P2。

## 1. 审计与保留基线

- 已阅读五份项目输入文档及框架 AGENTS、CLAUDE、改动分流、API 速查、SceneUI 参考；对照 ModuleCollector、GameplayState、UpdateManager、CameraRegistration、InputManager、SceneUIModule/基类、EUIItemSceneUIView、实际 EUI Binding 和 Cinemachine 3.1.7 源码。
- 以执行方案冻结决定为准：旧里程碑中逐田 Update、CropData ScriptableObject、三个生命周期槽与 Action 指令示例均不采纳。策划只冻结区域关系、10×10 地面、1×1 田与无人机 y=1.5，未给出所有对象精确坐标；本文第 4 节是本轮选定的场景布局参数。
- P3 开始时基线为 com.ember v0.12.2 / `86ef24a7dd1bf361f2e0f6c9f9ac99c8ab1ec33f`；收口时消费端已为 v0.12.5 / `df4a08fea622df985990f37c4978c385e7052e3d`，manifest、lock 与实际包版本一致。本轮没有改依赖声明或 PackageCache。
- 当前模板 source3d-2p5d 0.3.1 / base 0.6.0 不重新部署。框架源码仓库全程只读。
- P2 的 74 项测试（核心 58、Table 16）及 P2 Gate 保持用户手动确认通过；本轮没有 MCP 测试结果或新的 XML。
- 项目已有大量未跟踪 Assets/docs、manifest/lock、渲染设置、ProjectSettings 与解决方案修改。落盘前对 825 个既有 Assets/docs/manifest/lock/构建列表文件建立 SHA-256 清单；不清理、不提交、不覆盖无关内容。

实际场景为 `Assets/Game/Scenes/GameplayScene.unity`。构建列表还包含 FrameworkScene、MainScene、SettingsScene。本轮不修改构建列表、FrameworkScene、状态类或页面路由。实际启动链是 FrameworkScene → GameMainState → 加载 GameplayScene → 场景 Awake 握手 → GameplayState.OnEnter → Gameplay Phase OnInit → 打开 EUIGamePlayPage。

制作前审计的 GameplayScene 根节点（历史基线）：

```text
GamePlay Directional Light
GamePlayCamera
  GamePlayCinemachineCamera  [CinemachineCamera / EmberCameraRegistration / CinemachineFollow]
  LookAt
    Sphere
Level
  Ground
  Cube                      [SceneUIObject]
  Dynamic SceneUI Cube      [SceneUIObject / SceneUIAutoMover]
  CameraMovementBounds
[Spike] Drag Input Validation [完整 P1 验证区]
```

相机注册键为 `Gameplay.Main`，Activate On Awake=true，Force=false；原相机为约 35.264°/45°、OrthographicSize=10，并 Follow LookAt。PlayerControlModule 已是 Enabled=false，保持源码不变。

FrameworkScene 已有 PhysicsRaycaster、单 EventSystem 和 InputSystemUIInputModule。P3 通过该事件链消费点击，不初始化另一套输入，不修改 InputActionAsset，也不启用相机输入。

EUIGamePlayPanel 实际 `BgImage.m_IsActive=0`；不能仅凭其 Image 色值/射线字段判定页面遮挡。保留该用户修改，不提前做 P4-01。CanvasScaler=2560×1440 / Match 0.5。页面实际生成的字段只有 Btn_Back 和 Btn_Settings，本轮未改 Binding。

## 2. 已落盘内容与备份

**用户已执行制作菜单并保存 GameplayScene。证据为用户提供的 FarmM1SceneBuilder.Build 成功日志；随后磁盘核对确认 FarmM1 根节点和十个非零显式绑定引用已写入场景。此记录不是 MCP 自动验证，也不证明运行或 Gate 通过。**

初始备份目录：`docs/backups/P3/20260910-pre-p3/`。

| 文件 | 用途 |
|---|---|
| GameplayScene.unity.backup | 原始场景字节备份，含全部 P1 接线 |
| GameplayScene.unity.meta.backup | 保留原场景 GUID 的恢复文件 |
| SHA256.txt | 原场景及 meta 的 SHA-256 |
| existing-files-sha256.json | 修改前 825 个文件的校验清单 |

本次制作备份已实际生成于 `docs/backups/P3/build-20260910-183727-533/`，包含 `GameplayScene.unity.backup`、`GameplayScene.unity.meta.backup`、`README.txt`，三文件已核实存在。制作器先备份执行当时已保存的场景，再修改并保存；初始备份仍保留。

恢复方式：退出 Play Mode、关闭 GameplayScene，按需选择正确时间点的备份，将 `.unity.backup` 复制回 `Assets/Game/Scenes/GameplayScene.unity`，将 `.unity.meta.backup` 复制回对应 `.meta`，再在 Unity 打开该场景。不要把旧备份直接覆盖仍有未保存编辑的场景。新脚本无需删除；无 FarmM1SceneBinding 时模块不创建农场会话。

本轮新增源码：

| 文件（相对 Assets/Game/Module/FarmM1） | 职责 | 程序集 |
|---|---|---|
| Runtime/FarmM1Module.cs | Gameplay 生命周期、核心初始化、选择、SceneUI 句柄 | Assembly-CSharp |
| Scene/FarmM1SceneBinding.cs | 显式场景引用与握手、字段完整性校验 | Assembly-CSharp |
| Scene/FarmInteractable.cs | 场景身份、Collider 点击转发、选中与作物显隐 | Assembly-CSharp |
| Editor/FarmM1SceneBuilder.cs | 用户主动执行的场景制作菜单、备份和保护 | Assembly-CSharp-Editor |
| Editor/FarmM1SceneBindingEditor.cs | Inspector 状态与有界接线采样 | Assembly-CSharp-Editor |

新文件和目录配有 `.meta`。本轮没有新增 asmdef：GameTableModule、SceneUIModule、现有 EUI 都在 Assembly-CSharp，新增 asmdef 无法反向引用它们。最小接入沿用当前程序集，命名空间为 `Game.FarmM1`；编辑器为 `Game.FarmM1.Editor`。

依赖方向：Assembly-CSharp 中的 FarmM1 → Game.Farm.Runtime / GameTableModule / SceneUIModule / Ember.Core、Camera、SceneUI / Unity、Cinemachine、uGUI。GameTableModule → FarmTableAdapter → 不可变 FarmConfiguration。`Game.Farm.Runtime` 的空 references、noEngineReferences=true 完全不变；正式核心和 FarmM1 均不引用 DragInputSpike。

文档修改：更新 `MVP1-执行方案.md`，新增本报告。没有修改 Table Row、CSV、Binding、Catalog、Manifest 或 ETBL；没有修改 EUI 生成区、Prefab、P1 源码、PlayerControlModule、框架或模板快照。

## 3. 生命周期与输入契约

1. FarmM1Module 使用 `[EmberModule(ModulePhase.Gameplay)]`，继承现有 EmberSingleton 以满足 Collector 发现契约。所有业务数据是模块实例字段，没有新增静态业务缓存或静态场景注册表。
2. Binding.Awake / OnEnable 通过已发现的 Collector.TryGetModule 握手。它们不访问 FarmM1Module.Instance 创建实例，也不调用 OnInit 或启动 Runner。
3. 绑定先到：模块保留 pending binding，等待 Phase OnInit。模块先到：OnInit 进入等待状态，Bind 后再初始化。两条路径只附着一次；不同 Binding 同时登记会明确拒绝。
4. 热重进时 Collector 在 OnInit 前执行 ResetModuleData；此时新场景 Awake 可能已经完成，故 Reset 清掉旧运行数据但保留新 pending binding。
5. 真正附着时检查 PlayerControl 关闭、GameTableModule 配置就绪、SceneUIModule 已装配、框架主相机与 PhysicsRaycaster/EventSystem 可用。配置错误没有硬编码默认值兜底。
6. 只构造一个 FarmSessionState，注册 field_1/Ready/wheat、field_2/Ready/carrot、drone_a/无目标位置。水井、主控和 field_3 不登记为可操作 Plot。视图消费核心初始状态；不调用 Harvest/Plant/Water/MoveTo、Runner 或 Advance。
7. Module 用 IEmberUpdate 等待 SceneUIModule 激活，再订阅 ChannelReady/Unavailable 并立即检查已经就绪的 Channel。没有逐田 Update、计时协程、相机移动或奖励结算。Ready 回调注册前检查现有句柄，防止重复。
8. 点击经既有 EventSystem / PhysicsRaycaster 到 FarmInteractable，只转发选择请求。检查鼠标左键、有效 click、无拖动、按下/释放均为 Physics；再次 RaycastAll，如果命中任何 GraphicRaycaster 则拒绝世界选择。Settings 不在 Gameplay 顶层时也拒绝。
9. 点击新对象：旧描边关闭、新描边开启；再次点击同对象或点击农场空地：取消。P3 不弹出 P4 面板，也没有正式拖拽。点击不改变田地、无人机逻辑位置或进度。
10. Binding.OnDisable/OnDestroy 精确 Unbind；Module.OnDestroy 清除所有标记、点击订阅、Channel 订阅、选择、会话与场景引用。场景先卸载或模块先退出均幂等。禁止跨场景缓存旧句柄。

## 4. 已执行制作菜单的场景变更

菜单：`Ember/UnityFarm/MVP1/P3/Build Gameplay Slice`。

只允许在非 Play Mode、已保存且当前激活的 GameplayScene 执行。缺少审计对象、重复同名根节点、相机组件不符、PlayerControl 重新开启或已有 FarmM1 根节点时明确停止。菜单不会自动开关其他场景，不覆盖既有 FarmM1。

- 把 Level 下 Ground/Cube/Dynamic SceneUI Cube/CameraMovementBounds，以及 LookAt/Sphere 移到新的 `[P3 Archive] Template Demo (inactive)`，整体停用。保留原对象、组件和引用，消除演示渲染/移动/SceneUI 干扰。
- 只停用正式场景中的 `[Spike] Drag Input Validation` 根节点，保留整个原型层级；不修改 P1 Module、脚本、构建器或验证成果。P1 模块保持原装配但无活动场景绑定，不启动验证。
- 保留 GamePlayCamera、GamePlayCinemachineCamera、LookAt、主光源和 Gameplay.Main 注册器。停用闲置 PlayerControlSceneBinding 与 CinemachineFollow，清空相机 Follow/LookAt 目标；注册器字段不变。
- 最终相机按用户要求恢复 source3d-2p5d：世界位置 `(-20,20,-20)`、旋转 `(35.264,45,0)`、Lens Orthographic、Size=10、Dutch=0；父对象位置/旋转为零、缩放为一。用户已保存，磁盘核对一致。首次制作器曾使用 `(6,14,-14)/(45,0,0)/Size 7` 左半屏构图，该决定已撤销。本次制作器保留既有相机构图，只解除运动驱动；检查器采用最终模板参数及全画面安全边界。右侧工作台预留与上下空间仍需真实布局验收，不能沿用旧构图结论。
- 新材质路径：`Assets/GameResource/FarmM1/Materials/执行时间戳/`，使用 URP/Lit。色板区分草地、棕土、金麦、橙胡萝卜、蓝无人机、灰井和蓝水面。九株装饰作物是可辨认的网格造型，不表示核心产量。

```text
FarmM1 [FarmM1SceneBinding]
  Ground [Plane / MeshCollider / FarmInteractable(Ground)]
  Fence [4 Rails + 4 Posts，均无交互 Collider]
  ControlCenter [BoxCollider / FarmInteractable]
    Building / Roof / Antenna / Signal
    MarkerAnchor / SelectionFeedback (4 Edges，初始隐藏)
  DroneA [BoxCollider / FarmInteractable]
    Body(Capsule) / Wings / Indicator
    MarkerAnchor / SelectionFeedback
  Field_1 [BoxCollider / FarmInteractable]
    Soil / ReadyCrop(9 Crops + 9 Leaves)
    MarkerAnchor / SelectionFeedback
  Field_2 [同上]
  Field_3_Locked [BoxCollider / FarmInteractable]
    LockedSoil / Lock / LockShackle
    MarkerAnchor / SelectionFeedback
  Well [BoxCollider / FarmInteractable]
    StoneBase(Cylinder) / Water(Cylinder)
    MarkerAnchor / SelectionFeedback
```

| 对象 / 稳定 ID | 根世界坐标 | 核心/预告状态 | 本地 MarkerAnchor |
|---|---|---|---|
| Ground / 无业务 ID | (0,0,0)，Plane scale=(1,1,1)，实际 10×10 | 取消选择表面 | 无 |
| ControlCenter / control_center | (-3,0,-3) | 仅场景身份 | (0,2.1,0) |
| DroneA / drone_a | (0,1.5,-1.7) | 核心待命、未到达目标 | (0,0.7,0) |
| Field_1 / field_1 | (-2,0,2) | wheat / Ready | (0,1,0) |
| Field_2 / field_2 | (2,0,2) | carrot / Ready | (0,1,0) |
| Field_3_Locked / field_3 | (0,0,0.4) | 锁定、15g、M2，不进核心 Plot | (0,1,0) |
| Well / well | (3,0,-3) | M1 不消耗水 | (0,1.2,0) |

两块田土壤 Primitive scale=(1,0.1,1)，本地 y=0.05；围栏沿 x/z=±4.85。主体 Collider 都在挂 FarmInteractable 的根节点，装饰与选择描边不带 Collider；无人机 Collider center=(0,0,0)、size=(1.2,0.6,0.65)。

FarmM1SceneBinding Inspector 字段一一拖入：Gameplay Camera=原 CinemachineCamera；Camera Registration=同对象的 EmberCameraRegistration；Main Light=原主光源；Ground/Control Center/Drone/Field1/Field2/Locked Field/Well=表中对应 FarmInteractable。制作器通过 SerializedObject 写入这些引用。

每个对象的 FarmInteractable 设置 Kind/Stable Id/Display Name，Marker Anchor=自己的子节点，Selection Feedback=自己的描边子根；两田另填 Initial Crop Id=wheat/carrot，Crop Visual=自己的 ReadyCrop。Ground 只填 Kind，不使用 ID/标记/描边/作物引用。

## 5. SceneUI 接入与用户资源清单

目前复用现有 World Channel、EUISceneUIPage/BubbleRoot，使用 Catalog 1002、EUIFarmMarkerItem 正式文字气泡（1001 示例保留）；无需新 Canvas、EventSystem 或 SceneUIObject。六个标记由 FarmM1Module 统一注册；无人机 Dynamic，其余 Static，Anchor 指向各对象的显式 MarkerAnchor，世界偏移为零。相机最终投影继续使用原 Cinemachine 更新源。

早期 EUIBaseBubbleItem 没有文本字段，只用于图片位置标记。用户现已完成正式 Item，并生成 `private TMP_Text Txt_Status` 与 `ControlMap["Txt_Status"]`。本次只修改用户 partial，通过该真实字段赋值；未改生成文件。正式文字接入和字体修复现已由用户确认运行通过，P3-12 与 Gate 按手动验收收口。

原资源制作清单（用户已完成 Prefab 与 Binding；最终图片、字体、布局以实际资源为准；Catalog/逻辑已在本次接入）：

1. 通过项目 EUI 开发中心创建 Item `EUIFarmMarkerItem`，Prefab 保存到 `Assets/GameResource/Resources/UI/Module/FarmM1/Prefabs/EUIFarmMarkerItem.prefab`。业务代码路径使用 `Module/FarmM1`，预期生成目录 `Assets/Game/UI/Runtime/Module/FarmM1/`；最终以开发中心实际路径为准。
2. 根：RectTransform，尺寸建议 230×64，pivot=(0.5,0)，scale=(1,1,1)；EUIBinding 角色 Item，业务模式；CanvasGroup.blocksRaycasts=false、interactable=false。不挂 Canvas、GraphicRaycaster、EventSystem 或 SceneUIViewBehaviour。
3. 层级：根 → Background(Image，铺满、深色、Raycast Target=false)；根 → `m_Txt_Status`(TextMeshProUGUI，左右内距 10、上下内距 6、字号 24、居中、Raycast Target=false)。字体使用项目已有且包含中文的 TMP Font Asset，先预览“主控中心、小麦、胡萝卜、成熟、待命、锁定、15g、M2、水井”。不要新增下载字体。
4. 在 EUIBinding 中按正常工具扫描/登记 TextMeshProUGUI，期望业务绑定名 `Txt_Status`（现已实际生成为 TMP_Text 字段）；初始文本为“对象状态”。本资源不需要按钮或拖拽事件，也不需要动态列表。
5. 在现有 `Assets/GameResource/Resources/UI/Module/SceneUI/SceneUIViewCatalog.asset` 增加 Key=1002，Prefab=新 Item，Prewarm=6，MaxPooled=8，Metrics 采用 Prefab；保留 1001。1002 已接入产品标记，1001 示例条目保持原样。
6. 执行正式 Binding 生成并确认 Prefab、用户逻辑文件和 `.Binding.cs` 已落盘。不要手填生成文件。本次已读取真实类型、字段与 ControlMap，补充用户 partial 文本赋值和每个对象独立 Binder，FarmM1 注册已切换到 1002。
7. 后续文案数据来源：两田的作物名来自当前会话 Configuration；Ready 来自 FarmPlotState；无人机从 FarmDroneState 得到待命；field_3 使用冻结的锁定预告；水井为 M1 只读预告。不能在 View 再定义生长时间、产量、奖励或水规则。

无需制作 HUD、工作台、引用槽、卡片、参数弹窗、事件日志或拖拽资源。现有 Gameplay 页面继续保留设置/返回按钮；背景保持已停用状态。若 Game View 显示其他装饰挡住农场，记录具体对象后仅调整该资源，不打开 P4 工作台开发。

## 6. 最终验证证据与边界

- 用户此前确认正式文字逻辑无编译报错，本次进一步确认字体问题解决、运行通过、测试通过，并请求收口。该确认在已提供 P3 完整验收步骤之后，作为用户手动 Gate 结论。
- 已读取 [最终手动验收记录](validation/P3/manual-gate-20260911.md) 对应的依据：[2026-09-11 Play Mode 接线采样](validation/P3/wiring-20260911-181616-255.md)，失败项0，相机为最终模板参数、6个标记、两田Ready、无人机待命、PlayerControl关闭。
- 采样的实际窗口为747×1940，16:9投影是数学计算，不是1920×1080或2560×1440截图。用户本次没有逐项描述目标分辨率、往返次数，也没有提供新测试XML；按用户整体运行/测试通过确认收口，不编造独立证据或执行统计。
- 本会话无 Unity MCP 自动验证；没有使用 dotnet、BatchMode、Editor.log 或等待自动刷新替代。本次只改文档，没有新增需要重新编译的代码或资源。
- 原始静态交付记录、旧相机采样、场景与代码备份均保留，仍按各自时间点解释；不回写历史证据中的Gate结论。

## 7. P3-01～P3-13 与 Gate

| 任务 | 最终状态 | 依据 |
|---|---|---|
| P3-01 备份、清理演示 | 完成 | 制作成功记录与可恢复备份 |
| P3-02 保留必要对象 | 完成 | 接线采样、用户运行通过 |
| P3-03 固定相机 | 完成 | 最终位置(-20,20,-20)、旋转(35.264,45,0)、Size10采样通过 |
| P3-04 PlayerControl关闭 | 完成 | 采样与用户手动反馈 |
| P3-05 地面/围栏 | 完成 | 场景已保存、用户运行通过 |
| P3-06 主控 | 完成 | 同上 |
| P3-07 无人机/Collider | 完成 | 同上与待命状态采样 |
| P3-08 两块田 | 完成 | wheat/carrot初始Ready采样、用户运行通过 |
| P3-09 锁定田 | 完成 | 核心隔离采样、正式文字预告、用户字体问题解决确认 |
| P3-10 水井 | 完成 | 正式只读预告、用户字体问题解决确认 |
| P3-11 显式绑定 | 完成 | Play Mode接线有效、模块绑定当前场景 |
| P3-12 SceneUI | 完成 | 用户真实Binding、Catalog1002、字体修复后运行通过 |
| P3-13 点击/反馈 | 完成 | 用户基本操作反馈与最终运行验收确认 |

**Gate P3：通过（2026-09-11，用户手动验收）。本轮停止，不进入 P4。**

## 8. 历史记录：基础场景收口、相机修订与当时待办（2026-09-10）

- 用户在基本运行检查步骤之后确认“测试没问题”，作为从 FrameworkScene 进入、基础接线、点击/取消与输入控制检查的手动反馈；没有扩展为未要求执行的全部 Gate 项。
- 已读取 [用户 Play Mode 接线采样](validation/P3/wiring-20260910-184822-534.md)：失败项 0。该文件由用户在 Unity 点击采样按钮生成，不是 MCP 结果。记录使用旧相机 `(45,0,0)/Size 7`，实际窗口 `747×1940`；其中 16:9 数据是计算的投影，不能作为 1920×1080 或 2560×1440 的实际验证。
- 用户最后保存的相机位置、旋转、Size、Follow 状态与第 4 节一致。这里只做磁盘核对，没有把“现在应该可以了”记为最终构图完整运行复验。
- 修正 `Editor/FarmM1SceneBuilder.cs`：不再覆盖相机位置、旋转、Size 与 Dutch。修正 `Editor/FarmM1SceneBindingEditor.cs`：同步 35.264°/45° 与 Size 10，补世界位置/Dutch 检查；横向标记边界由旧左半屏 [0.04,0.49] 改为画面安全范围 [0.04,0.96]，纵向仍为 [0.12,0.88]。这是用户相机构图修订的同步，不改变 P2 断言；工作台预留和完整文字边界仍须人工验收。
- 本次没有修改 GameplayScene、运行时模块、P1/P2、CSV/ETBL、EUI/Binding/Catalog、框架或模板。没有新增程序集，没有 Git 提交。

当时剩余工作（历史保留；现已按第6～7节用户验收收口）：

1. 正式文字 Item/Binding 与业务接入已完成落盘；在 Unity 中验证显示、投影和回收。
2. 手动编译本次 Editor 改动，在最终相机下重新保存运行采样；以 1920×1080、2560×1440 分别检查完整对象、标记、点击及后续工作台空间。
3. Gameplay ↔ Main 往返至少三次，以及 Settings Push/Pop，验证标记回收、订阅解除与 UI 不穿透。
4. 重跑现有 74 项 P2 测试，保存结果；既往用户确认不替代本次 P3 回归。

当前 Unity MCP 不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。
## 9. 历史记录：正式文字标记接入（2026-09-10，验收前）

- 改动归属仅 UnityFarm。用户生成结果：Game.UI.EUIFarmMarkerItem，绑定字段 `TMP_Text Txt_Status`，Prefab EUIBinding 指向 m_Txt_Status（fileID 9102001）。用户美术调整原样保留；字体 GUID 在当前 Ember 包的钉钉进步体资源中可解析，未修改 PackageCache。
- 改动：FarmM1Module.cs 增加文字请求与对象独立 MarkerBinder；EUIFarmMarkerItem.cs 在用户 partial 赋值/清空文本；FarmM1SceneBindingEditor.cs 同步提示；SceneUIViewCatalog.asset 新增 1002（预热6/池容量8/使用 Prefab Metrics）；更新两份 P3 文档。无新程序集或运行时 MonoBehaviour，无生成区修改。
- 注册由 Gameplay Module 完成，等待 World Channel Ready，复用原防重复句柄及退出清理。每个 Binder 仅持有独立文字快照，不持有场景、核心会话或 UI 实例；Bind/RefreshContent 校验强类型 EUI Item 并写文字，Unbind 清空。Item OnClose/OnDispose 再清空，防止池复用串字。
- P3 只展示初始状态，不自动推进生长；六个对象均显示标记，不改变现有选中规则。未来执行阶段的实时状态更新尚未接入，不能把本次当成 P5 生长到成熟反馈闭环。

| 对象 | 本轮预期显示 | 来源 |
|---|---|---|
| control_center | 主控中心 | 场景 DisplayName |
| drone_a | 无人机 A · 待命 | DisplayName + 核心 LocationId 无有效目标 |
| field_1 | 小麦 · 成熟 | Configuration.Crop.DisplayName + 核心 Ready |
| field_2 | 胡萝卜 · 成熟 | 同上 |
| field_3 | 锁定田 · 15g · M2 解锁 | 已冻结的场景预告，不注册核心 Plot |
| well | 水井 · M1 不消耗水 | 已冻结的场景预告 |

验证边界：MCP 不可用，本轮只执行静态结构/绑定/资源引用与文件保护检查；此前用户“测试没问题”和旧图片采样不能作为正式文字气泡通过证据。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。

下一步：从 FrameworkScene 进入农场，确认六条文字与各对象对应、无 Status 残留、图片/字体样式未被程序覆盖、点击气泡区域不阻挡场景选择；往返至少三次确认不重复/不串字，再完成两档分辨率及既有74项回归。P3-12 暂不勾选，Gate 不通过，未进入 P4。
## 10. 字体修复与最终交付（2026-09-11）

独立框架任务先在0.12.3修复TTF二进制换行损坏，再在0.12.4开启钉钉SDF多图集并增加容量回归。当前UnityFarm实际解析0.12.5，lock提交为 `df4a08fea622df985990f37c4978c385e7052e3d`。本次只读核对，未修改框架、模板、PackageCache或依赖文件。

源TTF的SHA256为 `6F6A1E15F33D559FF3D0D7DCC8BD9AB25A6DBD8E9BCD29865DAF7615A17EA284`；动态图集多纹理开关已启用。用户最终确认“这个问题解决了，并且运行通过了，测试通过，可以收口了吗”。据此正式文字标记与P3 Gate按用户手动验收通过。

现有核心58项、Table16项共74项是测试基线；用户此次确认测试通过，没有提供新XML，因此不新增精确执行计数、耗时或自动测试声明。已保存的接线采样与独立人工确认各自注明来源。

P3范围内无待开发项；本轮不开始P4。后续若用户发起P4，先按执行方案提供正式EUI工作台制作清单，保留本轮相机、美术与P1隔离。此收口不代表P4/P5功能已实现。