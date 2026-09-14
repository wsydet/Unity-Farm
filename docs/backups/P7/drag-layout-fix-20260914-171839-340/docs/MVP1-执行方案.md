# 《U农场》MVP1 执行方案

> **文档版本**：v1.17  
> **制定日期**：2026-09-08  
> **最近更新**：2026-09-12（P7 测试与材料实施、文档同步；待Unity及真人结果）  
> **状态**：P0～P6已完成；P6保持用户手动验收结论。P7已实施测试源码与材料，P7-13/14完成，其余待实际验证/真人结果；Gate P7未通过，整个MVP1尚未完成  
> **目标版本**：Milestone 1「外驱入门」  
> **技术基线**：Unity 6000.5.4f1 / URP 17.5 / Ember Framework v0.12.5  
> **变更归属**：产品实现归 UnityFarm；已消费 source3d-2p5d 0.3.1（父基线 base 0.6.0）；Table 编码缺陷经授权独立回流框架 0.12.2，模板未变

---

## 0. 文档效力与使用方式

本文件把现有策划案、技术评估和 UnityFarm 当前工程状态收敛为一份可执行计划。

现有文档发生冲突时，优先级如下：

1. 本执行方案中标记为“冻结”的决定；
2. `MVP里程碑-Milestone-1.md` v5.5（P7按冻结实现同步）；
3. `游戏内容设计-资源与成长体系.md`；
4. `游戏策划文档-GDD.md`；
5. 其他学习路线和参考实现。

相关输入文档：

- [MVP 里程碑 v5.5](MVP里程碑-Milestone-1.md)
- [游戏策划文档 GDD](游戏策划文档-GDD.md)
- [资源与成长体系](游戏内容设计-资源与成长体系.md)
- [技术评估](技术评估-维度选择与MVP难度.md)
- [外驱与自驱教学路线](设计-外驱与自驱-MonoBehaviour教学路线.md)
- [玩家学习路线图](玩家学习路线图-技术清单.md)

本方案按阶段执行。上一阶段的 Gate 未通过，不进入下一阶段。实现过程中如果需要改变冻结决定，先修改本文并记录原因，再改代码或资源。

---

## 1. MVP1 要验证的唯一核心命题

MVP1 不验证完整编程语言，也不验证完整农场经营系统。

它只验证：

> 玩家能否在 3～5 分钟内，通过“建立引用 → 组装方法 → 运行 → 观察 → 自己修正”，直觉理解代码会驱动 3D 农场，以及 `Start` 和 `Update` 的时机差异。

### 1.1 三个必须出现的体验瞬间

| 瞬间 | 玩家行为 | 可见反馈 | 成功条件 |
|---|---|---|---|
| “真的动了” | 点击运行 | 无人机立即开始移动，当前指令高亮 | 点击运行后 200ms 内出现第一处反馈 |
| “Start 一次，Update 重复” | 对比两个槽的计数 | Start=1，Update 持续增加 | 玩家能用自己的话解释差异 |
| “我自己修好了” | 调整 MoveTo 所在槽位 | 行为变化与玩家调整一致 | 不由引导直接替玩家完成调整 |

### 1.2 MVP1 成功不是“功能都做出来”

只有同时满足以下三类结果，MVP1 才算完成：

- **功能闭环**：双田自动收获与补种能持续运行；
- **因果闭环**：显示的指令、场景动作、数据变化和日志完全一致；
- **学习闭环**：新手能解释 Start/Update，并完成一次独立修正。

---

## 2. 当前工程审计结论

本节 2.1～2.3 保留最初规划时的审计背景；当前 P0～P6 已完成，P7实施中，以第 9 节和第 27 节当前记录为准，不据此重做旧阶段。

### 2.1 已具备的底座

| 能力 | 当前状态 | MVP1 用法 |
|---|---|---|
| Ember 状态机 | 已接入 | 保留 Main → Gameplay → Settings 流程 |
| EUI / uGUI | 已接入 | 承载玩法工作台、HUD、日志和弹窗 |
| Gameplay Phase Module | 已接入 | 承载 FarmM1 运行时生命周期 |
| Cinemachine 正交相机 | 已接入 | 按用户恢复的模板视角固定：旋转 (35.264,45,0)、Size 10，不开放移动和缩放 |
| SceneUI | 已接入且有演示 | 用于田地倒计时、成熟标记和无人机状态 |
| PlayerPrefsModule | 已启用 | 保存 M1 完成状态、金币和累计产量 |
| GuideModule | 代码已存在，默认关闭 | 启用并通过自定义事件驱动六步引导 |
| Ember EventBus / Timer | 已具备 | 模块、UI、场景反馈之间解耦通信 |
| EUI Binding 生成 | 已具备 | 生成玩法页面控件绑定代码 |

### 2.2 当前缺失的业务内容

下列内容目前均没有正式落在 `Assets` 的运行时代码或资源中：

- 主控中心、无人机、农田、水井和锁定田；
- 作物配置及生长状态；
- 指令模型与执行器；
- Start / Update 教学生命周期；
- 场景物体到 UI 字段的拖拽；
- 方法卡片到代码槽的拖拽；
- 参数选择弹窗；
- Farm HUD、日志、引导和存档；
- 农场动画、飘字和水花反馈。

### 2.3 当前工程中需要处理的模板内容

| 现状 | 处理决定 |
|---|---|
| GameplayScene 是 Cube/Sphere/SceneUI 测试场 | 改造成 M1 农场场景，移除演示物体 |
| PlayerControlModule 默认启用 | M1 禁用玩家相机移动/缩放，代码保留供后续阶段使用 |
| 鼠标左键用于拖相机 | 释放给 3D 物体点击与拖拽 |
| EUIGamePlayPage 只有设置/返回按钮 | 扩充为 FarmM1 工作台外壳 |
| 主菜单仍显示 Ember Framework | M1 内测前改成《U农场》品牌信息 |
| GMPage 启动后始终显示 | 仅开发构建或显式调试配置下显示 |
| SceneUI 有静态/动态演示气泡 | 替换为 FarmM1 世界标记 |
| GuideModule 默认关闭 | 开启并配置 M1 引导资源 |

### 2.4 `docs` 下参考代码的使用规则

`docs/EditorImplementation` 和 `docs/UIPrefabManager` 只作为设计参考，不直接复制进 `Assets`。

原因：

- EditorImplementation 面向 M2 之后的文本编辑器，不属于 M1；
- 其渲染层是 UI Toolkit，与 M1 冻结的 uGUI 栈不一致；
- 包含 `ScriptParser` 存根、`GameObject.Find`、`Debug.Log` 和重复的 FarmPlot 原型；
- UIPrefabManager 与 Ember v0.11.5 已有 UI 开发中心能力重复。

允许复用其中的概念：命令模式、执行状态、行高亮事件、友好错误分层。正式实现必须重新按当前 Ember API 和 UnityFarm 结构设计。

---

## 3. MVP1 设计冻结

下列内容开工后默认不再反复讨论。

### 3.1 内容冻结

| 项目 | 冻结值 |
|---|---|
| 初始无人机 | 1 架，`drone_a`，外驱模式 |
| 可用引用槽 | `drones[0..2]`，M1 只有 0 号可赋值 |
| 初始农田 | 2 块，均初始成熟 |
| 第三块田 | 可见、锁定、标价 15g，M2 才可购买 |
| 作物 | 小麦 + 胡萝卜 |
| 水井 | 可点击和查看；M1 不消耗水 |
| 生命周期槽 | 仅 Start 和 Update |
| 可用方法 | ReportStatus / MoveTo / Harvest / Plant / Water |
| 编程交互 | 卡片拖拽，不开放手写文本 |
| 视觉 | Primitive + 颜色 + 基础动画与粒子 |
| 平台 | PC 键鼠，16:9 优先 |

### 3.2 作物数值冻结

| 作物 | 稳定 ID | 生长时间 | 单次产量 | 自动结算单价 | 是否依赖浇水 |
|---|---|---:|---:|---:|---|
| 小麦 | `wheat` | 30s | 3 | 2g | 否 |
| 胡萝卜 | `carrot` | 20s | 2 | 3g | 否 |

M1 HUD 中的作物数字表示“累计产量”，不表示可消费仓库库存。每次成功收获同时自动结算金币：

- 小麦一次成功收获：累计小麦 +3，金币 +6；
- 胡萝卜一次成功收获：累计胡萝卜 +2，金币 +6。

正式库存、市场和出售行为延后到 M2 以后，届时再做存档迁移。

### 3.3 Water 规则冻结

- Water 在 M1 不是必选动作；
- 成功浇水后土壤颜色变深并播放水花；
- 湿润期间生长速度固定提高 10%；
- 重复 Water 只刷新湿润持续时间，不叠加倍率；
- 空田可以显示湿润，但不产生作物收益；
- Water 不作为 M1 完成条件。

### 3.4 相机冻结

- 保留当前 Cinemachine + EmberCameraRegistration；
- 正交相机，采用 source3d-2p5d 视角：位置 (-20,20,-20)、旋转 (35.264,45,0)、Size 10（2026-09-10 用户修订，优先于历史约 45° 俯视决定）；
- M1 不允许 WASD、鼠标拖动、滚轮缩放；
- 场景全部交互均在固定画面内完成；
- 相机运动能力保留到 M3 再解锁。

### 3.5 UI 技术冻结

- M1 全部运行时 UI 使用 uGUI；
- 参考分辨率沿用当前 EUI 的 2560×1440，Match=0.5；
- 1920×1080 和 2560×1440 必须完整可用；
- 不混用 UI Toolkit，避免跨 UI 系统拖拽；
- 不直接把四个面板都作为独立全屏 EUI Page；
- EUIGamePlayPage 是页面壳，FarmM1 工作台是其内部业务组件。

### 3.6 玩家可见生命周期冻结

- 只有主控中心向玩家开放 Start / Update 槽；
- Drone、FarmPlot 等可以是 MonoBehaviour 场景组件，但没有玩家可编辑的自驱生命周期；
- 农作物计时由 `Farm` 正式核心统一推进，并由 `FarmM1` 编排层接入运行时，不允许每块田各自维护一个 Update；
- M1 不出现 Awake、FixedUpdate、LateUpdate、OnEnable、OnDisable、OnDestroy 的可编辑槽。

