# 正式模块命名与世界气泡

2026-10-03，Unity Farm，Unity 6000.5.4f1。

## 代码调整

- Gameplay 阶段的三个模块迁入 `Assets/Game/Module/FarmGameplay/Runtime`，命名空间为 `Game.FarmGameplay`：`FarmGameplayModule`、`FarmSimulationModule`、`FarmProgressModule`。编排、模拟、存档职责保持独立，使用 Ember 模块生命周期。
- 编辑命令服务命名为 `Game.Farm.Programming.FarmProgramCommands`，工作台宿主接口命名为 `IFarmWorkspaceHost`。更新用户代码、场景接线、编辑器验证工具和测试反射引用，保留脚本 meta GUID。
- 本次重命名范围是上述模块、命令服务及宿主接口；既有 FarmM1 场景、作者模型、引导资源和测试夹具仍沿用原有类型名。进度键 `UnityFarm.MVP1.Progress.v1` 与序列化格式保持兼容。
- `FarmInteractable` 记录来自 PhysicsRaycaster 的指针进入/离开；禁用时清除悬浮。`FarmGameplayModule.Bubbles` 集中管理气泡显示策略，并仅在可见性改变时通知 SceneUI。
- 玩法页可交互时：成熟田地常驻，其余对象（包括未成熟和锁定田地）仅悬浮显示。设置打开、玩法退出和页面过渡时隐藏气泡，并清除旧悬浮状态。
- 原有生成路由将 SceneUI 置于 TopMost / 20000，确实会压住设置。新增项目路由 `FarmUiPages.WorldAnnotations`，由 `SceneUIModule` 使用 Background / 500；未修改 Ember 包或自动生成的 GamePages。
- 标注不拦截输入：背景和文字 raycastTarget=false，根 CanvasGroup.blocksRaycasts=false。

## 实际运行验证

通过正常 FrameworkScene 启动、主页开始按钮进入玩法；使用单键备份隔离测试进度。

| 检查 | 结果 |
|---|---|
| 初始六个标注注册 | 只有两块成熟田地显示，其他四个隐藏 |
| 无人机悬浮 | 通过实际 EventSystem 物理射线结果派发进入回调，显示数量 2→3；退出后恢复 |
| 设置入口 | GameSettingsState 下活动标注数为 0，旧悬浮清除 |
| 关闭设置 | 返回玩法，恢复两块成熟田地提示 |
| 实际 Canvas 排序 | SceneUI=500，Gameplay=1000，设置遮罩=1499，Settings=1500 |
| 执行移动→收获 | field_1 变为 Empty，得到 3 小麦 / 6 金币，仅 field_2 保留成熟提示 |
| 五种非成熟对象 | 主控、无人机、空田、锁定田、水井均通过物理射线进入可见、退出隐藏检查 |
| 恢复环境 | 退出 Play，原始进度键逐值匹配，备份待恢复指针清除，runInBackground 恢复 false |

截图来自真实 Game View：`mature-only.png`、`drone-hover.png`、`settings-no-bubbles.png`、`after-harvest.png`。存档恢复记录见 `save-restoration.txt`。

上述为 MCP 驱动的运行烟测与实际画布回读；悬浮通过 EventSystem 回调验证，未声称完成真实鼠标设备端到端测试或全量自动测试套件。
