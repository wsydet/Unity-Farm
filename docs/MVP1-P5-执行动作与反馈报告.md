# MVP1 P5：执行、动作与反馈报告

> 历史阶段报告：本文状态、依赖版本与“下一阶段未开始”指该阶段当时。当前P0～P7开发已收口，先做[MVP1验证与调整](MVP1-验证与调整.md)，完成并经用户确认后才进入MVP2；历史验收证据不改写。


2026-09-12 · 归属：**仅 UnityFarm 项目**。

**P5-01～P5-16完成，Gate P5通过（2026-09-12，用户按文档手动验收）。** 用户先确认修复后编译通过，再明确反馈“按照文档测试通过，可以收口”。详见[最终手动验收记录](validation/P5/manual-gate-20260912.md)。这是用户整体验收结论，不是代理执行的 MCP 自动验证。本轮停止于 P5；P6 引导/保存与 P7 正式学习验证未开始，整个 MVP1 尚未完成。

## 基线与审计

已阅读框架 AGENTS、CLAUDE、改动分流和 API 参考，核对最新执行方案、里程碑、P2/P3/P4 报告、P4 最终手动 Gate、实际源文件/场景/Prefab/Binding及消费端状态广播 API。

- P0～P4 保持已收口状态，P4 方法卡文字问题不重复处理。
- 原有大量 Assets/docs 未跟踪文件及渲染、manifest/lock、ProjectSettings、解决方案修改保留；本轮不提交 Git。
- 框架仓库、PackageCache、模板、P1、Table 生成物、所有 .Binding.cs、EmberManaged、正式 Prefab、场景、字体和冻结相机均保持原样。
- 备份和落盘逐文件清单见 `validation/P5/installation.json`。静态核对见 `validation/P5/implementation-static.json`；两份文件都不是 Unity 编译/测试报告。

## 实际接入

| 范围 | 本轮实现 |
|---|---|
| P5-01/02 | Workspace 验证并复制结构化输入 → FarmM1Execution → 同一个 FarmLifecycleRunner → 动作等待 → 原 FarmInstructionExecutor |
| P5-03/04 | ReportStatus 状态文字/绿灯；无人机按缩放秒直线飞行，到达后提交 MoveTo |
| P5-05/06 | 原 Harvest 前提校验；失败给原因，Success 才结算、闪光和显示本次产量/金币 |
| P5-07/08 | 原 Plant/Water 规则；作物从幼苗高度长至成熟、按实际作物换色；湿润土壤变深，成功 Water 播放简易水花 |
| P5-09/10 | 当前行金色文字/箭头，必要时滚入可见区；HUD 显示 Start/Update 整遍计数 |
| P5-11 | 同一有界日志容纳编辑与执行，信息/成功/提示/错误分层，固定 Key 合并 |
| P5-12/13 | 三档速度、停止、独立重置、重新运行；同一检查点和累计进度语义 |
| P5-14/15 | 单田发现 Empty/AlreadyThere 后跨槽修正的测试；双田初始收获后再生长并收获至少三次的测试 |
| P5-16 | 页面暂停/隐藏/关闭、Settings、场景解绑、模块销毁/重置、应用退出、异常清理入口；退出验证按用户整体确认收口 |

上表说明实现范围；P5 任务和 Gate 已按用户整体确认收口，证据范围见本文末节和最终验收记录。

## 执行与取消协议

### 唯一核心与依赖

`FarmLifecycleRunner.cs` 保留无表现适配器的原同步调用语义；新增同类 partial 的动作模式。没有第二套 Runner、世界状态或奖励算法。Farm Runtime 与 FarmM1.Authoring 仍仅依赖 BCL；没有反向引用 Unity/UI/Table/P1。

`FarmM1Execution` 是现有 Workspace 的控制适配器，持有唯一 Runner。Run 先通过 Workspace 校验场景对象与输入并复制引用和行，随后同步置锁并发 Changed，最后调用 Runner。原 Gate、拖拽会话、参数草稿和全部模型写入口消费同一个执行状态。生成快照从不解析显示文本。控制事务拒绝重入。

### 单动作顺序

1. 当前指令来自 Runner 的不可变 Program。
2. `BeforeExecute` 可返回 `IFarmActionWait`；MoveTo 等待场景抵达，其他方法立即进入原执行器。
3. 原执行器提交真实结果；`Present` 只读取该结果，返回反馈等待。
4. 反馈完成后才进入下一行。失败也有短阅读窗口，继续执行后续行。
5. `InstructionCompleted` 在数据提交和反馈建立之后通知日志、HUD与采样；不是奖励写入口。

