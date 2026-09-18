# 教学执行卡删除后重建修复 · 2026-09-18

改动归属：仅 UnityFarm 项目，不涉及框架或模板升级。

## 问题与修复

玩家从空白创建执行卡 A 并添加移动、收获后，Guide 会记录 A 的稳定 ID。移除调用并删除 A、重建 B 后，旧实现仍只接受 A，导致 B 即使实际运行也无法推进后续引导；重置练习也无法清理旧身份。

现在 ObserveEdit 检测到教学定义已不存在时，释放旧身份，清理该定义的收获/播种观察、失败标志和最后 outcome。后续定义仍必须满足已观察到空白创建、再编辑出移动与收获的条件，才可接替教学对象。已完成的知识事实保留；只要原教学定义仍存在，其他定义依然不能冒充它完成。

修复文件：`Assets/Game/Module/FarmM1/Authoring/FarmM1GuideFacts.cs`。

## 验证边界

- 在 `FarmM1P6Tests` 新增参数化回归 `DeletedTutorialDefinitionCanBeRecreatedAndCompleteRemainingGuide`，覆盖直接重建、重置后重建；检查新 ID、编辑不能冒充执行、Start 实际完成，以及后续双田循环与目标事实。
- 保留已有 `DifferentDefinitionCompletionCannotProveTutorialDefinitionRan`，防止扩大身份接替条件。
- 两个修改的 C# 文件通过 `git diff --check`（仅有 Git 换行转换提示）。已静态核对删除、编辑通知与 Guide 观察链路。
- 本轮 MCP 实例列表只有 `ember-unity-framework`，没有 UnityFarm；没有触发其他项目编译，没有运行 EditMode/PlayMode 或替代编译流程。新用例尚未执行，不宣称通过。
- 当前 UnityFarm MCP 未连接或不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。

## 本地提交范围

按依赖、业务与资源、文档与证据、既有 Windows 构建分别提交。`Build` 是 2026-09-17 的既有试玩产物，本次没有重新构建，因此不包含本次 Guide 修复；不能用它验收修复结果。后续验证修复应使用当前 Assets，或重新生成 Windows 构建。

恢复场景 `Assets/_Recovery`（含目录 .meta）及仅排序变化的 `Unity Farm.slnx` 留在工作区，未删除。历史验证失败、备份和制作报告保持原样，本条记录不覆盖原有验收缺口。
