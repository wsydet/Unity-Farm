# P7 PlayMode首轮真实结果与测试修复（2026-09-14）

**实际结果：7项执行，0通过，7失败，0跳过，耗时193.9572867秒。Gate P7仍未通过。**

来源：用户明确反馈PlayMode执行错误，并提供桌面TestResults_20260914_160706.xml。原文件逐字节留存为[实际XML](results/TestResults_20260914_160706.xml)，未改写任何通过/失败字段。XML记录执行时间2026-09-14 08:02:16Z～08:05:30Z，即北京时间16:02:16～16:05:30；引擎3.5.0.0，程序集Game.FarmM1.Tests.PlayMode.dll。用户提供的真实运行结果不等于代理已执行Unity验证。

## 逐项失败

以下名称均属于FarmM1PlayModeTests；消息和堆栈以原XML为准。

| 测试 | 实际耗时秒 | XML记录的失败 |
|---|---:|---|
| FormalBindingsAndFiveObjectKindsOpenExpectedContext | 13.732670 | ControlCenter中心命中GraphicRaycaster；另有TearDown普通Log误判 |
| ParameterCandidatesCancellationAndRuntimeLockUseRealWidgets | 5.671268 | TearDown普通Log误判 |
| RealPointerCallbacksAcceptDroneRejectOtherObjectsAndDropMethods | 5.594402 | DroneA中心命中GraphicRaycaster；另有TearDown普通Log误判 |
| RealSceneThreeRegrowthCyclesPersistAndResetWithoutDuplicateCompletion | 122.269863 | TearDown普通Log误判 |
| ThirtyMovementCancellationsAndResetsLeaveNoActionOrReward | 6.613920 | TearDown普通Log误判 |
| ThreeSceneReentriesAndSettingsReleaseOldWorkspaceAndSubscriptions | 25.959432 | TearDown普通Log误判 |
| ThreeSpeedsScaleActualGrowthAndMovementTogether | 14.060803 | TearDown普通Log误判 |

其中5项未报告测试正文断言失败，但最终结果仍全部为Failed，不能改记为5项通过或宣布三个生长周期已验收。

## 1. 已确认的日志断言错误

七项TearDown都出现 `Unhandled log message: '[Log] ... [EmberCore.EventBus] ... Subscribe: key=5011 ...'`，栈指向返回Main时的正常Loading事件订阅。

项目当前UTF1.7.0源码表明，LogAssert.NoUnexpectedReceived检查的是全部AllLogs，包含普通Log和Warning；测试把它放在正式框架TearDown末尾，会将正常框架日志判成失败。UTF默认日志检查已经把未预期的Error、Assert和Exception计为失败。

修复：移除错误使用的NoUnexpectedReceived调用，在SetUp断言ignoreFailingMessages必须为false。没有关闭日志、没有启用ignoreFailingMessages、没有添加宽泛Expect，也没有屏蔽真实错误。存档恢复与其它断言保留。

## 2. 已确认的等待条件缺失与遮挡推断

原EnterFarm只等待Workspace可编辑、Gameplay页面和标记存在；LeaveFarm只等Main页面/解绑。这些条件未覆盖Loading退出动画和真实页面清理。

XML中两个点击失败场次，在Gameplay页面打开后已经发起下一次返回Main的Loading订阅，之前的Loading关闭和5013事件才出现。框架源码亦明确在目标页面就绪后继续等待/关闭Loading。因此，测试在加载遮罩仍有效时操作是有证据支持的时序问题；原XML未记录被命中的Graphic对象名字，不能据此确认正式布局自身存在遮挡缺陷。

修复：初始启动、进入Gameplay、返回Main均要求Page.IsOpened且默认Loading页面已从EUIViewEngine.ActivePages释放。继续使用原45秒/25秒有界等待，不加固定长延时，不修改TimeScale、正式遮罩或布局。

不能只查PageContext是否还有Loading：框架在退出动画开始时就移除路由，而ActivePages在退出完成并清理后才移除。

保留原“第一命中必须为PhysicsRaycaster且命中目标对象”的断言，不筛掉GraphicRaycaster、不改点击坐标寻找侥幸通过。失败详情新增实际Game View尺寸、指针坐标、前五个命中的完整对象层级和Raycaster类型。若加载结束后仍失败，按新增证据定位真正遮挡对象，再决定是否需要正式UI修复。

## 3. 本轮范围与状态

- 分流：仅UnityFarm。只改两个PlayMode测试文件及证据文档，正式玩法、核心Runner、场景/Prefab、Binding、框架和依赖保持原样。
- 七项测试、原生命周期/移动/奖励/存档断言保留，不通过降低目标或跳过测试收口。
- 原XML在results目录保留，安装哈希及备份见playmode-fix-20260914-installation.json。原初次安装和编译修复记录不覆盖。
- 当前无Unity MCP，未执行本次修复后的编译或Test Runner。源码已修，待用户复验；不存在新的通过数或新XML。

## 4. 现在只需要用户做这些

1. 退出Play Mode，在Unity中手动触发编译；有错误回传首条编译错误及完整堆栈。
2. 无编译错误后，打开Window → General → Test Runner → PlayMode。
3. 选中Game.FarmM1.Tests.PlayMode整组，点Run Selected；保持Unity前台，不操作游戏。
4. 结束点底部Export Results，保存一份**新的XML**发回。保留旧XML，不覆盖。
5. 若仍失败，附第一条红色测试的完整详情。点击测试的新详情将包含遮挡对象路径，无需你自己猜或修改UI。

这次可先只重跑PlayMode组；没有改EditMode源码，不要求为这两处测试修复重做全部手动玩法。若中断留下automated-save.pending，退出播放后执行P7/Restore Interrupted Test Save再继续；正常完成不用手动清档。

当前 Unity MCP 未连接或不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。


## 5. 页面公开API访问修正（2026-09-14）

用户回传FarmM1PlayModeFixture.cs(36,25)的CS1061。上一轮测试修复误用了EUIPage内部的PrefabPath属性，外部测试程序集无法访问；并非需要升级框架。已只读核对当前消费端com.ember@3ccbd6494dce源码，改为公开的page.EUIPageDef?.PrefabPath；EUIPageDef公开getter及其PrefabPath公开属性均已确认。仍按ActivePages判断Loading释放，不取消等待条件，不改变测试断言。归属仅UnityFarm，修改前备份，安装证据见page-api-fix-20260914-installation.json。

本轮无Unity MCP，尚未完成Unity编译验证或重跑；原XML仍为7失败，Gate未通过。请在Unity中手动触发编译；如有报错，回传首条错误及完整堆栈；无错后只重跑PlayMode组并导出新XML。
