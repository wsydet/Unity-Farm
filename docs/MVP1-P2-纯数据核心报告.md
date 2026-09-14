# MVP1 P2 纯数据核心报告

> 历史阶段报告：本文状态、依赖版本与“下一阶段未开始”指该阶段当时。当前P0～P7开发已收口，先做[MVP1验证与调整](MVP1-验证与调整.md)，完成并经用户确认后才进入MVP2；历史验收证据不改写。


日期：2026-09-10。变更归属：**仅 UnityFarm 项目**。代码、配置与生成物已完成；UnityFarm 已升级框架 0.12.2，用户确认现有 P2 测试全部通过。**P2-01～P2-13 完成，P2 Gate 通过（用户手动验收）**。没有进入 P3。编码缺陷已独立回流并发布框架 0.12.2；模板内容未变。

## 模板升级与开工依据

- manifest、packages-lock 与包缓存均为 Ember v0.12.1；lock commit：3eb0772ea9f8d108d37eaff99b4dcbeed93f0de5。
- 用户已通过项目中心升级，活动 source3d-2p5d 0.2.7 → 0.3.1；部署记录时间 2026-09-10 15:16:49；模板父基线 base 0.6.0。
- 历史 base 部署记录保留 0.5.5；模板兼容声明 0.12.0 适配框架 0.12.1。
- 模板无缺失；忽略换行与版本头后 298 个文件与最新包一致。差异只有 PlayerControlModule、FrameworkScene、GameplayScene。这是与最新参考的比较，不是旧部署快照差异。
- 用户回复“编译通过，开始吧”，本轮按用户手动模板编译确认开始 P2，不能标记为 MCP 验证。
- 保留 P1、两个场景、PlayerControlModule（仍关闭），没有回写框架、模板、PackageCache 或部署记录。
- 工程 main / 80b7277，已有大量未跟踪 Assets/docs 及 ProjectSettings 等修改；没有清理或提交它们。

## 程序集与依赖

| 程序集 | 目录 | 依赖 |
|---|---|---|
| Game.Farm.Runtime | Assets/Game/Module/Farm/Runtime | 仅 BCL，noEngineReferences=true |
| Game.Farm.Table.Runtime | Assets/Game/Table（Editor 子目录除外） | Farm 核心、Ember.Table.Runtime、Ember.Basic.Runtime |
| Game.Farm.Table.Editor | Assets/Game/Table/Editor | Farm 核心与项目 Table Runtime、Ember.Table.Editor、Ember.Core.Editor |
| Game.Farm.Tests.EditMode | Assets/Game/Tests/EditMode/Farm | Farm 核心、NUnit |
| Game.Farm.Table.Tests.EditMode | Assets/Game/Tests/EditMode/FarmTable | Farm 核心、项目与 Ember Table Runtime/Editor、NUnit |

GameTableModule 保持在原 Assembly-CSharp。生成 Catalog 纳入 Game.Farm.Table.Runtime，测试无需引用 Assembly-CSharp；测试程序集只在 Editor/TestAssemblies 中使用。

## 核心数据模型

- FarmId：原文 Ordinal、大小写敏感，不 Trim；运行时对象 ID 由注册传入，没有做成配置表。
- FarmConfiguration / CropConfig / FarmRulesConfig：完整校验、不可变领域配置；不引用 Table、Unity、Resources、P1 或场景。
- FarmObjectRegistry：实例字典，拒绝重复、查询/注销，ID 稳定排序。
- FarmPlotState / FarmDroneState / FarmProgressState：不可变观察状态；位置为已到达的目标 ID，进度是累计产量与收获次数，不是库存。
- FarmSessionState：Empty → Growing → Ready → Empty；金币、产量、次数全算完后才提交收获，避免部分结算。
- 显式 decimal 秒推进时间，在湿润到期点分段积分；返回本次成熟 ID（Ordinal 顺序），不会重复报告已成熟状态。
- FarmInstruction / Formatter / Executor：同一数据产生调用文本与执行参数，验证槽位、方法、目标、作物、Phase、Order。显示调用使用稳定 ID，显示名只在注释中。
- FarmLifecycleRunner：Run 验证完整程序再深复制指令与引用；Start 每次 Run 一遍，ExecuteUpdate 顺序执行整个列表。相同 Phase 的重复 Order 拒绝。Advance 使用规则间隔，一次最多执行一轮，不追帧。
- FarmWorldSnapshot：深复制时间、田地、位置和奖励，只恢复到原会话。Runner 构造时建立检查点，可在停止态重设。Stop 保留状态；Reset 回滚检查点及奖励、清零 Runner 计数，调用方的编辑列表保留。