### 3.7 正式核心与里程碑编排命名冻结

- 跨里程碑复用的农场领域模型和纯逻辑统一命名为 `Farm`，正式 Runtime 程序集为 `Game.Farm.Runtime`，根命名空间为 `Game.Farm`；
- `FarmPlotState`、`FarmProgressState`、`FarmInstruction`、`FarmOperationResult`、注册表、Runner、快照、停止和重置等长期业务核心不携带 `M1` 后缀；
- `FarmM1` 只用于 Milestone 1 专属的玩法编排、场景绑定、UI、Guide、完成条件、配置资产和存档适配，不作为通用农场核心的名称；
- P2 只创建并验证 `Farm` 正式核心；需要 Unity 场景或 M1 生命周期接入的 `FarmM1` 编排代码留到对应后续阶段；
- P1 `DragInputSpike` 继续保持原型隔离，不依赖 `Game.Farm.Runtime`，也不被正式核心引用。

### 3.8 Gameplay Module 生命周期与 EUI 正式资源协作冻结

- `FarmM1Module` 是 `ModulePhase.Gameplay` 的业务模块：启动扫描时只负责发现和构造，进入 Gameplay Phase 时执行 `OnInit`，退出 Gameplay Phase 时执行 `OnDestroy`；不得依赖场景中某个 MonoBehaviour 的 `Awake` 代替模块启动；
- P1 使用的场景内 `DragInputSpikeSceneBinding.Awake` 和独立 uGUI 验证界面只服务拖拽技术刺探，继续原样保留，不复制、不迁移为正式 FarmM1 UI；
- 正式 FarmM1 UI 必须接入现有 EUI 系统，以 `EUIGamePlayPage` 为页面壳，不在 GameplayScene 中另建一套由 `Awake` 主导的正式 MonoBehaviour UI；
- 每批正式 UI 开工前，先由程序侧输出 EUI 制作清单，至少写清页面/组件名称、层级、控件类型、绑定字段名、交互事件、初始状态和必要的动态列表；
- 按 2026-09-12 用户明确授权，由代理备份后制作必要正式 Prefab、调用项目 UI 中心、按需生成 Binding 并读取真实结果后接用户逻辑；无需用户逐个制作或逐项批准。既有绑定结构不变时无需重生成；
- 程序侧读取实际生成结果后，只在生成文件允许的用户区或独立用户 partial 中补全业务逻辑，不手改 `[EmberManaged]` 区块，不伪造绑定字段，不绕过 EUI 生成流程；
- `FarmM1Module`、EUI 页面壳、FarmM1 工作台和场景表现通过显式引用或业务事件协作，禁止使用 `GameObject.Find`、`FindObjectOfType` 或静态全局状态补接依赖。

---

## 4. 范围与非目标

### 4.1 本次必须实现

- 2.5D 固定视角 Primitive 农场；
- 场景物体点击和面板打开；
- 3D 无人机拖到 `drones[0]`；
- 方法卡片拖到 Start / Update；
- 有参指令的参数选择；
- 显示真实 C# 调用形态；
- 结构化指令执行；
- 运行、停止、重置、0.5x/1x/2x；
- 当前指令高亮和执行计数；
- 无人机移动、收获、补种、浇水表现；
- 两种作物的生长、收获和自动结算；
- HUD、世界状态、事件日志；
- 六步新手引导；
- M1 完成和最小进度持久化；
- EditMode、PlayMode、人工学习验证。

### 4.2 明确不做

- 手写代码、DSL、Lexer、Parser、AST、Roslyn；
- 语法高亮、自动补全、断点、变量监视；
- Awake 等其他生命周期；
- 自驱模式和第二架无人机；
- 科技树、正式仓库、市场、制造和加工链；
- 天气、电量消耗、失败惩罚；
- 自由相机和移动端输入；
- 正式 Low-poly 美术、音乐和完整音效；
- 多语言、账号、云存档和商业化。

### 4.3 防止范围蔓延的判断

新增需求只有满足以下任一条件才进入 M1：

1. 没有它就无法完成核心交互闭环；
2. 没有它会使代码显示、执行、场景反馈或数据不一致；
3. 没有它无法验证 Start / Update 的学习目标。

其他内容全部记录到 M2 Backlog，不在 M1 顺手实现。

---

## 5. 玩家完整流程

### 5.1 步骤 0：进入农场

初始可见内容：

- 主控中心；
- 悬浮待命的无人机 A；
- 已成熟的小麦田 `field_1`；
- 已成熟的胡萝卜田 `field_2`；
- 水井；
- 锁定的第三块田；
- HUD、简短欢迎提示和折叠状态的日志区。

目标：玩家 30 秒内理解“点击物体看面板，把无人机拖进主控中心”。

### 5.2 步骤 1：建立引用

1. 玩家点击主控中心，打开主控面板；
2. 玩家按住场景中的无人机；
3. 出现半透明拖拽影子，`drones[0]` 高亮；
4. 松开后槽位显示无人机 A 和绿色成功状态；
5. 日志记录 `drones[0] = 无人机-A`；
6. 引导推进到 Start。

失败反馈：

- 拖到非字段区：影子回弹，不改变数据；
- 拖错对象：槽位红色闪烁并说明只接受 Drone；
- 同一无人机重复放置：移动引用，不产生重复引用。

### 5.3 步骤 2：认识 Start

1. 打开无人机面板；
2. 把 ReportStatus 拖到 Start；
3. 代码槽显示对应调用；
4. 点击运行；
5. Start 计数变为 1，无人机闪绿灯并报告状态；
6. Update 为空，不发生持续行为。

### 5.4 步骤 3：认识 Update

1. 停止运行；
2. 把 ReportStatus 拖到 Update；
3. 再次运行；
4. Start 仍只执行一次；
5. Update 计数持续增长；
6. 相同状态日志合并显示次数，避免刷屏。

### 5.5 步骤 4：单田修正

1. 清理 Update 中的 ReportStatus；
2. 加入 MoveTo(field_1)；
3. 加入 Harvest(field_1, wheat)；
4. 运行后首次成功，之后出现未成熟/空田结果；
5. 玩家看到每轮重复 MoveTo；
6. 玩家停止，把 MoveTo(field_1) 移到 Start；
7. 再次运行，确认一次性准备动作与持续动作的差别。

引导只提出观察问题，不直接告诉玩家移动哪一行。

### 5.6 步骤 5：双田调度

第二块田正式加入任务。引导先让玩家点击一次“重置练习”，恢复两块初始成熟田；玩家已经编辑的指令保留。随后玩家发现：

- 一次在 Start 飞到 field_1，无法覆盖持续的两田往返；
- 无人机收 field_2 后停在 field_2；
- 下一轮要重新回到 field_1；
- 因此两次 MoveTo 都属于持续调度，需要位于 Update。

正确的最终指令顺序是：

1. MoveTo(field_1)
2. Harvest(field_1, wheat)
3. Plant(field_1, wheat)
4. MoveTo(field_2)
5. Harvest(field_2, carrot)
6. Plant(field_2, carrot)

Start 保留 ReportStatus 或保持为空，不再承担固定到 field_1 的移动。

### 5.7 步骤 6：形成循环并完成 M1

- 两块田成功收获后自动补种；
- 生长中执行 Harvest 返回 Growing；
- 生长中执行 Plant 返回 Occupied；
- 警告按结果和目标合并计数；
- 小麦和胡萝卜至少各完成两次成功收获；
- 玩家金币达到或超过 15g；
- 显示 M1 完成反馈；
- 突出第三块锁定田、水井和自驱开关，但不真正解锁 M2 功能。

---

## 6. 运行时规则

### 6.1 田地状态机

```text
Empty --Plant--> Growing --倒计时--> Ready --Harvest--> Empty
```

约束：

- Growing 期间不可覆盖播种；
- Ready 不会枯萎；
- Harvest 必须满足目标存在、无人机到位、作物成熟、作物类型匹配；
- 失败不改变田地数据；
- 只有 Success 触发产量、金币、粒子和飘字。

### 6.2 操作结果枚举

| 方法 | 主要结果 |
|---|---|
| MoveTo | Success / TargetNotFound / AlreadyThere |
| Harvest | Success / TargetNotFound / DroneNotInPosition / Empty / Growing / WrongCrop |
| Plant | Success / TargetNotFound / Occupied / CropLocked |
| Water | Success / TargetNotFound / AlreadyWet |
| ReportStatus | Success / ReceiverMissing |

所有结果必须统一驱动：

- 数据是否变化；
- 场景动画是否播放；
- HUD 是否更新；
- 日志颜色和文案；
- 引导是否推进。

禁止分别在 UI、场景和数据层再次猜测结果。

### 6.3 指令模型

每条指令至少包含：

- 接收者槽位；
- 方法稳定 ID；
- 目标对象稳定 ID；
- 作物稳定 ID；
- 所属生命周期槽；
- 排序位置。

显示文本从上述数据计算；执行器也读取同一份数据。M1 不解析显示文本。

这样可以保证：

- UI 显示和行为不会漂移；
- 指令可测试、可复制、可排序；
- M2 的文本解析器可以输出同一种指令数据；
- 后续需要存储代码槽时不依赖不可序列化的闭包。

### 6.4 教学生命周期 Runner

运行规则：

1. 点击运行时验证引用和指令参数；
2. 对 Start / Update 指令列表建立不可变快照；
3. UI 进入运行态，代码槽锁定；
4. Start 中所有指令顺序执行一次；
5. Update 每轮按顺序执行全部指令；
6. 单个动作完成后再进入下一条，避免视觉和逻辑错序；
7. 一轮目标周期为 1 个缩放后秒；
8. 动作总时间不足一秒时等待剩余时间；
9. 动作总时间超过一秒时不重入、不追帧，完成后再开始下一轮；
10. 停止后解除 UI 锁定。

速度：

| 档位 | Time Scale | 目标用途 |
|---|---:|---|
| 慢速 | 0.5 | 观察每条行为 |
| 标准 | 1.0 | 默认教学节奏 |
| 快速 | 2.0 | 跳过生长等待 |

