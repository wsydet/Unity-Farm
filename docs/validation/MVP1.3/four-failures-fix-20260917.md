# MVP1.3 四项 PlayMode 失败修正进度 · 2026-09-17

范围为 UnityFarm 项目测试和验证文档。保留全部已有工作树；没有修改框架、PackageCache、依赖、模板、正式 Prefab/Binding、存档或提交 Git。

## 当前结论

已修正前三项测试中可以从源码确认的时序/编排问题。第四项已补交互前置条件和分步诊断，但具体越界堆栈仍未取得，不能声称根因已排除。四项均未取得修正后的 Unity 编译或运行通过证据，S4 继续未收口。

| 原失败 | 本次处理 | 尚待验证 |
|---|---|---|
| FailedCardUsesUnscaledTimeAndDoesNotBlockNextRow | 将报告放到同一执行卡的失败行之后，核对真实 outcome 顺序、同一 JobId、失败原因和零收益；按实际 UI 时钟逐帧检查 0.6 秒红卡窗口及到期清除，保留重置立即清除检查。原 Start 报告在 PumpJob 前执行，不能证明失败后的下一行继续。 | 四档倍率真实绘制；原失败缺实际帧耗时，长帧是可能原因，未确证。 |
| FourSpeedsScaleActualGrowthAndMovementTogether | 准備阶段在正式游戏中完成移动/收获/补种，以作业完成计数等待；停止后把同一执行卡改成跨田移动，同步启动再采四帧。四档分别校验 unscaledDeltaTime × speed、实际世界时间、生长与位移，处理到达/成熟边界。 | 原超时发生倍率/状态未知。消除了短暂 CurrentInstruction 被跨帧漏采和准备阶段随 0.25× 拉长的条件；需重跑确认。 |
| RealSceneThreeRegrowthCyclesPersistAndResetWithoutDuplicateCompletion | 重入后按正式作物配置减去实际 WorldSeconds 检查两田生长，检查主控未启动、主控时间零，保留三轮真实再生长/累计奖励/存档/重置/不重复完成断言。 | 世界独立继续推进，不再用固定 29～30 / 19～20 秒范围误判页面加载时间；需重跑。 |
| SceneReferenceAndPickerUseSameInlineSlotWithoutMovingSources | 测试开始聚焦真实 Game 窗口并有界确认焦点，切到程序页；检查创建/调用/草稿返回结果，布局后检查草稿身份；行读取先核对数量并输出焦点、可编辑性、定义、版本、草稿和正文数量。所有原射线、跨页、原引用不移动、替换/取消/运行锁断言保留。 | 这只是前置条件修正与故障定位，不能以诊断断言代替修复。需取得第一条失败及完整堆栈确认具体路径；不得删除失焦取消或绕过引用门禁。 |

## MCP 边界与静态检查

本轮实例选择/初始状态读取成功。随后通过 execute_code 只读请求上一轮 TestJobManager 保留的失败明细，返回 success=false、message=null、data=null（原始响应见 fix-attempt-20260917-mcp.json）。按项目有界规则停止本轮自动 Unity 验证；没有再运行 refresh/tests、dotnet、BatchMode、Editor.log 或后台轮询。

静态核对了正式 Runner/SceneActions、时间入口、参数事务/拖拽及 EUI 刷新调用链，并对照改动前备份检查差异；这不等于 Unity 编译或测试通过。上一轮 EditMode 169/169 和 PlayMode 12 项中 4 项失败保持历史原始结果，不把它们写成修正后通过。

存档只读检查：MVP1.3/runtime 未发现 automated-save.pending，12 份 restored-pointer 保留。本轮没有进入 Play Mode，也没有读写 PlayerPrefs。用户技术确认、真人学习结果仍单独待取，未启动 M2。

## 下一次有界验证

连接可用后先检查 Editor/编译状态与历史 pending，再运行这四个原名 PlayMode 用例，保留失败完整堆栈与实际测试结果。若任一 MCP 查询失败/超时立即结束该轮。四项通过后，视变化范围决定是否跑全 PlayMode；两档视觉、完整互动和独立采样仍按原交接执行，不重做 UI 制作。

当前 Unity MCP 未连接或不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。