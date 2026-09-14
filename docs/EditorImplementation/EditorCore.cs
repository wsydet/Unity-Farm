// ============================================================
// EditorCore.cs — 游戏内代码编辑器的核心控制器
// ============================================================
// 设计思路：
//   编辑器不是操作系统级别的文本编辑器，而是针对"几十行代码"优化的
//   游戏专用编辑器。核心设计取舍：
//
//   1. 用 List<string> 存每一行文本（而非单个大字符串）
//      → 行号天然对应 index+1，插入/删除一行代价 O(n)，但对 <200 行足够
//   2. 光标用 (line, column) 二元组定位
//      → 天然对应"第几行第几个字符"，逻辑清晰
//   3. 选区用 (startLine, startCol) → (endLine, endCol)
//      → 支持跨行选择
//   4. Undo/Redo 用快照栈，记录完整的 BufferState
//      → 简单可靠，不需要 diff/patch，快照数量限制在 50 以内
//   5. 文本变更通过 event 通知 UI 层重绘
//      → 编辑器核心不依赖任何 Unity UI，纯数据层
//
//   UI 绑定说明：
//   在 Unity 中，此 Core 会被一个 MonoBehaviour 持有，该 MB 负责：
//   - 监听键盘输入（Input System 或 OnGUI）
//   - 将输入转换为 Core 的方法调用（InsertChar, DeleteChar, etc.）
//   - 订阅 Core 的 OnTextChanged 事件来刷新 UI Toolkit 的 TextField
//   - 管理 ScrollView 的滚动
// ============================================================

using System;
using System.Collections.Generic;
using System.Text;

namespace FarmCodeEditor
{
    /// <summary>
    /// 光标的二维定位
    /// </summary>
    public struct CursorPosition
    {
        public int Line;   // 0-based
        public int Column; // 0-based

        public CursorPosition(int line, int column)
        {
            Line = line;
            Column = column;
        }

        public override string ToString() => $"({Line}:{Column})";
    }

    /// <summary>
    /// 文本选区
    /// </summary>
    public struct TextSelection
    {
        public CursorPosition Start;
        public CursorPosition End;
        public bool HasSelection => !Start.Equals(End);

        /// <summary>
        /// 返回规范化的选区（start 在 end 之前）
        /// </summary>
        public TextSelection Normalized()
        {
            if (Start.Line < End.Line) return this;
            if (Start.Line == End.Line && Start.Column <= End.Column) return this;
            return new TextSelection { Start = End, End = Start };
        }
    }

    /// <summary>
    /// 用于 Undo/Redo 的缓冲区快照
    /// </summary>
    public struct BufferSnapshot
    {
        public List<string> Lines;
        public CursorPosition Cursor;
    }

    /// <summary>
    /// 编辑器核心——纯数据层，不依赖 Unity
    /// </summary>
    public class EditorCore
    {
        // ===== 文本缓冲区 =====
        private List<string> _lines;
        public IReadOnlyList<string> Lines => _lines;
        public int LineCount => _lines.Count;

        // ===== 光标与选区 =====
        public CursorPosition Cursor { get; private set; }
        public TextSelection Selection { get; private set; }

        // ===== Undo/Redo =====
        private const int MaxUndoSteps = 50;
        private Stack<BufferSnapshot> _undoStack = new Stack<BufferSnapshot>();
        private Stack<BufferSnapshot> _redoStack = new Stack<BufferSnapshot>();

        // ===== 事件 =====
        public event Action OnTextChanged;     // 文本内容变化
        public event Action OnCursorMoved;      // 光标移动
        public event Action<int> OnLineCountChanged; // 行数变化（用于更新行号栏）

        // ===== 只读标志 =====
        public bool IsReadOnly { get; set; } = false;

        // ===== 文件元数据 =====
        public string FileName { get; set; } = "untitled.cs";
        public bool IsDirty { get; private set; } = false;

        // ================================================================
        // 初始化
        // ================================================================