所有动作动画、作物计时和 Runner 周期使用同一时间尺度。退出 Gameplay 或发生异常时必须恢复 1.0。

### 6.5 运行、停止和重置

| 操作 | 指令 | 世界状态 | 累计进度 | 用途 |
|---|---|---|---|---|
| 运行 | 快照并锁定 | 继续变化 | 继续累积 | 执行当前方案 |
| 停止 | 保留并解锁 | 保留当前状态 | 保留 | 修改指令后继续观察 |
| 重置练习 | 保留玩家编辑的指令 | 恢复教学检查点 | 回滚到检查点 | 可重复验证，不利用重置重复刷奖励 |
| 清空指令 | 清空指定槽 | 不变化 | 不变化 | 重新组装 |

重置必须是独立按钮，不能把“停止”和“回滚世界”混成同一行为。

### 6.6 日志合并

日志条目的合并 Key 为：

```text
结果码 + 接收者 ID + 目标 ID + 作物 ID
```

同一 Key 在短时间内再次出现时更新已有行的次数和最后时间，不新增无限日志。成功结果不折叠，保证每次产出清晰可见。

---

## 7. UI 与交互布局

### 7.1 默认布局

```text
┌──────────────────────────────────────────────────────────────┐
│ HUD：累计产量 / 金币                  运行 停止 重置 倍速     │
├───────────────────────────────┬──────────────────────────────┤
│                               │ 主控中心：引用槽 + Start     │
│                               │              + Update        │
│      2.5D 农场场景             ├──────────────────────────────┤
│                               │ 上下文面板：无人机/田地/水井  │
│                               │ 无人机状态下显示方法卡片       │
├───────────────────────────────┴──────────────────────────────┤
│ 事件日志（可折叠，可滚动）                                   │
└──────────────────────────────────────────────────────────────┘
```

### 7.2 面板原则

- 主控中心面板在教学期常驻；
- 上下文面板一次显示一个对象，减少四面板拥挤；
- 无人机方法卡片和主控代码槽必须能同时看到；
- 参数弹窗不遮住目标代码槽；
- 运行时所有编辑入口灰化并显示停止提示；
- 场景区域至少保留屏幕宽度的 50%；
- 日志默认只占较小高度，可展开查看详情。

### 7.3 3D 对象拖到 UI

实现目标：使用同一个 EventSystem，把玩法相机的 PhysicsRaycaster 与 EUI Canvas 的 GraphicRaycaster 串成一次完整拖拽。

交互要求：

- 拖动的是 UI Ghost，不直接移动 3D 无人机；
- 有效目标实时高亮；
- 松开时由目标槽决定是否接受；
- 取消时 Ghost 回弹或淡出；
- Pointer 位于 UI 时不能触发场景相机输入；
- M1 禁用 PlayerControlModule，避免左键竞争。

### 7.4 方法卡片拖拽

- 卡片按下后显示方法名、签名和图标；
- Start / Update 均可接受；
- 有参数的方法松开后打开参数弹窗；
- 无参数方法直接生成指令；
- 未建立接收者引用时拒绝添加并引导先完成 drones[0]；
- 运行中拒绝拖入、删除、排序和修改参数。

---

## 8. 代码与资源职责规划

以下是计划结构，不要求机械照搬文件名；实现前如调整，需要保持职责边界。

### 8.1 运行时业务核心与 M1 编排

#### 8.1.1 `Farm` 正式核心

建议目录：`Assets/Game/Module/Farm/Runtime/`

| 类型/文件 | 职责 |
|---|---|
| `FarmSessionState` | 聚合本轮农场状态、运行状态和累计进度 |
| `FarmClock` | 统一处理作物时间和确定性推进 |
| `FarmPlotState` | 纯数据田地状态机 |
| `FarmProgressState` | 累计产量和金币，不包含具体里程碑完成条件 |
| `FarmInstruction` | 结构化指令数据 |
| `FarmInstructionList` | Start / Update 两个有序列表 |
| `FarmInstructionExecutor` | 验证并顺序执行指令 |
| `FarmLifecycleRunner` | Start 一次、Update 循环、停止和快照 |
| `FarmObjectRegistry` | 稳定 ID 到运行时对象的显式注册表 |
| `FarmOperationResult` | 所有操作结果码和结果数据 |

建立 `Game.Farm.Runtime.asmdef`。P2 的纯数据核心不引用 P1 Spike、场景、UI 或 M1 表现代码；后续表现层只能消费该程序集，不能把 Unity 场景依赖反向带入核心。

#### 8.1.2 `FarmM1` 里程碑编排

建议目录：`Assets/Game/Module/FarmM1/Runtime/`

| 类型/文件 | 职责 |
|---|---|
| `FarmM1Module` | Gameplay Phase 入口、创建 M1 会话、绑定场景、退出清理 |
| `FarmM1Session` | 使用 `Game.Farm.Runtime` 组装 M1 的双田教学检查点 |
| `FarmM1CompletionState` | M1 专属完成条件与完成状态 |
| `FarmM1Events` | UI、场景、引导使用的业务事件定义 |
| `FarmM1SaveAdapter` | 与 PlayerPrefsModule 的最小持久化适配 |

`FarmM1` 编排程序集在后续实际需要场景接入时再建立，并单向引用 `Game.Farm.Runtime` 及所需 Ember Runtime；不得让 `Game.Farm.Runtime` 反向引用 `FarmM1`、Unity UI 或 Cinemachine。

`FarmM1Module` 固定标记为 `[EmberModule(ModulePhase.Gameplay)]`。P2 不创建或启用该模块；后续接入时由 Gameplay Phase 驱动其 `OnInit` / `OnDestroy`，场景 `Awake` 只允许完成显式 SceneBinding 握手，不拥有模块生命周期或另一份业务状态。

### 8.2 场景表现

建议目录：`Assets/Game/Module/FarmM1/Scene/`

| 类型/文件 | 职责 |
|---|---|
| `FarmM1SceneBinding` | Inspector 显式注入相机、无人机、田地、水井和特效引用 |
| `FarmInteractable` | 统一点击、选中和拖拽语义 |
| `FarmControlCenterView` | 主控中心选中反馈和场景表现 |
| `FarmDroneView` | 移动、悬浮、指示灯和动作反馈 |
| `FarmPlotView` | 空地/生长/成熟/湿润视觉状态 |
| `FarmWellView` | 水井只读状态和预告反馈 |
| `FarmLockedPlotView` | 第三块田锁定表现 |
| `FarmWorldFeedback` | 飘字、粒子、问号气泡等一次性反馈 |

场景组件只呈现状态，不直接结算金币，不自行判断引导完成，也不维护另一份农场规则。

### 8.3 数据配置

正式数值由项目 CSV 提供，经 Ember.Table 生成 ETBL 与强类型 Binding/Catalog，再由 `FarmTableAdapter` 转换为领域配置。旧 `Crop_Wheat/Crop_Carrot` ScriptableObject 方案不在 P2 实施。

| 文件 | 内容 |
|---|---|
| `Assets/GameResource/TableSources/farm_crops.etable.csv` | id、display_name、growth_seconds、yield_amount、unit_price、unlocked |
| `Assets/GameResource/TableSources/farm_rules.etable.csv` | id、wet_growth_multiplier、wet_duration_seconds、update_interval_seconds |
| `Assets/Game/Table/Rows/` | 不可变 CropRow / FarmRulesRow |
| `Assets/Game/Table/Definitions/` | 两张 Required EmberTableDefinition |
| `Assets/Game/Table/Adapters/` | 项目 Adapter，完整转换后原子发布配置 |

小麦仍为 30 秒、产量 3、单价 2；胡萝卜仍为 20 秒、产量 2、单价 3。湿润倍率 1.1；湿润持续时间本轮取 **10 秒**（原策划未指定，为可调整初值），Update 目标间隔 1 秒，均从规则 CSV 读取。重复 Water 刷新持续时间，不叠加倍率。

`Game.Farm.Runtime` 仅引用 BCL，不依赖 Ember、Table、Resources、Unity、P1 或场景。`Game.Farm.Table.Runtime` 单向引用正式核心及 Ember.Table.Runtime；`GameTableModule` 是 Global 基础设施，负责配置发布，不创建 FarmM1Module。领域配置及 Row 不可变；实例 Adapter 校验整批后才替换旧有效配置。

Schema/CSV 类型校验使用配置表中心；数值范围与规则行唯一性补充在 `FarmTableValidation`、项目中心扩展校验和 Row 构造器中。生成器不提供自定义产品范围校验钩子，因此编辑器全量校验之外还需执行项目语义校验。禁止手改 Binding、Catalog、Manifest 和 ETBL。

后续 M1 UI、Guide、完成条件和表现配置仍留到对应阶段。

### 8.4 UI

建议资源目录：`Assets/GameResource/Resources/UI/Module/FarmM1/`

建议逻辑目录：`Assets/Game/UI/Runtime/Module/FarmM1/`

| UI 单元 | 职责 |
|---|---|
| `FarmM1Workspace` | 整体布局和区域管理 |
| `ControlCenterPanel` | 引用槽、Start/Update 槽、运行控制 |
| `DroneInspectorPanel` | 无人机只读字段、外驱/自驱预告、方法卡片 |
| `PlotInspectorPanel` | 作物、状态、倒计时、产量和价格 |
| `WellInspectorPanel` | 水位和 M2 预告 |
| `FarmParameterPopup` | plotName / cropType 参数选择 |
| `FarmInstructionItem` | 单条指令文本、排序、删除、执行高亮 |
| `FarmDragGhost` | 两类拖拽共用视觉影子 |
| `FarmHud` | 累计小麦、胡萝卜、金币、当前速度 |
| `FarmEventLog` | 分级日志、合并次数、自动滚动 |

现有 `EUIGamePlayPage` 继续负责页面生命周期、设置和返回。FarmM1 连接写在其用户区或新增用户 partial 文件，不写进 `[EmberManaged]` 区块。

正式 UI 资源采用以下固定协作顺序：

