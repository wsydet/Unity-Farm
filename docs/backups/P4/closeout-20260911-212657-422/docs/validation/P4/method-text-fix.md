# P4 方法卡文字修复

2026-09-11 · 仅 UnityFarm 项目。

用户反馈：“测试通过，唯一的问题是无人机的卡片上没有显示方法名，都只显示了‘拖入Start或者Update’。”这记录为用户手动测试确认及一个明确的显示缺陷；没有提供新的测试数量、程序集范围、XML 或目标分辨率截图。

## 定位

实际 Prefab 的 Txt_Name、Txt_Signature、Txt_Hint 分别引用不同且启用的 TMP 文本，运行逻辑已分别赋值。字体仍为原 DingTalk-JinBuTi SDF，pointSize90、ascent85.86、descent-22.140001、scale1；全行高度约为字号的1.2倍。

| 字段 | 字号 | 原高度 | 字体全行高度 | 结果 | 修复高度/顶部偏移 |
|---|---:|---:|---:|---|---|
| Txt_Name | 23 | 25 | 27.6 | 放不下 | 29 / 0 |
| Txt_Signature | 17 | 20 | 20.4 | 放不下 | 22 / 29 |
| Txt_Hint | 16 | 20 | 19.2 | 可显示 | 21 / 51 |

三者均设置 Ellipsis 且关闭自动缩放。实际消费端 TMP TextMeshProUGUI.cs 的垂直溢出分支在第一行也放不下且没有省略号候选时将字符数归零，与用户现象一致。不是方法数据、Binding 互相覆盖或字体文件损坏。

## 修改与执行

同步修正 FarmP4UiBuilder.Widgets.cs 的方法卡三行默认高度和顶部偏移，卡片仍为360×72。新增 MethodTextRepair 用户项目 Editor partial，通过 UI 中心 GetBindingSnapshot/ValidateBinding 找到真实控件，再用 PrefabUtility 编辑现有正式资源。只调整三行 RectTransform 的高度与Y坐标，保留字体、字号、颜色、宽度、卡片大小、绑定和玩法逻辑。

修复使用当前字体 faceInfo 计算最小高度并留1像素余量；总高度超出既有卡片或用户已重做锚点时停止，不覆盖其它美术。保存前备份 Prefab/meta，确认 Binding 序列化保持原样；未改字段或结构，无需重新生成 Binding。嵌套 MethodTemplate 没有文本子节点覆写，正常继承该源 Prefab 修改。

已安装固定任务的一次性请求：域加载后至多等待120秒的编辑器空闲执行窗口，处于 Play/Prefab Mode 或资源导入中不消费请求；开始修复前消费，实际失败不自动重试。不将该资源执行窗口用于编译验证。

退出 Play/Prefab Mode 后在 Unity 手动触发编译，首次修复会自动尝试。若未执行，菜单：`Ember/UnityFarm/MVP1/P4/Fix Method Card Text Height`。不执行 Create UI，不重建整个工作台。

实际资源结果将写入 `method-text-repair.json`（prefab-repaired / already-fits / failed）。当前仅完成脚本安装与静态尺寸验证，尚未取得这份执行结果或修复后的视觉确认。Gate P4 保留未通过，未进入 P5。

## 回归范围

重新进入 Gameplay，建立无人机引用并打开详情。五张卡应分别显示报告状态/移动到田地/收获作物/播种作物/浇水，以及对应英文方法签名；拖拽提示位于第三行。保留原拖拽行为，并检查锁定、参数窗取消恢复和 Settings 往返后的方法名称。

当前 Unity MCP 未连接或不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。