        public EditorCore(string initialText = "")
        {
            _lines = new List<string>();
            if (string.IsNullOrEmpty(initialText))
            {
                _lines.Add(""); // 至少有一个空行
            }
            else
            {
                _lines.AddRange(initialText.Split('\n'));
            }
            Cursor = new CursorPosition(0, 0);
            Selection = new TextSelection { Start = Cursor, End = Cursor };
            SaveSnapshot(); // 初始状态入栈
        }

        // ================================================================
        // 获取完整文本
        // ================================================================

        public string GetFullText()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < _lines.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(_lines[i]);
            }
            return sb.ToString();
        }

        public string GetLine(int index)
        {
            if (index < 0 || index >= _lines.Count) return "";
            return _lines[index];
        }

        // ================================================================
        // 编辑操作
        // ================================================================

        /// <summary>
        /// 在当前光标位置插入一个字符
        /// </summary>
        public void InsertChar(char c)
        {
            if (IsReadOnly) return;

            // 修复：有选区时输入应替换选区（标准编辑器行为）。
            // 快照必须先于选区删除保存，否则撤销会丢失被替换的选区内容；
            // 整个操作只产生一步 Undo（选区内删除不单独记快照）
            SaveSnapshot();
            DeleteSelectionCore(saveSnapshot: false);

            var line = _lines[Cursor.Line];
            _lines[Cursor.Line] = line.Insert(Cursor.Column, c.ToString());
            Cursor = new CursorPosition(Cursor.Line, Cursor.Column + 1);
            ClearSelection();
            IsDirty = true;
            OnTextChanged?.Invoke();
        }

        /// <summary>
        /// 在当前光标位置插入字符串（有选区时替换选区，一步 Undo）
        /// </summary>
        public void InsertText(string text)
        {
            if (IsReadOnly || string.IsNullOrEmpty(text)) return;
            SaveSnapshot();
            DeleteSelectionCore(saveSnapshot: false);
            InsertTextCore(text);
        }

        /// <summary>
        /// 原子替换：将 [start, end) 范围替换为 text（单次 Undo、单次事件）。
        /// 供自动补全等"先删后插"场景使用，避免逐字符删除产生 N+1 步 Undo 和 N 次重绘。
        /// </summary>
        public void ReplaceRange(CursorPosition start, CursorPosition end, string text)
        {
            if (IsReadOnly) return;

            SaveSnapshot();          // 快照必须先于删除：整个替换 = 一步 Undo，撤销可还原被替换内容
            var norm = new TextSelection { Start = start, End = end }.Normalized();
            Selection = norm;
            DeleteSelectionCore(saveSnapshot: false);
            InsertTextCore(text ?? "");
        }

        /// <summary>
        /// 插入文本的核心逻辑（不含选区处理与快照，由调用方保证）
        /// </summary>
        private void InsertTextCore(string text)
        {
            var parts = text.Split('\n');
            if (parts.Length == 1)
            {
                // 单行插入
                var line = _lines[Cursor.Line];
                _lines[Cursor.Line] = line.Insert(Cursor.Column, text);
                Cursor = new CursorPosition(Cursor.Line, Cursor.Column + text.Length);
            }
            else
            {
                // 多行插入（如粘贴多行代码）
                var currentLine = _lines[Cursor.Line];
                var beforeCursor = currentLine.Substring(0, Cursor.Column);
                var afterCursor = currentLine.Substring(Cursor.Column);

                // 第一行：beforeCursor + parts[0]
                _lines[Cursor.Line] = beforeCursor + parts[0];

                // 中间行：parts[1..n-1]
                for (int i = 1; i < parts.Length - 1; i++)
                {
                    _lines.Insert(Cursor.Line + i, parts[i]);
                }

                // 最后一行：parts[n-1] + afterCursor
                _lines.Insert(Cursor.Line + parts.Length - 1, parts[parts.Length - 1] + afterCursor);

                Cursor = new CursorPosition(
                    Cursor.Line + parts.Length - 1,
                    parts[parts.Length - 1].Length
                );
                OnLineCountChanged?.Invoke(LineCount);
            }

            ClearSelection();
            IsDirty = true;
            OnTextChanged?.Invoke();
        }

        /// <summary>
        /// 按回车键——拆分当前行（有选区时先替换选区，一步 Undo）
        /// </summary>
        public void InsertNewLine()
        {
            if (IsReadOnly) return;
            SaveSnapshot();
            DeleteSelectionCore(saveSnapshot: false);

            var currentLine = _lines[Cursor.Line];
            var beforeCursor = currentLine.Substring(0, Cursor.Column);
            var afterCursor = currentLine.Substring(Cursor.Column);

            // 智能缩进：检查当前行的前导空格
            string indent = GetAutoIndent(currentLine);

            _lines[Cursor.Line] = beforeCursor;
            _lines.Insert(Cursor.Line + 1, indent + afterCursor);
            Cursor = new CursorPosition(Cursor.Line + 1, indent.Length);
            ClearSelection();
            IsDirty = true;
            OnTextChanged?.Invoke();
            OnLineCountChanged?.Invoke(LineCount);
        }

        /// <summary>
        /// 删除光标前一个字符（Backspace）
        /// </summary>
        public void DeleteBackward()
        {
            if (IsReadOnly) return;

            if (Selection.HasSelection)
            {
                DeleteSelection();
                return;
            }

            if (Cursor.Column > 0)
            {
                // 删除光标前一个字符
                SaveSnapshot();
                var line = _lines[Cursor.Line];
                _lines[Cursor.Line] = line.Remove(Cursor.Column - 1, 1);
                Cursor = new CursorPosition(Cursor.Line, Cursor.Column - 1);
                IsDirty = true;
                OnTextChanged?.Invoke();
            }
            else if (Cursor.Line > 0)
            {
                // 光标在行首——合并到上一行
                SaveSnapshot();
                var prevLine = _lines[Cursor.Line - 1];
                var currentLine = _lines[Cursor.Line];
                var newColumn = prevLine.Length;
                _lines[Cursor.Line - 1] = prevLine + currentLine;
                _lines.RemoveAt(Cursor.Line);
                Cursor = new CursorPosition(Cursor.Line - 1, newColumn);
                IsDirty = true;
                OnTextChanged?.Invoke();
                OnLineCountChanged?.Invoke(LineCount);
            }
        }

        /// <summary>
        /// 删除光标后一个字符（Delete）
        /// </summary>
        public void DeleteForward()
        {
            if (IsReadOnly) return;

            if (Selection.HasSelection)
            {
                DeleteSelection();
                return;
            }

            var line = _lines[Cursor.Line];
            if (Cursor.Column < line.Length)
            {
                SaveSnapshot();
                _lines[Cursor.Line] = line.Remove(Cursor.Column, 1);
                IsDirty = true;
                OnTextChanged?.Invoke();
            }
            else if (Cursor.Line < _lines.Count - 1)
            {
                // 光标在行尾——合并下一行
                SaveSnapshot();
                var nextLine = _lines[Cursor.Line + 1];
                _lines[Cursor.Line] = line + nextLine;
                _lines.RemoveAt(Cursor.Line + 1);
                IsDirty = true;
                OnTextChanged?.Invoke();
                OnLineCountChanged?.Invoke(LineCount);
            }
        }

        /// <summary>
        /// 按 Tab 键——插入缩进（4空格或\t）
        /// </summary>
        public void InsertTab()
        {
            InsertText("    "); // 4 空格缩进
        }

        /// <summary>
        /// Shift+Tab——减少缩进
        /// </summary>
        public void Unindent()
        {
            if (IsReadOnly) return;
            var line = _lines[Cursor.Line];
            int spacesToRemove = 0;
            if (line.StartsWith("    ")) spacesToRemove = 4;
            else if (line.StartsWith("\t")) spacesToRemove = 1;
            else return;

            SaveSnapshot();
            _lines[Cursor.Line] = line.Substring(spacesToRemove);
            int newCol = Math.Max(0, Cursor.Column - spacesToRemove);
            Cursor = new CursorPosition(Cursor.Line, newCol);
            IsDirty = true;
            OnTextChanged?.Invoke();
        }

        // ================================================================
        // 选区操作
        // ================================================================

        public void SetSelection(CursorPosition start, CursorPosition end)
        {
            Selection = new TextSelection { Start = start, End = end };
        }

        public void ClearSelection()
        {
            Selection = new TextSelection { Start = Cursor, End = Cursor };
        }

        public void SelectAll()
        {
            var start = new CursorPosition(0, 0);
            var lastLine = _lines.Count - 1;
            var end = new CursorPosition(lastLine, _lines[lastLine].Length);
            Selection = new TextSelection { Start = start, End = end };
            Cursor = end;
        }

        /// <summary>
        /// 获取当前选中的文本
        /// </summary>
        public string GetSelectedText()
        {
            if (!Selection.HasSelection) return "";
            var norm = Selection.Normalized();

            if (norm.Start.Line == norm.End.Line)
            {
                return _lines[norm.Start.Line].Substring(
                    norm.Start.Column,
                    norm.End.Column - norm.Start.Column
                );
            }

            var sb = new StringBuilder();
            sb.AppendLine(_lines[norm.Start.Line].Substring(norm.Start.Column));
            for (int i = norm.Start.Line + 1; i < norm.End.Line; i++)
            {
                sb.AppendLine(_lines[i]);
            }
            sb.Append(_lines[norm.End.Line].Substring(0, norm.End.Column));
            return sb.ToString();
        }

        private void DeleteSelection() => DeleteSelectionCore(saveSnapshot: true);

        /// <summary>
        /// 删除当前选区；saveSnapshot=false 用于"输入/替换选区"的原子操作
        /// （由调用方在删除前统一保存一次快照，避免一次操作产生两步 Undo）
        /// </summary>
        private void DeleteSelectionCore(bool saveSnapshot)
        {
            if (!Selection.HasSelection) return;
            if (saveSnapshot) SaveSnapshot();
            var norm = Selection.Normalized();

            if (norm.Start.Line == norm.End.Line)
            {
                // 同行选择
                var line = _lines[norm.Start.Line];
                _lines[norm.Start.Line] = line.Remove(
                    norm.Start.Column,
                    norm.End.Column - norm.Start.Column
                );
            }
            else
            {
                // 跨行选择
                var firstLine = _lines[norm.Start.Line].Substring(0, norm.Start.Column);
                var lastLine = _lines[norm.End.Line].Substring(norm.End.Column);
                _lines[norm.Start.Line] = firstLine + lastLine;
                _lines.RemoveRange(norm.Start.Line + 1, norm.End.Line - norm.Start.Line);
                OnLineCountChanged?.Invoke(LineCount);
            }

            Cursor = norm.Start;
            ClearSelection();
            IsDirty = true;
            OnTextChanged?.Invoke();
        }

        // ================================================================
        // 光标操作
        // ================================================================

        public void MoveCursorUp()
        {
            if (Cursor.Line > 0)
            {
                int newCol = Math.Min(Cursor.Column, _lines[Cursor.Line - 1].Length);
                Cursor = new CursorPosition(Cursor.Line - 1, newCol);
                OnCursorMoved?.Invoke();
            }
        }

        public void MoveCursorDown()
        {
            if (Cursor.Line < _lines.Count - 1)
            {
                int newCol = Math.Min(Cursor.Column, _lines[Cursor.Line + 1].Length);
                Cursor = new CursorPosition(Cursor.Line + 1, newCol);
                OnCursorMoved?.Invoke();
            }
        }

        public void MoveCursorLeft()
        {
            if (Cursor.Column > 0)
            {
                Cursor = new CursorPosition(Cursor.Line, Cursor.Column - 1);
            }
            else if (Cursor.Line > 0)
            {
                Cursor = new CursorPosition(Cursor.Line - 1, _lines[Cursor.Line - 1].Length);
            }
            OnCursorMoved?.Invoke();
        }

        public void MoveCursorRight()
        {
            if (Cursor.Column < _lines[Cursor.Line].Length)
            {
                Cursor = new CursorPosition(Cursor.Line, Cursor.Column + 1);
            }
            else if (Cursor.Line < _lines.Count - 1)
            {
                Cursor = new CursorPosition(Cursor.Line + 1, 0);
            }
            OnCursorMoved?.Invoke();
        }

        public void MoveCursorToLineStart()
        {
            Cursor = new CursorPosition(Cursor.Line, 0);
            OnCursorMoved?.Invoke();
        }

        public void MoveCursorToLineEnd()
        {
            Cursor = new CursorPosition(Cursor.Line, _lines[Cursor.Line].Length);
            OnCursorMoved?.Invoke();
        }

        // ================================================================
        // Undo / Redo
        // ================================================================

        private void SaveSnapshot()
        {
            // 清空 redo 栈（新操作使 redo 历史失效）
            _redoStack.Clear();

            _undoStack.Push(new BufferSnapshot
            {
                Lines = new List<string>(_lines),
                Cursor = Cursor
            });

            // 限制 Undo 步数
            while (_undoStack.Count > MaxUndoSteps)
            {
                // 移除最旧的快照（Stack 底部）
                var temp = new Stack<BufferSnapshot>();
                while (_undoStack.Count > 1) temp.Push(_undoStack.Pop());
                _undoStack.Pop(); // 丢弃最旧的
                while (temp.Count > 0) _undoStack.Push(temp.Pop());
            }
        }

        public void Undo()
        {
            if (_undoStack.Count <= 1) return; // 至少保留初始状态

            _redoStack.Push(_undoStack.Pop());
            var snapshot = _undoStack.Peek();
            RestoreSnapshot(snapshot);
            OnTextChanged?.Invoke();
        }

        public void Redo()
        {
            if (_redoStack.Count == 0) return;

            var snapshot = _redoStack.Pop();
            _undoStack.Push(snapshot);
            RestoreSnapshot(snapshot);
            OnTextChanged?.Invoke();
        }

        private void RestoreSnapshot(BufferSnapshot snapshot)
        {
            _lines = new List<string>(snapshot.Lines);
            Cursor = snapshot.Cursor;
            ClearSelection();
            IsDirty = true;
        }

        // ================================================================
        // 辅助方法
        // ================================================================

        /// <summary>
        /// 智能缩进：分析当前行的前导空白，如果上一行以 { 结尾则增加缩进
        /// </summary>
        private string GetAutoIndent(string currentLine)
        {
            int leadingSpaces = 0;
            foreach (char c in currentLine)
            {
                if (c == ' ') leadingSpaces++;
                else if (c == '\t') leadingSpaces += 4;
                else break;
            }

            // 检查上一行是否以 { 结尾，如果是则增加一级缩进
            if (currentLine.TrimEnd().EndsWith("{"))
            {
                leadingSpaces += 4;
            }

            return new string(' ', leadingSpaces);
        }

        /// <summary>
        /// 在当前行自动插入右括号/右花括号
        /// </summary>
        public void AutoPairCharacter(char openChar)
        {
            char closeChar = openChar switch
            {
                '(' => ')',
                '[' => ']',
                '{' => '}',
                '"' => '"',
                '\'' => '\'',
                _ => '\0'
            };

            if (closeChar == '\0')
            {
                InsertChar(openChar);
                return;
            }

            // 插入开括号，光标后面跟闭括号
            // 但如果光标后面已经是该字符，则跳过（避免重复）
            var line = _lines[Cursor.Line];
            if (Cursor.Column < line.Length && line[Cursor.Column] == closeChar)
            {
                // 光标后面已经是闭括号，直接跳过
                Cursor = new CursorPosition(Cursor.Line, Cursor.Column + 1);
                OnCursorMoved?.Invoke();
                return;
            }

            SaveSnapshot();
            _lines[Cursor.Line] = line.Insert(Cursor.Column, $"{openChar}{closeChar}");
            Cursor = new CursorPosition(Cursor.Line, Cursor.Column + 1);
            ClearSelection();
            IsDirty = true;
            OnTextChanged?.Invoke();
        }
    }
}