1. 程序侧先提交 EUI 制作清单，不直接用脚本或场景 `Awake` 临时搭建正式页面；
2. 按用户当前授权由代理使用项目ember-eui-build技能，先备份再调用UI中心调整必要正式Prefab，绑定结构变化时执行生成；无需逐项UI审批；
3. 程序侧审阅生成后的实际类型、字段和层级，只在用户区或用户 partial 中补全事件订阅、状态刷新、拖拽转发和模块连接；
4. 绑定结构需要变化时先更新清单，按上述授权修改资源并重新生成，再读取真实结果补逻辑；禁止直接手改.Binding.cs或EmberManaged掩盖不一致。

EUI 制作清单至少包含：资源路径与类型、根节点和主要层级、控件名称与组件类型、需要生成的绑定字段、按钮/拖拽/列表事件、默认显隐与交互状态、运行期锁定状态、分辨率与锚点要求。

### 8.5 SceneUI

在现有业务 SceneUI 模块上增加 FarmM1 View：

- 田地状态：Static；
- 锁定田提示：Static；
- 水井提示：Static；
- 无人机状态：Dynamic；
- 倒计时与成熟标记由业务事件更新内容；
- 不为每块田创建独立 Canvas。

如果 P1 证明当前 SceneUI 扩展成本明显超出收益，允许降级为少量 World Space UI，但必须在本文风险记录中说明，并保证后续可替换。

### 8.6 测试

建议目录：

- `Assets/Game/Tests/EditMode/Farm/`
- `Assets/Game/Tests/PlayMode/FarmM1/`

P2 EditMode 测试程序集显式引用 `Game.Farm.Runtime`；后续 FarmM1 PlayMode 测试引用 M1 编排程序集及 `Game.Farm.Runtime`。两类测试均不依赖 docs 下的任何参考代码。

---

## 9. 分阶段执行清单

### P0：设计与工程基线冻结（2h）

#### 任务

- [x] P0-01 将本文登记为 MVP1 权威执行文档；
- [x] P0-02 修正资源文档中 M1“一块田”的旧描述；
- [x] P0-03 修正技术评估中的 Awake/三个槽旧描述；
- [x] P0-04 修正 MVP 文档最终双田指令顺序；
- [x] P0-05 明确累计产量与自动结算金币语义；
- [x] P0-06 明确停止和重置的区别；
- [x] P0-07 明确 Water 不叠加；
- [x] P0-08 建立 M2 Backlog，接收所有非 M1 需求；
- [x] P0-09 记录当前 Unity / URP / Ember 版本；
- [x] P0-10 确认不改 UnityFarm PackageCache。

#### Gate P0

- 策划、程序和测试使用同一份对象、数值、指令和生命周期定义；
- 没有一田/两田、两槽/三槽、库存/累计产量的歧义；
- 最终双田循环在纸面推演中可连续运行。

**完成记录（2026-09-08）**：P0 已通过。同步文件包括 `MVP里程碑-Milestone-1.md`、`游戏内容设计-资源与成长体系.md`、`技术评估-维度选择与MVP难度.md`、`玩家学习路线图-技术清单.md`、`设计-外驱与自驱-MonoBehaviour教学路线.md`、`游戏策划文档-GDD.md`，并新增 `M2-Backlog.md`。

### P1：拖拽与输入技术刺探（4h）

#### 任务

- [x] P1-01 创建独立验证场景或隔离验证区；
- [x] P1-02 在玩法相机增加 PhysicsRaycaster；
- [x] P1-03 验证当前 EventSystem 同时处理 Physics 和 Graphic Raycast；
- [x] P1-04 实现只拖 Ghost、不移动 3D 对象的验证；
- [x] P1-05 实现 uGUI 字段槽接受 Drone；
- [x] P1-06 实现 uGUI 方法卡片到代码槽；
- [x] P1-07 验证取消、非法目标、回弹和目标高亮；
- [x] P1-08 禁用 PlayerControl 后验证左键无竞争；
- [x] P1-09 验证不同分辨率与 Canvas Scale；
- [x] P1-10 记录刺探结论，再决定是否进入正式 UI。

#### Gate P1

- 两种拖拽各连续成功 20 次；
- 1920×1080 与 2560×1440 坐标一致；
- UI 上开始拖拽不会触发场景操作；
- 3D 上开始拖拽能正确落入 UI；
- 没有双 EventSystem 或双输入模块冲突。

**执行记录（2026-09-09，P1 Gate 通过）**：已在 `Assets/Game/Module/DragInputSpike/` 落盘隔离原型、Gameplay Phase 的 `DragInputSpikeModule`、`DragInputSpikeSceneBinding`、验证区构建器与有界自动检查，并新增 `MVP1-P1-拖拽技术刺探报告.md`。Play Mode 自动检查为 PASS 21 / FAIL 1：两类拖拽分别 20/20，单 EventSystem/Input Module、Physics/Graphic Raycast、Ghost-only、目标高亮、非法拒绝、取消回弹、UI 不穿透与 PlayerControl 禁用均通过；唯一失败为 Unity Editor 不执行运行时 `Screen.SetResolution`。用户随后手动切换 1920×1080 与 2560×1440，EmberUI 日志确认实际变化，布局与拖拽表现一致，因此以人工补验覆盖该环境限制，P1-01～P1-10 全部通过。本轮停在 P1，不进入 P2。

### P2：纯数据核心与 EditMode 测试（8h）

本阶段实现的是跨里程碑复用的 `Farm` 正式核心；`FarmM1` 仅作为后续 Milestone 1 场景、UI、Guide 和完成流程的编排名称。

#### 任务

- [x] P2-01 创建 `Game.Farm.Runtime` 正式核心程序集；
- [x] P2-02 定义稳定 ID 和配置数据；
- [x] P2-03 实现田地状态机；
- [x] P2-04 实现累计产量和金币结算；
- [x] P2-05 实现湿润固定加速与刷新；
- [x] P2-06 实现对象注册表；
- [x] P2-07 实现结构化指令；
- [x] P2-08 实现显示文本生成；
- [x] P2-09 实现指令参数验证；
- [x] P2-10 实现统一操作结果；
- [x] P2-11 实现 Start/Update Runner 的纯逻辑部分；
- [x] P2-12 实现运行快照、停止和重置模型；
- [x] P2-13 编写核心 EditMode 测试。

#### Gate P2

**通过（2026-09-10，用户手动验收）**：框架 0.12.2 修复编码问题后，UnityFarm 已升级并由用户确认测试全部通过。现有测试清单为 74 项（核心 58、Table 16）；本轮未提供新 XML，来源为用户确认，不记为 MCP 自动执行。

- 不加载场景即可跑通完整田地周期；
- 错作物、空田、未成熟、位置错误均不修改数据；
- 显示文本和执行参数来自同一条指令；
- Water 连续调用不会叠加到 10% 以上；
- Start 每次 Run 恰好一次；
- Update 不重入；
- 重置恢复检查点且不重复刷奖励。

### P3：GameplayScene 垂直切片（6h）

#### 任务

- [x] P3-01 备份并清理 GameplayScene 演示对象；
- [x] P3-02 保留相机注册、主光源、框架必要引用；
- [x] P3-03 固定 Cinemachine 模板正交视角（35.264,45,0 / Size 10）；
- [x] P3-04 关闭 PlayerControlModule 或解绑其输入；
- [x] P3-05 创建 10×10 农场地面和基础围栏；
- [x] P3-06 创建主控中心 Primitive；
- [x] P3-07 创建无人机 A Primitive 和 Collider；
- [x] P3-08 创建 field_1、field_2；
- [x] P3-09 创建第三块锁定田；
- [x] P3-10 创建水井；
- [x] P3-11 建立 FarmM1SceneBinding 显式引用；
- [x] P3-12 接入 SceneUI 标记（正式文字显示与字体修复经用户手动验收通过）；
- [x] P3-13 验证对象点击、选中和场景反馈。

**最终收口记录（2026-09-11）**：用户在字体修复与 P3 验收步骤后确认“这个问题解决了，并且运行通过了，测试通过，可以收口了吗”；据此 P3-01～P3-13 完成，Gate P3 按用户手动验收通过。最新 Play Mode 接线采样 `wiring-20260911-181616-255.md` 失败项 0。消费端 manifest、lock 与解析包均为 0.12.5，提交 `df4a08fea622df985990f37c4978c385e7052e3d`。证据边界见 [最终手动验收记录](validation/P3/manual-gate-20260911.md)；不是本会话 MCP 自动验证。

#### Gate P3

**通过（2026-09-11，用户手动验收）：接线记录与用户最终运行、测试通过确认作为阶段收口依据。没有本会话 MCP 自动编译/测试结果；不新增未提供的测试数量、XML、截图或逐项操作记录。**

- 从 FrameworkScene 启动能正常进入农场；
- 画面内所有 M1 对象均可见且无遮挡；
- 无 Missing Script、Missing Prefab 或空绑定；
- 相机无法被玩家移动；
- SceneUI 标记与对象位置一致；
- 离开再进入场景不会重复注册。

### P4：玩法工作台与两类拖拽（10h）

#### 开工协作前置

- 程序侧先提供本阶段完整 EUI 制作清单；
- 按最新授权由程序使用项目skill制作EUI与Binding，用户按需调整美术；实际资源生成后再补用户逻辑（已完成）；
- 在上述前置完成前，不用 P1 场景 uGUI 或临时 `Awake` MonoBehaviour 代替正式资源，也不开始编写依赖虚构绑定字段的业务逻辑。

#### 任务

- [x] P4-01 调整 EUIGamePlayPage 为透明玩法 UI 壳（复用 P3 已停用 BgImage，2026-09-11 磁盘核对；不覆盖用户资源）；
- [x] P4-02 创建 FarmM1Workspace；
- [x] P4-03 创建主控中心引用槽；
- [x] P4-04 创建 Start/Update 代码槽；
- [x] P4-05 创建无人机状态面板；
- [x] P4-06 创建五张方法卡片；
- [x] P4-07 创建田地和水井只读面板；
- [x] P4-08 创建参数选择弹窗；
- [x] P4-09 创建指令行控件；
- [x] P4-10 支持删除、排序和跨槽移动；
- [x] P4-11 接入 3D Drone → 字段槽；
- [x] P4-12 接入方法卡片 → 生命周期槽；
- [x] P4-13 建立运行期编辑锁定；
- [x] P4-14 创建 HUD 和事件日志；
- [x] P4-15 程序使用项目 skill 调用 UI 中心制作正式资源并生成 Binding（2026-09-11 用户确认成功，ui-generation.json 实际记录七个 Item 和宿主）；用户负责后续美术调整；
- [x] P4-16 程序侧基于实际生成文件补全逻辑，只写用户区或用户 partial，不修改 EmberManaged 区块。

