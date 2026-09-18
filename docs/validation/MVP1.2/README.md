# MVP1.2 实施与验证记录

日期：2026-09-15。依据：[MVP1.2方案](../../MVP1.2-修改方案.md)。归属：仅UnityFarm。

**最新核对：源码、用户UI逻辑与回归用例已安装；[UI报告](ui-generation.json)已于15:53保存6项资源并生成3份Binding，另有[17:14局部采样](runtime-20260915-171420-670.md)。完整编译/测试、两档视觉与整体玩法验收仍待完成，S1～S3没有验收通过结论。**

下文第1～6节保留首次实施时的交付与未验证记录；其中“尚无报告/未执行制作/无采样”是当时状态，最新以第7节为准。人工续验先读已有报告，成功的制作任务不重复运行。

## 1. 承接的真实基线

- 项目：`C:/Users/wuyu/My/Unity Farm`。Unity6000.5.4f1，实际消费Ember0.13.1；没有改依赖或PackageCache。
- MVP1.1最新方案v1.2，其S1～S3由用户“验证通过，收口文档”整体技术确认，见[原记录](../MVP1.1/manual-closeout-20260915.md)。12:23的资源报告保存10项、Binding不变；其中编译/运行字段仍false，与用户整体确认分别记录。
- 先读Git状态，工作树原有大量用户源码、Prefab、Guide和未跟踪文件。实施中发现同期MVP1.1文档收口，重新读取和备份后承接，没有回滚或接管其改动。
- [落盘前基线清单](../../backups/MVP1.2/baseline-20260915-150249-061/manifest.json)含源码/资源/元数据与Git状态；[最新文档备份](../../backups/MVP1.2/current-docs-20260915-152555-950/manifest.json)保留随后收到的MVP1.1收口。
- P7用户签收、6通过1失败的历史XML和无有效真人学习记录的状态保持。本版不新增P8、不启动MVP2。

## 2. 实际源码改动

| 链路 | 本版实现 |
|---|---|
| Farm核心 | `NeedsCrop`仅Plant；Harvest目标/作物参数必须为空，遗留参数明确拒绝。执行时读取无人机实际LocationId，再读实际作物，调用原领域收获/原子结算，结果携带实际目标、作物、数量与金币。空田/未到田/未成熟失败零收益，继续下一行 |
| 工作台 | 收获直接添加；新移动以Pending草稿展示，未填不能复制为运行输入。固定只读field_1/2/3引用与候选共源，场景可用性保留实例身份，第三田始终不可提交 |
| 参数事务 | 场景/主控FieldReference负载、FieldParameter目标策略与选择器最终复用Confirm。Drop释放时复查版本、原行/草稿身份、接收者和引用；有效替换只提交一次，失效/错类型/取消不改原值 |
| 手势与悬停 | 场景田地只拖Ghost；超过EventSystem阈值后取消点击资格。参数槽位于既有参数Button，重排仍用左侧Handle。高亮用临时选择圈状态，退出/版本变化/运行/停止/重置清理 |
| 正式EUI用户代码 | 原Binding字段承接指令内参数槽和自动田地引用区；主控源项保留，锁田可看不可拖。选择器加显式未选状态，引用失效不自动改选另一田。无参数Harvest不弹框；Plant保留作物、Water保留原目标和规则 |
| Guide与记录 | 单田观察当前位置/空田/生长；双田观察遗漏与返回，不依赖指定收获作物。成功事实、日志和手动采样消费实际结果；提供本版独立240秒采样入口 |
| 测试与存档保护 | 迁移旧指令构造、Guide和示例；新增引用事务及正式射线交互测试。PlayMode夹具备份/输出转到本版runtime目录，阻断历史及本版pending，仅隔离/恢复`UnityFarm.MVP1.Progress.v1`；本轮没有运行夹具或操作任何PlayerPrefs |

纯BCL核心、唯一Runner、不可变运行快照、动作等待/取消、收益与存档字段保持。内部领域`Harvest(drone, plot, crop)`仍用于统一执行器和核心测试，不作为玩家重载开放。

## 3. 正式UI制作的交付边界

