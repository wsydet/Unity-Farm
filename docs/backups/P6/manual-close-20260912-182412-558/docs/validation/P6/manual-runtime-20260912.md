# P6 手动运行反馈与下拉框修复（2026-09-12）

## 实际证据

- 用户原话：“运行都没有问题，唯一的问题是移动和收获的卡片下拉框是全白色的，好像字体也是白色的，看不清内容，帮我修复这个应该就可以收口了”。记录为用户手动运行反馈，不推导测试数量、XML、逐项记录或修复后的视觉通过。
- 已读取 `product-generation.json`：2026-09-12 14:31:38 +08:00，`assets-prepared-binding-unchanged`，`bindingStructureUnchanged: true`。这证明前一轮正式资源制作已执行，不替代编译或玩法验证。
- 本轮磁盘检查：正式 EUIFarmParameterItem 中三份 Item Background 仍为 RGB 245/245/245；Item Label 的 TMP 字色为 RGB 244/238/213。旧制作器只设置 Template 和文字颜色，遗漏列表项背景与选中状态。

## 修复范围

- 仅 UnityFarm。三份参数下拉框（执行者、目标田地、作物）统一深绿底、奶白文字、金色勾选标记；悬停、选中、按下、禁用状态保持对比度，滚动条使用现有主题颜色。
- 原制作器复用同一配色函数，避免再次制作时退回默认白底。
- 正式资源修复通过 PrefabUtility Load/Save/Unload；执行前备份 Prefab、meta 与 Binding；校验绑定未变并读取保存后的资源颜色。无布局、字体、业务事件或参数选择逻辑变更，无需重新生成 Binding。
- 固定任务请求仅消费一次，失败不自动重试。菜单：`Ember/UnityFarm/MVP1/P6/Fix Parameter Dropdown Contrast`。
- 执行后的 `dropdown-contrast.json` 才能证明 Prefab 已保存；安装脚本不代表资源已执行。报告包含修改前后颜色、备份路径、Binding 状态和错误，不宣称 Unity 编译/运行/视觉通过。

## 最少剩余确认

1. 手动触发 Unity 编译；退出 Play/Prefab Mode。若一次性请求未成功执行，运行上述菜单一次，检查报告状态为 `prefab-saved-binding-unchanged`。
2. 重新进入 Gameplay，打开移动和收获卡片的参数列表：展开、悬停、选择、收起后均能读清内容，确认/取消仍正常。种植共用下拉框，顺便确认其作物选项可读。
3. 用户确认此次修复后的显示正常后，再记录 Gate P6 收口。不要求重做已反馈正常的整轮运行，不启动 P7。

当前 Unity MCP 不可用，本次未完成 Unity 编译验证。请在 Unity 中手动触发编译；如果仍有报错，请将首条编译错误及其完整堆栈发回当前对话。