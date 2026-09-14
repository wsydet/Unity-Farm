# MVP1 P4：玩法工作台与两类拖拽报告

2026-09-11 · 归属：**仅 UnityFarm 项目** · 状态：**独立玩法代码已由用户确认手动编译、测试通过；UI 自动制作 skill 和 Editor 脚本已安装，等待 Unity 执行；Binding 业务接线与交互验收待完成；Gate P4 未通过**。

## 1. 审计结果与证据边界

已阅读执行方案 v1.5、M1 里程碑、M2 Backlog、P1/P2/P3 报告与 P3 最终手动 Gate，按冻结决定和最终验收记录消解历史冲突。框架 AGENTS、CLAUDE、UnityFarm 改动分流与 API 手册均已查阅；核对 ModuleCollector、EUILogic/EUIPage/EUIItem、EUIItemFactory、EUIBindingBridge、InputManager、SceneUI 实际调用以及项目生成文件。

- 工程已有大量未跟踪 Assets/docs，以及 manifest/lock、渲染与项目设置修改；保留，不做清理或提交。
- 实际 com.ember 0.12.5，原锁定提交 `df4a08fea622df985990f37c4978c385e7052e3d`；本轮不升级依赖或模板。
- P3 仍按[最终手动记录](validation/P3/manual-gate-20260911.md)通过，用户字体修复、运行和测试确认不冒充 MCP 结果。
- [既有接线采样](validation/P3/wiring-20260911-181616-255.md)失败0，窗口747×1940；里面的16:9锚点计算不是目标分辨率截图。
- 固定相机位置(-20,20,-20)、旋转(35.264,45,0)、Size10、Dutch0及禁用Follow/PlayerControl保留。两个场景未修改。
- Gameplay Prefab 的 BgImage 实际停用，参考分辨率2560×1440 / Match0.5，复用作为P4-01。
- 正式已生成字段：EUIGamePlayPage 的 `Button Btn_Back/Btn_Settings`；EUIFarmMarkerItem 的 `TMP_Text Txt_Status`，ControlMap同名。没有工作台或卡片的实际 Binding，不能把清单中的预期字段当作现有产物。
- 六个场景身份和两块核心 Plot 沿用P3；field_3、水井和主控不注册为核心Plot。P2 `FarmInstructionExecutor.Validate` 对所有有目标方法（含MoveTo）均要求核心Plot，因此P4只候选field_1/field_2，未扩大规则。

## 2. 本轮文件与依赖

| 位置 | 实现 |
|---|---|
| Assets/Game/Module/FarmM1/Authoring/ | 新增 Game.FarmM1.Authoring.asmdef、FarmM1Workspace、WorkspaceContracts、DragSession |
| Assets/Game/Module/FarmM1/Runtime/FarmM1Module.cs | 在原模块附着/卸载/Update/选择流程中接入工作台；原SceneUI与会话初始化不替换 |
| 同目录 FarmM1Module.Workspace.cs | 页面握手、场景可用性适配器、运行状态接入、拖拽持有与释放 |
| 同目录 FarmM1DragController.cs | UI指针桥接、目标反馈、Ghost适配、取消及退出清理 |
| 同目录 FarmM1MethodDragSource.cs / FarmM1DropTarget.cs | 正式可复用的 uGUI 事件组件；参数由真实Item逻辑显式注入 |
| Assets/Game/Module/FarmM1/Scene/FarmInteractable.cs | 原点击保留，补Drone拖拽转发及对象可用性通知 |
| Assets/Game/UI/Runtime/GamePlayScene/EUIGamePlayPage.cs | 只改已有生命周期用户钩子，EmberManaged块保持原字节 |
| 同目录 EUIGamePlayPage.FarmM1.cs | 真实生命周期与模块连接，资源视图partial钩子暂待P4-16 |
| Assets/Game/Tests/EditMode/FarmM1Authoring/ | 新增独立BCL测试程序集与契约测试源码 |
| docs/ | 执行方案v1.6、本报告、[完整EUI制作清单](MVP1-P4-EUI制作清单.md)、静态/手动验证材料 |

依赖：`Assembly-CSharp(FarmM1/EUI/场景) → Game.FarmM1.Authoring → Game.Farm.Runtime`。新Authoring和测试程序集均noEngineReferences=true；纯核心原asmdef与全部源码保持不变。M1的Unity组件沿用Assembly-CSharp，不新建第二个Module。没有让核心引用Unity、Table、UI、FarmM1或Spike。

新.meta与目录.meta配对生成，既有.meta保留。未改Prefab、场景、GamePages、任何.Binding.cs/EmberManaged、CSV/ETBL/Catalog/Manifest、字体、美术或模板。新增的 `FarmM1GhostVisual` 只是使用已创建EUIItem与真实控件的适配器；尚未实例化，不代表Ghost资源已接入。

