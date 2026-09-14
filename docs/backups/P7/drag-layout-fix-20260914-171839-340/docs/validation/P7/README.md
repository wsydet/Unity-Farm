# P7 验证入口与证据状态

日期：2026-09-12。阶段：**P7 实施中；Gate P7 未通过；MVP1 未完成**。归属：仅 UnityFarm。

**最新实际结果（2026-09-14）：用户PlayMode XML为7项执行、7失败、0通过。已修测试日志误判和Loading等待，待修复后重跑；见[反馈与新操作步骤](playmode-feedback-20260914.md)。下文初次交付时的“未执行”描述保留为历史状态，以本段为当前结果。**

本目录的清单和模板不是测试结果。空白字段表示未取得数据，不表示零、失败或通过。

| 内容 | 文件 | 当前状态 |
|---|---|---|
| 本轮实现、缺口与任务状态 | [P7 报告](../../MVP1-P7-测试学习验证与文档同步报告.md) | 源码/材料已准备，Unity 与真人结果待补 |
| Unity 执行、存档保护、分辨率、压力与周期 | [技术验收清单](technical-checklist.md) | 未执行 |
| E-01～22、P-01～18 与 Gate 的映射 | [测试覆盖矩阵](coverage-matrix.md) | 覆盖设计，不是通过报告 |
| 招募条件与邀请草稿 | [招募材料](learning-recruitment.md) | 未联系任何人 |
| 仅给测试者的任务卡 | [测试者任务卡](participant-task.md) | 无修正答案 |
| 主持流程、计时和判分（勿发测试者） | [主持手册](facilitator-only.md) | 可直接使用 |
| 每人复制一份填写 | [个体观察表](participant-result-template.md) | 空白模板 |
| 三人汇总与学习 Gate | [真人结果汇总](learning-results.md) | 实际人数 0；待真人结果 |
| 缺陷复现、分级与复验 | [缺陷登记](defects.md) | 未确认新增 P0/P1 产品缺陷 |

先在 Unity 手动编译，执行全部项目 EditMode 和新增 PlayMode，保留真实 XML、失败堆栈和环境信息，再开展正式新手学习验证。不得用代理、作者自测或旧阶段用户确认代替真人。

本轮工具目录没有 Unity MCP，未执行自动编译或 Unity 测试；未使用 dotnet、BatchMode、Editor.log、进程轮询或等待刷新替代。旧 P2～P6 的确认仍是历史证据。

P6 磁盘状态补核：现在已有 ../P6/dropdown-contrast.json，时间 2026-09-12T18:30:42.0107669+08:00，状态 prefab-saved-binding-unchanged，错误为空，bindingUnchanged=true，编译/视觉验证标记仍为 false。原请求已成为 dropdown-contrast.request.consumed-20260912-183042-003。本轮未运行制作器；不回写 P6 收口当时的历史记录。

最少回传：Unity 版本/日期/操作系统/实际 Game View 尺寸、编译结论、四个 EditMode 程序集及一个 PlayMode 程序集的 XML、技术清单实际记录，以及三名符合条件测试者的独立观察表。若有失败，先给首条错误、复现步骤、完整堆栈和对应证据，不必整理成漂亮报告。
