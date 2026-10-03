# MVP1 原生窗口与外观皮肤

2026-10-03，Unity 6000.5.4f1，Unity Farm。

## 已落地

- 11 个正式 Prefab：主界面、设置页、Gameplay 页，以及 8 个农场工作台/Item。圆角、标题栏、工具栏、语义色和 Noto Sans CJK 字体统一；保留 EUI 生成 Binding 与页面框架生命周期。
- 框架项目字体皮肤库登记 `FarmLight`（ID 4）和 `FarmDark`（ID 5），保留原 3 套皮肤。设置页提供预览、即时切换与持久化，默认浅色。
- 当前 Ember 版本仅提供字体皮肤服务，没有通用颜色皮肤服务。`FarmAppearanceModule` 调用 `EmberFontSkins.SetSkin`，再通知项目 `FarmUiSkinBinding` 更新颜色；未修改框架包。动态 Item、调用卡、下拉模板独立携带映射，隐藏页面重新启用时读取当前外观。
- 修复标签背景尺寸和布局、旧 Gameplay 标题/底图叠层、设置按钮遮挡、小文字垂直截断，以及阴影偏移造成的双边缘。
- 农场材质与灯光调整为柔和粉彩、低高光，增加独立 URP Volume（Neutral、轻量 Bloom、色调和暗角），关闭景深、动态模糊和色差。退出 Gameplay 时恢复框架相机设置。

## 职责划分

| 代码 | 职责 |
|---|---|
| `FarmGameplayModule` | Gameplay 场景、UI、引导与模块间协调 |
| `FarmSimulationModule` | 执行器、场景动作、模拟推进和倍率 |
| `FarmProgressModule` | 进度读取、进入检查点、累计奖励和保存 |
| `FarmProgramCommands` | 追加调用、函数文档路由、移动生命周期、过期编辑校验 |
| `FarmAppearanceModule` | Global 阶段的外观选择、框架换肤与偏好保存 |
| `FarmUiSkinBinding` / `FarmAppearanceSettingsView` | 颜色呈现、设置交互；不持有模拟或存档规则 |

正式模块重命名与气泡显隐、层级修复的后续验证见 [farm-bubbles](../farm-bubbles/README.md)。

## 验证

- Unity MCP 编译后控制台无脚本错误。出现过 MCP WebSocket 重载连接警告；恢复后工具可用。
- 重新加载 11 个 Prefab：334 个 TMPEx 的浅色/深色字体映射均可解析，721 个颜色引用已登记（包含嵌套资源在各 Prefab 的引用计数）。皮肤库 Validate 通过。
- 从主页按钮进入设置；切换深色、返回主页、重启 Play 后仍为深色。Gameplay 的设置入口、切回浅色及动态调用卡变色已回读验证。
- 使用业务命令创建函数及 Start/Update 调用；Start 执行一次，Update 持续执行。暂停保持主控计时，世界继续；恢复、停止、倍率和重置成功。
- 创建“移动到一号田 → 收获”函数并通过 Start 调用：无人机到达 `field_1`，获得 3 小麦、6 金币，执行错误数 0；重置恢复进入检查点的 0/0。
- 多次正常进出 Play，Gameplay 模块可以重新绑定，控制台无游戏异常。
- 本轮自动 EditMode 测试请求曾因域重载连接中断未返回测试结果，**不能视为测试套件通过**。新增命令测试源码已保留；交付依据为编译、资源回读和上述运行烟测。
- 最终截图来自真实 Game View，3840×2160。未使用离屏相机截图作为最终颜色依据。其它宽高比和完整构建尚未验证。

## 资源与维护

- 皮肤库：`Assets/GameResource/Resources/Config/FontSkins/EmberFontSkins.asset`。
- Noto 源文件、SDF、OFL 许可证：`Assets/GameResource/Fonts/NotoSansCJK/`。源文件来自 Noto 官方 `notofonts/noto-cjk` 仓库，用户已授权下载。
- 后处理：`Assets/GameResource/FarmM1/Rendering/FarmPastelProfile.asset`。
- 外观偏好键：`UnityFarm.Appearance.v1`；MVP1 进度键和存档格式不变。
- 正式资源制作入口：`Ember/UnityFarm/MVP1/Apply Native Desktop And Pastel Scene`。这是显式重建美术样式的工具；每次先备份到 `docs/backups/MVP1-visual-refresh/`，不自动在域重载运行。日常手调美术不需要执行它。
- 实际生成清单：`resource-generation.txt`。最新截图：`main-light.png`、`main-dark.png`、`settings-light.png`、`settings-dark.png`、`workspace-light.png`、`workspace-dark.png`。
- 运行验证使用 P6 单键备份隔离存档；结束后恢复测试前进度，详见 `save-restoration.txt`。