普通业务失败只影响该指令，后续行继续，一遍完成后增加 Update 次数；控制请求失败不改变 Runner 或世界。整遍 Update 不是一笔必须全成功的交易。Water 刷新返回 Success + Refreshed=true，因为它确实修改持续时间。

只有 Harvest 检查到位，按执行方案 6.2 的明确前提执行；Plant/Water 校验对象、参数与状态。P2 的 MoveTo 是逻辑到达；真实移动、等待、动画与取消协议留到 P5。

核心同步单线程使用；所有时间由调用者显式传入。没有 DateTime.Now、Unity Time、Debug.Log 或静态业务状态。BCL-only 边界优先，纯核心不引入 Ember GC 标记依赖。

## CSV 与 Table Adapter

作物源：Assets/GameResource/TableSources/farm_crops.etable.csv

| id | display_name | growth_seconds | yield_amount | unit_price | unlocked |
|---|---|---:|---:|---:|---|
| wheat | 小麦 | 30 | 3 | 2 | true |
| carrot | 胡萝卜 | 20 | 2 | 3 | true |

规则源：Assets/GameResource/TableSources/farm_rules.etable.csv

| id | wet_growth_multiplier | wet_duration_seconds | update_interval_seconds |
|---|---:|---:|---:|
| default | 1.1 | 10 | 1 |

湿润持续 10 秒是本轮可调初值，原策划未指定。重复 Water 刷新该时长，不叠加倍率。数值不在执行器/UI 中硬编码；核心测试用合成作物，产品测试从策划 Markdown 读取期望数值。

两张 Definition 均 Required，未知列 Error，配置源、Row、输出路径与上限。CropRow/FarmRulesRow 为 sealed、getter-only，构造器复用领域约束。

流程：CSV → 配置表中心 Schema/主键/类型校验 → 项目数值语义校验 → 配置表中心正式导出 → Binding/Catalog/ETBL → GameTableModule → FarmTableAdapter → FarmConfiguration。

Adapter 构造完整候选配置，全部通过后一次替换 Current。缺表、类型不符、重复/空 Row、无规则或多规则行拒绝，不回退默认值。Engine Required 失败保留旧数据库；Adapter 失败保留旧领域配置。已有会话持有不可变配置，不受后续编辑反向修改。

GameTableModule 已启用为 Global Module，缺配置明确初始化失败并清理；销毁/重置清空 Adapter。没有 FarmM1Module。

## 正式生成物

初次交付时尚未生成；用户本次测试后已核对以下生成物落盘，Catalog 实际资源加载测试通过。本会话没有手写或修改生成器产物：

- Assets/Game/Table/Generated/Game_Farm_Table_CropRowTableBinding.TableBinding.g.cs
- Assets/Game/Table/Generated/Game_Farm_Table_FarmRulesRowTableBinding.TableBinding.g.cs
- Assets/Game/Table/Generated/GameTables.Catalog.g.cs（更新）
- Assets/Game/Table/Generated/EmberTableArtifacts.manifest.json（更新）
- Assets/GameResource/Resources/Config/Tables/farm_crops.bytes
- Assets/GameResource/Resources/Config/Tables/farm_rules.bytes
- 相应新 .meta 由生成器/Unity 管理。

## 验证状态与验收结论

**最终结论：P2 Gate 通过（2026-09-10，用户手动验收）。** 框架编码修复完成后，用户先确认框架项目测试通过；发布 v0.12.2 后，用户又确认 UnityFarm“这下测试都通过了”。

- 已读取 UnityFarm 的 manifest 与 packages-lock：框架目标均为 v0.12.2，lock commit 为 86ef24a7dd1bf361f2e0f6c9f9ac99c8ab1ec33f，与发布提交一致。
- 现有测试源码仍声明 74 个案例（核心 58、Table 16）；全部通过的结论来自用户本次确认。本轮没有新 XML 或 MCP 测试输出，不伪造执行时长、测试 ID 或日志。
- 首轮 XML C:\Users\wuyu\Desktop\TestResults_20260909_180842.xml 记录 74 项中 73 通过、1 失败，执行时间为 2026-09-10 08:28:48Z；仅作为缺陷复现历史，不能当作最终通过报告。
- 田地状态、奖励结算、湿润加速、注册表、结构化指令、格式化、Runner、快照/停止/重置和 Table 数据链路均已有实现与对应测试。
- 本次只更新项目文档；没有改 C#、CSV、测试、场景、P1 或 PlayerControlModule。本会话未独立执行 Unity MCP 编译验证。
- 项目中心窗口与单表导出交互没有单独取得用户确认，仍属于可补充的工具验收记录；不把“测试通过”扩展为这些交互已实测。
- P3 的 GameplayScene 垂直切片具备开工条件，但本轮依照范围停在 P2，P3 尚未开始。

