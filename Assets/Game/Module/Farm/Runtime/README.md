# Farm 纯数据核心

配置通过构造参数注入，所有状态由 FarmSessionState 实例所有。没有场景、Table、Unity 时间或静态业务状态。

- FarmId：保留原文，Ordinal、大小写敏感；缺省 ID 仅用于未指定可选参数。
- FarmConfiguration：不可变 CropConfig 集合与 FarmRulesConfig。初始化非法配置抛出参数异常；业务操作与 Adapter 返回 FarmOperationResult。
- FarmSessionState：注册、田地状态转换、显式时间推进和原子收获结算；状态对象只读。
- FarmLifecycleRunner：Run 冻结引用与指令，Start 一次；ExecuteUpdate 顺序执行完整 Update。Advance 接收已缩放秒数，最多启动一轮，不追帧。
- FarmWorldSnapshot：独立深快照，限制恢复到原会话。Runner 默认以构造时世界为检查点；可在停止时 CaptureCheckpoint。
- Stop 保留世界、进度、运行快照和计数；Reset 恢复检查点并清零 Runner 计数，调用方的编辑列表不受影响。
- 常见指令业务失败不回滚之前已成功的其他指令，也不阻断下一行；每条失败指令自身零副作用。Run 参数验证失败不执行任何前缀。
- 位置是“已到达目标 ID”。只有 Harvest 要求到位（按执行方案 6.2）；Plant/Water 只验证对象、参数和田地状态。移动动画与等待完成协议留到 P5。
- Advance 返回本次成熟的田地 ID（Ordinal 顺序），成熟后再次推进不会重复发出该转换。
- BCL-only 边界优先，因此纯核心不引入 Ember.Basic 的 GC 标注依赖。

查看项目 docs/MVP1-P2-纯数据核心报告.md 获取生成、测试和验收状态。
