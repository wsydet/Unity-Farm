# MVP1 P1 拖拽与输入技术刺探

本目录只服务 `MVP1-执行方案.md` 的 P1-01～P1-10，不属于正式 `FarmM1 Runtime`。

## 生成与运行

1. 等待 Unity 编译完成。
2. 执行菜单 `Ember/UnityFarm/MVP1/P1 Spike/Rebuild Drag Input Validation Area`。
3. 构建器会为 `FrameworkScene` 的主玩法 Camera 补齐 `PhysicsRaycaster`，并在
   `GameplayScene` 内重建唯一的 `[Spike] Drag Input Validation` 隔离验证区。
4. 从 `FrameworkScene` 进入 Play Mode，再通过正常状态机进入 Gameplay；
   `DragInputSpikeModule` 会在 `ModulePhase.Gameplay` 启动并自动运行有界验证。
   也可以点击 `Run Spike Checks Again` 重跑。
5. 正常情况下以画面 `P1 GATE PASS` 和对应的 `EmberDebug.LogEvent` 为准。
   如果 Unity Editor 不接受运行时 `Screen.SetResolution`，允许面板保持 PASS 21 /
   FAIL 1，但必须确认唯一失败项就是分辨率切换，并在 Game View 手动完成
   1920×1080 与 2560×1440 的实际切换和拖拽补验。

自动验证覆盖：

- 复用 `FrameworkScene` 的单一 EventSystem 与单一 Input Module；
- 玩法相机 `PhysicsRaycaster` 与 Canvas `GraphicRaycaster` 协同；
- 3D Drone → `drones[0]` 连续 20 次；
- uGUI 方法卡片 → Start/Update 连续 20 次（各 10 次）；
- 真实 3D Drone 坐标保持不变，只移动 UI Ghost；
- 有效目标绿色高亮、非法目标红色拒绝；
- 非法放置和取消时 Ghost 回弹淡出；
- 从 UI 开始拖拽不会触发场景输入探针；
- `PlayerControlModule` 明确处于 `Enabled = false`；
- 1920×1080 与 2560×1440 的实际分辨率切换、Raycast 命中与 Canvas 坐标一致性。

当前已知 Unity Editor 的 Game View 可能忽略运行时 `Screen.SetResolution`。这属于
测试工具限制，不能直接强制通过；长期保留本工具时应改成“手动切换后采样”。

## 边界

- 不包含农场数据、金币、作物状态机、引导或存档。
- 不使用 UI Toolkit。
- 不使用 `GameObject.Find` / `FindObjectOfType`。
- 不修改 Ember Framework、Ember 模板、`Library` 或 `PackageCache`。
- `DragInputSpikeModule` 是 Gameplay 阶段模块；`DragInputSpikeSceneBinding`
  只负责注入验证区 Inspector 引用和承载协程。
- 场景内对象由 `SerializedObject` 写成显式 Inspector 引用；跨场景的主 Camera
  与 EventSystem 通过 Ember Camera Manager 和 `EventSystem.current` 接入，不做对象查找。