### 已执行的静态文件检查

- 基于落盘前逐文件 SHA-256 清单，除计划修改的 3 个文件外，已有 Assets/docs 文件无变化。P1、PlayerControlModule 与场景保持原样。
- 新程序集引用均能在项目或已安装包的 asmdef 中解析；核心 noEngineReferences=true 且 references 为空。
- 新资源/脚本与 .meta 配对完整；Assets 未发现重复 GUID；Definition 的 CSV/Row/框架脚本 GUID 指向正确。
- C# 字符串/注释与括号的静态完整性扫描未发现异常。
- 以上仅为静态检查，不等同于 Unity 编译、导表或 EditMode PASS。

### 测试清单（现有 74 项，用户确认升级 0.12.2 后全部通过）

- CompleteCycle_EmptyGrowingReadyEmpty_SettlesExactlyOnce（1 例）
- OccupiedPlots_RejectPlantWithoutOverwriting（2 例）
- RepeatedPlant_FailsAndPreservesWetness（1 例）
- HarvestBeforeReady_RejectsWithoutRewards（1 例）
- WrongCrop_RejectsWithoutAnyMutation（1 例）
- WrongPosition_RejectsWithoutAnyMutation（1 例）
- UnknownReceiverOrTarget_RejectsAllOperations（1 例）
- InvalidCropAndLockedCrop_RejectBeforeMutation（1 例）
- MoveToAndReportStatus_ReturnExplicitLocation（1 例）
- WaterOnEmptyPlot_RefreshesButNeverCreatesCropOrRewards（1 例）
- RepeatedWater_AlwaysUsesSingleFixedMultiplier（1 例）
- WetExpiryInsideTimeStep_IntegratesWetAndDrySegments（1 例）
- MaturityBoundary_IsExactAndEmitsTransitionOnlyOnce（1 例）
- LargeStep_ReportsMaturityInOrdinalPlotOrder（1 例）
- InvalidAndZeroTime_DoNotMutate（1 例）
- Rewards_AccumulateAcrossCropTypesAndCycles（1 例）
- SettlementOverflow_DoesNotClearReadyPlotOrPartiallySettle（2 例）
- WorldSnapshot_IsDeepAndRestorationIsRepeatable（1 例）
- ForeignAndNullSnapshots_AreRejected（1 例）
- Registration_RejectsCrossKindDuplicatesAndInvalidInitialStates（1 例）
- StableId_UsesOrdinalCaseSensitiveSemantics（1 例）
- InvalidIds_AreRejectedWithoutNormalization（5 例）
- Registry_RegisterQueryUnregisterDuplicateAndOrderedIds（1 例）
- Configuration_RejectsInvalidAndDuplicateValuesAndCopiesInput（1 例）
- CoreAssembly_HasNoEngineOrTableOrSpikeReferences（1 例）
- EachMethod_ValidatesRequiredParametersAndExecutesSameData（5 例）
- TargetMethods_RejectMissingTarget（4 例）
- CropMethods_RejectMissingCrop（2 例）
- UnexpectedArgumentsUnknownMethodPhaseOrderAndSlots_RejectUnchanged（1 例）
- InvalidFormat_ReturnsFailureAndNoText（1 例）
- StartRunsExactlyOncePerRun_UpdateRunsWholeOrderedList（1 例）
- InvalidProgramTail_DoesNotExecuteValidPrefixOrChangeRunner（1 例）
- DuplicateOrderOrDuplicateReceiver_RejectsBeforeRun（1 例）
- SameOrderAcrossDistinctLifecycles_IsValid（1 例）
- ProgramSnapshot_CopiesInstructionObjectsReceiverArrayAndLists（1 例）
- RejectedRunWhileRunning_PreservesProgramWorldAndCounters（1 例）
- ExpectedBusinessFailure_DoesNotStopLaterInstructionsOrSettleItsRewards（1 例）
- ReceiverRemovedAfterRun_ReturnsFailuresWithoutWorldMutation（1 例）
- StopPreservesStateAndCannotAdvanceStoppedRunner（1 例）
- ResetRestoresCheckpointRollsBackRewardsAndRetainsExternalEditedProgram（1 例）
- LaterCheckpointRetainsEarlierRewards（1 例）
- RunnerTime_UsesConfiguredIntervalAndDoesNotCatchUpLongFrames（1 例）
- RepeatedRuns_AreDeterministicAcrossCultureAndRegistrationOrder（1 例）
- EmptyProgram_IsValidAndCountsLifecyclePasses（1 例）
- Definitions_RowSchemas_AndProjectValuesAreValid（1 例）
- BakeAndCodeGeneration_AreDeterministic（1 例）
- GeneratedCatalogBindingManifestAndBytes_AreCurrent（1 例）
- GeneratedCatalog_LoadsActualResourcesAndAdapterPublishesCompleteConfiguration（1 例）
- CsvCropValuesAndBoost_MatchFrozenDesignWithoutDuplicatedProductNumbers（1 例）
- InvalidCsv_IsStrictlyRejected（3 例）
- NumericallyParseableButInvalidRange_IsRejectedByProjectValidation（1 例）
- MissingRequiredTable_RetainsOldDatabaseAndConfiguration（1 例）
- EmptyCatalogCannotSilentlyInitializeFarm（1 例）
- InvalidBinaryOrRows_RetainOldRequiredSnapshot（3 例）
- AdapterRejectsDuplicateNullMissingAndAmbiguousRows_WithoutReplacingSnapshot（1 例）
- LoadedDomainConfig_DrivesGrowthBoostAndSettlement（1 例）

