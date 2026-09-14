# P7 技术验收清单（待实际执行）

本轮无 Unity MCP，未完成 Unity 编译/测试。**请在 Unity 中手动触发编译；若仍有报错，回传首条编译错误及完整堆栈。**

## 1. 环境与最短执行顺序

环境模板：日期/执行者=待填；Unity=磁盘6000.5.4f1（实际启动后确认）；OS/硬件=待填；Ember=磁盘锁定0.12.5；Git HEAD/本轮 installation.json=待填；Game View实际尺寸、显示缩放、速度=待填。

1. 保存用户场景后退出 Play Mode，在 Unity 手动触发编译。无错误后才运行测试，不重建 P3/P4/P6 正式资源，不升级依赖。
2. Window → General → Test Runner → EditMode，运行下列全部项目测试程序集，导出真实 XML 到本目录新建的 results/，文件名含日期和 EditMode。不要只运行新增类。
   - Game.Farm.Tests.EditMode
   - Game.Farm.Table.Tests.EditMode
   - Game.FarmM1.Authoring.Tests.EditMode
   - Game.FarmM1.Assets.Tests.EditMode
3. Test Runner → PlayMode，运行 Game.FarmM1.Tests.PlayMode；从 Edit Mode 发起，关闭 Editor Pause，保持 Game View 可见且应用前台，不操作鼠标干扰。自动测试加载 FrameworkScene；无须手动提前进入游戏。完整运行保留 XML、失败首条堆栈和实际总数/耗时/跳过数。任何跳过、未发现或未运行不能写成全部通过。
4. 做下列正式交互、分辨率、压力和长期运行手动验收。全部技术验证通过后，按主持手册组织三人学习验证。

PlayMode 自动测试有界：启动≤45s、常规等待≤25s、三周期≤180s。它会使用正式 EUI 和同一 Runner，不修改正式资源，不保存测试指令到产品。真实帧率过低、页面未就绪或资源失败应返回错误，不能通过放宽断言隐藏。

## 2. 存档保护

- 自动测试只备份/操作 UnityFarm.MVP1.Progress.v1。运行前写入 runtime/automated-save-唯一ID.json 和 automated-save.pending；正常 TearDown 先退出 Gameplay，再写测试结果副本并恢复原值。原本不存在则只删除该键。
- 崩溃/手动中止时若留下 pending，先退出 Play Mode，再执行 Ember/UnityFarm/MVP1/P7/Restore Interrupted Test Save。保留所有备份/恢复副本；pending 未处理前测试拒绝继续。不能删除 pending 来跳过保护。
- 人工清档复用 Ember/UnityFarm/MVP1/P6/Save Validation/Backup And Start Fresh / Restore Backup。开工审计发现 P6 save-backup-pointer.txt 已存在；**先核对该备份并执行现有 Restore Backup**，再开始新的清档场次。该菜单会保留清档期间的数据副本。本轮未恢复或清除用户存档。
- 每名学习测试者独立清档，结束后恢复。严禁 PlayerPrefs.DeleteAll；不要删除整个注册表、persistentDataPath 或其它项目存档。

## 3. 正式功能回归（全部待执行）

下列是里程碑“功能验收”的映射；P0/P1 此处指缺陷优先级，不是开发阶段编号。结果栏仅由实际执行填写。

| ID | 操作与预期 | 结果/证据/缺陷 |
|---|---|---|
| F-01 | FrameworkScene → Main → Gameplay；可点击主控、Drone、两田、水井、锁定田，打开对应面板；所有对象/标记可见，相机不可移动 | 待执行 |
| F-02 | 3D Drone→drones[0] 和方法→Start/Update 各20次真实键鼠拖拽；Ghost移动，3D对象不被拖动；非Drone、槽1/2、界外、Esc取消拒绝且不残留 | 待执行 |
| F-03 | 未赋引用时无候选/不得加行；MoveTo/Harvest/Plant/Water参数仅有效两田和已解锁作物；取消不留半行；排序/跨槽/改参文本与实际参数一致 | 待执行 |
| F-04 | Start ReportStatus一次、Update重复完整遍；空Update无持续动作但有整遍计数；编辑锁覆盖引用、卡片、排序、删除、跨槽、参数确认；Stop解锁 | 待执行 |
| F-05 | 真实MoveTo到达后才能Harvest；故意未到位/错作物/空田/生长中收获返回对应原因；失败产量金币不变，无奖励特效 | 待执行 |
| F-06 | 小麦成功 +3累计/+6g、胡萝卜 +2累计/+6g；HUD、核心进度、结果、场景/日志一致；不把累计当库存 | 待执行 |
| F-07 | Plant→Growing→Ready；两种作物30s/20s；详情与SceneUI倒计时一致、成熟可辨；只成功时收获闪光及奖励文字 | 待执行 |
| F-08 | Water水花/土色/固定+10%，重复只刷新10s、不叠加；空田无收益；M1不依赖水井消耗；电量/自驱仅静态预告 | 待执行 |
| F-09 | 当前行高亮与真实动作顺序一致；同结果/接收者/目标/作物日志合并，异目标不串；成功产出独立，日志≤80条，无无限刷屏 | 待执行 |
| F-10 | 0.5x/1x/2x同时作用动作、生长、整遍节奏；短遍补剩余、长遍不追帧；停止保留世界、重置回滚本次检查点奖励但保留引用/代码 | 待执行 |
| F-11 | 新存档引导0～6只提示目标；两作物各至少2次真实收获且金币≥15才完成；重置回滚完成与本次奖励但不重发提示；已完成重入保留累计/跳强制引导 | 待执行 |
| F-12 | 中途退出重进引用/代码空、引导重开；已收获作物从完整生长期重建，无离线/初始奖励套利；Main/Gameplay/Settings、隐藏/退出取消动作和订阅，timeScale=1；品牌正确、无常驻GM，第三田仍锁定15g | 待执行 |