#### Gate P4

**通过（2026-09-11，用户手动验收）。** 用户先确认测试通过并指出唯一方法卡文字问题，修复后确认“没问题了，是否可以收口”。实际修复报告为prefab-repaired、Binding保持不变；据此完成P4-01～P4-16。没有本会话MCP自动编译/测试结果，不新增未提供的测试数量、XML、分辨率截图或逐项操作记录。详见[最终手动验收记录](validation/P4/manual-gate-20260911.md)与[P4报告](MVP1-P4-玩法工作台与拖拽报告.md)。

- 不通过 Inspector 手动操作即可完成整个编排流程；
- 空引用不会进入参数候选；
- 参数弹窗只显示场景中有效对象和已解锁作物；
- 代码行顺序和列表顺序一致；
- 运行中无法修改；
- UI 在两种目标分辨率下不遮住关键场景对象。
- 正式工作台由 EUI 页面生命周期管理，GameplayScene 中不存在替代它的 `Awake` 驱动临时 UI。

### P5：执行、动作和反馈闭环（10h）

**最终收口（2026-09-12）**：同一个 P2 Runner 已接正式工作台、可取消的动作等待、场景反馈与控制。用户在编译确认后按文档测试，并明确反馈“按照文档测试通过，可以收口”；据此勾选 P5-01～P5-16，Gate P5 按用户手动验收通过。详见 [最终记录](validation/P5/manual-gate-20260912.md)与[P5 报告](MVP1-P5-执行动作与反馈报告.md)。不是代理执行的 MCP 结果，不补造测试数量、XML 或实测延迟。

#### 任务

- [x] P5-01 把 UI 指令列表接入 Runner；
- [x] P5-02 建立动作完成等待协议；
- [x] P5-03 实现 ReportStatus 反馈；
- [x] P5-04 实现 Drone MoveTo；
- [x] P5-05 实现 Harvest 前提校验；
- [x] P5-06 实现 Harvest 成功反馈；
- [x] P5-07 实现 Plant 和生长视觉；
- [x] P5-08 实现 Water 湿润效果；
- [x] P5-09 实现当前指令高亮；
- [x] P5-10 实现 Start/Update 计数；
- [x] P5-11 实现日志结果分层和 Key 合并；
- [x] P5-12 实现 0.5x/1x/2x；
- [x] P5-13 实现停止和重置；
- [x] P5-14 跑通单田修正流程；
- [x] P5-15 跑通正确双田最终流程；
- [x] P5-16 验证 Time Scale 在所有退出路径恢复。

#### Gate P5

**通过（2026-09-12，用户按文档手动验收）。** 以下条件按用户整体确认收口；逐项测量和自动测试统计未单独提供，现有短采样也不作为完整双田周期或低于 200ms 的独立证明。证据边界见[最终记录](validation/P5/manual-gate-20260912.md)。

- 运行反馈延迟小于 200ms；
- 动画完成顺序与指令顺序一致；
- 最终双田方案连续运行三个生长周期；
- 两种作物都持续增加；
- 只有 Success 增加数据和播放奖励效果；
- 日志不会无限刷屏；
- 快速模式同时加速生长与动作；
- 停止、重置和重新运行没有残留协程。

### P6：引导、保存与产品化收口（6h）

#### 任务

- [x] P6-01 开启 GuideModule；
- [x] P6-02 创建 FarmM1GuideConfig；
- [x] P6-03 定义引用建立、指令加入、运行、修正等自定义事件；
- [x] P6-04 配置步骤 0～6；
- [x] P6-05 引导只提示目标，不自动修正玩家代码；
- [x] P6-06 保存 M1 完成状态；
- [x] P6-07 保存累计产量和金币；
- [x] P6-08 定义首次进入与已完成再次进入的差异；
- [x] P6-09 改主菜单品牌与版本；
- [x] P6-10 将 GMPage 限制到开发模式；
- [x] P6-11 展示水井、锁定田和自驱开关预告；
- [x] P6-12 验证 Main / Gameplay / Settings 往返。

#### Gate P6

**通过（2026-09-12，用户手动验收）。** 用户先确认运行正常、仅下拉框显示需修复，随后明确确认“确认，收口吧”。按整体手动确认收口，不补造逐项运行或自动测试证据；见[最终记录](validation/P6/manual-gate-20260912.md)。

- 新存档能完整走引导；
- 中途退出后不会进入无法继续的半状态；
- 已完成玩家可以跳过强制引导；
- 完成后金币达到第三块田预告门槛；
- 正式测试画面没有 Ember Demo 品牌和常驻 GM 调试 UI。

### P7：测试、学习验证与文档同步（8h）

#### 任务

- [ ] P7-01 补全 EditMode 测试；
- [ ] P7-02 编写核心 PlayMode 测试；
- [ ] P7-03 做空引用和错误配置检查；
- [ ] P7-04 做场景重复进入检查；
- [ ] P7-05 做运行/停止/重置压力检查；
- [ ] P7-06 做两档分辨率检查；
- [ ] P7-07 做三个生长周期稳定性检查；
- [ ] P7-08 邀请至少 3 名未看策划案的测试者；
- [ ] P7-09 记录首次有效拖拽耗时；
- [ ] P7-10 记录能否解释 Start/Update；
- [ ] P7-11 记录能否独立修正 MoveTo；
- [ ] P7-12 根据测试结果只修 P0/P1 问题；
- [x] P7-13 同步 GDD、资源文档、学习路线中的旧口径（2026-09-12文档与源码静态核对，不代表运行通过）；
- [x] P7-14 建立 M2 开工输入清单（M2-Backlog第8节；数据待取得，不启动M2）。

P7实施记录：新增测试、存档保护、采样入口和真人材料见[P7报告](MVP1-P7-测试学习验证与文档同步报告.md)。P7-01/02源码已补但尚未在Unity验证，01～12保留未勾选。全部矩阵和手动入口见[validation/P7](validation/P7/README.md)。

#### Gate P7 / MVP1 Definition of Done

**当前未通过。Unity编译/自动测试、本轮技术回归及三人真人学习数据均待取得；不沿用P0～P6历史确认代替本轮结果。**

- 全部 P0 功能验收通过；
- 全部自动测试通过；
- Unity 编译无错误；
- 从 FrameworkScene 正常启动和退出；
- 3 名测试者中至少 2 名在 30 秒内完成第一次引用拖拽；
- 3 名测试者都能解释 Start 一次、Update 重复；
- 至少 2 名测试者能独立完成一次 MoveTo 调整；
- 至少 2 名测试者主动注意到自驱、水井或第三块田预告；
- 没有框架或模板改动混入 UnityFarm 业务提交。

---

## 10. 自动测试矩阵

### 10.1 EditMode

| 编号 | 测试 |
|---|---|
| E-01 | Empty 田地 Plant 后进入 Growing |
| E-02 | Growing 倒计时结束进入 Ready |
| E-03 | Ready Harvest 成功后回到 Empty |
| E-04 | Empty Harvest 返回 Empty 且无数据变化 |
| E-05 | Growing Harvest 返回 Growing |
| E-06 | WrongCrop 不收获、不结算 |
| E-07 | DroneNotInPosition 不收获 |
| E-08 | Occupied 田地不可覆盖 Plant |
| E-09 | Water 固定 +10%，重复调用不叠加 |
| E-10 | 湿润到期恢复正常速度 |
| E-11 | 小麦结算 +3 产量、+6g |
| E-12 | 胡萝卜结算 +2 产量、+6g |
| E-13 | 指令显示文本使用稳定 ID 对应的显示名 |
| E-14 | 指令执行读取与显示相同参数 |
| E-15 | 无效接收者槽拒绝执行 |
| E-16 | Start 每次 Run 只执行一次 |
| E-17 | Update 每轮按固定顺序执行 |
| E-18 | Stop 终止后不再增加 Update 计数 |
| E-19 | 运行快照不受 UI 原列表变化影响 |
| E-20 | Reset 恢复世界和奖励检查点 |
| E-21 | 日志相同 Key 合并，不同目标不误合并 |
| E-22 | 最终双田序列连续三轮位置正确 |

### 10.2 PlayMode

| 编号 | 测试 |
|---|---|
| P-01 | FrameworkScene → GameplayScene 正常 |
| P-02 | FarmM1Module 在 Gameplay Phase 激活和销毁 |
| P-03 | SceneBinding 所有必填引用有效 |
| P-04 | 点击五类场景对象打开正确面板 |
| P-05 | 3D Drone 能拖入 drones[0] |
| P-06 | 非 Drone 不能放入引用槽 |
| P-07 | 方法卡片能放入 Start 和 Update |
| P-08 | 参数弹窗数据源正确 |
| P-09 | 运行中编辑锁定 |
| P-10 | Stop 后恢复编辑 |
| P-11 | 当前行高亮与场景动作一致 |
| P-12 | 田地倒计时与 SceneUI 一致 |
| P-13 | 0.5x/1x/2x 生长和动作同比变化 |
| P-14 | 离开 Gameplay 后 Time Scale 恢复 1 |
| P-15 | 重进 Gameplay 无重复事件和重复 SceneUI |
| P-16 | Settings Push/Pop 后 FarmM1 状态正确 |
| P-17 | 完成状态和金币可持久化 |
| P-18 | 清档后恢复首次引导 |

---

## 11. 人工体验测试脚本

测试者不能先阅读策划案，也不接受口头教学。

观察并记录：

| 指标 | 目标 |
|---|---|
| 首次发现主控中心可点击 | 15 秒内 |
| 首次完成无人机引用拖拽 | 30 秒内 |
| 首次运行后理解发生了什么 | 60 秒内 |
| 能解释 Start / Update | 体验结束前 |
| 能独立移动一条指令 | 是 |
| 能发现双田需要往返 | 是 |
| 主动问到自驱/水井/第三块田 | 至少命中一项 |
| 因等待、日志或面板拥挤产生明显困惑 | 否 |

