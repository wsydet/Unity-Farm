# 《U农场》MVP1 P1 拖拽技术刺探报告

> 历史阶段报告：本文状态、依赖版本与“下一阶段未开始”指该阶段当时。当前P0～P7开发已收口，先做[MVP1验证与调整](MVP1-验证与调整.md)，完成并经用户确认后才进入MVP2；历史验收证据不改写。


> **日期**：2026-09-09  
> **范围**：MVP1 P1-01～P1-10  
> **改动分流**：仅 UnityFarm 项目  
> **当前结论**：自动检查 21/22，唯一失败为 Unity Editor 不执行运行时分辨率切换；1920×1080 与 2560×1440 已人工补验，P1 Gate 通过。本轮不进入 P2。

## 1. 当前工程审计

### 1.1 EventSystem 与输入模块

- `FrameworkScene.unity` 中存在一个 `EventSystem`。
- 该对象只挂有一个 `InputSystemUIInputModule`，没有 `StandaloneInputModule`。
- `GameplayScene.unity` 中没有第二个 EventSystem 或 Input Module。
- `GameplayScene` 的 `PlayerControlModule` 原本消费 `CameraDrag` 左键输入；虽然实现了 `EventSystem.current.IsPointerOverGameObject()` 的 UI 屏蔽，但从 3D 无人机开始的左键拖拽仍会与相机拖动竞争。
- 本轮已把 `PlayerControlModule` 特性改为 `Enabled = false`，只释放输入消费端，不修改 Ember Input Manager。

### 1.2 相机、EUI Canvas 与 SceneUI

- `GameplayScene` 使用 Cinemachine 正交相机驱动 `FrameworkScene` 注册的主 Camera；
  场景构建器已为该物理 Camera 增加并启用 `PhysicsRaycaster`。
- `EUIGamePlayPanel.prefab` 使用 uGUI，包含 `GraphicRaycaster`。
- 其 `CanvasScaler` 为 `Scale With Screen Size`，参考分辨率 2560×1440，`Match=0.5`。
- 现有 SceneUI 由 Gameplay Phase 的业务 `SceneUIModule` 持有，宿主是 EUI Overlay；SceneUI 气泡本身不是独立 Canvas，也不应承担拖拽事件源或放置目标。

## 2. 实际实现结构

原型代码全部隔离在：

`Assets/Game/Module/DragInputSpike/`

| 文件 | 职责 |
|---|---|
| `DragInputTypes.cs` | 仅供 Spike 使用的 Drone / MethodCard 载荷与目标枚举 |
| `DragSource.cs` | 统一处理 3D 无人机和 uGUI 方法卡片的 BeginDrag / Drag / EndDrag |
| `DropTarget.cs` | `drones[0]`、Start、Update、非法目标的接收与高亮 |
| `SceneInputProbe.cs` | 记录场景 PointerDown / BeginDrag，验证 UI 起拖不穿透 |
| `DragInputSpikeModule.cs` | `ModulePhase.Gameplay` 模块；持有拖拽状态、UI Ghost、回弹淡出、拓扑审计和自动验证 |
| `DragInputSpikeSceneBinding.cs` | GameplayScene 场景引用注入与协程宿主，不持有业务状态 |
| `Editor/DragInputSpikeSceneBuilder.cs` | 为 FrameworkScene 主相机补齐 PhysicsRaycaster，并在 GameplayScene 重建隔离验证区 |
| `README.md` | 场景生成、运行和 Gate 判定步骤 |

场景构建菜单：

`Ember/UnityFarm/MVP1/P1 Spike/Rebuild Drag Input Validation Area`

预期改动：

- `FrameworkScene` 主玩法 Camera：增加一个 `PhysicsRaycaster`；
- `GameplayScene`：增加唯一的 `[Spike] Drag Input Validation` 隔离根节点。

验证区只放置 uGUI Canvas + GraphicRaycaster、3D Drone、场景输入探针、方法卡片、三个有效槽、一个非法槽、单一 UI Ghost 和验证结果面板，不创建 EventSystem 或 Input Module。场景内依赖通过 `SerializedObject` 写成显式 Inspector 引用；跨场景的主 Camera 和 EventSystem 分别通过 Ember Camera Manager 与 `EventSystem.current` 接入。运行时代码不使用 `GameObject.Find`、`FindObjectOfType` 或同类隐式查找。

`DragInputSpikeModule` 由框架在进入 `GameplayState` 时初始化、离开时销毁；`DragInputSpikeSceneBinding` 只按现有 Module/SceneBinding 约定完成引用注入。代码类型名、文件名和命名空间使用能力名称，不再携带里程碑编号；模块目录名中的 `Spike` 和 P1 菜单层级用于标记其原型性质。

## 3. 输入与 Raycast 链路

```text
Input System 左键/指针
        │
        ▼
FrameworkScene 单一 EventSystem + 单一 InputSystemUIInputModule
        │
        ├── Gameplay Camera / PhysicsRaycaster
        │      └── 3D Drone Collider / DragSource
        │
        └── uGUI Canvas / GraphicRaycaster
               ├── Method Card / DragSource
               └── drones[0], Start, Update / DropTarget

DragSource ──经 DragInputSpikeModule 只更新──> UI Ghost
真实 3D Drone Transform ──保持不变
```

放置决定只由 `DropTarget` 的载荷契约产生：Drone 只进入 `drones[0]`；MethodCard 只进入 Start / Update；非法目标统一拒绝。Ghost 设置为 `blocksRaycasts=false`，不会遮挡 GraphicRaycaster 的目标命中。

## 4. 自动验证覆盖与结果