按[ember-eui-build](../../../../ember-unity-framework/.agents/skills/ember-eui-build/SKILL.md)执行流程；技能明确：“工具缺失时仍可完成技能、Editor 制作脚本和静态检查，但不能声称已调用 Unity。”当前没有可用Unity编辑器MCP，故本轮交付一次性资源制作入口，未宣称已生成。

脚本：`Assets/Game/Module/FarmM1/Editor/FarmMvp12UiBuilder.cs`。菜单：**Ember/UnityFarm/MVP1.2/Apply UI And Guide**。

| 正式目标 | 制作动作与绑定所有权 |
|---|---|
| EUIFarmReferenceItem | 既有Item，保留Txt_Slot/Txt_Value/Inspect/Clear/DropTarget绑定；根上添加已序列化的引用拖拽/悬停转发组件 |
| EUIFarmInstructionItem | 既有Item，把Btn_EditParameters制作为参数位置的槽，旁置结束括号；关联文本/Drop/悬停/反馈组，不增设另一套业务参数 |
| EUIFarmWorkspaceItem | 既有Item，ReferenceContent承载无人机与田地两行；调整Start/Update滚动区和上下文布局，保留原美术素材与日志入口 |
| EUIGamePlayPanel | 同步其既有嵌套业务Item；保留Framework Page保护，不生成/改写其EmberManaged |
| 两个正式Guide资产 | 保留七步结构，更新目标0/4/5及相应步骤名称 |

输出目录仍为`Assets/Game/UI/Runtime/Module/FarmM1/`。已读取既有真实Binding/ControlMap，用户代码只复用这些字段及从实际Button/Item根取得序列化组件。制作脚本先备份上述目标、meta与原代码，经PrefabUtility保存和重载，校验Binding不变，调用实际0.13.1公开`EUIBindingCodeGenUtility.TryRegenerateCode`生成3个业务Item，记录真实快照、路径和错误。

固定任务ID：`UnityFarm-MVP1.2-UI-20260915-v1`。`ui.request`只触发一次资源制作，执行前消费；失败、忙碌或超时不自动重试。不要重新运行旧MVP1.1/P4制作入口来处理本版。成功会输出`ui-generation.json`，仍不代表编译、运行或视觉通过。没有该报告时，正式资源仍待生成；新用户逻辑需要这些组件后才能进入可玩验证。

## 4. 验证状态与覆盖

实际执行的只有源码/调用链、现有资源路径与Binding、Git/备份、文档和静态差异核对。静态结果见[static-audit.json](static-audit.json)，不能用作Unity编译或测试通过证据。

| 验收组 | 已准备的验证 | 本轮实际结果 |
|---|---|---|
| 无参收两种实际作物且仅结算一次 | FarmRunnerEditTests新增同一指令逐次读真实作物用例；FarmActionRunner等待/取消/重复提交回归 | 未执行 |
| 未到田/空田/未成熟失败可见并继续 | 核心失败继续测试、Authoring实际结果日志、正式PlayMode失败反馈/后续行 | 未执行，红卡与日志视觉待查 |
| 固定引用、三入口统一、替换/取消/失效 | FarmM1ReferenceParameterTests；真实场景/主控拖入/选择器PlayMode | 未执行 |
| 草稿/版本/删除/运行锁/重排/页面退出 | Authoring事务测试、正式射线与悬停/运行锁PlayMode | 未执行 |
| 正式保存、序列化与Binding | FarmM1AssetEditTests新增参数槽/引用组件及Guide检查 | 制作未执行，测试未执行 |
| 两档清晰可用 | 1920×1080、2560×1440下空槽/填入/锁田/替换/滚动/日志截图与交互 | 未执行，无截图 |
| 单田/双田、停止重置、奖励完成与存档 | P6/P7测试构造已迁移；正式PlayMode回归，手动采样输出本版目录 | 未执行，无本版XML/采样/签收 |
| 真人学习 | [本版教学补充](teaching.md)，保持P7原任务与独立门槛 | 未取得有效记录 |

首次发现Unity MCP不可用后已停止自动验证。没有运行dotnet、BatchMode，没有读取Editor.log或通过进程轮询推断结果。旧版签收、测试源码和资源报告均未冒充本版通过。

## 5. 首次交付时的人工续验步骤（使用前按第7节核对已完成项）