访谈只问开放问题：

1. 你刚才做了什么？
2. 为什么无人机会动？
3. Start 和 Update 有什么区别？
4. 哪一步让你觉得麻烦？
5. 如果再给你一块田，你会怎么改？
6. 你下一步最想解锁什么？

不使用“你是不是理解了……”之类诱导性问题。

---

## 12. 风险登记

| 风险 | 等级 | 触发信号 | 处理 |
|---|---|---|---|
| 3D→UI 拖拽不稳定 | 高 | 坐标偏移、Drop 丢失 | P1 先刺探，不通过不做正式 UI |
| PlayerControl 抢左键 | 高 | 拖动无人机时相机移动 | M1 禁用该模块输入 |
| 动作和逻辑错序 | 高 | 未到田就收获 | 单指令完成后再执行下一条 |
| 最终双田循环失效 | 高 | 第二轮 field_1 不再产出 | 固定每轮 MoveTo field_1 + field_2 |
| 日志仍刷屏 | 中 | 两田交替警告不断新增 | 按结果/目标 Key 合并 |
| Time Scale 泄漏 | 中 | 返回主界面仍加速 | 所有退出路径 finally 恢复 1 |
| EUI 生成覆盖业务代码 | 中 | 重新绑定后逻辑丢失 | 只写用户区/用户 partial，不写 Managed 区 |
| SceneUI 扩展过重 | 中 | P3 花费明显超预算 | 允许降级 World Space UI，并记录债务 |
| GuideModule 配置过复杂 | 中 | 配置耗时超过手写流程 | 仍用 Custom Event，减少非必要遮罩动画 |
| Primitive 第一印象太差 | 中 | 测试者认为是编辑器测试场 | 统一色板、简单灯光、悬浮和成熟反馈 |
| 文档再次漂移 | 中 | 同一规则多处不同 | 本文作为权威，P7 批量同步旧文档 |
| 过早抽象进 Ember | 高 | 出现“以后也许复用”理由 | 全部先留 UnityFarm，证明复用后另案评估 |

---

## 13. 改动分流与所有权

### 13.1 仅 UnityFarm

以下全部属于产品业务：

- FarmM1 规则、数值和存档；
- 无人机、田地、水井和主控中心；
- GameplayScene 农场布局；
- FarmM1 UI、Guide、SceneUI View；
- 产品品牌、调试入口策略；
- M1 测试和策划文档。

### 13.2 当前不改 Ember 框架

Ember v0.12.1 已提供状态、模块、UI、SceneUI、输入、事件、相机和存储底座。除非实际实现证明存在通用缺陷，否则不修改 `Packages/com.ember`。

### 13.3 当前不改 Ember 模板

FarmM1 是《U农场》专属玩法，不应自动部署到其他新项目。不得把产品场景、作物、UI 或引导保存回 `source3d-2p5d` 模板。

### 13.4 PackageCache 禁令

- 禁止修改 `Library/PackageCache/com.ember@...`；
- 需要查看 API 时只读 PackageCache 或框架仓库；
- 如果发现 Ember 缺陷，在 `ember-unity-framework` 仓库复现、修复、发布，再由 UnityFarm 升级；
- 不允许把 PackageCache 临时试验作为交付结果。

---

## 14. 工时与开发检查点

| 阶段 | 基准工时 |
|---|---:|
| P0 设计冻结 | 2h |
| P1 拖拽刺探 | 4h |
| P2 纯数据核心 | 8h |
| P3 场景切片 | 6h |
| P4 UI 工作台 | 10h |
| P5 执行与反馈 | 10h |
| P6 引导与存档 | 6h |
| P7 QA 与文档 | 8h |
| 基准合计 | 54h |
| 风险缓冲 | 6h |
| 计划总量 | 约 60h / 7～8 个工作日 |

检查点建议：

1. P0 完成：只提交文档冻结；
2. P1 完成：提交独立拖拽验证结论；
3. P2 完成：提交纯数据核心和 EditMode 测试；
4. P3 完成：提交可进入的 Primitive 农场；
5. P4 完成：提交能组装但未完全表现的工作台；
6. P5 完成：提交完整可玩闭环；
7. P6 完成：提交可交给新手的版本；
8. P7 完成：提交 MVP1 候选版本和测试报告。

每个检查点保持单一目标，禁止把框架升级、模板更新或 M2 功能混入。

---

## 15. 开工顺序

确认本文件后，严格按以下顺序开始：

1. 先完成 P0 文档冲突同步；
2. 再完成 P1 3D→uGUI 拖拽刺探；
3. P1 Gate 通过后才创建正式 `Game.Farm.Runtime` 核心程序集；`FarmM1` 编排留到后续对应阶段；
4. 先写纯数据和测试，再连接 Scene/UI；
5. 先跑通单田，再扩展双田；
6. 先保证数据/行为一致，再做动画和引导；
7. 自动测试通过后才找新手测试；
8. 新手测试通过后才宣布 MVP1 完成。

当前阶段：**P0～P6已完成，Gate P6保持用户手动验收通过；P7实施中，测试源码/材料和文档同步已交付，Gate P7未通过，整个MVP1尚未完成。**

## 16. P2 实施记录（2026-09-10）

- 消费端已通过项目中心补齐 source3d-2p5d，活动部署记录由 0.2.7 更新到 0.3.1；父基线 base 0.6.0，历史 base 0.5.5 记录保留。
- 文件核对无模板缺失；相对最新模板的三处内容差异为 PlayerControlModule 与两个现有场景。未覆盖这些差异；PlayerControlModule 仍关闭。
- 用户在本对话明确确认模板编译通过并授权开始 P2。该记录为用户手动验证，不能标记为 Unity MCP 自动验证。
- P2-01～P2-13 已有实现与测试源文件，目录、依赖、语义和文件清单见 [P2 纯数据核心报告](MVP1-P2-纯数据核心报告.md)。
- 新增 Game.Farm.Runtime、Game.Farm.Table.Runtime、Game.Farm.Table.Editor、Game.Farm.Tests.EditMode、Game.Farm.Table.Tests.EditMode。
- 首轮历史结果：用户提供 TestResults_20260909_180842.xml，报告内执行时间为 2026-09-10 08:28:48Z：**实际 74 项，73 通过、1 失败、0 跳过**。核心 58/58；Table 15/16。唯一失败 GeneratedCatalogBindingManifestAndBytes_AreCurrent；这是用户提供的 Unity Test Runner 结果，不是本会话 MCP 执行。
- Binding、Catalog、Manifest 与两个 ETBL 已落盘。首轮的生成 C# BOM 冲突归属“框架升级”，已在独立框架提交 86ef24a 修复并发布 v0.12.2；没有放宽 UnityFarm 的测试断言。
- GameTableModule 已启用，缺少正式表时明确初始化失败；请完成导出后再进入 Play Mode。
- 收口结果：UnityFarm manifest 与 packages-lock 均为 v0.12.2，lock hash 为 86ef24a7dd1bf361f2e0f6c9f9ac99c8ab1ec33f。用户在框架项目测试通过、发布升级后确认“这下测试都通过了”；据此 P2-01～P2-13 完成，P2 Gate 通过。现有 74 项测试按用户确认全部通过，本轮未提供新 XML，不伪造新报告或 MCP 结果。项目中心窗口和单表导出交互未单独取得用户确认，不并入测试通过声明。P3 未开始。

- 本轮静态文件检查：非计划修改的已有 Assets/docs 哈希保持不变；程序集引用可解析，新资源 .meta 配对完整，未发现重复 GUID。此结果不替代 Unity 编译或 EditMode 验证。

## 17. P3 实施记录（2026-09-10，历史过程；最终结论见第 18 节）

- 改动归属仅 UnityFarm；框架、模板、PackageCache、P1 和 P2 核心/生成物均保持原样。
- FarmM1 采用 Gameplay Phase 生命周期与 Inspector 显式握手，沿用 Assembly-CSharp；纯核心 Game.Farm.Runtime 继续仅依赖 BCL。
- 用户已于 2026-09-10 18:37 执行制作器并保存 GameplayScene，提供成功日志；执行前备份为 `docs/backups/P3/build-20260910-183727-533/`，磁盘确认备份存在、FarmM1 根节点和十个非零显式引用已保存。这是用户执行与磁盘核对记录，不是 MCP 验证；尚未完成运行接线、正式文字气泡与 Gate 验收。
- Gameplay 页面 BgImage 实际已停用，保留现状，不提前实施 P4 页面改造。
- 当前 Unity MCP 不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。
- 具体文件、Hierarchy、Inspector、EUI 制作要求和验收步骤见 [P3 报告](MVP1-P3-场景垂直切片报告.md)。

### P3 本次收口补记

- 用户要求恢复 source3d-2p5d 相机构图；最终保存值：世界位置 (-20,20,-20)、旋转 (35.264,45,0)、Orthographic Size 10、Dutch 0，Follow/LookAt 为空，CinemachineFollow 与 PlayerControl 均关闭。
- 场景制作器改为保留已保存的相机位置、角度及 Lens 取景参数，只解除运动驱动；接线检查器同步最终相机基线，并改为检查全画面安全边界。旧左半屏构图要求不再由该检查器证明，后续工作台空间仍需实际布局验收。
- 本次仅修改两份 Editor 脚本与两份文档，没有再次写入场景，没有修改框架、模板、P1/P2、EUI 或生成物；未提交 Git，未进入 P4。
- 已发现的 Play Mode 记录和用户反馈按手动证据记载；本次 MCP 不可用，没有自动编译或回归结果。P3 Gate 仍未通过。
### P3-12 正式文字逻辑接入（2026-09-10）

