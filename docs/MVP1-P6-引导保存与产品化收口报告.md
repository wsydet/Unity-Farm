# MVP1 P6：引导、保存与产品化收口报告

> 历史阶段报告：本文状态、依赖版本与“下一阶段未开始”指该阶段当时。当前P0～P7开发已收口，先做[MVP1验证与调整](MVP1-验证与调整.md)，完成并经用户确认后才进入MVP2；历史验收证据不改写。


日期：2026-09-12。归属：**仅 UnityFarm 项目**。P0～P5 保持原验收结论。

**最终状态：P6-01～P6-12 完成，Gate P6 按用户手动验收通过（2026-09-12）。运行正常与下拉框修复后的确认来源见[最终记录](validation/P6/manual-gate-20260912.md)。P7 未开始，整个 MVP1 尚未完成。**

## 审计与保护

以磁盘执行方案 v1.13 的冻结规则开工，本轮补充恢复决策后推进到 v1.14。已核对框架 AGENTS/CLAUDE、UnityFarm 改动分流、API 手册，项目里程碑、P2～P5 报告、P5 最终人工验收、Guide/PlayerPrefs、Module/Workspace/Runner、场景绑定、正式 Prefab/Binding 和 Main/Gameplay/Settings/GM 实现。

P5 的通过依据仍是用户先确认编译、后确认“按照文档测试通过，可以收口”。本轮没有重写历史来源，没有追加测试数量、XML、延迟或逐项运行证据。

保留已有未提交 Assets/docs、渲染设置、依赖与 ProjectSettings。框架、PackageCache、模板、依赖、场景、相机、P1、Farm 核心、原测试及 Table 生成物不改。无 Git 提交。

## 接入与任务状态

| 任务 | 实现 | 验证状态 |
|---|---|---|
| P6-01 | 开启已有 Global GuideModule，增加会话级、不落独立步骤进度的 Initialize 参数 | 用户整体手动确认通过；非逐项自动结果 |
| P6-02/04 | FarmM1GuideConfig；制作器保存 GuideDefine 的 0～6 步，复用 CompareInt、OnCustom、GuideGroup | 用户整体手动确认通过；非逐项自动结果 |
| P6-03 | FarmM1Events；编辑 Revision、结构化 Program、真实 Outcome 与整遍计数驱动事实 | 用户整体手动确认通过；非逐项自动结果 |
| P6-05 | 现有 Txt_EditHint 显示目标/观察问题，不执行 Guide 遮罩或写代码的执行器 | 用户整体手动确认通过；非逐项自动结果 |
| P6-06/07 | PlayerPrefsModule 保存一个 JSON 中的完成、金币、累计产量与成功收获次数 | 用户整体手动确认通过；非逐项自动结果 |
| P6-08 | 新存档七步；未完成重入从可重建起点开始；已完成跳过强制引导 | 用户整体手动确认通过；非逐项自动结果 |
| P6-09 | 制作器改主菜单为 UnityFarm / MVP1 · M1 外驱入门 · v0.1.0 | 用户整体手动确认通过；非逐项自动结果 |
| P6-10 | GM 默认不创建，仅显式 UnityFarm.Debug.ShowGM 配置为 true 时创建 | 用户整体手动确认通过；非逐项自动结果 |
| P6-11 | 保留水井与 15g 锁定田详情；增加关闭、禁用的自驱 Toggle 预告 | 用户整体手动确认通过；非逐项自动结果 |
| P6-12 | Settings/隐藏/关闭/解绑/应用退出清理接线；添加主动状态采样菜单 | 用户整体手动确认通过；非逐项自动结果 |

仍使用同一个 FarmM1Module、FarmM1Workspace、FarmSessionState、FarmLifecycleRunner、SceneBinding、FarmInteractable 和正式 EUI 生命周期。没有新的 Runner、动作系统或奖励结算规则。

`FarmM1ProgressRecord` 与 `FarmM1GuideFacts` 位于既有 `Game.FarmM1.Authoring`：仅依赖 BCL 与 Farm 核心。GuideConfig、PlayerPrefs/JSON、资源读取、UI、完成反馈位于 Unity 适配层；M1 完成条件没有进入 Farm 核心。

## 引导事件与条件

GuideModule 是唯一的步骤状态机。FarmM1GuideFacts 仅维护当前会话已观察到的业务事实，作为黑板 int[7] 输入。正式 GuideDefine 每步使用 CompareInt 读取对应事实；OnCustom 唤醒检查，不靠收到事件的次数直接过关。配置不使用自动编辑、自动 Run、遮罩或自动赋引用的执行器。