`DragInputSpikeModule` 在 Gameplay Phase 初始化后自动执行一轮有界检查，也可通过验证区按钮重跑。自动检查先用 `EventSystem.RaycastAll` 确认 PhysicsRaycaster / GraphicRaycaster 的实际命中，再通过标准 `ExecuteEvents` 分派对应拖拽接口。

### 4.1 两类拖拽

| 验证项 | 目标 | 本次实际结果 |
|---|---:|---|
| 3D Drone → `drones[0]` | 连续成功 20 次 | 自动检查 20/20，通过 |
| MethodCard → Start / Update | 连续成功 20 次，Start/Update 各 10 次 | 自动检查 20/20，通过（Start 10 / Update 10） |
| 真实 3D Drone 坐标 | 20 次后不变 | 通过 |
| 有效目标高亮 | 绿色 | 通过 |
| 非法目标 | 红色并拒绝 | 通过 |
| 取消 / 非法放置 | Ghost 回弹并淡出 | 通过 |
| UI 区域开始拖拽 | 场景探针计数不增加 | 通过 |

### 4.2 两种分辨率

| 分辨率 | 实际切换 | Physics 命中 | Graphic 命中 | Canvas 坐标一致 |
|---|---|---|---|---|
| 1920×1080 | 人工切换成功；EmberUI 日志确认 | 通过 | 通过 | 与 2560×1440 一致 |
| 2560×1440 | 人工切换成功；EmberUI 日志确认 | 通过 | 通过 | 与 1920×1080 一致 |

自动检查最多等待 5 帧确认 `Screen.width/height` 达到目标值。当前 Unity Editor Game View 不接受运行时 `Screen.SetResolution`，因此自动面板为 PASS 21 / FAIL 1；用户随后手动切换两档固定分辨率，`EmberUI.Manager` 分别记录 1920×1080 和 2560×1440，并确认布局与拖拽表现无差异。该人工结果用于补足自动化环境限制。

### 4.3 输入拓扑

| 验证项 | 本次实际结果 |
|---|---|
| 已加载场景只有一个启用的 EventSystem | Play Mode 自动检查通过 |
| 已加载场景只有一个启用的 Input Module | Play Mode 自动检查通过 |
| PlayerControlModule 显式禁用 | Play Mode 自动检查通过 |
| 同一 EventSystem 汇总 Physics / Graphic Raycast | Play Mode 自动检查通过 |

## 5. 已发现问题与技术债

1. `FrameworkScene` 主玩法 Camera 的 `PhysicsRaycaster` 已由构建器补齐并通过 Play Mode 检查。
2. `PlayerControlModule` 原本启用并消费左键相机拖动，是明确的输入竞争源；本轮已按冻结方案禁用。
3. 自动回归使用“先真实 RaycastAll、再标准 ExecuteEvents 分派”的确定性方式完成两类各 20 次压力检查；用户已完成人工观察，正式实现仍应保留一次真实指针冒烟测试。
4. 验证区不创建 EventSystem，严格复用 `FrameworkScene` 的单一 EventSystem/Input Module；必须从框架启动流程进入 Gameplay，直接播放 GameplayScene 会因 Module 未发现而拒绝绑定。
5. Unity Editor Game View 不响应运行时 `Screen.SetResolution`，自动面板会保留 21/1 的环境性失败；若长期保留该工具，应改成“手动切换后采样”，不能直接删除断言或强制通过。
6. Spike 使用基础 uGUI `Text` / `Image`，仅为降低验证变量，不代表正式 FarmM1 视觉实现。

## 6. SceneUI 建议

**建议有条件继续使用现有 SceneUI，职责只限世界状态标记。**

SceneUI 当前使用 EUI Overlay 宿主页、单一 BubbleRoot 和玩法相机投影，不会天然增加 EventSystem 或独立 Canvas；它适合后续田地倒计时、成熟标记和无人机状态。但正式拖拽输入仍应由玩法相机 PhysicsRaycaster 与工作台 Canvas GraphicRaycaster 直接完成，SceneUI 不应成为拖拽桥接层。

P1 Play Mode 已通过，当前建议转为正式技术结论。若后续 SceneUI Overlay 在实际层级排序中遮挡 3D 起拖，再单独记录并评估，而不是修改本次结论或在 P1 修改框架。

## 7. P1 Gate 结论

**P1 Gate：通过。**

通过依据：

- Unity 已成功编译并从 `FrameworkScene` 正常进入 Gameplay；
- 自动检查完成全部 22 个断言，其中 21 项通过；
- 唯一失败项仅为 Editor 不接受 `Screen.SetResolution`，不是拖拽或坐标错误；
- Drone 与 MethodCard 两类拖拽自动压力检查分别为 20/20；
- 单 EventSystem、单 Input Module、Physics/Graphic Raycast、Ghost-only、目标高亮、非法拒绝、取消回弹、UI 不穿透和 PlayerControl 禁用均通过；
- 用户手动切换 1920×1080 与 2560×1440，EmberUI 日志确认实际分辨率变化，人工观察布局与拖拽表现一致。

自动面板仍显示 `P1 GATE BLOCKED` 是已记录的测试工具限制，不代表功能 Gate 失败。P1-01～P1-10 可勾选；本轮按范围约束停在 P1，不进入 P2。

## 8. 原型代码处置建议

- **P1～P4 期间保留**：用于后续正式工作台接线的回归基准。
- **迁移契约，不整包迁移实现**：保留单 EventSystem、Ghost-only、目标决定接收、UI 起拖不穿透、分辨率一致等行为契约；正式 FarmM1 代码按业务职责重新实现。
- **P4 稳定后删除或移出构建**：删除场景构建器、场景探针、自动压力面板和 GameplayScene 中的 Spike 验证根节点；如果需要长期回归，只把最小验证转为 PlayMode 测试。
