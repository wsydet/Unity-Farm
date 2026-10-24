# MVP1.3 实施交接

> **2026-10-23 历史适用范围：本文保留原阶段的方案、实现背景和验收记录，不作为新开发任务入口。** 当前规则从[策划总览](策划总览.md)进入，学习顺序见[未来开发路线](等级与教学路线.md)，近期实施按[等级交接](lv1-lv6-开发总览与公共约定.md)。下文“当前”“权威”、旧排期与 Gate 仅对应其原日期和阶段；未完成验证继续保留，不因归档视为通过。旧 GDD／资源／学习路线已迁入[历史归档](archive/README.md)。

> 更新：2026-10-03。当前为 MVP1.3 玩法加窗口／皮肤、模块与气泡增量，主要实现已落盘，完整技术和学习验收未收口。当前文档补齐不启动 MVP2。

## 当前交付与入口

先读[内容总结](MVP1-已实现游戏内容总结.md)、[验证与调整](MVP1-验证与调整.md)，再按[1.3 产品契约](MVP1.3-修改方案.md)定位反馈。9 月 17 日的[收束记录](validation/MVP1.3/stage-closeout-20260917.md)保留历史；最新增量见[原生窗口／皮肤](validation/MVP1-visual-refresh/README.md)和[模块／气泡](validation/farm-bubbles/README.md)。

主控为“持有引用／生命周期／自定义函数”三页签。生命周期页有函数列表与 Start／Update；支持同页拖拽、函数页“添加到 Start／Update”和生命周期“＋添加调用”。添加后定位调用，不自动运行，不复制正文，见[操作路径](validation/MVP1.3/function-navigation-20260917.md)。既有正式 EUI／Guide 不盲目重新制作。

## 当前源码归属

| 职责 | 入口 |
|---|---|
| Gameplay、场景／UI／引导／气泡协调 | [FarmGameplayModule](../Assets/Game/Module/FarmGameplay/Runtime/FarmGameplayModule.cs)及 partial |
| 模拟、唯一运行器、场景动作与倍率 | [FarmSimulationModule](../Assets/Game/Module/FarmGameplay/Runtime/FarmSimulationModule.cs) |
| 进度、进入基线、保存与完成提示 | [FarmProgressModule](../Assets/Game/Module/FarmGameplay/Runtime/FarmProgressModule.cs) |
| 工作台事务／函数定义 | [FarmM1Workspace](../Assets/Game/Module/FarmWorkbench/Authoring/FarmWorkspace.cs)及 partial |
| 调用添加、程序文档路由与过期校验 | [FarmProgramCommands](../Assets/Game/Module/FarmWorkbench/Authoring/FarmProgramCommands.cs)，命名空间 `Game.Farm.Programming`，宿主 `IFarmWorkspaceHost` |
| 纯数据执行契约 | [FarmLifecycleRunner](../Assets/Game/Module/Farm/Runtime/FarmLifecycleRunner.cs)及 Actions partial |

原 FarmM1Module 已拆分迁移。仍名为 FarmM1 的场景、作者模型、Guide 与测试不需要为本次规划全量重命名。Gameplay 三模块使用 Ember 模块生命周期；世界时间仍只有一个推进入口。

## 验证状态与接手顺序

9 月 17 日 EditMode 169/169 通过仅属于当时版本；原 PlayMode 12 项报告 4 项失败，修正后未归档对应通过结果，当日资源测试初始化超时。

10 月 3 日记录支持编译后无脚本错误、局部调用与运行控制、一次移动收获、皮肤与气泡检查；最新 EditMode 请求未返回结果。截图为 3840×2160，悬浮验证由射线结果派发回调；不代表完整自动回归、目标两档交互、真实鼠标端到端、完整双田时序或构建通过。T01～T16、历史失败复验、当前技术签收及真人学习仍见[验证入口](validation/MVP1.3/README.md)。

1. 先核对用户新增反馈与任务范围，区分分析、修改、验证与转阶段；本次补文档不自动执行剩余测试。
2. 读取适用规则、完整 Git 状态和未跟踪文件，保留已有改动；核对实际 manifest／lock／解析包与部署记录，先判定产品／框架／模板归属。
3. 按以上职责读取真实源码与资源，承接 P0～P7／1.1 已有签收，仅按影响范围回归，不构造 P8 或重做旧阶段。
4. 确认反馈涉及的契约后修正并留证；若决定进入后续阶段，按[路线](archive/2026-10-23-旧策划/MVP后续教学路线.md)裁剪范围，并核对[M2 Gate](M2-Backlog.md#7-m2-立项-gate)中的实际输入。
5. [网页 C.1](prototypes/MVP1.3-ui/README.md)及[index.html](prototypes/MVP1.3-ui/index.html)仅作历史布局参考；当前三页签、外观、运行时序和进入检查点以正式资源／产品契约为准。

## 保持的产品契约

- 倍率 0.25×／1×／2×／5×；有效启动回 1×，暂停冻结主控／作业，继续与停止保留倍率；活动 Gameplay 世界生长／湿润继续，Settings／退出不推进。
- Update 独立教学节拍快速返回，长帧不补发所有节拍；执行卡等待到达，忙碌不排队、不抢占。定义共享，教程从空白创建，不导入网页答案。
- 折叠／隐藏只改变显示，快捷栏保留运行控制；地图主控或快捷栏恢复页签，不重启执行。
- 未持有无人机时，方法入口、编排与运行受引用门禁约束；田地自动持有，移动引用同槽三入口保持。
- 右下角独立日志折叠保留摘要，关闭／最小化不清记录；普通失败红卡、零收益、下一条继续，忙碌不刷失败；位置依赖失效按作业终止契约处理。
- 重置先取消，再恢复本次进入检查点及其后世界／收益，保留当前编辑内容；运行快照、一次收益与 v1 进度边界保持。
- 程序尚未跨次保存；第三田、第二机、自驱、条件／循环和文本编辑器仍未开放。外观偏好保存不代表新增玩法存档。
- 成熟田地气泡常驻，其余对象悬浮显示；设置／转场隐藏，标注不拦截射线，世界标注位于 Gameplay 和设置下方。

## 工程与验证约束

本次环境静态核对为 Unity 6000.5.4f1、Ember 0.17.5；未升级依赖、部署模板或运行 Unity。后续产品改动保留 Farm 纯 BCL 边界；通用框架／模板改动另行分流，不在 PackageCache 修补，不自动提交 Git。

正式 UI 使用 EUI 制作与真实 Binding 生成，不手改生成区域或用临时 UI 替代。涉及 Unity 验证时遵循当时适用的有界 MCP 规则；首次不可用／失败／超时停止该自动验证，不用 dotnet、BatchMode、Editor.log 或轮询替代。隔离存档前核对最新 pending／备份，结束后恢复项目专属原值，不盲目导入历史测试余额。技术结果、用户确认和真人结果分别留据。