| 步骤 | 提示目标 | 推进依据 |
|---|---|---|
| 0 进入农场 | 查看主控中心 | 实际选中有效 ControlCenter |
| 1 建立引用 | 拖无人机到 drones[0] | Workspace 成功提交后的 Revision 变化，引用仍对应有效场景与核心无人机 |
| 2 Start | 在 Start 报告一次状态 | 当前唯一 Runner 发出的成功 ReportStatus / Start 结果 |
| 3 Update | 观察反复报告 | 同一运行中成功的 Update 报告及至少两遍已完成 Update |
| 4 单田修正 | 先观察重复行为，再自行改动 | 单田 Update MoveTo/Harvest 首次成功后真实 Empty/Growing；其后玩家成功修改结构；新运行 Start MoveTo 确认到位、Update 无 MoveTo 且含 wheat Harvest，完整执行至少一遍 |
| 5 双田调度 | 重置后让两田持续收获和补种 | 真实 Update 快照中两组 MoveTo→Harvest→Plant 有序；Start 不含 MoveTo；两作物本次均有成功收获，并实际成功补种 |
| 6 循环/M1 | 两作物各两次，金币 ≥15g | 保存基线与本次核心绝对 Progress 合并后满足真实收获次数及金币条件 |

事件标识 6101～6108 分别为进入、引用建立、指令变化、运行被接受、结果观察、整遍完成、成功重置、修正验证。接受 Run 不等于步骤完成；失败结果只记录错误发现，不能直接完成步骤。修正验证另读完整 Update 后的真实 FarmDroneState.LocationId，并检查玩家修改后的快照结构；因此 Start MoveTo 返回 AlreadyThere 时也可通过真实到位状态继续，不把该非 Success 结果本身当成推进事件。

参数草稿创建/取消、相同引用重复赋值、无变化移动、失败编辑没有成功 Revision，不产生新的编辑事实。日志与运行锁 Changed 不冒充编辑。重复相同 Outcome 对象忽略；监听启停幂等。

玩家提前完成的真实事实可由后续步骤直接读取。即使没有照引导顺序做，只要真实累计核心结果满足 M1 门槛，显示完成并停止强制引导。清空列表不抹除已观察知识，但后续目标仍要求重新编排和真实运行；缺失引用时显示恢复目标。重置保留知识和指令，清掉本次双田结果事实，重新建立 GuideGroup。没有通过步骤编号恢复丢失的依赖。

## 存档字段、读写与恢复

唯一产品键：`UnityFarm.MVP1.Progress.v1`。值为一次写入的 JSON：

| 字段 | 意义 |
|---|---|
| version | 当前格式 1 |
| coins | 累计自动结算金币，long |
| wheatYield / carrotYield | 累计产量，long，不是库存 |
| wheatHarvests / carrotHarvests | 真实成功收获次数，long |
| completed | 当前累计次数各 ≥2 且 coins ≥15 的一致性标记 |
| completionPresented | 完成提示已展示；仅防重复通知，不充当完成依据 |

加载仅发生在新核心会话绑定时。先验证版本、非负、完成标记与门槛的一致性，再按当前正式作物配置校验产量/次数/金币关系；数值溢出或不一致拒绝。异常原 JSON 另存同前缀 `.invalid.<ticks>` 后使用新记录，不删除无关键。

进入时保存一份不可变累计基线。运行时总计始终为：**进入基线 + 本次核心 Progress 的绝对值**。不会把 Outcome 的金币再发一次，也不会在每次刷新或加载中累加上次总计。每次真实结果提交后、停止、退出和成功重置后计算并写入；JSON 未变化不重复刷盘。模块卸载也在核心释放前保存。

### 检查点关系

- Runner 的世界/奖励检查点仍在本次会话构造时建立，P5 Stop/Reset 语义不变。
- 停止/Settings 保留实际核心世界、指令和已提交收益，不自动继续运行。
- 重置恢复本次进入时的世界及奖励，并立即把存档覆写为进入基线；不会再加载重置前已回滚的旧奖励。
- 本次刚达成 M1 后如果主动重置，当前完成标记与收益一起回滚；`completionPresented` 保留，重新达到门槛不重复弹完成日志。这是显式“重置练习”的回滚，不是丢档。
- 如果进入时已经完成，进入基线含其累计数据和完成状态，随后重置只回滚这次新练习，原完成与累计值保留。

### 中途离开后的最小恢复决策

不保存步骤编号、引用、指令、对象位置、剩余计时、湿润、动画、当前行或世界快照。

- 首次新存档：两田成熟、无人机待命、引用/指令空。
- 未完成重新进入：累计值从存档载入；引用/指令空，引导从步骤 0 重开。
- 某作物从未成功收获：对应初始田仍成熟。
- 某作物已有成功收获记录：对应田从完整正常生长期重建，湿润清零。不能退出重进立即重复领取该作物的初始成熟奖励，也不计算离线收益。
- 已完成重新进入：同一恢复规则，但跳过强制引导；静态完成状态可见，不再发完成日志或额外奖励。

这属于执行方案未规定的恢复细节：恢复后的新检查点可能含生长田。此时重置回到该完整生长期，不会把它升级成免费成熟田；初次正常引导步骤 5 的重置仍恢复两块初始成熟田。重新开始的引导可等待自然生长并继续；Growing 失败本身不推进步骤，也不会卡住数据。

## 生命周期与正式 UI

