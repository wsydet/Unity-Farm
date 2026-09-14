# MVP1 P4：玩法工作台与两类拖拽报告

2026-09-11 · 归属：**仅 UnityFarm 项目** · **七个正式 Item、Binding 和 Gameplay 宿主已实际生成；P4 视图接线已由用户确认测试通过；方法卡名称显示缺陷修复待执行与复验；Gate P4 未通过，未进入 P5。**

## 审计与保护范围

按最新执行方案冻结决定，已审计 M1、M2 Backlog、P1/P2/P3 报告和 P3 最终 Gate，以及框架改动分流、API 手册和实际消费包源码。复用 FarmM1Module、FarmM1SceneBinding、FarmInteractable 和唯一 FarmSessionState，未添加另一个 Module 或世界状态。

com.ember 保持 v0.12.5 / df4a08fea622df985990f37c4978c385e7052e3d；模板保持 source3d-2p5d 0.3.1 / base 0.6.0。保留全部用户改动，不提交 Git、不清理文件、不修改框架、PackageCache、依赖或模板。

P3 固定相机、两个场景、字体、美术、Catalog 1002/1001、Marker Item 和 PlayerControl 关闭状态保留。P1 与正式实现隔离。P2 核心及 Table 生成物未改。

## 实际资源与 Binding

用户确认“我成功创建UI了”。磁盘 `validation/P4/ui-generation.json` 记录 20:17:23 完成，状态 assets-and-bindings-generated，错误为空，包含七个 Item 的实际控件路径与类型、14 个生成文件及 Gameplay 宿主。制作备份目录为 `docs/backups/P4/ui-20260911-201720-922/`。

先前一次性请求在编辑器忙碌时停止；本次成功结果已替代等待生成状态。没有重置请求、再次创建或应用尚未安装的调度补丁。

正式资源位于 `Assets/GameResource/Resources/UI/Module/FarmM1/Prefabs/`：EUIFarmWorkspaceItem、EUIFarmReferenceItem、EUIFarmMethodItem、EUIFarmInstructionItem、EUIFarmParameterItem、EUIFarmDragGhostItem、EUIFarmLogItem。

读取七份真实 `.Binding.cs` 后补对应用户 `.cs`；新增 Workspace.Status 和 Gameplay.FarmM1.View 用户 partial，以及仅处理已制作 Item 的 FarmM1ViewItems。没有修改 `.Binding.cs`、EmberManaged、GamePages、Prefab 或既有 .meta。实例化模板是正式 EUI 列表复用，不是运行时搭建临时控件。

Gameplay 模板 Page 保留 Framework 模式，使用实际 ControlMap 的 `FarmWorkspaceRoot` RectTransform；消费端生成器不能重生成该框架 Page，未绕过此限制。七个新 Business Item 正常走 UI 中心生成。

项目技能仍在 `.agents/skills/ember-eui-build/`。美术调整不需要重新创建 UI；只有绑定结构改变时，执行 `Ember/UnityFarm/MVP1/P4/Regenerate Item Bindings (Keep Art)`，再按真实生成结果调整逻辑。制作清单见 [EUI 制作清单](MVP1-P4-EUI制作清单.md)。

## 代码、程序集与生命周期

- `FarmM1/Authoring/`：独立 BCL 编排模型、参数事务、拖拽会话、目标策略及运行状态契约。唯一写入口 FarmM1Workspace，不调用执行器执行、不推进时间。
- `FarmM1/Runtime/`：原模块负责 Gameplay 生命周期、场景可用性、拖拽 Tick 和状态接入。本次仅补详情关闭所需的清除原选择接口，未创建另一份选择状态。
- `UI/Runtime/Module/FarmM1/`：七个正式 Item 用户逻辑，引用槽、五张方法卡、指令行、参数窗、Ghost、只读详情、HUD 和日志。
- `EUIGamePlayPage.FarmM1.View.cs`：实现既有页面握手 partial，通过 EUIItemFactory 管理嵌套工作台。
- 依赖保持 `Assembly-CSharp → Game.FarmM1.Authoring → Game.Farm.Runtime`；未新增程序集，核心与 Authoring 继续仅依赖 BCL。

页面、场景、Gameplay Phase 可按不同顺序到达，沿用原显式握手。页面暂停或隐藏时同步锁定模型，取消拖拽、参数草稿与 Dropdown；恢复后保留已编排列表。关闭/释放时撤销自己的事件订阅，Dispose Item 并销毁列表克隆。场景先卸载或模块先退出均通过原模块通知页面释放；重进不继承旧引用。