安装前逐文件哈希基线保存在本轮备份目录；修改过的4个既有文件逐字节备份。备份路径和实际文件核对结果以 `validation/P4/installation.json` 为准。没有执行Git提交。

## 3. 编排、参数与展示基础

FarmM1Workspace持有3个只读引用槽和Start/Update两个只读指令列表，外界只能走编辑方法。FarmInstruction自身不可变，每次移动/删除重新编号；显示始终调用已有FarmInstructionFormatter，不解析文本。旧行对象失效后拒绝晚到回调，避免删除另一个位置的新行。

0号槽接受活动场景Drone且要求核心有同一ID，1/2号一律拒绝。重复赋同一引用不增加日志/版本；清除仍被指令使用的引用会拒绝并提示先删相关指令。

ReportStatus无参数直接写入；其它方法创建独立FarmM1ParameterDraft，不先追加列表。确认必须匹配当前草稿实例、版本和接收者，并重新校验场景对象、核心与解锁配置；失败保持原列表，允许用户改参数或取消。旧窗取消/确认不能影响新窗。现有行编辑也只在确认成功后替换。

候选按场景有效对象与核心注册交集生成，按ID稳定排序并去重；空引用时接收者、田与作物候选均为空。田地与作物状态/数值来自同一FarmSessionState和Configuration；HUD读取不可变Progress，其yield为累计产量。日志保留最近80条编排事件与递增序号，不声称执行或结算。

## 4. 页面、模块与场景生命周期

1. Collector发现模块；Gameplay Phase调用OnInit/OnDestroy，场景Awake仅完成原绑定握手。
2. 模块在原P3会话附着后创建一个Workspace及一个ExecutionGate。场景先到/Phase先到仍沿用原pending binding；页面先到可登记等待Workspace。
3. EUIGamePlayPage通过OnOpenUser登记宿主，OnShow/OnResume恢复可见标志；模块用实际Page.IsOpened和Gameplay顶层状态决定是否可编辑，覆盖异步进入动画时段。
4. OnPause/OnHide同步锁定输入、取消草稿/Ghost，保留已编辑列表；Settings恢复后继续该会话。
5. OnClose/OnDispose幂等解绑页面。场景先卸载则通知宿主清视图并释放会话；模块先退出亦清空选择、拖拽、事件与句柄。新一轮不继承旧会话的引用或草稿。
6. 正式Item在P4-16由页面视图钩子通过EUIItemFactory持有/释放；当前钩子没有虚构字段或临时UI。不存在Awake动态搭建工作台。

## 5. 两类拖拽与编辑锁

共同输入链：既有单EventSystem/InputSystemUIInputModule → 玩法相机PhysicsRaycaster（Drone）或Gameplay Canvas GraphicRaycaster（方法卡/行）→ 本轮事件转发 → 单一FarmM1DragSession → 目标FarmM1DropPolicy → Workspace。

- 3D拖拽只有FarmInteractable.Drone会发起，按下来源必须为PhysicsRaycaster；由EUI宿主显式接入控制器。代码不写无人机Transform。
- 方法卡/行只挂事件转发器，不持有世界规则。行拖拽属于方法编排；同槽使用“移除源行后的最终索引”，目标把UI插入边界转换后提交，跨槽保留方法/参数。
- 目标拥有接受/拒绝策略，hover只改变正式高亮组alpha，不改用户颜色；非法目标、跨边界结束、Esc、失焦、运行、页面隐藏、对象停用和场景退出均清Ghost与高亮。
- Ghost只使用UI Item及宿主Canvas坐标转换；不拿3D pressEventCamera换算UI坐标，不新增输入模块，不移动源物体。
- Drop先清拖拽会话再提交，有参方法因此打开草稿时不会被旧拖拽清理误取消。指针ID防止第二指针投放或重复提交。
- IFarmM1ExecutionState是P5接入契约，执行端必须在动作开始前置IsRunning并发Changed；停止完全结束后解锁。ExecutionGate一旦接入不允许替换/解绑源来绕过锁。
- 所有数据修改方法直接读运行状态；即使按钮未灰化或回调晚到，仍拒绝拖入、引用修改、确认参数、删除、排序、跨槽和清空。

P4没有把指令交给Runner、没有移动等待、生长推进、奖励、当前执行行、执行次数、倍速或停止/重置语义。正式执行按钮保持不可用；运行锁的契约测试与未来真实执行联动验收分别记录。

## 6. 验证结果

实现交付时工具列表没有Unity MCP，代理未执行Unity编译或EditMode/PlayMode测试，也未使用dotnet、BatchMode、Editor.log、生成csproj或等待自动刷新代替。随后用户确认“没有报错，测试通过，告诉我我接下来要做什么”，现将独立代码记录为**用户手动编译无错误、测试通过**。未提供实际测试数量、程序集范围或XML，不推定这些细节；见[手动验证记录](validation/P4/manual-code-validation-20260911.md)。