- 用户完成 Prefab 美术调整与正式 Binding 生成；实际生成字段为 `private TMP_Text Txt_Status`，ControlMap 键为 `Txt_Status`。本次保持 Prefab、字体、图片、布局与 .Binding.cs 不变。
- FarmM1Module 直接使用已有 TryRegisterSceneUI API，Catalog 1002 指向正式 EUIFarmMarkerItem，预热6/池容量8，尺寸读取 Prefab。1001 示例保留。
- 每个对象独立 Binder 持有 P3 初始展示文本，绑定/刷新写入、解绑清空；EUI 用户逻辑关闭/销毁时再次清空。不缓存场景或会话到对象池，不启动执行、生长或奖励。
- 两田显示 Table 配置作物名与核心阶段；无人机读取 LocationId 展示待命；主控、锁定田与水井使用显式场景名称/预告。六个标记维持注册后显示，显示策略未擅自切换为选中才出现。
- 尚无本轮 Unity 编译/运行结果，P3-12 保持未勾选，Gate 未通过，未进入 P4。
## 18. P3 最终验收与阶段收口（2026-09-11）

- P3-01～P3-13 完成，Gate P3 通过；证据来源为用户手动验收与已落盘接线采样，未冒充 MCP 验证。
- 消费端当前 com.ember v0.12.5，lock hash `df4a08fea622df985990f37c4978c385e7052e3d`，解析包版本一致。本轮仅读取依赖状态；没有修改 manifest/lock 或执行升级。
- 字体问题在独立框架任务修复：0.12.3 修复共享二进制被文本换行转换损坏；0.12.4 启用多图集并增加容量回归，当前消费 0.12.5。当前源字体哈希与完整原件一致，多图集开关已启用，用户确认运行问题解决。
- 现有 P2 测试基线为74项（核心58、Table16）；用户本次确认测试通过，未提供新 XML，不伪造本次执行统计。
- 最新接线采样窗口为747×1940，16:9数值是几何计算；两档目标分辨率、场景往返等验收按本轮上下文中的用户整体通过确认收口，没有额外截图/逐项记录，也不把采样当作这些步骤的独立证明。
- 本轮仅更新两份文档、新增手动验收记录并备份旧文档；不改代码、场景、Prefab、美术、生成物、框架或模板，不提交 Git。P1 隔离与 BCL 核心边界不变，未开始 P4/P5。

## 19. P4 独立实现与资源协作（2026-09-11，历史过程；最终结论见第21节）

- 改动仅 UnityFarm。P3 相机、场景、文字资源与字体、P1 隔离原型、P2 核心/74 项既有测试、Table 生成物和依赖版本保持原样；未部署模板或升级包。
- `Game.FarmM1.Authoring` 是 M1 编排专用 BCL 程序集，单向引用 `Game.Farm.Runtime`；持有唯一编辑列表、3 个引用槽和有界编辑日志，使用 P2 的不可变 FarmInstruction、Validator 与 Formatter。没有第二份农场状态/规则。
- 参数采用独立草稿，确认时重新验证接收者、活跃场景对象、核心 Plot 和已解锁作物；取消不落空行。MoveTo 继续采用 P2 当前只支持核心 Plot 的契约，不把水井/锁定田混入候选。
- 删除、排序、跨槽、接收者和参数修改均在业务写入口校验同一执行状态；执行源通过 IFarmM1ExecutionState 接入，生产代码没有假运行开关。本阶段运行、停止、重置和倍速按钮待 P5 接入，不能据此声称完成执行链。
- 正式事件转发组件复用 EventSystem/PhysicsRaycaster/GraphicRaycaster；Ghost 视图只接收真实 EUI Item 引用，不创建 UI 节点。方法卡、已有行的拖拽与无人机起拖已具备协议，实际 Ghost/目标反馈与指针验证待资源接入。
- FarmM1Module 仍由 Gameplay Phase 驱动。页面使用真实已有生命周期用户区与独立 partial 握手；场景/页面先到均可等待，暂停/隐藏取消草稿和拖拽，退出清理引用和订阅。视图 partial 钩子在真实生成 Binding 后补全。
- 新增 `Game.FarmM1.Authoring.Tests.EditMode` 契约测试源码，覆盖候选、事务、顺序、全入口运行锁、失效回调、拖拽取消/拒绝与解绑。不把源码案例数记作执行结果；既有 P2 基线仍为 74 项。
- Unity MCP 当前工具列表不可用，本次未执行 Unity 编译或 EditMode/PlayMode；不使用 dotnet、BatchMode、Editor.log 或等待自动刷新替代。静态证据、手动验证步骤、完整任务状态见 P4 报告。
- 后续用户反馈“没有报错，测试通过，告诉我我接下来要做什么”，据此记录独立代码手动编译无错误、测试通过；未提供执行数量、程序集范围或 XML，不推定这些细节。见[手动验证记录](validation/P4/manual-code-validation-20260911.md)。下一步直接制作正式 EUI。
- 本节为独立代码阶段记录；当前资源和接线状态见第20节。P4-01、15完成，其余等待本轮视图验证；Gate 未通过，严格停止在 P4。


## 20. P4 EUI 自动制作授权与技能（2026-09-11，历史过程；最终结论见第21节）

- 用户将分工改为：程序编写 skill、调用项目 UI 中心生成并调整 Prefab、重新绑定生成及编写逻辑；用户只在美术不满意时手动修改。该授权替代历史记录中的“用户逐个制作/生成”步骤。
- skill 按用户要求保存在本项目 `.agents/skills/ember-eui-build/`，未安装到全局目录，未修改框架或模板。
- 已安装 4 个 Editor 源文件，调用现有 EUICreationService、EUIBindingEditorUtility 和统一生成器；一次性请求只用于资源制作，不作为编译验证。
- 用户已确认成功创建 UI；ui-generation.json 记录20:17:23完成七个 Item、真实 Binding 和宿主，P4-15完成。已读取生成字段并补七个用户逻辑及 Gameplay 视图 partial；未改生成区、Prefab 和美术。本轮不重新提交创建请求。P4-16及Gate等待本轮手动编译与交互验收。
- 现有 Gameplay Page 是消费端的 Framework 模式；保持其模式、生成区和原有绑定，只通过真实 ControlMap 的 FarmWorkspaceRoot 接入新的 Business 工作台。
- 手动执行入口：`Ember/UnityFarm/MVP1/P4/Create UI From UI Center`。后续美术调整使用 `Regenerate Item Bindings (Keep Art)`，不重建布局。详情见[UI 自动制作状态](validation/P4/ui-automation-status.md)。


### P4 真实视图接线（2026-09-11）

- 引用槽、五张方法卡、Start/Update 指令列表、参数事务、同槽/跨槽排序、两类拖拽、只读详情、HUD 和最近80条日志通过实际 Binding 接入唯一 Workspace。
- Item 的事件与克隆随 Gameplay Page 生命周期创建/释放；暂停、失焦、取消和退出清理 Ghost、Dropdown 与草稿。所有编辑仍受统一模型运行锁约束，执行相关按钮不可用。
- 本轮保护核对及安装备份见 `validation/P4/view-static.json`、`view-installation.json`。资源成功生成、早前独立模型测试通过均不代表这批新视图代码通过编译或运行。
- [手动验收清单](validation/P4/view-manual-checklist.md)列出两类拖拽各20次、参数与排序、两档分辨率、页面/场景往返及回归步骤。取得相应证据后再勾选 P4-02～14、16。
- 当前 Unity MCP 未连接或不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。


### P4 方法卡名称显示修复（2026-09-11）

- 用户确认“测试通过”，唯一反馈为卡片只显示拖拽提示；按用户手动结果记录，不伪称 MCP 或新增测试数量。
- 已定位现有字体全行高度超过名称/签名文本框，Ellipsis 模式使其整行不显示；保留原字体与字号，仅修正方法卡三行高度和垂直间距。
- 默认制作脚本已修正，现有资源使用一次性专用 Editor 修复入口，实际结果由 `validation/P4/method-text-repair.json` 记录；尚未取得资源执行和视觉复验，P4-06与Gate仍待收口。详情见 [修复记录](validation/P4/method-text-fix.md)。
- 当前 Unity MCP 不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；若仍有报错，请反馈首条编译错误及完整堆栈。


## 21. P4 最终验收与阶段收口（2026-09-11）

- P4-01～P4-16完成，Gate P4通过；来源为用户手动测试通过及方法卡修复后的“没问题了”确认。详见[最终记录](validation/P4/manual-gate-20260911.md)。
- `method-text-repair.json`记录21:17:43修复成功，文字高度为29/22/21，Binding未变化；创建与修复的一次性请求均已消费。方法卡显示缺陷关闭。
- 逐项拖拽/往返次数、两档分辨率截图、测试数量和XML未单独提供；用户整体确认作为人工收口依据，不补造自动证据或改写原报告中的false验证标记。
- 运行期编辑锁以P4已有统一写入口与执行状态契约收口；真实Runner、动作、生长、奖励、执行反馈、倍速/停止/重置属于P5，尚未开发。
- 本轮只更新收口文档与手动记录，保留源码、Prefab、美术、场景、Binding、P1隔离、BCL核心和依赖；不升级框架、不部署模板。项目skill继续留在UnityFarm内。
- P0～P4完成；P5为后续阶段，本轮不自动进入。

## 22. P5 实施与待验证记录（2026-09-12，历史过程；最终结论见第23节）