## P2-01～P2-13 状态

| 任务 | 已落盘内容 | 验收 |
|---|---|---|
| P2-01 | 正式核心程序集 | 完成，用户确认测试通过 |
| P2-02 | 稳定 ID、配置、CSV、Row、Definition、Adapter | 完成，0.12.2 升级后用户确认全部通过 |
| P2-03 | 田地状态机 | 完成，用户确认测试通过 |
| P2-04 | 累计产量/金币原子结算 | 完成，用户确认测试通过 |
| P2-05 | 湿润加速、刷新、到期分段 | 完成，用户确认测试通过 |
| P2-06 | 注册表 | 完成，用户确认测试通过 |
| P2-07 | 结构化指令 | 完成，用户确认测试通过 |
| P2-08 | 同源显示文本 | 完成，用户确认测试通过 |
| P2-09 | 参数/顺序验证 | 完成，用户确认测试通过 |
| P2-10 | 统一结果 | 完成，用户确认测试通过 |
| P2-11 | Start/Update Runner | 完成，用户确认测试通过 |
| P2-12 | 深快照、停止、检查点重置 | 完成，用户确认测试通过 |
| P2-13 | 74 个测试案例源码 | 完成，现有 74 项由用户确认全部通过 |

## 已解决的编码缺陷与回流记录（历史）

首次定位时按原任务的框架只读限制停止项目内 workaround；用户随后授权回流框架修复。修复随 v0.12.2 发布，框架与 UnityFarm 的测试先后由用户确认通过。以下保留 0.12.1 复现证据和修复范围，不代表当前仍阻塞。

### 证据与影响

- 失败位置：Assets/Game/Tests/EditMode/FarmTable/FarmTableEditTests.cs:87。
- 报告期望 Crop Binding 为 1170 字节，实际 1173；首字节期望 47（0x2F），实际 239（0xEF）。
- 磁盘三个生成 C# 均以 EF BB BF 2F 2F 20 开头：Crop Binding 1173 字节、Rules Binding 1103 字节、Catalog 725 字节。
- Table/Editor/Generation/EmberTableCodeGenerator.cs 中 EmberTableArtifactContent.Text 使用 UTF8Encoding(false).GetBytes，输出无 BOM。
- Basic/Editor/ScriptEncodingPostprocessor.cs 的 OnPostprocessAllAssets 会为导入的 .cs 调用 FileEncodingUtility.ConvertToUTF8BOM，后者以 UTF8Encoding(true) 写回。
- Table/Editor/Generation/EmberTableArtifactBatch.cs 的 TryCheckOwnedArtifactsCurrent、预览和提交都比较原始字节；Table/Editor/Bake/EmberTablePipeline.cs 的单表导出调用此检查。
- 因此这不仅是产品测试问题：全量导出后导入器改变生成字节，后续预览可能持续显示替换，单表导出会被 ArtifactStale 阻止。后两项为源码路径推断，本会话未在 Unity 中执行。
- 原失败在第一个 Binding 比较处中止，同一测试后面的 ETBL 与 Manifest 校验尚未执行，不能据此宣布它们全部通过。

