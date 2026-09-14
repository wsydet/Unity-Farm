# P7 测试覆盖与验收映射

状态：源码与操作步骤已准备；本轮 Unity 编译/EditMode/PlayMode **均未执行**。下表是覆盖位置，不能当作通过清单。

## EditMode：执行方案 E-01～E-22

路径前缀 Assets/Game/Tests/EditMode/。表内缩写 S=Farm/FarmStateEditTests.cs，R=Farm/FarmRunnerEditTests.cs，A=Farm/FarmActionRunnerEditTests.cs，W=FarmM1Authoring/FarmM1AuthoringTests.cs，X=FarmM1Authoring/FarmM1ExecutionEditTests.cs。

| 编号 | 现有测试入口/覆盖 |
|---|---|
| E-01～03 | S.CompleteCycle_EmptyGrowingReadyEmpty_SettlesExactlyOnce |
| E-04～05 | S.HarvestBeforeReady_RejectsWithoutRewards、CompleteCycle |
| E-06 | S.WrongCrop_RejectsWithoutAnyMutation |
| E-07 | S.WrongPosition_RejectsWithoutAnyMutation |
| E-08 | S.OccupiedPlots_RejectPlantWithoutOverwriting |
| E-09 | S.RepeatedWater_AlwaysUsesSingleFixedMultiplier |
| E-10 | S.WetExpiryInsideTimeStep_IntegratesWetAndDrySegments |
| E-11～12 | S.Rewards_AccumulateAcrossCropTypesAndCycles；FarmTable/FarmTableEditTests.LoadedDomainConfig_DrivesGrowthBoostAndSettlement 校验正式 Table 转换 |
| E-13 | W.ReportStatusUsesCoreFormatterAndDoesNotExecute；R.EachMethod_ValidatesRequiredParametersAndExecutesSameData |
| E-14 | R.EachMethod_ValidatesRequiredParametersAndExecutesSameData；W.ParameterizedDropIsAtomicAndUsesStructuredIds |
| E-15 | R.UnexpectedArgumentsUnknownMethodPhaseOrderAndSlots_RejectUnchanged |
| E-16～17 | R.StartRunsExactlyOncePerRun_UpdateRunsWholeOrderedList；A.CountsWholeLists_WaitsOnlyRemainingCycleTime_AndNeverCatchesUp |
| E-18 | R.StopPreservesStateAndCannotAdvanceStoppedRunner |
| E-19 | R.ProgramSnapshot_CopiesInstructionObjectsReceiverArrayAndLists；A.SnapshotCopiesInputsBeforeWait_AndInvalidTailExecutesNothing |
| E-20 | R.ResetRestoresCheckpointRollsBackRewardsAndRetainsExternalEditedProgram；A.StopAfterSuccessfulHarvestRetainsReward_ResetRollsItBack |
| E-21 | X.AlternatingFailuresMergeByTargetAndTrackLatestEntry；ReportStatusCoalescesButSuccessfulWaterDoesNot |
| E-22 | A.FinalTwoFieldProgramRunsThreeGrowthCyclesAndOnlySuccessSettles |

新增 FarmM1P7EditTests：100 轮交替“等待取消/收获后停止”并重置、有效前缀加失效尾部的原子拒绝、完成后回滚但提示去重保留、完成存档重入与恢复检查点、伪完成日志/轮询不产生学习事实或奖励。保留 FarmM1P6Tests 的真实学习事实、存档一致性、单田修正与双田完成测试。

新增 FarmM1AssetEditTests：正式四场景和 FarmM1/Main/Gameplay Prefab 的 Missing Script/悬空引用；PreviewScene 中逐个清空十个必填绑定、重复 ID、错初始作物；正式七步 Guide 资源、目标完整性与无自动编辑 Executor。注入只在预览副本中，不保存正式资源。错误 CSV、缺表、非法数值/二进制继续由 FarmTableEditTests 覆盖。

## PlayMode：执行方案 P-01～P-18

路径 Assets/Game/Tests/PlayMode/FarmM1/。FarmM1PlayModeFixture 从正式 FrameworkScene 启动，经真实状态机进入 Gameplay。FarmM1 生产适配层仍在 Assembly-CSharp；测试侧反射访问真实实例和真实 EUI ControlMap，未为测试重组产品程序集。模型使用强类型 FarmM1Workspace；没有测试版 Module、UI 或 Runner。