Gameplay 可交互时建立一个会话 GuideConfig（引用正式 GuideDefine），黑板使用本会话事实数组。Initialize(..., false) 不写 `guide_progress.json`，避免另一份步骤存档与最小产品存档相互冲突。

Settings、页面隐藏/关闭、场景释放、模块退出及应用退出停止 Guide，解除自己的 Workspace 订阅并释放会话配置。Settings 返回保留同一世界/列表/事实，重新装配 GuideGroup 从当前事实定位；离开场景则整体释放，下次新建。P5 取消动作、拖拽/草稿清理、编辑锁及 Time Scale=1 保留。

本轮使用项目 `.agents/skills/ember-eui-build/SKILL.md`。制作入口：

`Ember/UnityFarm/MVP1/P6/Prepare Guide And Product UI`

制作器先备份两份正式 Prefab、meta、相关 Binding 和既有配置，使用 PrefabUtility Load/Save/Unload 与 UI 中心的真实 Binding 校验/快照接口。目标：

| 资源 | 必要改动 |
|---|---|
| EUIFarmWorkspaceItem.prefab | 沿用 Txt_EditHint 路径/类型，移到农场上方并扩大为目标提示；沿现有字体与配色增加提示底色；DroneFeatures 留外驱说明，增加 off/disabled 自驱 Toggle |
| EUIMainPanel.prefab | TitleText / VersionText 改产品品牌和版本，不变绑定 |
| Config/FarmM1/FarmM1GuideConfig.asset | 正式 GuideConfig 子类，提示与单个顺序引导条目 |
| Config/FarmM1/FarmM1Guide.asset | 0～6 步及 CompareInt / 自定义事件配置 |

绑定路径和字段结构没有变化，制作器比较并保存真实 Binding 快照，**不需要重新生成 Binding**。未手改 `.Binding.cs` 或 EmberManaged。Gameplay 的 FarmWorkspace 是正式嵌套 Prefab，仅根 Transform 有覆盖，继续通过现有 FarmWorkspaceRoot 接线。

自驱开关没有业务事件、默认关闭且不可交互。锁定田达到 15g 后只改提示，仍没有购买入口；水井仍可查看、M1 浇水不消耗水量。没有 M2 功能。

资源请求使用固定任务 ID，执行前消费一次；忙碌/失败不自动重试。未取得 `product-generation.json` 成功报告时，仅能说制作脚本已安装，不能称正式资产已完成。

## 验证与实际证据

- `installation-*.json`：实际落盘列表、安装前后哈希和备份路径；不是编译报告。
- `implementation-static.json`：本轮静态检查，范围与结果以文件为准。
- `product-generation.json`：仅在 Unity 真正执行制作器后生成；资源报告不替代编译、视觉或运行验证。
- `FarmM1P6Tests.cs`：取消/重复事务、Start/Update 真实条件、单田错误与修改后验证、双田真实收获、绝对存档防叠加/重置、恢复时不重复领初始成熟作物、不一致存档等测试源码。**本轮未执行，不报告通过数量。**
- `Capture Current Runtime Evidence` 菜单：用户可在实际 Play Mode 保存当前状态、Guide 自有订阅标记、计数、累计值和存档 JSON。只采样，不宣布 Gate。
- 原 P2～P5 自动测试源保留，按本轮清单回归；不开展 P7 新手学习验证。

当前会话没有可调用的 Unity MCP 工具。没有运行 dotnet、BatchMode、Editor.log 或等待自动刷新来替代编译。**本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。**

用户已整体手动确认并授权收口，P6 任务与 Gate 已更新。原[验收清单](validation/P6/manual-checklist.md)保留操作方法，未单独回报的细项不补写勾选；最终来源见[收口记录](validation/P6/manual-gate-20260912.md)。

## 手动运行反馈与最后显示问题（历史过程）

2026-09-12 用户反馈运行没有问题，仅移动和收获的参数下拉框看不清。已取得 `product-generation.json` 成功记录（14:31:38 +08:00）；早期“未取得报告”是当时状态。

根因是 TMP 默认列表项浅灰背景未被主题覆盖，与奶白字接近。新增一次性正式 Prefab 修复，统一三个参数下拉框的背景、字色与交互状态，原制作器调用同一函数；不改字体、布局、Binding 或运行逻辑。详见 [实际反馈与剩余视觉确认](validation/P6/manual-runtime-20260912.md)。

本次代码与请求已准备，实际资源执行以 `dropdown-contrast.json` 为准；用户尚未确认修复后显示。不追加自动测试、编译或逐项验收证据，Gate P6 等待这一显示问题确认后收口。
## 最终收口

2026-09-12，用户在修复交付后明确确认“确认，收口吧”。上述历史待确认状态由本次整体手动验收取代，P6-01～P6-12 与 Gate P6 收口。自动编译、Test Runner 和下拉框资源执行报告的证据缺口没有被改写为通过；实际来源与范围见[最终手动验收记录](validation/P6/manual-gate-20260912.md)。本轮仅文档变更，未开始 P7，未提交 Git，整个 MVP1 尚未完成。