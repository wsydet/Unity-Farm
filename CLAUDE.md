## Unity Farm 文档入口

项目协作遵守 [AGENTS.md](AGENTS.md)与[文档编写规范](docs/文档编写规范.md)。当前策划从[策划总览](docs/策划总览.md)进入，未来学习顺序看[等级路线](docs/等级与教学路线.md)，近期开发按[lv1–lv6 总览](docs/lv1-lv6-开发总览与公共约定.md)及单级交接进行。

`docs/archive/` 与 `docs/backups/` 是历史资料；搜索当前需求时默认排除，追溯时查[归档目录](docs/archive/README.md)。旧文件中的“当前”“权威”与旧 Gate 仅适用于其原日期和阶段，不能据此覆盖现行方案或重做已有功能。

<!-- EMBER:PROJECT-RULES:BEGIN -->
## Ember 项目公共规则（自动同步）

需要测试或进行 Unity 验证前，必须完整阅读并遵守[项目测试与 Unity 编译验证规范](<Library/PackageCache/com.ember@9a5d3cf851a3/Documentation~/maintenance/unity-validation.md>)。
代码修改完成后必须主动通过 Unity MCP 请求重编译，确认本轮编译/域重载完成后读取 Console；不能以刷新请求成功代替编译完成。
理解简化用语先读[通用术语字典](<Library/PackageCache/com.ember@9a5d3cf851a3/Documentation~/maintenance/glossary.md>)，再按正式活动模板读取 Assets/Game/Documentation/<template-id>/glossary.md（若存在）；字典不扩展操作授权。
新项目、较大功能及跨对话接续按[AI 分阶段开发与交接规范](<Library/PackageCache/com.ember@9a5d3cf851a3/Documentation~/maintenance/ai-workflow.md>)执行；调用 ember-dev-workflow 并说明需求后按工程量推荐完整模式（主对话调度隔离子智能体分阶段）或简化模式（当前对话完成），由用户选择；已有指定或接续任务沿用。完整模式由主对话统一派发阶段子智能体、收取结果和安排返工；简化模式在当前对话完成并自检。
验收地点独立于模式，消费端待验收时保留任务与证据，不标整体完成；满足所选验收条件后由主对话归档清理。未调用技能的小修复和连续调试可简化。保留已有授权，不因阶段切换重复审批；同一对话复查不记为独立验收。
规则适用于所有模板和未部署模板的项目。包路径变化后由框架重新同步；链接暂不可用时，通过 UPM 定位当前 com.ember 包中的 `Documentation~/maintenance/unity-validation.md`。
此区块由 Ember 管理，安装、升级和编辑器重载时更新。项目自定义规则请写在区块外；保留已有自定义规则，不以此区块覆盖它们。
<!-- EMBER:PROJECT-RULES:END -->
