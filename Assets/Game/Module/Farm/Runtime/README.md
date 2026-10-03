# Farm 纯数据核心

配置通过构造参数注入，所有状态由 FarmSessionState 实例所有。没有场景、Table、Unity 时间或静态业务状态。

- FarmId：保留原文，Ordinal、大小写敏感；缺省 ID 仅用于未指定可选参数。
- FarmConfiguration：不可变 CropConfig 集合与 FarmRulesConfig。初始化非法配置抛出参数异常；业务操作与 Adapter 返回 FarmOperationResult。
- FarmSessionState：注册、田地状态转换、显式时间推进和原子收获入库；SellCrops 显式出售库存换取金币，BuyExpansion 消耗 15 金币开放第三田与土豆；状态对象只读。
- FarmLifecycleRunner：Run冻结引用、生命周期和执行卡定义；Start一次，Update按独立教学节拍快速调用。生命周期只接受ReportStatus/TryStartJob，执行卡是带田地／作物参数的有限正文、单作业占用，忙碌不排队。Advance接收已缩放逻辑秒，长帧仅派发最后跨过的网格节拍；实际等待剩余时间用于切片，世界只推进一次。
- FarmJobDefinition：稳定 ID／名称／版本和独立不可变正文；调用保存 DefinitionId 及可选田地／作物参数。禁止嵌套函数调用，启动前整体校验快照。正文可使用条件分支和已解锁田地遍历，支持最多 8 层控制块、256 行，单次作业最多 4096 步。
- Pause冻结主控相位/作业等待，保留身份及锁；世界继续。Resume不重放Start或追赶暂停节拍；Stop后Advance仍推进世界。
- FarmWorldSnapshot：独立深快照，限制恢复到原会话。Runner 默认以构造时世界为检查点；可在停止时 CaptureCheckpoint。
- Stop 保留世界、进度、运行快照和计数；Reset 恢复检查点并清零 Runner 计数，调用方的编辑列表不受影响。
- 常见指令业务失败不回滚之前已成功的其他指令，也不阻断下一行；每条失败指令自身零副作用。Run 参数验证失败不执行任何前缀。
- MVP1.2 指令：MoveTo/Water 仅保存目标田，Plant仅保存作物，Harvest两者都为空。Harvest/Plant执行时解析无人机已到达的位置；Harvest再读取田里实际作物，结果携带实际田地/作物、产量供仓储表现和累计共用；收获结果不发放金币。运行前拒绝遗留Harvest参数，不提前校验当前位置。领域显式目标入口仍可内部复用；Water原规则不变。
- 动作模式由同一个 Runner 等待移动结束再提交到达，离场清除位置，取消不伪造到位。当前位置作业可注入纯 BCL 可用性查询，不引入场景依赖。
- Advance 返回本次成熟的田地 ID（Ordinal 顺序），成熟后再次推进不会重复发出该转换。
- BCL-only 边界优先，因此纯核心不引入 Ember.Basic 的 GC 标注依赖。

查看项目 docs/MVP1-P2-纯数据核心报告.md 获取生成、测试和验收状态。

2026-10-03 实现同步：扩建、条件自动化、参数化及五槽存档已接入，当前由 FarmGameplayModule 协调 FarmSimulationModule／FarmProgressModule，复用同一世界时间入口。当前验证见[扩建与存档验证](../../../../../docs/validation/Expansion/README.md)，操作与数据边界见[功能说明](../../../../../docs/扩建-条件自动化-参数化与存档.md)。旧阶段报告保留为历史证据。