### 最小复现

1. 在 Ember v0.12.1 的配置表中心全量导出包含一张合法表的项目。
2. 让正式 Unity 导入流程处理生成的 Binding/Catalog 脚本。
3. 比较 Generate 返回的字节与磁盘文件，或执行 TryCheckOwnedArtifactsCurrent。
4. 期望：未编辑任何源数据时生成物保持一致；实际：导入器增加三字节 BOM，检查失败。

### 已授权并落实的修复范围

1. 在框架源码统一 Table 生成 .cs 的 UTF-8 BOM 策略，使生成字节经过现有脚本导入器后保持不变。建议仅对 .cs 文本产物显式拼接一次 GetPreamble()；GetBytes 本身不输出 BOM。JSON、CSV 和 ETBL 不增加 BOM。
2. 保持生成物逐字节检查及 Manifest 所有权保护，不通过放宽 UnityFarm 测试、关闭导入器、手改生成脚本或 PackageCache 消除失败。
3. 同时核查 Table ProjectScaffold 的 C# 写入和重复执行判定，避免同类“导入后被当成用户改动”。保留用户现有 Module 修改。
4. 补充框架回归：生成与导入前后字节一致；重复全量导出为 Unchanged；单表导出正常；真实内容被改动仍被拒绝；JSON/ETBL 编码与内容不变。
5. 经 Unity 编译及框架测试验证后发布新的 patch 版本，再让 UnityFarm 升级 com.ember，配置表中心全量重新导出，编译并重跑两个 Farm EditMode 程序集及项目校验。
6. 这是生成器/导入契约的框架修复，当前证据不要求模板升级；若实现最终改变模板初始内容，再单独按模板规范处理。已修复并发布 v0.12.2（86ef24a），模板未变化。

编码问题已解除：UnityFarm lock 已解析到修复提交，用户确认测试全部通过。P2 Gate 通过，本轮尚未进入 P3。

## 已知问题和技术债

- P2 无已知阻塞项。编码冲突已通过框架 0.12.2 修复，用户确认项目测试全部通过；项目中心及单表导出窗口的独立交互结果仍未单独记录。
- 配置表中心验证 Schema/类型，项目范围与规则唯一性由项目菜单、项目中心扩展及 Runtime Row 构造器验证。没有复制框架 CSV/烘焙实现。
- GameTableModule 已启用，需先导出表，不能以空 Catalog 静默成功。
- 湿润持续 10 秒为可调初值；后续只改数据时可导出当前表。
- 动画、UI、场景、Guide、完成条件、存档、统一 Unity 时间缩放与退出恢复留到后续阶段。

## 全部文件清单

修改 3 个已有文件（保留其 .meta）：

- Assets/Game/Module/Table/GameTableModule.cs
- Assets/Game/Module/Table/GameTableModule.User.cs
- docs/MVP1-执行方案.md

新增 72 个文件（包含新 .meta，正式生成物不计入）：

