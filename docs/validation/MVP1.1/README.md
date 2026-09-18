# MVP1.1 实施与复验记录

日期：2026-09-15。归属仅 UnityFarm；框架只读。P0～P7历史收口保留，无P8、无M2。

## 实际状态

| 阶段 | 已交付 | 验收结论 |
|---|---|---|
| S1 指令与执行规则 | 中文Formatter、单目标移动/浇水、单作物播种/收获、执行时解析已到达位置、实际目标结果；核心与编排回归源码 | 按用户整体技术确认通过 |
| S2 界面与教学 | 卡片/引用/参数/拖影/位置/日志中文；0.6秒非缩放时间红色背景、文字及!标记；逐条失败事件；Guide事实与默认目标迁移 | 正式Prefab/Guide报告已核对；按用户整体技术确认通过 |
| S3 回归与文档 | 迁移旧用例、新增核心/编排/PlayMode用例，更新当前文档和主持口径；完成非编译静态检查 | 按用户整体技术确认收口；自动测试明细待补档，真人学习独立待验证 |

**2026-09-15用户明确“验证通过，收口文档”，S1～S3按本次整体技术验收通过并收口。** 来源、环境和证据边界见[最终收口记录](manual-closeout-20260915.md)。首次实施时代理无Unity MCP，未执行Unity编译或Test Runner，也未使用替代自动验证；用户后续确认单独记录。本次只更新文档，不重复运行制作器或要求重做已确认的验证。

## 实现要点

- FarmInstruction的NeedsTarget仅对MoveTo/Water为真。Harvest/Plant保留作物，TargetId必须为空，遗留目标参数不静默迁移。
- 启动只检查结构、引用、显式目标和作物；执行器逐行读取FarmDroneState.LocationId。位置未到达或实际田地不可用返回业务失败。M1只提供纯BCL的可用性查询，核心不引用Unity。
- 保留唯一Runner、运行快照、写锁、移动等待/离场清位置/取消、成功原子收益和Reset检查点。场景反馈改读Result.TargetId。
- 普通失败不创建成功动作或奖励、不增加反馈等待；卡片逐次收到失败事件，即使日志合并仍重新显示红色。UI更新使用Time.unscaledTime，删除/复用/停止/重置/隐藏/释放清理。
- 合并键包含方法、失败明细、结果码、接收者、实际目标、作物；保留10秒窗口和80行上限。
- 单田Guide使用实际结果判断田地；双田快照只在移动行检查目标、作业行检查作物，完成事实按实际播种田地记录。漏掉返回移动后，在另一块空田播种是合法行为。
- 数值配置、作物种类、完成条件、进度字段/存档键、奖励算法、依赖和模板未改。未读取/改写PlayerPrefs，未清档。

## 正式EUI制作

使用[ember-eui-build技能](../../../../ember-unity-framework/.agents/skills/ember-eui-build/SKILL.md)及消费工程实际API。技能规定：“不用运行时 Awake 搭界面，不手写 Prefab YAML。”首次实施时代理无Unity编辑器工具，交付了制作入口；后续正式资源已保存，实际结果见下文报告。

已读取现有真实Binding/ControlMap；业务逻辑使用已有Txt_Code、Txt_Order、Cg_Locked、参数Dropdown与CanvasGroup等绑定。指令根Image已存在，只调整运行状态。没有新增生成字段或手改EmberManaged。

制作入口（已执行，保留供后续维护，不因文档收口重跑）：

**Ember → UnityFarm → MVP1.1 → Apply UI And Guide**

- 脚本：Assets/Game/Module/FarmM1/Editor/FarmMvp11UiBuilder.cs。
- 任务ID：UnityFarm-MVP1.1-UI-20260915-v1；请求已消费，磁盘保留[消费标记](ui.request.consumed-20260915-121324-624)。不重新创建请求。
- 制作器要求退出Play Mode并保存/退出Prefab Mode；当前已取得成功报告，本次无需再次执行菜单。
- 先备份7个Item、Gameplay宿主、Guide配置/定义、元数据和现有Binding到docs/backups/MVP1.1，再LoadPrefabContents、修改静态文案/必要日志行高度、SaveAsPrefabAsset、finally卸载。
- 重新读取已保存资源并记录真实Binding快照；绑定结构不变，无须重新生成。若结构意外变化立即报错，不手写生成区。
- 已核对[ui-generation.json](ui-generation.json)：2026-09-15 12:23:13 +08:00，status为saved-binding-unchanged，error为空，saved列出7个Item、Gameplay宿主和2份Guide资源，共10项；真实Binding快照已回读，7份既有Binding结构不变。
- 报告备份目录为[ui-20260915-122313-781](../../backups/MVP1.1/ui-20260915-122313-781/)。报告仅证明资源保存，unityCompilationVerified/runtimeVerified保持false；用户技术通过确认见独立收口记录，不改写制作器字段。