| 编号 | 自动覆盖（FarmM1PlayModeTests） | 必须保留的人工证据 |
|---|---|---|
| P-01 | 每例 SetUp 的 FrameworkScene 启动与 EnterFarm | 实际启动和最终退出 Play Mode/应用 |
| P-02 | Main 阶段未激活、Gameplay 激活、LeaveFarm 销毁 | 退出应用无异常 |
| P-03 | FormalBindingsAndFiveObjectKindsOpenExpectedContext + Asset EditMode | Inspector/Console实际错误 |
| P-04 | FormalBindings… 实际射线及六对象点击、上下文 | 两档画面的可读性与无遮挡 |
| P-05～06 | RealPointerCallbacks… 20 次 Drone Drop、非法对象拒绝、Ghost-only | 真人鼠标完整按下/移动/松开及坐标体验；回调测试不等于硬件输入 |
| P-07 | RealPointerCallbacks… 20 次方法投放，交替 Start/Update | 有参方法、行拖拽、取消/边界 |
| P-08 | ParameterCandidatesCancellationAndRuntimeLockUseRealWidgets | 所有下拉展开、文字对比及选择确认 |
| P-09～10 | 同上，正式 Run/Stop 按钮、模型锁与编辑恢复 | 参数、删除、排序等所有入口 |
| P-11 | RealSceneThreeRegrowthCycles… 真实收获时实际 Transform 已到目标；Runner 顺序另由 EditMode 覆盖 | 当前行高亮/场景反馈逐帧一致、200ms 可见反馈 |
| P-12 | 三周期使用实际 Table、生长及核心状态 | SceneUI 和田地详情倒计时/成熟显示一致 |
| P-13 | ThreeSpeedsScaleActualGrowthAndMovementTogether | 0.5x/1x/2x 主观节奏与动作可见性 |
| P-14 | 三次 LeaveFarm、Settings、Stop/Reset 的 timeScale=1 | 应用退出、隐藏/失焦及异常路径 |
| P-15 | ThreeSceneReentries… 三次新会话、旧Workspace拒写、标记6→0→6 | 无重复实体气泡/文字、无多重按钮事件 |
| P-16 | 同上，Settings Push/Pop 保留同一Workspace、停止/解锁/引导订阅 | 弹窗遮挡、取消草稿和Ghost |
| P-17 | RealSceneThreeRegrowthCycles… 真实金币/次数、JSON、完成提示去重、重入 | 关闭应用并重启的磁盘恢复 |
| P-18 | 每例新存档两田Ready/空引用，Guide首次可用；单键备份恢复 | 完整首次引导与中途重进 |

ThirtyMovementCancellationsAndResetsLeaveNoActionOrReward 补 30 轮正式移动取消/停止/重置。三周期测试使用 1x 和正常 Table，等待上限 180 个真实秒；每种作物至少 4 次成功收获（初始成熟 + 3 次重新生长），不会用三遍 Update 替代。硬件/环境过慢导致超时仍是失败待诊断，禁止改数值或降为跳过。

## Gate P7 映射

| Gate 条件 | 所需证据 | 当前 |
|---|---|---|
| 全部 P0 功能验收 | technical-checklist.md 的 F-01～F-12 覆盖里程碑功能清单，必要修复复验 | 待运行 |
| 全部自动测试 | 四个项目 EditMode 程序集和一个 PlayMode 程序集的真实 XML；若发现其它项目测试也纳入 | 未执行 |
| Unity 无编译错误 | 本候选版本 Unity 编译结果 | 未验证 |
| FrameworkScene 正常启动/退出 | PlayMode + 手动实际退出 | 未验证 |
| 首次拖拽/解释/修正/主动预告四项 | learning-results.md，至少三份真人原始观察表 | 未取得 |
| 无框架/模板改动混入 | 本轮安装清单及保护文件哈希；提交时另审最终 diff | 本轮只做产品测试与文档，不提交 |

两档分辨率和真人结果不能由上述源码、模拟坐标、历史 XML 或旧手动确认代替。P7-13 文档同步与 P7-14 输入清单可以独立完成，但不解除 Gate。
