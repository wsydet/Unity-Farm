# MVP1.3 三页签与函数调用入口 · 2026-09-17

用户实际试玩反馈：新建执行卡后找不到加入 Update 的入口；明确授权采用“持有引用／生命周期／自定义函数”三页签与同页函数调用列表。本次变更仅属于 UnityFarm 项目，是对旧两页签设计的已授权调整。

## 实际落盘

- 持有引用：保留无人机/田地引用及方法入口。
- 生命周期：左侧滚动列表显示函数名称、步骤数和编辑按钮，右侧显示 Start 与 Update；可以直接同页拖入。列表引用共享定义，添加调用不复制正文。
- 自定义函数：命名、新建空卡、编辑动作；显示具名的拖动调用入口和“添加到 Start／Update”。添加后跳回生命周期页、高亮新行并滚动到新增位置，不自动启动。
- Start/Update 各自有“＋添加调用”：显式选择函数后确认；取消不写入，列表版本变化拒绝过期确认。
- 运行锁与持有无人机门禁继续经过 Workspace；函数改名同步到调用入口与调用行。生命周期行在窄列内使用相对宽度，保留排序、移动阶段和删除按钮。
- 折叠/地图恢复、右下日志、独立世界时间、有限作业等待、忙碌跳过及本次进入检查点不改。

复用现有 EUIFarmMethodItem 的真实 Binding，增加正式调用模板上的序列化编辑按钮；运行时仅通过 EUI Item 克隆已制作模板并管理事件。没有运行时搭建控件或手写 Binding/Prefab YAML。

## 正式资源证据

工作台 Prefab 已在 Unity Editor 保存，EUIFarmWorkspaceItem.Binding.cs 已由公开生成入口重新生成并读回。Gameplay 面板嵌套引用该工作台，因此自动继承此次升级。

首次制作报告 [navigation-generation.json](navigation-generation.json) 保留 failed 状态：它成功保存并生成工作台之后，对已继承布局的 Gameplay 嵌套实例触发“禁止重复制作”保护。没有回滚或重做成功资源。

随后修正嵌套判定，并通过独立收尾菜单只校验已有资源与更新 Guide。[navigation-completion.json](navigation-completion.json) 实际状态为 inherited-prefabs-validated-and-guide-saved，两个 Prefab 各 69 个序列化对象引用有效，两个正式 Guide 资产已保存。不能单独将首次 failed 报告视为资源尚未落盘，也不能把收尾报告当运行验收。

本轮源码修改前备份：docs/backups/MVP1.3/navigation-code-20260917-163708-808；制作前资产/元数据与 Binding 备份：docs/backups/MVP1.3/navigation-20260917-163855-757；Guide 收尾备份：docs/backups/MVP1.3/navigation-guide-20260917-164123-940。后续源码补丁也各有 navigation-code 备份与 SHA256 receipt。

## 验证结果及边界

1. Unity MCP 明确绑定 Unity Farm@9b9a07276ac82114，FrameworkScene、Edit Mode。首次 scripts 刷新没有导入新增文件，产生新类型未找到的 CS0246；随后针对新增资产执行 all 刷新。域重载完成后控制台错误为 0。收尾代码再次经 MCP 刷新，域重载后错误仍为 0。
2. 实际执行两个制作菜单并读取磁盘报告；对生成 Binding 的 DesktopView 与 ControlMap 接线读回。上述资源制作已完成。
3. 资源 EditMode job 78c480d2e0304e859a2dabdad0087b61 初始化超时，completed=0，没有实际测试结果。见[原始 MCP 响应](navigation-editmode-20260917-mcp.json)。按有界规则停止本轮自动验证，没有重试、改用 dotnet/BatchMode/Editor.log 或后台轮询。
4. 最后追加了收尾菜单防重复执行保护，该小补丁仅静态检查，未在超时后再请求编译。因此当前完整最终版本尚未完成最终 Unity 编译验证；不能把此前编译通过扩大为该补丁也已验证。
5. 新增 FunctionNavigationCreatesCallsThroughVisibleButtonsAndSamePageDrag，覆盖 UI 新建、添加到 Update、选择器取消/确认、同页实际射线拖拽、共享定义、重命名同步、折叠恢复与运行锁。测试代码已落盘，未执行；截图调用未运行，没有生成本轮运行截图。
6. 1920×1080 / 2560×1440 视觉、实际拖拽可用性、真人是否能独立发现入口仍待确认；S4 不标记完成，上一轮四项失败的状态不自动改成通过。

本轮未进入 Play Mode 或操作 PlayerPrefs；MVP1.3/runtime 的 automated-save.pending 不存在。实际存档及已有用户改动保留，没有自动提交 Git。框架另有外部改动，本任务未写框架、PackageCache、依赖或模板。

## 用户现在如何操作

重新进入 Gameplay 后：持有无人机 → 自定义函数页命名并新建 → 编辑动作 → 点击“添加到 Update”。界面应切到生命周期页，Update 中出现具名调用，左侧仍保留该函数。也可以在生命周期页直接拖入左侧调用卡，或使用 Update 的“＋添加调用”选择函数。

无需重跑原 Apply UI And Guide 或新 Upgrade Function Navigation。制作已经执行；Complete Function Navigation 也加入成功后不重复覆盖保护。

当前 Unity MCP 未连接或不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。