新增测试源码覆盖：空引用、M1槽限制、重复引用、五方法结构化数据、参数取消/过期/对象失效、已锁作物、显示/列表顺序、同槽/跨槽、全编辑入口运行锁、缺少通知仍拒绝修改、页面暂停、非法投放/多指针/重复Drop、拖拽结束与草稿时序、退出解绑、80条日志上限和程序集边界。源码中的案例数仅为清单，不是执行数量；具体声明数在静态记录中统计。

即时静态检查及安装核对写入 `validation/P4/static-audit.md`、`validation/P4/installation.json`。静态检查不能证明Unity可编译、真实鼠标射线命中、资源绑定成功或分辨率布局通过。

P2既有74项（核心58、Table16）是旧基线，P3最终通过来自用户手动确认；本轮未生成测试XML，不扩写历史证据。

## 7. 任务状态

| 任务 | 当前状态 |
|---|---|
| P4-01 透明壳 | 完成：已有BgImage停用，核对并保留，未重复覆盖 |
| P4-02 Workspace | 独立编排模型与页面握手已实现；正式Item及联调待完成 |
| P4-03 引用槽 | 0号规则/引用模型已实现；3实例UI待制作 |
| P4-04 Start/Update | 两有序列表已实现；两可视槽待制作 |
| P4-05 无人机面板 | 核心只读访问/选择转发具备；面板待制作/接线 |
| P4-06 五卡 | 5个方法/事件转发具备；共享Item待制作/接线 |
| P4-07 只读面板 | 状态/配置读取具备；田、水井/锁定预告UI待制作 |
| P4-08 参数窗 | 事务/候选/校验已实现；正式模态Item待制作/接线 |
| P4-09 指令行 | 不可变指令/格式化具备；Item待制作/接线 |
| P4-10 编辑操作 | 模型删除/排序/跨槽已实现；UI及运行验证待完成 |
| P4-11 Drone拖拽 | 原Interactable事件与正式协议已接；Ghost/目标资源待接线，未验证真实指针 |
| P4-12 方法拖拽 | 目标策略/事件组件已实现；共享卡片和代码槽待接线 |
| P4-13 编辑锁 | 全入口状态契约与测试已编写；用户已确认测试通过，具体执行范围未提供；正式UI联动待验证 |
| P4-14 HUD/日志 | 只读Progress/有界编辑日志具备；正式显示待制作；执行日志仍属P5 |
| P4-15 正式资源 | 已改为程序自动制作；项目 skill/Editor 脚本已安装，等待 Unity 执行并产生真实资源 |
| P4-16 真实Binding业务 | 待读取自动生成的真实产物；现有页面通过用户生命周期和实际 ControlMap 接入 |

除P4-01外不勾选完整任务，不能以独立代码源码代替资源、编译或运行验收。**Gate P4未通过，严格停在P4。**

## 8. 最新分工与下一步

用户已授权程序包办 UI 创建、Prefab 布局与组件接线、正式 Binding 生成以及用户逻辑；用户只调整不满意的美术。历史清单仍定义所需结构，但不再要求用户逐个制作。

- 项目 skill：`.agents/skills/ember-eui-build/SKILL.md`。
- Editor 入口：`Ember/UnityFarm/MVP1/P4/Create UI From UI Center`；首次创建前预检所有目标并备份现有页面。已提交固定任务 ID 的一次性请求，执行前消费，失败不自动重试。
- 资源生成后，程序读取实际 `.Binding.cs`、Prefab 和 ControlMap，再补 P4-16。目前没有生成报告，不能声称 UI 已生成或业务已接线。
- 既有 Gameplay 模板 Page 的 Framework 模式在消费端无法正常重生成，因此保留它的生成代码和模式；仅追加真实 RectTransform 宿主引用，由用户 partial 读取 ControlMap。7 个新 Item 正常使用 Business 模式。
- 美术修改后只执行 `Ember/UnityFarm/MVP1/P4/Regenerate Item Bindings (Keep Art)`，该入口不重建布局、不覆盖用户逻辑。
- 源码、接口及生成状态证据见[UI 自动制作状态](validation/P4/ui-automation-status.md)。

接线完成后的原验收要求保持：两类真实拖拽各20次、非法/取消/失焦清理、参数确认与取消、行删除/排序/跨槽、两档目标分辨率和场景完整边界、Main↔Gameplay至少3次及Settings往返、不残留订阅/Ghost/旧引用、P2/P3不回归。真实执行仍属P5，不使用假运行验证。

当前 Unity MCP 未连接或不可用，本次新增 UI 自动制作脚本未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。编译完成后如一次性请求未执行，再点击上述创建菜单一次即可，无需逐个制作 UI。
