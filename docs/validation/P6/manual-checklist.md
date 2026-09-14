# P6 最小手动验收清单

日期：2026-09-12。Gate P6 已按用户整体手动确认通过，见[最终记录](manual-gate-20260912.md)。以下保留原操作清单；用户未单独回报逐项结果，空框表示缺少独立逐项记录，不表示阶段仍待验收，不补造自动测试结果。严格停在 P6。

## 1. 编译与一次资源制作

- [ ] 请在 Unity 中手动触发编译。若报错，反馈首条编译错误及完整堆栈。
- [ ] 保存并退出 Play/Prefab Mode，执行一次 `Ember/UnityFarm/MVP1/P6/Prepare Guide And Product UI`。若一次性请求已成功且 `product-generation.json` 为 `assets-prepared-binding-unchanged`，无需重复执行。
- [ ] 确认正式两份 Guide 资产存在、资源报告无错误；再手动确认编译。Binding 结构本轮无需再生成。
- [ ] Unity Test Runner 执行 `Game.FarmM1.Authoring.Tests.EditMode`，包括新增 FarmM1P6Tests；回归既有 Farm 与 Table EditMode 测试。记录真实程序集范围与结果，有 XML 就保存，不推定案例数。

## 2. 备份与新存档引导

退出 Play Mode，执行 `P6/Save Validation/Backup And Start Fresh`。只备份并清除 `UnityFarm.MVP1.Progress.v1`，不会 DeleteAll。测试结束执行 `Restore Backup`，同时保留测试期间数据副本。已有备份未恢复时不能覆盖它。

从 FrameworkScene 启动，按下列顺序实际操作：

- [ ] Main 显示 UnityFarm / MVP1 产品版本，无常驻 GM。进入 Gameplay，新存档金币/产量为 0，两田成熟。
- [ ] 步骤 0：点击主控中心；步骤 1：把场景无人机拖入 drones[0]。
- [ ] 参数草稿取消、非法投放、重复赋同一引用都不误推进；Guide 不自动放引用或加行。
- [ ] 步骤 2：Start 加 ReportStatus，运行，看一次真实报告。
- [ ] 步骤 3：停止，Update 加 ReportStatus，运行两遍以上，看 Start=1 与 Update 递增。
- [ ] 步骤 4：停止并清理 Update，手动加入 MoveTo(field_1)、Harvest(field_1,wheat)。运行，看到首次成功和后续 Empty/重复位置提示。观察问题不能直接告诉玩家移动哪行。
- [ ] 玩家自行停止、把 MoveTo 改到 Start 并重跑，至少完成一遍 Update。仅编辑但不运行、失败结果、取消动作都不算完成修正。
- [ ] 步骤 5：重置练习，确认该首次进入检查点的两田恢复成熟、金币及收益归零，引用/列表保留。
- [ ] 玩家自行编排下面的最终双田顺序，Start 无固定田地 MoveTo；引导本身不会生成这些行。

```text
Update:
  MoveTo(field_1)
  Harvest(field_1, wheat)
  Plant(field_1, wheat)
  MoveTo(field_2)
  Harvest(field_2, carrot)
  Plant(field_2, carrot)
```

- [ ] 步骤 6：持续运行直到两种作物各成功收获至少两次且金币 ≥15g。观察真实收获/补种与倒计时；Growing/Occupied 不发奖励。最低两种各两次的正常奖励为 24g。
- [ ] M1 完成反馈只出现一次，没有额外发金币；第三块田仍锁定，提示达到 15g 门槛。水井与禁用的自驱 Toggle 只预告 M2。
- [ ] 正确双田循环继续运行三个生长周期；P5 顺序等待、运行快照/编辑锁、高亮、整遍计数、日志合并、倍速仍正确。

## 3. 保存、重置、重新进入

- [ ] 部分成功后 Stop：记录累计值；重复 Stop/设置/刷新页面没有额外收益。
- [ ] 同次进入中 Reset：回到进入基线及世界检查点；随后退出/重进不恢复刚回滚的旧奖励。
- [ ] 在引用、单田错误、双田已补种阶段分别退出 Main 后重进：没有残留引用/列表/运行；未完成引导从 0 重开，累计值一致。
- [ ] 已有收获记录的作物重进从完整生长期恢复，未收获的仍成熟；立即 Harvest 不重复领取已领过的初始成熟作物。重新生长后可正常收获。
- [ ] 此恢复会话的 Reset 回到进入时的完整生长期及累计基线，不免费变成熟；重新编排后仍可完成引导。
- [ ] 完成后**不执行回滚重置**直接退出/重启：累计产量、次数、金币正确加载；跳过强制引导，无重复完成日志/奖励。
- [ ] 已完成玩家重进再 Reset：进入前的完成状态和累计收益保留，只回滚本次练习。
- [ ] 单独验证“刚完成后在同次进入中 Reset”：本次奖励及 completed 一起回滚到原检查点，completionPresented 防重复提示；该操作不会留下“完成但币/次数不足”的数据。
- [ ] 连续进入/退出不运行：累计值不增长，不因重复加载叠加收益。

## 4. 页面和退出清理

- [ ] Main → Settings → Main，页面正常返回。
- [ ] Gameplay 运行/移动中 → Settings → Gameplay：动作取消、Time Scale=1；引用/列表和真实已提交数据保留，玩家重新 Run。Guide 无重复订阅或临时遮罩。
- [ ] Gameplay → Main → Gameplay：重新绑定一套 Workspace/Guide/Runner，无旧动作或旧页面回调。
- [ ] 关闭/隐藏 Gameplay、退出场景及退出应用：无残留动作、Ghost、参数窗、Guide 订阅，Time Scale 恢复 1。
- [ ] 1920×1080 与 2560×1440 核对目标提示、工作台、主菜单与自驱预告；文字不截断，不遮住必要交互；保留冻结相机。

可在关键节点执行 `P6/Capture Current Runtime Evidence`，保存实际 `runtime-*.json`；分别包含 Gameplay、Settings、Main 与重新进入的采样更便于核对。快照只能证明记录到的字段，不证明整个引导、视觉或测试通过。

## 5. Gate 回报

用户已确认运行正常，并在下拉框修复交付后明确授权收口。P6 任务及 Gate 已按整体手动确认更新，详见[最终记录](manual-gate-20260912.md)。不推定自动测试或独立逐项结果；不开始 P7，不把 P6 当作整个 MVP1 完成。