200ms 专项：1x，从 Run 点击的可定位视频帧到第一处已渲染的高亮/状态/动作帧，记录帧率、两帧时码、差值和证据。至少分别覆盖 Start报告与Start移动。结果必须小于200ms；采样菜单只读状态，不证明已渲染或低于200ms。无视频/时码时保持“未测”，不能凭感觉通过。

## 4. 压力与往返

- [ ] 手动30轮 Run→移动中Stop→重新Run→收获后Stop→Reset，另做重复Run/Stop/Reset快速点击；逐轮记录已提交收益是否保留、Reset是否回滚、位置/高亮/锁/草稿/Ghost/水花是否清理。
- [ ] Main↔Gameplay至少3次、Settings Push/Pop至少3次；各次6→0→6标记，无重复气泡/回调；Settings保留同一会话但不自动恢复Run。
- [ ] 参数窗打开、拖拽中、移动中、反馈中分别进入Settings或退出Gameplay；失焦/Esc/关闭页面清理，恢复后旧回调不能生效；停止PlayMode/应用后无异常。
- [ ] 空引用/失效Collider/错误身份等由PreviewScene负例与正式运行检查共同验证；不得在正式资源上保存故障。CSV错误使用既有测试Fixtures，不改正式表或ETBL。

| 轮次/路径 | 起始状态/速度 | 操作顺序 | 前/后金币与次数 | pending/锁/Ghost/标记/Scale | 实际结论/证据 |
|---|---|---|---|---|---|
| 待填 | | | | | |

## 5. 两档分辨率（必须实际切换）

分别在 Game View 下拉框创建并选择 **1920×1080、2560×1440** 固定尺寸；不是Free Aspect，不用窗口大小或Screen.SetResolution调用当作已切换证据。每档填写采样里的Screen.width/height并保留带尺寸的截图。

| 分辨率 | 全景/HUD/两个代码槽/方法卡同屏 | MoveTo、Harvest下拉展开可读 | 参数窗不遮目标、长列表滚动 | 两类拖拽各20次与边界/取消 | 六对象/标记无遮挡、相机冻结 | 结果/截图 |
|---|---|---|---|---|---|---|
| 1920×1080 | 待验 | 待验 | 待验 | 待验 | 待验 | |
| 2560×1440 | 待验 | 待验 | 待验 | 待验 | 待验 | |

若视图不满足50%场景空间或关键对象可点击要求，记录确切对象、分辨率、截图和复现；不先改相机或整套布局。只在确认阻断核心体验时按P0/P1修最小部分。

## 6. 三个完整再生长周期

技术测试者可按执行方案5.6配置最终双田顺序；这份清单不能交给学习测试者。Start为空或ReportStatus，Update顺序为 field_1 的 MoveTo/Harvest(wheat)/Plant(wheat)，再 field_2 的 MoveTo/Harvest(carrot)/Plant(carrot)。

从备份清档后的新场次开始，1x运行，使用 P7/Start 240s Runtime Recording，结束用 P7/Stop And Save Runtime Recording。原P5的90s采样不足以当然证明本项。P7采样最长240秒或达到容量后停止，不操作代码、不自动Run、不判断Gate；文件只在真实菜单执行后产生。

初始Ready收获记为“初始”，随后每块田各完成3次 Plant→完整Growing→Ready→Harvest；即两作物各至少4次成功收获，至少48g，实际若胡萝卜多收以真实结果算。不能把3遍Update或初始收获算3个生长周期。各周期记录Plant/Ready/Harvest时码、Harvest结果、增量、核心累计与位置。

| 作物/田 | 初始成功 | 再生长1 | 再生长2 | 再生长3 | 实际累计产量/成功次数/金币核对 | 证据 |
|---|---|---|---|---|---|---|
| wheat / field_1 | 待填 | | | | | |
| carrot / field_2 | 待填 | | | | | |

运行中抽查SceneUI与核心倒计时、短暂失败无奖励、顺序和日志上限。结束后Stop保留收益，Reset回到该场次检查点；重新加载存档不得恢复已回滚收益。

## 7. 收口回传

编译结论与环境、所有测试XML、技术清单真实结果、两档尺寸截图、200ms测量、三周期结果/采样、压力/往返记录、存档恢复确认，以及缺陷复现与复验。随后回传三名真人观察表。数据不足继续保持未勾选；技术验收通过也不能单独宣布MVP1完成。