- Assets/Game/Module/Farm.meta
- Assets/Game/Module/Farm/Runtime.meta
- Assets/Game/Module/Farm/Runtime/FarmConfiguration.cs
- Assets/Game/Module/Farm/Runtime/FarmConfiguration.cs.meta
- Assets/Game/Module/Farm/Runtime/FarmId.cs
- Assets/Game/Module/Farm/Runtime/FarmId.cs.meta
- Assets/Game/Module/Farm/Runtime/FarmInstruction.cs
- Assets/Game/Module/Farm/Runtime/FarmInstruction.cs.meta
- Assets/Game/Module/Farm/Runtime/FarmInstructionFormatter.cs
- Assets/Game/Module/Farm/Runtime/FarmInstructionFormatter.cs.meta
- Assets/Game/Module/Farm/Runtime/FarmLifecycleRunner.cs
- Assets/Game/Module/Farm/Runtime/FarmLifecycleRunner.cs.meta
- Assets/Game/Module/Farm/Runtime/FarmObjectRegistry.cs
- Assets/Game/Module/Farm/Runtime/FarmObjectRegistry.cs.meta
- Assets/Game/Module/Farm/Runtime/FarmOperationResult.cs
- Assets/Game/Module/Farm/Runtime/FarmOperationResult.cs.meta
- Assets/Game/Module/Farm/Runtime/FarmSessionState.cs
- Assets/Game/Module/Farm/Runtime/FarmSessionState.cs.meta
- Assets/Game/Module/Farm/Runtime/FarmState.cs
- Assets/Game/Module/Farm/Runtime/FarmState.cs.meta
- Assets/Game/Module/Farm/Runtime/Game.Farm.Runtime.asmdef
- Assets/Game/Module/Farm/Runtime/Game.Farm.Runtime.asmdef.meta
- Assets/Game/Module/Farm/Runtime/README.md
- Assets/Game/Module/Farm/Runtime/README.md.meta
- Assets/Game/Table/Adapters.meta
- Assets/Game/Table/Adapters/FarmTableAdapter.cs
- Assets/Game/Table/Adapters/FarmTableAdapter.cs.meta
- Assets/Game/Table/Definitions/FarmCrops.asset
- Assets/Game/Table/Definitions/FarmCrops.asset.meta
- Assets/Game/Table/Definitions/FarmRules.asset
- Assets/Game/Table/Definitions/FarmRules.asset.meta
- Assets/Game/Table/Editor.meta
- Assets/Game/Table/Editor/FarmTableValidation.cs
- Assets/Game/Table/Editor/FarmTableValidation.cs.meta
- Assets/Game/Table/Editor/Game.Farm.Table.Editor.asmdef
- Assets/Game/Table/Editor/Game.Farm.Table.Editor.asmdef.meta
- Assets/Game/Table/Game.Farm.Table.Runtime.asmdef
- Assets/Game/Table/Game.Farm.Table.Runtime.asmdef.meta
- Assets/Game/Table/Rows/CropRow.cs
- Assets/Game/Table/Rows/CropRow.cs.meta
- Assets/Game/Table/Rows/FarmRulesRow.cs
- Assets/Game/Table/Rows/FarmRulesRow.cs.meta
- Assets/Game/Tests.meta
- Assets/Game/Tests/EditMode.meta
- Assets/Game/Tests/EditMode/Farm.meta
- Assets/Game/Tests/EditMode/Farm/FarmRunnerEditTests.cs
- Assets/Game/Tests/EditMode/Farm/FarmRunnerEditTests.cs.meta
- Assets/Game/Tests/EditMode/Farm/FarmStateEditTests.cs
- Assets/Game/Tests/EditMode/Farm/FarmStateEditTests.cs.meta
- Assets/Game/Tests/EditMode/Farm/FarmTestWorld.cs
- Assets/Game/Tests/EditMode/Farm/FarmTestWorld.cs.meta
- Assets/Game/Tests/EditMode/Farm/Game.Farm.Tests.EditMode.asmdef
- Assets/Game/Tests/EditMode/Farm/Game.Farm.Tests.EditMode.asmdef.meta
- Assets/Game/Tests/EditMode/FarmTable.meta
- Assets/Game/Tests/EditMode/FarmTable/FarmTableEditTests.cs
- Assets/Game/Tests/EditMode/FarmTable/FarmTableEditTests.cs.meta
- Assets/Game/Tests/EditMode/FarmTable/Fixtures.meta
- Assets/Game/Tests/EditMode/FarmTable/Fixtures/duplicate-id.etable.csv
- Assets/Game/Tests/EditMode/FarmTable/Fixtures/duplicate-id.etable.csv.meta
- Assets/Game/Tests/EditMode/FarmTable/Fixtures/invalid-number.etable.csv
- Assets/Game/Tests/EditMode/FarmTable/Fixtures/invalid-number.etable.csv.meta
- Assets/Game/Tests/EditMode/FarmTable/Fixtures/invalid-range.etable.csv
- Assets/Game/Tests/EditMode/FarmTable/Fixtures/invalid-range.etable.csv.meta
- Assets/Game/Tests/EditMode/FarmTable/Fixtures/missing-column.etable.csv
- Assets/Game/Tests/EditMode/FarmTable/Fixtures/missing-column.etable.csv.meta
- Assets/Game/Tests/EditMode/FarmTable/Game.Farm.Table.Tests.EditMode.asmdef
- Assets/Game/Tests/EditMode/FarmTable/Game.Farm.Table.Tests.EditMode.asmdef.meta
- Assets/GameResource/TableSources/farm_crops.etable.csv
- Assets/GameResource/TableSources/farm_crops.etable.csv.meta
- Assets/GameResource/TableSources/farm_rules.etable.csv
- Assets/GameResource/TableSources/farm_rules.etable.csv.meta
- docs/MVP1-P2-纯数据核心报告.md
