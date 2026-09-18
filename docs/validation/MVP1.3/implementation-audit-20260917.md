# MVP1.3 落盘核查与MCP复验 · 2026-09-17

> **后续修正进度**：前三项测试时序/编排问题已修正；引用越界已补前置条件与诊断，根因仍待完整堆栈。MCP 明细请求失败后按有界规则停止，修正后尚未编译/复测，不能标记四项已通过。见[四项失败修正记录](four-failures-fix-20260917.md)。

用户本轮要求：重新尝试MCP，检查1.3是否全盘落盘。范围仅UnityFarm，框架只读。本次只核查、运行现有测试和记录，没有修改玩法源码/正式资源/测试代码，没有重新制作UI或提交Git。

## 结论

**S1～S3主要实现、正式EUI/Guide、测试代码及材料均已落盘；S4尚未完成，不能称为1.3全盘交付或技术验收通过。** 未发现核心交付文件缺失，但实际PlayMode验证报告4项失败；两档分辨率、完整交互与独立运行采样仍未完成。

本轮MCP成功固定Unity Farm@9b9a07276ac82114，Unity6000.5.4f1、FrameworkScene、Edit Mode、ready_for_tools=true。控制台错误查询成功返回0条。沿用当前已加载程序集运行测试，没有再次请求强制刷新。当前程序集可加载且实际执行测试；不把上一轮未取得的编译结果补写为成功。

## 四阶段落盘情况

| 阶段 | 已核对的落盘内容 | 实际证据与缺口 |
|---|---|
| S1 时间与执行 | FarmLifecycleRunner/Actions、FarmJobDefinition、FarmM1Execution、Module.Execution、SceneActions：独立Update、实际等待切片、世界/主控时间分离、暂停/取消/倍率、进入检查点 | 核心/编排EditMode通过；场景倍率等PlayMode存在失败，运行出口未全关 |
| S2 定义与工作台 | Definitions/References、Desktop、WorkbenchView、拖拽/参数：共享定义、引用门禁、快捷栏/地图恢复、独立日志；正式Prefab及Binding已存在 | 正式资源无缺失脚本/断引用、55个Workbench引用及独立根检查通过；引用参数PlayMode失败、两档视觉待验 |
| S3 教程 | GuideFacts、Module.Guide、2份Guide资产、无答案任务卡及主持材料 | 七步/无自动编辑执行器资源检查通过；完整玩家操作与真人学习未验证 |
| S4 验证与记录 | 时间线/定义/正式资源/PlayMode用例、240秒采样菜单、单键存档隔离恢复、实施与验证文档 | EditMode169通过；PlayMode12完成并列出4失败；缺独立双田采样、两档视觉、用户技术确认、真人结果 |

核对了90份相关C#文件，均有.meta，SHA256见[source-audit-20260917.json](source-audit-20260917.json)。它是当前工作树指纹，不等于90份均为本轮新增，也不表示静态阅读覆盖每一行。HEAD仍为77cb337b3b23a30d08c5e92c31c0713eec18f443，已有未提交修改保留。

[原始UI生成报告](ui-generation.json)为saved-and-regenerated：6个Prefab、2份Guide和5份生成Binding全部存在、非空且.meta存在。本次未重跑成功任务。Unity资源测试进一步通过正式场景/Prefab缺失脚本和断引用检查、Workbench字段检查、七步Guide结构检查。

## 本次真实测试结果

| 测试 | 结果 | 原始记录 |
|---|---|
| EditMode：Farm、FarmM1.Authoring、FarmM1.Assets三个程序集 | 169总数，169通过，0失败，0跳过；Unity报告用例耗时5.2652778秒 | [MCP完整结果](editmode-20260917-mcp.json) |
| PlayMode：Game.FarmM1.Tests.PlayMode | completed=12/12、status=failed，failures_so_far列出4项且failures_capped=false | [MCP最终状态](playmode-20260917-mcp.json) |

PlayMode最终返回result=null，未提供逐例成功明细/正式summary/堆栈，故不伪造“8项通过”报告或XML。本次归档真实MCP JSON；原始Unity XML尚未导出。没有重新运行已失败的测试，也没有屏蔽错误、修改断言或把历史P7 XML用于本版。

### 待处理的四项失败

1. **FailedCardUsesUnscaledTimeAndDoesNotBlockNextRow**：等待后卡片已恢复普通颜色，未满足红卡阅读时间断言。源码按Time.unscaledTime记录0.6秒；本轮缺少断言瞬间的实际帧耗时，尚不能区分实现问题和测试帧超时。测试消息固定写“2x”，不能据此推断失败发生在哪一档。对应T12/T15。
2. **FourSpeedsScaleActualGrowthAndMovementTogether**：等待“补种后开始跨田移动”超时。待确认首个移动/反馈耗时、具体倍率及当前作业状态，不能直接断言世界倍率实现错误。对应T02/T11。
3. **RealSceneThreeRegrowthCyclesPersistAndResetWithoutDuplicateCompletion**：重入后期望小麦剩余29～30秒，实际26.448565109秒。测试已执行到生产循环、保存和重入后的断言，但没有独立逐次采样归档。该固定范围未充分考虑1.3停止主控时世界继续生长和进入页面所耗时间，需要按实际时间契约复核；不能为迎合旧断言冻结世界。对应T06/T09/T11。
4. **SceneReferenceAndPickerUseSameInlineSlotWithoutMovingSources**：ArgumentOutOfRangeException，index越界。该测试直接索引_updateRows[0]和DefinitionBody[0]，MCP本次未给堆栈，不能断言具体越界行；需检查草稿、跨页拖入与文档切换期间行是否仍有效。对应T07/T14/T16。

本次只完成定位到失败用例及静态核查，不声称已修复；部分测试迁移/时序假设仍需排查，游戏缺陷与测试缺陷分开定性。

## 存档保护

运行前P6、P7、MVP1.2、MVP1.3四处待恢复指针均不存在。现有PlayMode夹具每例只隔离UnityFarm.MVP1.Progress.v1，退出正式Gameplay后恢复并校验。运行后核对12份备份，各有test-result.json和restored-pointer.txt；原始existed/value在12份备份间完全一致，automated-save.pending不存在。没有重复恢复或清除其他PlayerPrefs，也没有在文档输出用户存档内容。

## 证据边界与后续

本轮测试是代理技术结果；用户此前“没有编译报错”是用户观察，两者都不代表整体技术签收。真人学习仍无有效结果，M2 Gate保持。

后续先定位四项失败，再对修复影响范围复验；随后完成1920×1080与2560×1440正式画面/完整跨页操作、暂停移动/反馈/收益边界、独立双田采样与T01～T16剩余项。成功制作任务不要重跑。上一轮MCP中断记录[verification-20260917.md](verification-20260917.md)保留历史语义，不能继续用“全部测试未执行”概括当前状态。