等待句柄仅由模块 Update → Runner.Advance 的缩放秒推进，没有协程、Task、异步回调或独立计时器。移动速度 3 世界单位/缩放秒，最短移动 0.15 秒；普通成功反馈 0.3 秒、Water 0.45 秒、业务失败 0.2 秒。这些是最小表现参数，农场数值仍来自正式 Table 配置。

### 移动中停止

核心 LocationId 表示“已到达的田”，不能把飞行中的无人机当成仍能在出发田收获。已接受的异步移动通过核心内部 BeginMove 返回 Success 并清除到达身份；抵达后才由原 MoveTo 提交目标 ID。它不结算产量或金币。

中途停止保留当前 Transform，不瞬移到起点或目的地；LocationId 保持未到达。重新运行从该位置继续新指令，必须先成功 MoveTo 才能 Harvest。取消后的旧等待不能提交到达或结算。原同步 MoveTo 仍立即到达，既有 P2 调用语义保留。

Stop 同步取消当前等待和临时反馈后才解除编辑锁；已提交的成功结果保留。Reset 取消执行、恢复 Runner 构造时的世界/奖励检查点、恢复初始无人机位置，再解锁；保留已编辑指令和引用，取消未确认参数草稿。反复重置不能累计检查点之后的奖励。表现异常发生在成功提交之后时保留这次真实结果，不伪造回滚或在重跑时重复结算。

### 周期与时间

Start 每次 Run 计一次并按序完成；首遍 Update 在 Start 完成后按原 1 个缩放秒节奏开始。UpdateCount 只在全部行及反馈完成后增加。周期从每遍 Update 开始计时；不足配置周期只等剩余量，超过则下一次推进开始新遍，不再额外等完整一秒，也不追帧补跑。空槽同样按整遍计数。

Runner、动作与生长共用 Time.deltaTime；水花使用缩放时间。0.5x/1x/2x 对应同一 Time.timeScale。停止态仅选择下一次运行速度，世界不推进；Stop/Reset/离开运行页/异常恢复 1x。Settings 按停止处理，保留世界与指令；返回后由玩家重新 Run，Start 重新计 1。

页面失去可交互性时先关闭编辑入口并取消草稿/拖拽。GameStateChanged 显式处理 Settings，不依赖 Gameplay 在被覆盖时继续 Update。SceneBinding 的禁用/销毁、模块销毁/重置和应用退出也收敛到清理入口；退出释放状态广播、Item事件、Marker Binder、动作句柄及临时水花。

## 正式资源接线

没有改变绑定结构，因此无需执行 UI 制作器或重新生成 Binding。本轮遵循项目 ember-eui-build 技能，只修改用户逻辑。

| 真实现有控件/资源 | 接线 |
|---|---|
| Workspace Btn_Run/Stop/Reset | 模块 RunExecution/StopExecution/ResetExecution |
| Btn_SpeedHalf/Normal/Double | 选择 0.5/1/2；当前档禁用 |
| Txt_RunState | 运行状态、档位与 Start/Update 计数 |
| Instruction Txt_Code/Txt_Order/Cg_Locked | 当前快照的 Phase/Order 对齐编排行，切换高亮；继续保留统一编辑锁 |
| Log Txt_Entry/LogSummary | 结果级别、次数、最后逻辑时间与最新一次发生位置 |
| FarmM1SceneBinding Drone/Field1/Field2 | 现有 Transform、CropVisual、Renderer 与 MarkerAnchor |
| Catalog 1002 / EUIFarmMarkerItem | 现有正式文字标记更新状态、倒计时和短结果；长原因放日志 |

场景表现沿已有显式对象引用读取子 Renderer，排除选中描边；以 MaterialPropertyBlock 修改表现颜色，不改共享材质。作物颜色读取两块初始田的既有材质。Water 的临时 ParticleSystem 仅在真实成功后创建，使用已绑定水井的现有 Water 网格/材质；由模块取消、清空和销毁。没有运行时创建 UI，也没有新增相机/输入系统。

## 日志语义

Key 固定为结果码 + 接收者 ID + 目标 ID + 作物 ID。10 个逻辑秒内的同 Key 更新原行次数/最后时间，即使中间夹着另一田的结果也能合并。合并后显示最近一次的 Phase/行号，避免把 Update 的报告仍显示为 Start。

按执行方案 5.3，重复 ReportStatus 成功属于无产出的状态报告，允许合并；其余 Success（包括刷新湿润的 Water）独立记录。Water 刷新沿用 P2 的 Success + Refreshed=true，不另造 AlreadyWet 或叠加倍率。该区分落实 5.3 状态报告合并与 6.6 成功产出独立可见的要求。