界面按模型 Changed 刷新，只在 Revision 改变时重建指令行，避免参数显示刷新误销毁拖拽源；所有指令显示调用 P2 Formatter。按钮只调用 Workspace 写入口，显示文本从不作为执行输入。

## 玩法与拖拽

引用槽固定 drones[0..2]，只有 0 接受有效场景 Drone。1/2 显示未开放并拒绝投放。清除使用中的引用会提示先删除指令；查看按钮复用模块选择入口。

Start/Update 持有结构化有序列表。五张共享方法卡对应 ReportStatus、MoveTo、Harvest、Plant、Water；选择无人机时方法卡与代码槽同时显示。空引用时方法卡锁定，参数候选为空。ReportStatus 直接生成，其它方法打开独立草稿。确认前不添加半条指令；取消、Esc、失焦或离开页面丢弃草稿。

参数候选来自有效场景与核心对象交集，仅 field_1/field_2 和已解锁作物；field_3 与 well 不充当核心 Plot。编辑已有行保留参数，确认时再次校验草稿身份、版本、引用与目标；失效田地仍可在有效接收者下重新编辑参数。失败不改原行。

行支持参数、删除、上下移、跨槽按钮及手柄拖拽。鼠标落点按实际 Content 中行中心确定插入边界，统一由 DropPolicy 修正移除源行后的下标。旧行引用失效后拒绝晚到回调。

两类拖拽复用既有 EventSystem、PhysicsRaycaster 与 GraphicRaycaster；3D Drone 不移动，只移动 EUI Ghost，坐标转换使用目标 Canvas 的 event camera。目标策略决定接受/拒绝，高亮仅切换现有 CanvasGroup。非法投放、离开 UI 后松手、取消、源失效、暂停和退出清理 Ghost 与高亮。拖拽先结束再提交，打开参数窗不会被旧拖拽尾部清理取消。

HUD 显示同一 Progress 的金币与累计产量，不作库存。田地详情读同一状态及配置，水井和锁定田只读。日志展示最近 80 条真实编排事件，可展开滚动；不伪造执行结果。

## P4 / P5 边界与验证

IFarmM1ExecutionState 是未来 P5 的执行状态源，ExecutionGate 禁止替换/解绑源绕过锁。所有模型写入口直接检查运行态；按钮、卡片、参数确认同步锁定，晚到回调仍被模型拒绝。原契约测试覆盖此边界。

本轮未接 Runner、无人机动作、生长、奖励、执行计数、当前行高亮或倍速/停止/重置语义；执行相关按钮保持不可用。真正运行与 UI 的联动验收留待 P5，不能用假执行冒充。

证据分开记录：

- 先前独立代码：用户已确认编译无错误、测试通过，见 [手动记录](validation/P4/manual-code-validation-20260911.md)，未提供新的测试数量或 XML。
- 正式资源：用户确认和实际 `ui-generation.json`。报告中的 unityCompilationVerified/runtimeVerified 为 false，生成成功不等于业务逻辑编译或运行成功。
- 本次视图代码：即时静态检查与安装前后保护哈希见 `validation/P4/view-static.json`、`view-installation.json`；没有 Unity 编译、EditMode/PlayMode 或分辨率截图证据。
- P2 既有基线仍为 74 项（核心58、Table16）；P3 通过来自最终手动确认和原接线记录，不扩大历史证据。

## 任务状态与下一步

P4-01 保持完成；P4-15 按用户确认及实际生成产物完成。P4-02～14、P4-16 已有模型和真实 UI 接线，但本轮编译/交互验证尚未取得，保持未勾选。**Gate P4 未通过，本轮严格停在 P4。**

完整手动步骤见 [视图接线验收](validation/P4/view-manual-checklist.md)：编译、两类拖拽各20次、空引用/非法目标、参数确认取消、删除排序跨槽、暂停/场景往返、两档分辨率及 P2/P3 回归。用户只需运行验证和按需调整美术，无需逐个创建或手动赋运行时引用。

当前 Unity MCP 未连接或不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。


## 方法卡文字后续修复

用户确认测试通过，唯一反馈为方法名与签名不显示、仅显示拖拽提示。已核对实际绑定和赋值，定位为名称25/签名20的文本框高度小于原字体所需27.6/20.4，Ellipsis 将放不下的首行截空；提示所需19.2因此可见。

已补精确调整三行高度及Y偏移的 Editor 修复与一次性资源请求，默认制作代码同步修正；没有重建工作台、改 Binding、修改运行逻辑或更换字体。实际执行与复验尚待完成，详见 [修复记录](validation/P4/method-text-fix.md)。上述早期“待验证”表述为交付时状态；最新用户反馈按本节记录，不外推测试数量或未提供的分辨率截图。Gate P4 保留未通过。
