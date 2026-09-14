# P4 UI 自动制作状态

2026-09-11。归属：仅 UnityFarm 项目。用户授权程序制作 UI 和业务逻辑，用户负责后续美术调整。

## 已安装

- `.agents/skills/ember-eui-build/`：SKILL.md、agents/openai.yaml、接口参考与生成适配器源文件。
- `Assets/Game/Module/FarmM1/Editor/`：FarmP4UiBuilder.cs、FarmP4UiBuilder.Widgets.cs、FarmP4UiBuilder.Layout.cs、EmberEuiSkillAdapter.cs，均配有独立.meta。
- `ui-generation.request`：固定任务 ID 的一次性资源制作请求；执行前消费，失败不自动重试，不循环监听。手动创建菜单亦会消费该请求，防止重复运行。
- 本次安装共13个新文件，安装时核对的85个保护文件未变；未修改核心、P1、场景、Table、依赖、框架或模板。

## 执行状态

安装后检查时没有 `ui-generation.json`，请求尚未被编辑器消费，7个新Item和Binding尚未生成。不能将已安装的脚本视为已运行的UI中心调用。P4-16逻辑接线等待真实生成文件。

当前没有可调用的Unity MCP。已要求用户在Unity手动触发编译；如未自动执行资源制作，点击一次 `Ember/UnityFarm/MVP1/P4/Create UI From UI Center` 即可。出现错误时保留生成器实际错误，不自动删除部分产物重试。

## 生成方案

创建7个Business Item，使用现有P3字体引用与独立农场面板配色；不修改字体资产。目标为2560×1440设计分辨率、1920×1080等比适配。农场中央不放全屏射线背景，参数模态层及Ghost有各自正确的射线设置。

已有Gameplay Page保留Framework模式、生成代码与原有受保护绑定，仅追加真实FarmWorkspaceRoot引用并调整页面导航位置；新工作台由用户partial及EUIItemFactory管理。Page生成区不能在消费端重新生成，此限制来自实际0.12.5生成器，不伪装embedded或绕过包模式校验。

重生成Item绑定菜单只调用绑定验证和UI中心统一生成器，不重建美术或覆盖已存在的用户.cs骨架。

## 验证边界

实际消费包4份相关接口源码与只读框架参考在换行规范化后相同。技能元数据、链接、4份Editor源码的括号/region、元数据配对与新增GUID唯一性静态检查通过，详情见 `ui-automation-static.json`。

系统skill quick_validate.py因运行环境缺少PyYAML未能运行；使用针对本技能两项纯标量frontmatter、JSON引号字符串UI元数据的独立结构检查。不把该检查称为完整YAML验证器。

尚无本次Unity编译、资源生成、运行或截图证据。先前用户确认通过的是独立玩法代码，不能覆盖本轮新Editor脚本。Gate P4未通过，未进入P5。
