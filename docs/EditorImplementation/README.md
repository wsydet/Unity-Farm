# 游戏内置 IDE — 实现文件

> 这是《U农场》游戏内置代码编辑器的参考实现。
> 所有代码为纯 C#，可直接导入 Unity 项目使用。

## 文件与职责

| 文件 | 职责 | 关键类型 |
|------|------|---------|
| **EditorCore.cs** | 文本缓冲区、光标、选区、Undo/Redo | `EditorCore`, `CursorPosition`, `TextSelection` |
| **SyntaxHighlighter.cs** | Token 化 + 语法高亮 + 颜色主题 | `SyntaxHighlighter`, `RichToken`, `SyntaxTheme` |
| **AutoCompleteEngine.cs** | 上下文感知补全 + 模糊匹配 + 优先级 | `AutoCompleteEngine`, `Suggestion`, `CompletionContext` |
| **CodeExecutionBridge.cs** | 编辑器 → 3D 场景执行同步 | `CodeExecutionBridge`, `IGameCommand`, `HarvestCommand` |
| **ErrorDiagnostics.cs** | 友好的中文错误提示 + 一键修复 | `ErrorDiagnostics`, `Diagnostic` |
| **EditorManager.cs** | MonoBehaviour 入口，集成所有模块 | `EditorManager`, `ScriptParser` |

## 架构

```
用户键盘输入
    │
    ▼
EditorManager (MonoBehaviour)  ←── Unity 场景中的 GameObject
    │
    ├── EditorCore             ←── 纯数据层，文本缓冲区
    │     ├── Undo/Redo 栈
    │     ├── 光标/选区管理
    │     └── 事件通知 (OnTextChanged 等)
    │
    ├── SyntaxHighlighter      ←── 增量高亮，脏行缓存
    │     └── SyntaxTheme      ←── 可换肤的颜色方案
    │
    ├── AutoCompleteEngine     ←── 科技树绑定的补全数据库
    │     └── CompletionContext←── 上下文分析
    │
    ├── ErrorDiagnostics       ←── 三级错误 (致命/警告/建议)
    │     └── Levenshtein      ←── 拼写纠错
    │
    └── CodeExecutionBridge    ←── 三档速度执行
          └── IGameCommand     ←── 命令接口
```

## 关键设计决策

1. **核心与 UI 分离**：`EditorCore` 是纯数据层，不依赖 Unity。`EditorManager` 负责将数据渲染到 UI Toolkit。
2. **增量更新**：每次按键只重新高亮当前行，而非整个文档。
3. **等级绑定**：语法高亮、自动补全、错误消息措辞都与 `SyntaxLevel` 绑定。
4. **命令模式**：每个游戏行为实现 `IGameCommand` 接口，执行器不关心具体行为。
5. **友好报错**：错误消息根据玩家等级自动切换措辞风格（拟人化 → 半技术 → 编译器风格）。
6. **统一 UI 栈决策（v5.3）**：M1 卡片面板已确定为 **uGUI**（拖拽支持成熟）。uGUI 与 UI Toolkit 之间不支持跨系统拖放，因此正式实现二选一：编辑器渲染层改为 uGUI（推荐，InputField 原生支持中文 IME），或保留 UI Toolkit 但"卡片→文本"过渡走独立的导出接口。本仓库的核心逻辑是纯数据层，两种渲染栈均可复用。
7. **中文 IME 输入（v5.3）**：`EditorManager` 的示例输入路径基于 legacy `Input.inputString` 轮询，对中文 IME 组合输入支持差。正式实现应改走 TextField/InputField 焦点事件接收文本，`EditorCore` 仅作缓冲区后端。

## v5.3 修订记录

| 文件 | 修订 |
|------|------|
| `EditorCore.cs` | 修复有选区时输入不替换选区的 bug；新增 `ReplaceRange` 原子操作（单步 Undo、单次事件），`InsertText`/`InsertNewLine` 拆出无快照核心 |
| `EditorManager.cs` | 补全应用改为原子 `ReplaceRange`（不再逐字符删除）；正则静态化 + `Compiled`；`LoadTemplateCode` 解绑旧 Core 事件；补充 UI 栈与 IME 说明 |
| `CodeExecutionBridge.cs` | 修复断点恢复时跳过断点行（该行从未执行）的 bug；手动暂停/断点暂停统一为协程内等待（`WaitWhilePaused`），`Pause()` 真正生效；`FarmPlot.Harvest` 返回 `HarvestResult` 枚举（动画/产出仅 Success 触发）；`Plant` 禁止覆盖生长中作物；`IGameCommand` 契约注明禁嵌套协程 |
| `ErrorDiagnostics.cs` | 拼写检查跳过已声明标识符与声明位置（消除 `sail`→`sell` 类误报）；`Analyze` 先收集声明；`LooksLikeStatement` 正则支持无空格方法调用（修复分号漏判） |
| `SyntaxHighlighter.cs` | 游戏类型查表改为静态 `HashSet`（O(1) 查询） |

## 使用方式

1. 在 Unity 场景中创建 `CodeEditorPanel` GameObject
2. 挂载 `EditorManager` 和 `CodeExecutionBridge` 组件
3. 配置 UI Document 引用（UXML 中需要匹配 `name` 属性）
4. 在游戏控制台中调用 `editor.LoadTemplateCode()` 初始化模板

## 编辑器的三个进化阶段

```
阶段 1 (Lv1-2)： 按钮卡片 ←→ 卡片自动翻译为文本
阶段 2 (Lv3-5)： 辅助文本编辑器 (语法高亮 + 猫头鹰补全 + 友好报错)
阶段 3 (Lv6+)：  接近真实 IDE (多文件 + 断点 + 变量监视 + 性能分析)
```

## 依赖

- Unity 2021 LTS+ (UI Toolkit)
- 不需任何第三方插件
