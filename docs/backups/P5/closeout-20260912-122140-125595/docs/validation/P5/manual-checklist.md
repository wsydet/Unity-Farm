# P5 待执行的 Unity 验收清单

2026-09-12。本清单只有编译项已按用户在当前对话的明确确认勾选，其余均待执行。证据见 [用户编译确认](manual-compilation-20260912.md)。P0～P4 的历史手动验收不重复记为本轮验证。

## 1. 编译与回归

- [x] 编译本轮改动通过（2026-09-12 用户明确确认；不是 MCP 自动验证）。
- [ ] Test Runner 跑 Game.Farm.Tests.EditMode、Game.Farm.Table.Tests.EditMode、Game.FarmM1.Authoring.Tests.EditMode，导出本轮 XML。
- [ ] 从 FrameworkScene 启动进入农场；相机/字体/布局保持用户基线，工作台与六个标记正常。
- [ ] 基本引用、参数修改/取消、排序/删除/跨槽仍可用；运行期间所有编辑被拒绝，停止后恢复。

## 2. 先单田

1. 把无人机拖入 drones[0]，Start 放 ReportStatus，运行：观察即时高亮/状态反馈、绿灯、真实位置报告。Start=1；空 Update 没有动作。
2. 停止，把 ReportStatus 移到 Update，再运行：Start=1，Update 按整遍增加，重复报告合并计数。
3. 停止，清空两槽。在 Update 依次加入 MoveTo(field_1)、Harvest(field_1,wheat)；重置后运行。
4. 第一次到达后收获，小麦 +3、金币 +6；后续 AlreadyThere/Empty 不增加奖励。移动结束前不能提交收获，当前行与动作一致。
5. 停止，把 MoveTo 移到 Start，保留 Update 的 Harvest；重置再运行，观察一次准备与重复收获的区别。
6. 把 Harvest 的 cropType 改成 carrot，重置运行：WrongCrop，田地/产量/金币不受该失败改变。查看田地后改回 wheat。
7. 单独 Harvest(field_2,carrot) 而未 MoveTo(field_2)：DroneNotInPosition，明确失败原因。修正为先移动再收获。

- [ ] 上述单田发现、停止、跨槽/参数修正、重跑成立。
- [ ] 使用录屏逐帧或 Profiler 测量点击 Run 到首次实际可见反馈，低于 200ms；不能把同步方法耗时当作已渲染帧耗时。
- [ ] 在移动中停止：当前位置保留，没有继续移动；此时没有到达身份，直接 Harvest 失败；重新 MoveTo 可继续。

## 3. 再双田

停止并重置，Start 可保留 ReportStatus，Update 严格为：

1. MoveTo(field_1)
2. Harvest(field_1,wheat)
3. Plant(field_1,wheat)
4. MoveTo(field_2)
5. Harvest(field_2,carrot)
6. Plant(field_2,carrot)

可先使用采样菜单，再运行；采样只观察，不会替你编排。

- [ ] 每条动作与反馈结束后才进入下一行；长列表当前行滚入可见区。
- [ ] 初始两次收获后继续观察至少三个“播种 → 生长成熟 → 再收获”周期；两种作物各至少 4 次累计成功收获（含初始）。
- [ ] 小麦累计至少 12、胡萝卜累计至少 8；金币与每次实际成功结果相符。周期中 Growing/Occupied 只给原因，不增加奖励。
- [ ] 故意把首次去 field_1 放在 Start，而 Update 从 Harvest(field_1) 开始并前往 field_2：第二遍位置失败；把 MoveTo(field_1) 恢复到 Update 首行即可修正。
- [ ] 重复失败/状态报告合并，成功收获分别可见；日志最多 80 行，两个目标不误合并。

## 4. Plant、Water 与速度

- [ ] 成功补种显示幼苗，再随核心生长量长高，成熟和空田可区分；在另一田种不同作物时颜色与实际作物匹配。
- [ ] 成功 Water 显示水花/湿润；重复刷新时间，倍率仍为配置的 1.1；湿润到期土壤恢复。
- [ ] 空田 Water 不创造作物、产量或金币。Water 不是双田成功的必要条件。
- [ ] 同一移动/生长分别用 0.5x、1x、2x 对比，动作与生长同比变化；水花和反馈也跟随速度。

## 5. 停止、重置和所有退出

- [ ] 成功收获的反馈中停止：已提交产量/金币保留；反馈立即清理，下一行不执行。
- [ ] 生长/移动/反馈中重置：两田初始成熟、无人机初始位置、奖励回滚、计数清零、已编辑列表和引用保留。
- [ ] 至少三次“收获 → 重置 → 重跑”不累计检查点之后的奖励。
- [ ] 2x 运行中进入 Settings：动作/等待结束，Time.timeScale=1；返回保留世界和列表，等待玩家重新运行。
- [ ] 2x 运行中关闭/隐藏玩法页面、返回 Main、卸载场景、退出 Play Mode或应用：没有残留动作/水花，Time.timeScale=1。
- [ ] 重进 Gameplay 只有一个会话、六个标记，没有重复订阅/重复执行；默认 1x。
- [ ] 可选异常检查：Play Mode 临时禁用当前目标田，再恢复；运行应停止并显示场景对象失效原因，时间恢复 1，编辑可在对象恢复后继续。
- [ ] 1920×1080 和 2560×1440：HUD计数、当前行、日志错误原因、奖励和世界状态读得清。

保存 XML、采样与用户实际确认后更新对应任务和 Gate；未取得的项目继续留空。本轮不做 P6 引导/保存或 P7 新手学习验证。