1. **编译与制作一次**：退出Play Mode，保存并退出Prefab Mode，在Unity手动触发编译。固定请求若已执行，先看本目录`ui-generation.json`；若尚未执行，运行上述`Apply UI And Guide`菜单一次。核对status、saved、bindings、generatedFiles和error，回读3份实际Binding/ControlMap后再编译。失败即停止，保留首条错误与完整堆栈，不反复运行覆盖资源。
2. **测试**：Unity Test Runner执行Farm、FarmM1Authoring、FarmM1Assets及受影响FarmM1 PlayMode测试，导出独立XML到本目录。开始PlayMode前核对最新pending/备份；夹具正常结束自动恢复单键。若测试中断留下本版`runtime/automated-save.pending`，先核对所指备份，再使用`Ember/UnityFarm/MVP1.2/Restore Interrupted Test Save`；不要恢复旧版已恢复备份。运行测试前保存编辑器场景。
3. **正式场景两档抽查**：从FrameworkScene正常进入Gameplay。确认三项田地引用自动可见、第三田锁定；添加收获无弹窗。添加移动空草稿，依次用场景拖田、主控引用拖田、点击同槽选择，检查结构一致、源不动、替换只一次；取消/错对象/锁田/失效不改原值，运行锁、行重排与高亮无冲突。分别在1920×1080和2560×1440检查长行/滚动和展开日志。
4. **生产与回归**：按[当前单田/双田材料](teaching.md)观察未到田、空田、未成熟均红卡并记录原因、下一条继续；在两个实际成熟作物上用同一无参收获验证各原收益6g、失败无增量。运行双田补种循环至两种作物再次收获，检查实际目标/作物日志；中途停止移动/动作等待、重跑、重置检查点，再正常退出重入，确认累计与完成去重、不能重领初始成熟奖励。可主动使用本版`Start 240s Runtime Recording`菜单留下有界采样；采样不替代视觉或验收。

已有存档无需清除；有过收获的田重入从生长期恢复，等自然成熟再验。不要为方便测试把旧档改成新档。人工验证完成后记录实际版本/分辨率/步骤/结果/证据，未执行项继续保留待验证。

当前 Unity MCP 未连接或不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。

## 6. 剩余问题

- 正式UI制作尚无实际执行报告，新组件布局/Binding输出需要上述一次操作；当前不能宣称可玩交付完成。
- 未取得Unity编译/测试结果；所有新增C#存在尚未经过Unity编译的限制。
- 增加田地引用行压缩了代码滚动区，两档分辨率的点击面积、长文本和日志清晰度需要实际画面确认。
- 单田/双田Guide、等待取消、奖励和存档回归尚未执行；历史失败XML和学习状态不能代替本版结果。

本轮没有自动提交Git。用户原有修改和未跟踪文件保留；框架只读，未改PackageCache、依赖或模板。

## 7. 后续实际证据核对（2026-09-15，文档更新）

- [ui-generation.json](ui-generation.json)：status=saved-and-regenerated，error为空，保存3个业务Item、Gameplay宿主与2个Guide，共6项；generatedFiles列出3份Binding。编译/运行验证字段仍false。已保存/生成不等于两档布局、编译或PlayMode通过；不盲目重跑Apply UI And Guide。
- [runtime-20260915-171420-670.md](runtime-20260915-171420-670.md)：用户主动发起的局部采样，出现ReportStatus成功、移动AlreadyThere、收获Growing和播种Occupied，包含运行/停止及分辨率变化。它不是完整双田成功周期、测试XML或指定两档画面验收；不得从该文件猜当前余额。
- 本次没有取得完整新XML、用户对1.2的整体技术确认或有效真人结果；保留待验证。P7原XML与1.1签收不替代本版证据。
- P6当前save-backup-pointer.txt、P7与MVP1.2的automated-save.pending本轮核对均不存在；未操作PlayerPrefs或恢复任何旧备份。今后验证前重新检查当时状态。
- [1.3方案](../../MVP1.3-修改方案.md)新增独立Update和执行卡教程，尚未实现；本文件只适用于1.2。其学习任务另按[1.3验证准备](../MVP1.3/README.md)冻结，不改写本版原始采样。