制作清单：

| 资源 | 调整与初始状态 | Binding/事件 |
|---|---|---|
| EUIFarmReferenceItem | 无人机[0]；其余槽仍锁定 | 原引用拖拽、查看、清空 |
| EUIFarmMethodItem | 中文方法与签名、简短拖拽提示 | 原DragSource |
| EUIFarmInstructionItem | 中文默认调用；运行失败红底/红字/!，0.6秒 | 原文本与遮罩；既有根Image；EUI更新和释放 |
| EUIFarmParameterItem | 调用对象只读；移动/浇水显示目标，播种/收获仅显示作物 | 原Receiver/Target/Crop下拉与分组、确认/取消 |
| EUIFarmLogItem | 允许两行失败原因，72高 | 原Txt_Entry；不新增日志执行器 |
| EUIFarmWorkspaceItem及Gameplay嵌套实例 | 开始时（Start）/重复执行（Update）、中文静态文案、计数适应字号 | 原绑定、页面生命周期与列表所有权 |
| EUIFarmDragGhostItem | 中文拖影数据 | 原Txt_Label |
| FarmM1GuideConfig及关联Define | 七步文案同步当前位置语义 | 保留条件、事件与空自动编辑Executor |

## 已做静态检查

- 起始Git：UnityFarm仅有3份未跟踪文档（MVP1总结、MVP1.1方案、MVP2方案）；框架干净。
- git diff --check无空白错误。
- 审阅结构校验→快照→动作等待→执行器→结果→场景/UI/Guide链路。
- 搜索正式调用点并迁移测试/示例中的作业目标；遗留非法目标仅保留在拒绝用例中。
- Farm运行时仍仅BCL；未修改其asmdef、领域数值/存档与奖励实现。
- 无Binding/EmberManaged手改、PackageCache/依赖/模板改动或Git提交。
- 静态检查不等于C#编译、测试运行或UI视觉通过。新增测试案例数量不作为通过数量。

## 后续回归参考（本次已由用户整体确认）

以下保留本版交付时的复验范围，便于后续修改按影响选取。本次文档收口无需重新编译、运行菜单或整套测试；未单独提供的XML、截图和测量明细不由用户整体确认推导。

1. 后续确有代码/资源变化时，先完成相应编译并核对正式资源。当前UI/Guide已有成功报告，不重放已消费请求；新资源修改按正式EUI流程留新记录。
2. Test Runner执行Farm、FarmM1Authoring、FarmM1Assets相关EditMode；再执行FarmM1 PlayMode并导出新的XML。旧XML保持原样。
3. 从FrameworkScene进入。建立无人机引用；先放播种（小麦），后放报告状态/移动。核对无到达位置时卡片立即变红、日志有动作/原因、没有收益，后行继续。比较0.5x/1x/2x下提示时长；在红色时停止/重置/退出，确认状态清理。
4. 编排“移动到田地[0]→收获小麦→播种小麦→移动到田地[1]→收获胡萝卜→播种胡萝卜”。启动前未到田仍可运行；只有到达后才作业。运行中点选另一块田，实际目标不变。验证空田、未成熟、错作物、非空播种；检查成功和失败的颜色/动画/收益不混用、两田失败日志不误合并。
5. 移动途中停止后直接作业必须失败，重新移动到达后恢复；成功收获反馈时停止不重复结算，Reset回滚本次收益。浇水仍选择显式目标，允许原规则下远程浇水，湿润10秒/1.1倍刷新不叠加。
6. 单田修正和双田往返教学各走一次；漏掉返回移动时核对实际位置，不期待旧指定田地报错。继续双田至各至少两次成功收获/金币≥15，核对重置、完成去重、重入进度。
7. 在1920×1080和2560×1440核对中文、索引、括号、完整调用、下拉、拖拽、当前位置及左下角日志；保存实际截图/问题。完整标准仍见[方案验收清单](../../MVP1.1-修改方案.md#9-验收清单用户整体技术确认)。

本轮不要求清档。若后续为了新档教学测试确需隔离，先核对当时最新pending和备份，只保护本项目专属键，测试后按相应备份恢复；不要再次恢复已处理的历史指针，不清无关PlayerPrefs。

## 证据边界与剩余问题

- 最新历史PlayMode XML仍为6通过1失败；用户后续整体确认独立保存，本轮没有新全绿结果。
- 正式UI/Guide保存有真实报告，MVP1.1技术整体已获用户通过确认。没有单独提供新Test Runner数量/XML、两档截图或逐项测量，不声称代理验证或自动测试全绿；证据补档不重新打开已确认的S1～S3。
- 真人学习验证尚未开始；本次实现、作者测试及自动测试不能替代，原三人门槛保持。
- 本次仅文档收口；MVP1.2和MVP2方案原样保留，不由本次确认自动开工。