- 本轮按用户授权开始 P5，改动仅 UnityFarm。保留框架、模板、PackageCache、场景、Prefab、字体、相机、真实 Binding 和全部 EmberManaged；未进入 P6/P7。
- 同一个 FarmLifecycleRunner 新增 BCL 动作等待接口；原同步入口保持兼容。FarmM1Execution 在第一条动作之前同步锁定已有 Workspace，取消完成后再解锁。
- 移动中清除“已到达田地”身份，实际到达后才提交目标。停止保留当前物理位置，取消等待，不把途中状态误判为可以收获；重置恢复原核心检查点及初始位置，保留列表与引用。
- 顺序为指令快照 → 移动前置等待 → 原执行器结果 → 反馈等待 → 下一行。Harvest、Plant、Water 规则和所有奖励仍由原核心决定。
- 正式现有按钮、HUD、指令行、日志与 Catalog 1002 已接用户逻辑；无需绑定结构变化或资源再生成。反馈使用现有对象、材质和作物模型，水花为成功后创建且由会话清理的临时世界特效。
- Update 以整遍完成计数，周期不足等剩余，超时不追帧；统一缩放秒推进动作、生长和周期。Settings、页面隐藏/关闭、场景解绑、模块退出/重置、应用退出及异常均清理并恢复 Time Scale 1。
- 失败和无产出的 ReportStatus 合并，Key 为原冻结的四项，10 秒窗口、最多 80 行；其它 Success 分行。ReportStatus 例外遵循 5.3，Water 刷新仍遵循 P2 的 Success + Refreshed。
- 新增动作 Runner 和真实执行锁/单田修正/日志回归测试源码，以及用户主动启动的有界 Play Mode 采样菜单。实现落盘时没有本轮 Unity 验证结果；修复 CS1002 后，用户于 2026-09-12 明确确认编译通过，见 [用户编译确认](validation/P5/manual-compilation-20260912.md)。尚未取得 EditMode/PlayMode 执行或 Gate 证据，不能把源码案例数、静态检查或 P2/P3/P4 历史确认当作新结果。
- P5-01～13 实现待验证；P5-14～16 测试与验收步骤已准备，实际运行待验证。P5-01～16 均不勾选，Gate P5 未通过。
- 详见 [P5 报告](MVP1-P5-执行动作与反馈报告.md)与[手动验收清单](validation/P5/manual-checklist.md)。取得对应证据后才更新任务状态，本轮严格停在 P5。

## 23. P5 最终验收与阶段收口（2026-09-12）

- 用户先确认 CS1002 修复后编译通过，再明确反馈“按照文档测试通过，可以收口”。P5-01～P5-16完成，Gate P5按用户手动验收通过；来源见[最终记录](validation/P5/manual-gate-20260912.md)。
- 收口覆盖正式指令接入与编辑锁、动作等待/取消、五种方法及结果反馈、当前行与整遍计数、日志合并、倍速、单田修正、双田三个生长周期、停止/重置/重跑和退出恢复时间。
- 已核对用户生成的 `runtime-20260912-121506-624.md`：约24.6秒、3840×2160、TimeScale均为1，记录运行/停止/计数归零；没有指令结果或收获增量。它不是完整双田周期、倍速或200ms延迟的独立证据，这些按用户整体验收确认收口。
- 未单独提供测试数量、实际程序集范围、XML、延迟实测值、逐项退出记录或两档目标分辨率截图，不推定或补造；原静态/安装/修复报告中的自动验证标记保持原值。
- 本次只备份并更新 UnityFarm 文档，保留现有代码、资源、Binding、框架、模板、依赖和用户改动，不提交 Git。P0～P5完成；本轮严格停止于P5，P6/P7未开始，整个MVP1尚未完成。

## 24. P6 实施与最小恢复决策（2026-09-12，历史过程；最终结论见第26节）

- 改动归属仅 UnityFarm。复用既有 GuideModule、PlayerPrefsModule、FarmM1 编排和同一个 Runner；Farm 核心、场景、字体、冻结相机、依赖、框架和模板不变。
- 步骤 0～6 由真实编辑 Revision、结构化指令、执行结果和整遍计数产生黑板事实；GuideModule 的自定义事件只唤醒条件。失败只提供错误发现，不自动完成修正；引导不能写玩家代码。
- 最小持久化为一个 PlayerPrefs JSON：完成标记、累计金币/产量/成功收获次数、完成提示去重。累计值=进入基线+当前核心绝对 Progress，重复通知或加载不重复结算。
- 重置保留 P5 检查点回滚：世界与本次收益一起回滚，立即覆写存档。若本次刚完成后主动重置，completed 也回滚，避免完成与金币/次数矛盾；已完成再进入后的重置保留进入前的完成与累计值。完成提示去重标记不回滚，不额外发奖。
- 恢复细节补充：不保存步骤编号、指令、引用、世界快照、位置或剩余计时。未完成者重进从步骤 0 重开；首次新存档两田成熟。已有该作物收获记录的田重进时从完整生长期重建，未收获的仍成熟，避免退出重进立即重复领取初始成熟奖励。恢复会话的重置回到该完整进入检查点，可能包含生长田；不自动变成熟、不计算离线收益。初次正常引导步骤 5 的重置仍恢复两块初始成熟田。
- Settings 保留同一会话及事实，但停止动作并释放 Guide 订阅；返回由玩家重新运行。场景退出释放全部临时状态，完成玩家重进跳过强制引导。
- UI 必要修改由项目 ember-eui-build 制作器完成：UnityFarm 品牌/版本、现有 Txt_EditHint 目标区、禁用自驱预告；Binding 结构保持不变，无需重新生成。固定请求执行前消费，不自动重试。仅有脚本和请求不等于正式 Prefab/配置已生成。
- P6-01～P6-12 的实现与待验收项见 [P6 报告](MVP1-P6-引导保存与产品化收口报告.md)、[验收清单](validation/P6/manual-checklist.md)和[证据状态](validation/P6/evidence-status.md)。全部任务暂不勾选，Gate P6 未通过。
- 当前会话没有 Unity MCP 工具，未执行编译或 Test Runner；未使用 dotnet、BatchMode、Editor.log 或等待刷新替代。请在 Unity 中手动触发编译；如有报错，反馈首条错误及完整堆栈。
- P5 历史验收仍为用户手动确认，不追加统计、XML、延迟或逐项证据。本轮严格停在 P6，不开始 P7，不自动提交 Git，整个 MVP1 尚未完成。
## 25. P6 手动反馈与参数下拉框修复（2026-09-12，历史过程；最终结论见第26节）

- 用户确认“运行都没有问题”，仅指出移动/收获参数下拉框白底浅字不可读；不将该反馈改写为修复后的通过或自动测试结果。
- 正式资源制作报告现已存在且状态成功、Binding 未变。为现有参数 Prefab 添加备份后的一次性主题配色修复，并同步原制作器；不改变玩法或布局。
- [本次反馈、根因与剩余确认](validation/P6/manual-runtime-20260912.md)说明证据来源及菜单。取得修复后视觉确认再勾选任务与 Gate P6；不启动 P7、不自动提交 Git。
## 26. P6 最终手动验收与阶段收口（2026-09-12）

- 用户先反馈“运行都没有问题”，仅参数下拉框看不清；修复交付后明确回复“确认，收口吧”。P6-01～P6-12 完成，Gate P6 按用户整体手动验收通过，来源见[最终记录](validation/P6/manual-gate-20260912.md)。
- 保留正式产品资源制作成功报告；下拉框显示按用户后续确认关闭。未发现下拉框资源执行报告，不补造菜单执行记录、测试数量、XML、逐项结果或 MCP 验证。
- 引导事件、真实完成判定、最小存档、检查点与退出恢复规则保持第24节已实施决定，未增添 M2 玩法。
- 本轮只备份并同步文档，保留所有源码、资源及用户改动，不提交 Git。P0～P6完成；严格停在P6，P7未开始，整个MVP1尚未完成。
## 27. P7 实施与待验证记录（2026-09-12）

- 审计起点v1.16，里程碑磁盘为v5.4（原索引v5.3已过时），本轮同步为v5.5；冻结规则、P0～P6收口和用户改动保留。
- 归属仅UnityFarm。框架只读，未改PackageCache、依赖、模板、正式场景/Prefab/Binding/EmberManaged或Farm核心；不自动提交Git。
- 新增P7 EditMode压力/进度回滚/失效引用测试及正式资产检查，新增核心PlayMode程序集，测试通过真实FrameworkScene/Gameplay/EUI与同一个Runner执行。生产FarmM1适配层仍在Assembly-CSharp，测试侧反射只用于取得真实实例，没有另造运行框架。
- 复用既有P5采样器增加P7的240秒菜单及实际核心累计/分辨率信息。测试只备份/恢复M1专属存档键，中断有持久备份与恢复菜单，不清无关PlayerPrefs。
- 已准备三人招募条件、无答案任务卡、主持脚本、计时/判分、观察表、汇总模板；未发邀请、未组织真人，实际学习数据为零。自动测试通过后才执行正式学习验证。
- 已同步GDD、资源体系、两份学习路线、技术评估及里程碑旧口径；M2开工输入清单已建立，未实施M2。P7-13/14可凭文档核对完成；01～12及Gate保留待验证。
- P6下拉框磁盘新状态：dropdown-contrast.json已存在，18:30:42 +08:00记录prefab-saved-binding-unchanged，原请求已消费。只补记本轮读到的真实报告，不重跑制作器、不改写P6当时缺证据的历史记录，报告也不代表编译/视觉已验证。
- 当前无Unity MCP可调用，未执行Unity编译或Test Runner，没有新增XML、自动通过数量、分辨率截图、压力/周期实测或真人结果。请在Unity中手动触发编译；若仍有报错，回传首条编译错误及完整堆栈。
- 状态、证据边界与剩余输入见[P7报告](MVP1-P7-测试学习验证与文档同步报告.md)和[验证入口](validation/P7/README.md)。没有将静态检查、测试源码、资源制作或旧手动确认当作本轮通过。

### P7 编译反馈补充（2026-09-14）

用户实际回传新增测试的CS0246/CS0619编译阻断。已最小修正NUnit特性和Unity6000.5 EntityId API兼容，未修改冻结玩法/依赖；[修复记录](validation/P7/compilation-fix-20260914.md)区分失败证据与待复验。当前仍未完成Unity编译复验，P7-01～12和Gate保持未勾选；不视为编译或测试通过。

### P7 PlayMode首轮真实失败与测试修复（2026-09-14，最新状态）

已取得用户提供的TestResults_20260914_160706.xml：7项执行、0通过、7失败、0跳过，耗时193.9572867秒。全部TearDown把正常事件订阅Log误判为失败，两项还在Loading尚未完成退出时进行世界射线点击。已修测试日志断言与启动/转场等待，保留真实错误检查和不可穿透UI的断言，增加射线命中对象诊断；没有修改正式玩法/UI资源。原XML和逐项分析见[PlayMode反馈记录](validation/P7/playmode-feedback-20260914.md)。本轮无Unity MCP，修复后尚未编译/重跑；7项仍按原XML记录失败，不把其中仅TearDown失败的5项改成通过。当前继续停在P7，任务/Gate不提前勾选。