# P3 交付静态检查（2026-09-10）

证据来源：本会话 PowerShell / rg 磁盘静态检查。没有调用 Unity；不是编译、EditMode 或 Play Mode 结果。

- 修改前清单 825 个文件；复核唯一变化为 docs/MVP1-执行方案.md，缺失文件 0。其余 824 个文件 SHA-256 不变，包括原始场景、P1、PlayerControl、P2、Table 生成物、manifest/lock 与构建列表。
- GameplayScene 当前字节与初始备份一致，SHA-256 为 CB1F4A730E74CEAE72EE49C0E13B7259CC255674C07534FF533B4EDF7C314266。
- 全部 Assets .meta 扫描，重复 GUID 组数 0；5 个新增 C# 均有对应 .meta，4 个新文件夹均有 folder .meta。
- 5 个新增 C# 的去字符串/注释后括号结构扫描通过。该检查不会发现所有类型、API 或 C# 语义错误，不能视为编译通过。
- 制作器的 SerializedObject Set 字段名全部存在于本轮对应序列化类型；Runtime/Editor 层级保持预定义程序集边界。
- Game.Farm.Runtime 仍为 references=[]、noEngineReferences=true。FarmM1 没有新增 asmdef，没有反向修改核心依赖。
- 新源码未发现 GameObject.Find、FindObjectOfType、FindObjectsByType、直接 Debug.Log、DragInputSpike 类型引用，或 Harvest/Plant/Water/Advance 调用。
- 本轮未触发导表或 EUI Binding 生成，没有修改生成 Binding/Catalog/Manifest/ETBL。

## 相机几何计算（不是 Game View 实测）

按位置 (6,14,-14)、旋转 (45,0,0)、OrthographicSize=7、aspect=16/9 计算；两目标分辨率宽高比相同。

| 标记 | 归一化 X | 归一化 Y |
|---|---:|---:|
| control_center | 0.138 | 0.455 |
| drone_a | 0.259 | 0.525 |
| field_1 | 0.179 | 0.652 |
| field_2 | 0.339 | 0.652 |
| field_3 | 0.259 | 0.571 |
| well | 0.379 | 0.409 |

这是制作器指定布局的计算，不是实际场景已生成、对象无遮挡或标记渲染正确的证据。实际场景制作菜单和 Inspector 接线采样尚未执行。

## 未完成的验证

- Unity 编译。
- 场景生成、保存、Missing Script/Prefab 检查与 FrameworkScene 启动。
- 真鼠标选择/取消、UI 防穿透、WASD/拖动/滚轮固定相机。
- SceneUI 显示、正式文字气泡及生命周期回收。
- 退出重进、Settings Push/Pop、两档实际分辨率截图。
- P3 接入后的 74 项 P2 测试回归；历史通过仅来自用户确认。

当前 Unity MCP 未连接或不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。