统一列表上限仍为 80，合并检索也只遍历这 80 条，没有额外无限字典。重置移除本次执行结果，保留编辑历史并追加检查点回滚说明。常规业务失败不刷 Unity Console；真正异常用 EmberDebug 记录并停止。

## 测试与证据边界

新增测试源：

- `FarmActionRunnerEditTests.cs`：动作/反馈顺序、移动未到达、取消后晚到完成、已成功奖励保留及重置回滚、整遍计数、短/长周期、不追帧、快照隔离、非法尾部、表现异常、连续双田三个再生长周期、缩放输入同步推进。
- `FarmM1ExecutionEditTests.cs`：真实 Runner 接入 Gate 的同步锁、控制重入拒绝、未确认草稿/场景失效、单田修正、日志跨目标合并/窗口/容量、状态报告例外、Reset 表现先于解锁、异常后重跑。

上述测试由本次 P5 实现新增，代理未运行 Test Runner。用户现已按文档总体确认测试通过；未单独提供实际程序集范围、测试数量或 XML，不将源码案例数当作执行统计。合成配置测试本身不证明正式 Table、Unity 时间或 Game View 通过；P2/P3/P4 历史确认保持原来源。

代理侧 Unity MCP 工具不可用，未执行自动刷新/编译、Unity Test Runner 或 Play Mode。用户随后明确确认修复后编译通过，来源见 [用户编译确认](validation/P5/manual-compilation-20260912.md)；随后又按文档总体确认测试通过并授权收口，见[最终记录](validation/P5/manual-gate-20260912.md)。未用 dotnet、BatchMode、Editor.log、等待自动刷新替代。静态检查仅覆盖文件完整性、依赖、语法括号、资源引用和受保护文件哈希，不能证明编译或运行。

可选采样菜单：

- `Ember/UnityFarm/MVP1/P5/Start 90s Runtime Recording`
- `Ember/UnityFarm/MVP1/P5/Stop And Save Runtime Recording`

用户从 FrameworkScene 进入 Play Mode 后主动开始采样，最多 90 秒；它不修改玩家指令、不自动 Run，也不验证编译。只记录实际结果、位置、TimeScale、计数、产量与田地时间到 `validation/P5/runtime-*.md`，不会自动宣布 Gate 通过。代理没有调用该菜单。用户已生成 `runtime-20260912-121506-624.md`，本次读取核对约24.6秒采样，仅包含运行/停止/计数归零，TimeScale均为1，无指令结果或收获增量；Game View为3840×2160。不能将它当作双田三个周期、倍速、两档目标分辨率或200ms反馈延迟的独立证明。

逐步人工验证见 [P5 验收清单](validation/P5/manual-checklist.md)。本次按已取得的用户整体确认勾选必需功能项；可选异常检查和未提供的独立证据单独说明。

编译与按文档测试均已取得用户手动通过确认，Gate P5 据此收口。未取得自动测试数量、XML、实测延迟或逐项视频，不追加未报告的数据，也不因本次文档收口重复要求编译。


## 2026-09-12 编译错误修复

用户报告 `EUIFarmWorkspaceItem.cs(69,110): error CS1002: ; expected`。检查实际源码发现 `DefaultHint()` 跨行字符串拼接缺少 `+`；已补齐该运算符，并备份修改前源码和本报告。

修复落盘时的证据来源为用户提供的编译错误及源码复核；此前静态检查未覆盖此语法错误。后续用户明确反馈“编译通过，我该怎么测试呢”，据此记录修复后的手动编译通过。当时仍待玩法测试；此后用户按文档测试通过并授权收口，最终结论见下节。

## 2026-09-12 最终验收与收口

用户明确反馈：

> 按照文档测试通过，可以收口

据此完成 P5-01～P5-16，Gate P5 按用户手动验收通过，覆盖先单田修正、再双田三个生长周期，以及动作/结果因果、日志、倍速和停止/重置/退出清理。最终记录见 [manual-gate-20260912.md](validation/P5/manual-gate-20260912.md)。用户总体确认与短采样各有证据边界，未补造逐项操作、测试数量、XML 或延迟实测值；历史 JSON 中的自动验证 false 标记保持原值。

本次收口仅修改文档并备份旧版本，未改代码、Prefab、Binding、场景或依赖。阶段到此停止，P6/P7 尚未开始，P5 收口不等于整个 MVP1 完成。
