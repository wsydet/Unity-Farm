// ============================================================
// EditorManager.cs — 编辑器集成管理器 (MonoBehaviour)
// ============================================================
// 设计思路：
//   这是将所有编辑器子模块粘合在一起的 MonoBehaviour。
//   挂载在场景中的 "CodeEditor" GameObject 上。
//
//   职责：
//   1. 持有所有子模块的引用
//   2. 监听键盘输入（通过 Unity Input System 或 legacy Input）
//   3. 将输入事件路由到 EditorCore
//   4. 触发语法高亮更新
//   5. 管理自动补全面板的显示/隐藏
//   6. 管理错误诊断的时机（实时 vs 点击运行时）
//   7. 提供公共 API 给其他系统（如 CodeExecutionBridge）
//
//   编辑器渲染：
//   - 使用 UI Toolkit (UI Document) 渲染界面
//   - 行号区域：独立的 ScrollView + Label 列表
//   - 代码编辑区：TextField 或自定义 VisualElement
//   - 自动补全弹出面板：一个浮动的 ListView
//   - 控制台面板：底部的 ScrollView + Log 条目
//
//   ⚠️ UI 栈决策（v5.3 修订，见 MVP 里程碑文档技术方案）：
//   M1 面板已确定为 uGUI（拖拽支持成熟）。uGUI 与 UI Toolkit 之间不支持跨系统拖放，
//   因此正式实现时二选一：
//     a) 编辑器渲染层改为 uGUI（推荐：InputField 原生支持中文 IME，与 M1 面板统一）；
//     b) 保留 UI Toolkit，但"卡片→文本"的过渡必须通过独立的导出接口，
//        而不是从 uGUI 面板直接拖进 UI Toolkit 编辑器。
//   本文件的核心逻辑（EditorCore/AutoComplete/Diagnostics）是纯数据层，与渲染栈无关。
//
//   ⚠️ 中文 IME 输入（重要）：
//   下方 HandleKeyboardInput 用 legacy Input.inputString 轮询字符，
//   该方法对 IME 组合输入（中文注释、中文变量名）支持很差——中文游戏会打不出字。
//   正式实现应改走 UI Toolkit TextField / uGUI InputField 的焦点事件接收文本，
//   EditorCore 只作为缓冲区后端。若保留轮询方案，至少要在编辑器获得焦点时
//   禁用 Input.imeCompositionMode 的手动管理并依赖操作系统输入法钩子。
//
//   简化处理：
//   上述 UI 渲染细节用 UI Toolkit Builder 或 USS 实现，
//   这里只展示核心逻辑的 C# 驱动代码。
// ============================================================

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FarmCodeEditor
{
    /// <summary>
    /// 编辑器管理器——MonoBehaviour 入口
    /// 挂载在场景中的 CodeEditorPanel GameObject 上
    /// </summary>
    public class EditorManager : MonoBehaviour
    {
        // ===== 子模块 =====
        public EditorCore Core { get; private set; }
        public SyntaxHighlighter Highlighter { get; private set; }
        public AutoCompleteEngine AutoComplete { get; private set; }
        public ErrorDiagnostics Diagnostics { get; private set; }
        public CodeExecutionBridge Executor { get; private set; }

        // ===== 配置 =====
        public SyntaxLevel CurrentLevel
        {
            get => _currentLevel;
            set
            {
                _currentLevel = value;
                Highlighter.CurrentLevel = value;
                AutoComplete.CurrentLevel = value;
                Diagnostics.PlayerLevel = value;
                RefreshAllHighlights();
            }
        }
        private SyntaxLevel _currentLevel = SyntaxLevel.Commands;

        // ===== UI 状态 =====
        private bool _isAutoCompleteVisible;
        private List<Suggestion> _currentSuggestions;
        private int _selectedSuggestionIndex;

        // ===== UI Toolkit 引用 =====
        [Header("UI Document 引用")]
        [SerializeField] private UIDocument _uiDocument;
        private ScrollView _lineNumberScrollView;
        private ScrollView _codeScrollView;
        private TextField _codeInputField;
        private VisualElement _autoCompletePanel;
        private ScrollView _consoleScrollView;
        private Label _lineNumbersLabel;
        private VisualElement _cursorHighlight;

        // ===== 键盘状态 =====
        private float _keyRepeatTimer;
        private KeyCode _lastKey;
        private const float KeyRepeatDelay = 0.5f;
        private const float KeyRepeatRate = 0.03f;

        // ================================================================
        // Unity 生命周期
        // ================================================================

        void Awake()
        {
            // 初始化所有子模块
            Core = new EditorCore();
            Highlighter = new SyntaxHighlighter();
            AutoComplete = new AutoCompleteEngine();
            Diagnostics = new ErrorDiagnostics();
            Executor = GetComponent<CodeExecutionBridge>();

            // 订阅事件
            Core.OnTextChanged += OnTextChanged;
            Core.OnCursorMoved += OnCursorMoved;
            Core.OnLineCountChanged += OnLineCountChanged;

            if (Executor != null)
            {
                Executor.OnLineExecuting += OnExecutionLineChanged;
                Executor.OnLineCompleted += OnExecutionLineCompleted;
                Executor.OnLog += OnConsoleLog;
            }
        }

        void Start()
        {
            // 初始化 UI Toolkit 引用
            if (_uiDocument != null)
            {
                var root = _uiDocument.rootVisualElement;

                // 绑定 UI 元素（名称需与 UXML 中的 name 属性一致）
                _lineNumberScrollView = root.Q<ScrollView>("line-numbers");
                _codeScrollView = root.Q<ScrollView>("code-scroll");
                _codeInputField = root.Q<TextField>("code-input");
                _autoCompletePanel = root.Q<VisualElement>("autocomplete-panel");
                _consoleScrollView = root.Q<ScrollView>("console-output");
                _lineNumbersLabel = root.Q<Label>("line-numbers-content");
                _cursorHighlight = root.Q<VisualElement>("cursor-highlight");

                // 初始渲染
                RefreshAllHighlights();
                RenderLineNumbers();
            }

            // 初始模板代码
            if (Core.LineCount == 1 && string.IsNullOrEmpty(Core.GetLine(0)))
            {
                LoadTemplateCode();
            }
        }

        void Update()
        {
            HandleKeyboardInput();
        }

        // ================================================================
        // 键盘输入处理（核心交互）
        // ================================================================

        private void HandleKeyboardInput()
        {
            // 处理特殊组合键
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            // Ctrl+Z: Undo
            if (ctrl && Input.GetKeyDown(KeyCode.Z))
            {
                Core.Undo();
                return;
            }

            // Ctrl+Y: Redo
            if (ctrl && Input.GetKeyDown(KeyCode.Y))
            {
                Core.Redo();
                return;
            }

            // Ctrl+A: 全选
            if (ctrl && Input.GetKeyDown(KeyCode.A))
            {
                Core.SelectAll();
                return;
            }

            // Ctrl+C / Ctrl+X / Ctrl+V——在 Unity 中，这些由操作系统的剪贴板处理
            // 这里省略具体实现，核心思路是将选中文本写入 GUIUtility.systemCopyBuffer

            // Tab: 自动补全选择或插入缩进
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (_isAutoCompleteVisible && _currentSuggestions.Count > 0)
                {
                    ApplySuggestion(_currentSuggestions[_selectedSuggestionIndex]);
                    return;
                }
                if (shift) { Core.Unindent(); return; }
                Core.InsertTab();
                return;
            }

            // Escape: 关闭补全面板
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_isAutoCompleteVisible) { HideAutoComplete(); return; }
            }

            // 上下箭头：在补全列表中导航
            if (_isAutoCompleteVisible && Input.GetKeyDown(KeyCode.UpArrow))
            {
                _selectedSuggestionIndex = Mathf.Max(0, _selectedSuggestionIndex - 1);
                UpdateAutoCompleteSelection();
                return;
            }
            if (_isAutoCompleteVisible && Input.GetKeyDown(KeyCode.DownArrow))
            {
                _selectedSuggestionIndex = Mathf.Min(_currentSuggestions.Count - 1, _selectedSuggestionIndex + 1);
                UpdateAutoCompleteSelection();
                return;
            }

            // Enter: 选择补全项 / 换行
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                if (_isAutoCompleteVisible && _currentSuggestions.Count > 0)
                {
                    ApplySuggestion(_currentSuggestions[_selectedSuggestionIndex]);
                    return;
                }
                Core.InsertNewLine();
                return;
            }

            // 方向键：移动光标
            if (Input.GetKeyDown(KeyCode.LeftArrow))  { Core.MoveCursorLeft(); return; }
            if (Input.GetKeyDown(KeyCode.RightArrow)) { Core.MoveCursorRight(); return; }
            if (Input.GetKeyDown(KeyCode.UpArrow))    { Core.MoveCursorUp(); return; }
            if (Input.GetKeyDown(KeyCode.DownArrow))  { Core.MoveCursorDown(); return; }
            if (Input.GetKeyDown(KeyCode.Home))       { Core.MoveCursorToLineStart(); return; }
            if (Input.GetKeyDown(KeyCode.End))        { Core.MoveCursorToLineEnd(); return; }

            // Backspace / Delete
            if (Input.GetKeyDown(KeyCode.Backspace)) { Core.DeleteBackward(); return; }
            if (Input.GetKeyDown(KeyCode.Delete))    { Core.DeleteForward(); return; }

            // 普通字符输入
            // Unity 中捕获文本输入的最佳方式是使用 Event.current（OnGUI）
            // 或 Input.inputString。这里使用 polling 方式演示：
            string inputString = Input.inputString;
            foreach (char c in inputString)
            {
                // 过滤掉控制字符（方向键、Backspace 等会产生 \b 等字符）
                if (c == '\b' || c == '\n' || c == '\r') continue;
                if (char.IsControl(c)) continue;

                // 自动配对括号
                if (c == '(' || c == '[' || c == '{' || c == '"' || c == '\'')
                {
                    Core.AutoPairCharacter(c);
                }
                else
                {
                    Core.InsertChar(c);
                }
            }
        }

        // ================================================================
        // 事件响应
        // ================================================================

        private void OnTextChanged()
        {
            // 触发增量语法高亮
            int dirtyLine = Core.Cursor.Line;
            Highlighter.MarkDirty(dirtyLine);

            // 实时错误检查（仅当前行）
            var lineDiags = Diagnostics.CheckSingleLine(Core.GetLine(dirtyLine), dirtyLine);
            UpdateErrorUnderlines(dirtyLine, lineDiags);

            // 更新自动补全
            UpdateAutoComplete();

            // 渲染
            RenderCodeLines();
            RenderLineNumbers();
            UpdateCursorPosition();
        }

        private void OnCursorMoved()
        {
            UpdateCursorPosition();
            UpdateAutoComplete();
        }

        private void OnLineCountChanged(int newCount)
        {
            Highlighter.MarkDirtyFrom(Core.Cursor.Line);
            RenderLineNumbers();
        }

        /// <summary>
        /// 当执行桥接器开始执行某行时——高亮该行
        /// </summary>
        private void OnExecutionLineChanged(int lineNumber)
        {
            // 设置执行行高亮（黄色背景）
            // 编辑器中的该行行号处显示 ▶ 箭头
            if (lineNumber < 0 || lineNumber >= Core.LineCount) return;
            HighlightExecutionLine(lineNumber);
        }

        /// <summary>
        /// 当执行桥接器完成某行时——取消高亮
        /// </summary>
        private void OnExecutionLineCompleted(int lineNumber)
        {
            ClearExecutionHighlight(lineNumber);
        }

        /// <summary>
        /// 控制台日志
        /// </summary>
        private void OnConsoleLog(string message)
        {
            AddConsoleEntry(message);
        }

        // ================================================================
        // 自动补全
        // ================================================================

        private void UpdateAutoComplete()
        {
            // 收集当前文档中的变量和函数声明
            var declaredVars = CollectDeclaredVariables();
            var declaredFuncs = CollectDeclaredFunctions();

            var context = AutoCompleteEngine.BuildContext(Core, declaredVars, declaredFuncs);
            var suggestions = AutoComplete.GetSuggestions(context, maxResults: 5);

            if (suggestions.Count > 0 && !string.IsNullOrEmpty(context.WordAtCursor))
            {
                ShowAutoComplete(suggestions);
            }
            else
            {
                HideAutoComplete();
            }
        }

        private void ShowAutoComplete(List<Suggestion> suggestions)
        {
            _currentSuggestions = suggestions;
            _selectedSuggestionIndex = 0;
            _isAutoCompleteVisible = true;

            if (_autoCompletePanel != null)
            {
                _autoCompletePanel.style.display = DisplayStyle.Flex;
                RenderAutoCompleteItems();
                // 定位到光标下方
                PositionAutoCompletePanel();
            }
        }

        private void HideAutoComplete()
        {
            _isAutoCompleteVisible = false;
            _currentSuggestions = null;
            if (_autoCompletePanel != null)
            {
                _autoCompletePanel.style.display = DisplayStyle.None;
            }
        }

        private void ApplySuggestion(Suggestion suggestion)
        {
            // 原子替换：一次操作、一步 Undo（v5.3 修复：原实现逐字符 DeleteBackward，
            // 一次补全产生 N+1 步 Undo 和 N 次重绘/事件）
            var context = AutoCompleteEngine.BuildContext(Core, new List<string>(), new List<string>());
            string partialWord = context.WordAtCursor;
            if (!string.IsNullOrEmpty(partialWord))
            {
                int startCol = Core.Cursor.Column - partialWord.Length;
                var start = new CursorPosition(Core.Cursor.Line, startCol);
                Core.ReplaceRange(start, Core.Cursor, suggestion.InsertText);
            }
            else
            {
                Core.InsertText(suggestion.InsertText);
            }
            AutoComplete.RecordUsage(suggestion.DisplayText);
            HideAutoComplete();
        }

        private void RenderAutoCompleteItems()
        {
            if (_autoCompletePanel == null || _currentSuggestions == null) return;
            _autoCompletePanel.Clear();

            for (int i = 0; i < _currentSuggestions.Count; i++)
            {
                var sug = _currentSuggestions[i];
                var item = new VisualElement();
                item.AddToClassList("autocomplete-item");
                if (i == _selectedSuggestionIndex)
                    item.AddToClassList("autocomplete-item--selected");

                var icon = new Label(sug.IconGlyph);
                icon.AddToClassList("autocomplete-icon");

                var textContainer = new VisualElement();
                textContainer.AddToClassList("autocomplete-text");

                var name = new Label(sug.DisplayText);
                name.AddToClassList("autocomplete-name");

                var desc = new Label(sug.Description);
                desc.AddToClassList("autocomplete-desc");

                textContainer.Add(name);
                textContainer.Add(desc);
                item.Add(icon);
                item.Add(textContainer);

                int index = i; // 闭包捕获
                item.RegisterCallback<ClickEvent>(evt => ApplySuggestion(_currentSuggestions[index]));

                _autoCompletePanel.Add(item);
            }
        }

        private void UpdateAutoCompleteSelection()
        {
            RenderAutoCompleteItems();
        }

        private void PositionAutoCompletePanel()
        {
            // 根据光标的屏幕位置定位补全面板
            // 实际实现需要计算 TextField 中光标位置的像素坐标
            // 这里省略像素级计算
        }

        // ================================================================
        // 渲染
        // ================================================================

        /// <summary>
        /// 刷新指定行的高亮
        /// </summary>
        private void RefreshLineHighlight(int lineNumber)
        {
            string text = Core.GetLine(lineNumber);
            string richText = Highlighter.GenerateRichTextLine(lineNumber, text);
            // 将 richText 写入对应的 UI Label
        }

        /// <summary>
        /// 刷新所有行的高亮
        /// </summary>
        private void RefreshAllHighlights()
        {
            Highlighter.ClearCache();
            for (int i = 0; i < Core.LineCount; i++)
            {
                RefreshLineHighlight(i);
            }
        }

        /// <summary>
        /// 渲染代码行（将语法高亮后的文本写入 UI）
        /// </summary>
        private void RenderCodeLines()
        {
            // 实际实现中，这里将 Highlighter 输出的 RichToken 列表
            // 渲染为 UI Toolkit 的 VisualElement 树。
            // 每个 RichToken → 一个 Label，设置其颜色。
            // 出于性能考虑，可以采用虚拟化：只渲染视口内可见的行。
        }

        /// <summary>
        /// 渲染行号栏
        /// </summary>
        private void RenderLineNumbers()
        {
            if (_lineNumbersLabel == null) return;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Core.LineCount; i++)
            {
                // 如果有断点，行号前显示 🔴
                bool hasBreakpoint = Executor != null && Executor.HasBreakpoint(i);
                sb.AppendLine(hasBreakpoint ? $"🔴 {i + 1,3}" : $"   {i + 1,3}");
            }
            _lineNumbersLabel.text = sb.ToString();
        }

        /// <summary>
        /// 更新光标位置（在 UI 中移动光标指示器）
        /// </summary>
        private void UpdateCursorPosition()
        {
            // 计算光标在 TextField 中的像素位置
            // 移动 _cursorHighlight VisualElement
        }

        /// <summary>
        /// 高亮执行行（黄色背景）
        /// </summary>
        private void HighlightExecutionLine(int lineNumber)
        {
            // 在行号栏显示 ▶ 箭头
            // 在代码行添加 execution-highlight 样式
        }

        private void ClearExecutionHighlight(int lineNumber)
        {
            // 移除执行高亮样式
        }

        /// <summary>
        /// 在指定行显示错误波浪线
        /// </summary>
        private void UpdateErrorUnderlines(int lineNumber, List<Diagnostic> diagnostics)
        {
            // 清除该行的旧错误标记
            // 添加新的红色/黄色波浪线 VisualElement
            foreach (var diag in diagnostics)
            {
                // 在 diag.ColumnStart 到 diag.ColumnEnd 处添加下划线
                // 点击弹出修复建议
            }
        }

        /// <summary>
        /// 添加控制台条目
        /// </summary>
        private void AddConsoleEntry(string message)
        {
            if (_consoleScrollView == null) return;
            var entry = new Label(message);
            entry.AddToClassList("console-entry");
            _consoleScrollView.Add(entry);
            // 自动滚动到底部
            _consoleScrollView.verticalScroller.value = _consoleScrollView.verticalScroller.highValue;
        }

        // ================================================================
        // 公共 API（供 UI 按钮调用）
        // ================================================================

        public void OnRunButtonClicked()
        {
            // 点击运行按钮：先进行完整的错误检查
            var allLines = new List<string>();
            for (int i = 0; i < Core.LineCount; i++)
                allLines.Add(Core.GetLine(i));

            var diagnostics = Diagnostics.Analyze(allLines);
            var errors = diagnostics.FindAll(d => d.Severity == ErrorSeverity.Error);

            if (errors.Count > 0)
            {
                // 有错误，先展示在编辑器中
                foreach (var error in errors)
                {
                    UpdateErrorUnderlines(error.LineNumber, new List<Diagnostic> { error });
                    AddConsoleEntry($"🔴 第{error.LineNumber + 1}行: {error.ShortMessage}");
                }
                AddConsoleEntry($"⚠️ 发现 {errors.Count} 个错误，请修复后再运行。");
                return;
            }

            // 编译并执行
            var parser = new ScriptParser(); // 本文件未实现，见解释器设计
            var instructions = parser.Parse(allLines);
            Executor?.LoadInstructions(instructions);
            Executor?.Run();
        }

        public void OnStopButtonClicked()
        {
            Executor?.Stop();
        }

        public void OnSpeedButtonClicked(int speedLevel)
        {
            if (Executor == null) return;
            Executor.Speed = speedLevel switch
            {
                0 => ExecutionSpeed.StepByStep,
                1 => ExecutionSpeed.Fast,
                2 => ExecutionSpeed.Instant,
                _ => ExecutionSpeed.StepByStep
            };
        }

        public void OnLineNumberClicked(int lineNumber)
        {
            // 点击行号 = 切换断点
            Executor?.ToggleBreakpoint(lineNumber);
            RenderLineNumbers();
        }

        /// <summary>
        /// 加载模板代码（新玩家初始体验）
        /// </summary>
        public void LoadTemplateCode()
        {
            // 根据 CurrentLevel 加载不同的模板
            string template = CurrentLevel switch
            {
                SyntaxLevel.Commands =>
                    "// 🤖 欢迎来到U农场！\n" +
                    "// 在下面写下你的第一条指令，然后点击 ▶ 运行\n" +
                    "// 试试看：输入 harvest 然后按 Tab 选择田地\n\n" +
                    "Harvest(\"field_1\");\n",

                SyntaxLevel.Variables =>
                    "// 📊 变量可以帮助你追踪资源数量\n" +
                    "int wheat = Storage.Get(\"wheat\");\n" +
                    "if (wheat >= 10)\n" +
                    "{\n" +
                    "    Craft(\"bread\", 2);\n" +
                    "}\n",

                SyntaxLevel.Keywords =>
                    "// 🔄 使用循环让机器自动工作\n" +
                    "for (int i = 0; i < Farm.Plots.Count; i++)\n" +
                    "{\n" +
                    "    var plot = Farm.Plots[i];\n" +
                    "    if (plot.IsReady)\n" +
                    "    {\n" +
                    "        drone.Harvest(plot.Name);\n" +
                    "    }\n" +
                    "}\n",

                _ => "// ✨ 开始写代码吧！\n"
            };

            // 替换前先解绑旧 Core 的事件，避免旧缓冲区的残留订阅（v5.3 修复）
            if (Core != null)
            {
                Core.OnTextChanged -= OnTextChanged;
                Core.OnCursorMoved -= OnCursorMoved;
                Core.OnLineCountChanged -= OnLineCountChanged;
            }

            // 重新初始化 Core（替换默认空文本）
            Core = new EditorCore(template);
            Core.OnTextChanged += OnTextChanged;
            Core.OnCursorMoved += OnCursorMoved;
            Core.OnLineCountChanged += OnLineCountChanged;
            RefreshAllHighlights();
            RenderLineNumbers();
        }

        // ================================================================
        // 辅助
        // ================================================================

        // ===== 正则缓存（v5.3：静态 + Compiled，避免每次按键都 new Regex 全文扫描） =====
        private static readonly System.Text.RegularExpressions.Regex VarDeclRegex =
            new System.Text.RegularExpressions.Regex(@"(int|float|string|bool|var)\s+(\w+)\s*=",
                System.Text.RegularExpressions.RegexOptions.Compiled);

        private static readonly System.Text.RegularExpressions.Regex FuncDeclRegex =
            new System.Text.RegularExpressions.Regex(@"(void|int|float|string|bool)\s+(\w+)\s*\(",
                System.Text.RegularExpressions.RegexOptions.Compiled);

        private List<string> CollectDeclaredVariables()
        {
            var vars = new List<string>();
            // 简单正则扫描整个文档
            for (int i = 0; i < Core.LineCount; i++)
            {
                foreach (System.Text.RegularExpressions.Match m in VarDeclRegex.Matches(Core.GetLine(i)))
                {
                    vars.Add(m.Groups[2].Value);
                }
            }
            return vars;
        }

        private List<string> CollectDeclaredFunctions()
        {
            var funcs = new List<string>();
            for (int i = 0; i < Core.LineCount; i++)
            {
                foreach (System.Text.RegularExpressions.Match m in FuncDeclRegex.Matches(Core.GetLine(i)))
                {
                    funcs.Add(m.Groups[2].Value);
                }
            }
            return funcs;
        }
    }

    // ================================================================
    // ScriptParser 的存根定义
    // （实际实现在解释器模块中）
    // ================================================================

    /// <summary>
    /// 脚本解析器——将代码文本编译为 ExecutableInstruction 列表
    /// 这是连接"代码编辑器"和"游戏执行"的关键桥梁
    /// </summary>
    public class ScriptParser
    {
        /// <summary>
        /// 解析所有代码行，返回可执行指令列表
        /// 这是解释器模块的核心，具体实现见解释器设计文档
        /// </summary>
        public List<ExecutableInstruction> Parse(List<string> lines)
        {
            var instructions = new List<ExecutableInstruction>();

            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i].Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("//"))
                    continue; // 跳过空行和注释

                // === 命令匹配（简化版，实际应为 AST 解析） ===

                // Harvest("plotName")
                if (line.StartsWith("Harvest(") || line.StartsWith("harvest("))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(line, @"[Hh]arvest\(""([^""]+)""\)");
                    if (match.Success)
                    {
                        instructions.Add(new ExecutableInstruction
                        {
                            SourceLine = i,
                            SourceText = line,
                            Command = new HarvestCommand(),
                            Arguments = new Dictionary<string, object> { { "plotName", match.Groups[1].Value } }
                        });
                    }
                }
                // Plant("plotName", "cropType")
                else if (line.StartsWith("Plant(") || line.StartsWith("plant("))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(line, @"[Pp]lant\(""([^""]+)"",\s*""([^""]+)""\)");
                    if (match.Success)
                    {
                        instructions.Add(new ExecutableInstruction
                        {
                            SourceLine = i,
                            SourceText = line,
                            Command = new PlantCommand(),
                            Arguments = new Dictionary<string, object>
                            {
                                { "plotName", match.Groups[1].Value },
                                { "cropType", match.Groups[2].Value }
                            }
                        });
                    }
                }
                // 更多命令匹配...
            }

            return instructions;
        }
    }

    /// <summary>
    /// Plant 命令（存根）
    /// </summary>
    public class PlantCommand : IGameCommand
    {
        public string CommandName => "Plant";

        public IEnumerator Execute(Dictionary<string, object> args, Action<string> onLog)
        {
            string plotName = args.TryGetValue("plotName", out var p) ? p.ToString() : "unknown";
            string cropType = args.TryGetValue("cropType", out var c) ? c.ToString() : "wheat";
            onLog($"🌱 正在 {plotName} 播种 {cropType}...");
            yield return new WaitForSeconds(0.4f);
            onLog($"✅ {plotName} 播种完成！");
        }
    }
}
