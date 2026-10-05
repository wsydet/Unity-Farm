# UnityFarm 文档入口

**更新：2026-10-04。当前工作区在 MVP1.3 基础上接入扩建、条件自动化、田地／作物参数、三田遍历、仓储出售和五槽存档。** 本轮用户已明确授权实施，新增六级任务、渐进开放与逐级教程；当前契约见[扩建、自动化与存档](扩建-条件自动化-参数化与存档.md)。旧方案的未立项与自动售卖描述不再代表当前实现；真人学习验收仍独立记录。

## 现在看什么

正式工作台模块现使用 `FarmWorkbench` 命名空间与目录，脚本类型统一使用 `FarmWorkspace`、`FarmExecution` 等无阶段后缀的名称。UI 与资源目录使用 `Farm`；旧存档键和历史验收记录保持兼容。

2026-10-05 命名清理验证：286 个文件迁移，153 个 `.meta` 内容及 GUID 保持不变；Unity 编译无错误，[205 项 EditMode 测试全部通过](validation/Naming/EditMode-results.json)，包含正式场景与 Prefab 引用检查。

1. [扩建、自动化与存档](扩建-条件自动化-参数化与存档.md)：当前玩家路径、程序卡、数值与完整存档契约；[MVP1 内容总结](MVP1-已实现游戏内容总结.md)保留扩建前基线。
2. [后续 MVP 与教学路线](MVP后续教学路线.md)：近期优先级、阶段出口、技术依赖，以及暂缓范围；是规划建议，不是开工批准。
3. [MVP1 验证与调整](MVP1-验证与调整.md)：当前证据覆盖、待验证项、新手任务与反馈方式。
4. [MVP2 执行方案](MVP2-执行方案.md)与[候选池](M2-Backlog.md)：第三田＋土豆持续维护的推荐范围、购买／存档契约和转阶段条件。
5. [MVP1 总执行方案](MVP1-执行方案.md)、[1.3 产品契约](MVP1.3-修改方案.md)与[实施交接](MVP1.3-实施交接.md)：既有规则、历史决定及当前工程落点。

## 实现与验证依据

| 时间／用途 | 入口与证据边界 |
|---|---|
| 2026-10-04 六级目标与渐进教学 | [本轮验证](validation/Learning/README.md)：真实任务升级、逐级隐藏、教程与存档迁移 |
| 2026-10-03 扩建、自动化与存档 | [本轮验证](validation/Expansion/README.md)：自动测试、正式 UI 与真实存读档烟测 |
| 2026-10-03 原生窗口与皮肤 | [交付记录](validation/MVP1-visual-refresh/README.md)：11 个正式 Prefab、字体／颜色映射、编译与局部运行烟测；自动 EditMode 请求未返回结果 |
| 2026-10-03 模块与世界气泡 | [交付记录](validation/farm-bubbles/README.md)：Gameplay／Simulation／Progress 职责分离、气泡策略与 Canvas 回读；不是硬件鼠标端到端或全量测试 |
| 当前完整技术验收 | [1.3 验证入口](validation/MVP1.3/README.md)：T01～T16、两档目标分辨率、完整双田采样及历史失败复验仍逐项核对 |
| 2026-09-17 阶段历史 | [当日收束](validation/MVP1.3/stage-closeout-20260917.md)、[三页签操作路径](validation/MVP1.3/function-navigation-20260917.md)、[四项失败修正](validation/MVP1.3/four-failures-fix-20260917.md)；保留当时结论，不覆盖后续实现 |
| 真人学习 | [学习汇总](validation/P7/learning-results.md)、[1.3 无答案任务卡](validation/MVP1.3/participant-task.md)、[主持材料](validation/MVP1.3/facilitator-only.md)；汇总尚未归档有效个体结果 |
| 既有技术签收 | [P7 收口](validation/P7/manual-closeout-20260914.md)、[MVP1.1 收口](validation/MVP1.1/manual-closeout-20260915.md)；确认仅对对应版本有效 |
| MVP1.2 历史 | [本版记录](validation/MVP1.2/README.md)；已有资源报告和局部采样，未用后续烟测补写当时验收 |

本次文档核对环境为 Unity 6000.5.4f1、Ember 0.17.5（manifest、lock 与实际解析包一致）。工作区含既有未提交修改，HEAD 不能单独标识当前候选；框架包版本不代表模板全部部署同步。本轮扩建已运行 Unity，结果见对应验证记录；不回填为历史阶段的测试结果。

## 长期设计与历史资料

- [MVP1 里程碑](MVP里程碑-Milestone-1.md)、[GDD](游戏策划文档-GDD.md)、[资源与成长体系](游戏内容设计-资源与成长体系.md)。
- [外驱与自驱教学路线](设计-外驱与自驱-MonoBehaviour教学路线.md)、[玩家学习路线](玩家学习路线图-技术清单.md)、[技术评估](技术评估-维度选择与MVP难度.md)。
- 阶段报告：[P1](MVP1-P1-拖拽技术刺探报告.md) · [P2](MVP1-P2-纯数据核心报告.md) · [P3](MVP1-P3-场景垂直切片报告.md) · [P4](MVP1-P4-玩法工作台与拖拽报告.md) · [P5](MVP1-P5-执行动作与反馈报告.md) · [P6](MVP1-P6-引导保存与产品化收口报告.md) · [P7](MVP1-P7-测试学习验证与文档同步报告.md)。

当前玩法看扩建与存档契约，扩建前基线看内容总结与 1.3 契约，未来优先级看后续路线，实际结果看对应日期的验证记录。长期 Lv、旧 M1～M8、工时与无人机数量表保留设计素材，不作为已批准排期。历史报告、XML、采样、备份和失败记录不改写为新版本通过结果；`docs/backups/` 不参与当前文档链接修订。
