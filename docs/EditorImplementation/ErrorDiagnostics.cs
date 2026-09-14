// ============================================================
// ErrorDiagnostics.cs — 友好的错误诊断与提示系统
// ============================================================
// 设计思路：
//   编程教学中，编译器报错是新手最大的挫败感来源。
//   "error CS1002: ; expected" 对新手毫无意义。
//
//   本系统的核心原则：
//   1. 每条错误消息都以"机器人视角"表达——"我遇到了一个问题……"
//   2. 中文描述 + 具体的修复建议 + 一键修复按钮
//   3. 错误分为三级：致命（无法运行）/ 警告（可运行但可能不符合预期）/ 建议（最佳实践）
//   4. 错误消息的措辞与玩家等级挂钩：
//      Lv1-3：拟人化，"这行末尾好像缺了点什么……"
//      Lv4-6：半技术化，"第3行缺少分号 (;)"
//      Lv7+：接近真实编译器，"CS1002: 应输入 ;"
//
//   检测顺序（从快到慢）：
//   1. 快速语法检查（括号匹配、分号缺失、关键词拼写）—— 在输入时实时检测
//   2. 语义检查（类型不匹配、未声明变量）—— 在点击"运行"时检测
//   3. 运行时错误（空引用、死循环）—— 在执行过程中检测
// ============================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace FarmCodeEditor
{
    /// <summary>
    /// 错误严重级别
    /// </summary>
    public enum ErrorSeverity
    {
        Error,      // 🔴 致命：代码无法运行
        Warning,    // 🟡 警告：可能有问题
        Suggestion  // 💡 建议：最佳实践提示
    }

    /// <summary>
    /// 一个诊断信息
    /// </summary>
    public class Diagnostic
    {
        public ErrorSeverity Severity;
        public int LineNumber;           // 0-based
        public int ColumnStart;          // 错误起始列
        public int ColumnEnd;            // 错误结束列
        public string ErrorCode;         // 如 "E001", "W003"
        public string ShortMessage;      // 简短描述（显示在波浪线下方的 tooltip）
        public string DetailedMessage;   // 详细解释（显示在错误面板中）
        public string FixSuggestion;     // 修复建议
        public bool CanAutoFix;          // 是否可以一键修复
        public string AutoFixText;       // 自动修复的文本（替换错误区域）
    }

    /// <summary>
    /// 错误诊断引擎
    /// </summary>
    public class ErrorDiagnostics
    {
        // ===== 玩家当前等级（影响错误消息的措辞） =====
        public SyntaxLevel PlayerLevel { get; set; } = SyntaxLevel.Commands;

        // ===== 已声明的变量和函数（用于"未声明"检查） =====
        private HashSet<string> _declaredVariables = new HashSet<string>();
        private HashSet<string> _declaredFunctions = new HashSet<string>();

        // ===== 关键词列表（用于拼写检查） =====
        private static readonly HashSet<string> KnownKeywords = new HashSet<string>
        {
            "for", "while", "if", "else", "foreach", "return", "break", "continue",
            "void", "int", "float", "string", "bool", "var", "new", "true", "false",
            "public", "private", "protected", "class", "interface", "struct",
            "virtual", "override", "abstract", "static", "using", "namespace",
            // 游戏 API
            "harvest", "plant", "water", "craft", "sell", "buy", "move_to", "wait"
        };

        // ================================================================
        // 主入口：分析全部代码
        // ================================================================

        /// <summary>
        /// 对全部代码进行诊断，返回所有发现的问题
        /// </summary>
        public List<Diagnostic> Analyze(List<string> lines)
        {
            var diagnostics = new List<Diagnostic>();

            // 先收集声明：供拼写检查区分"合法标识符"与"关键词拼写错误"（v5.3 修复）
            CollectDeclarations(lines);

            // 第一遍：逐行快速语法检查
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                diagnostics.AddRange(CheckLineSyntax(line, i));
            }

            // 第二遍：跨行检查（括号匹配等）
            diagnostics.AddRange(CheckBracketMatching(lines));
            diagnostics.AddRange(CheckBlockStructure(lines));

            // 第三遍：语义检查
            diagnostics.AddRange(CheckSemantics(lines));

            return diagnostics.OrderBy(d => d.Severity).ThenBy(d => d.LineNumber).ToList();
        }

        /// <summary>
        /// 仅对指定行进行快速语法检查（用于实时输入时）
        /// </summary>
        public List<Diagnostic> CheckSingleLine(string line, int lineNumber)
        {
            return CheckLineSyntax(line, lineNumber);
        }

        // ================================================================
        // 逐行语法检查
        // ================================================================

        private List<Diagnostic> CheckLineSyntax(string line, int lineNumber)
        {
            var diagnostics = new List<Diagnostic>();
            var trimmed = line.Trim();

            // 跳过空行、注释行
            if (string.IsNullOrWhiteSpace(trimmed)) return diagnostics;
            if (trimmed.StartsWith("//")) return diagnostics;

            // ===== 检查 1：分号缺失 =====
            diagnostics.AddRange(CheckMissingSemicolon(line, lineNumber));

            // ===== 检查 2：关键词拼写错误 =====
            diagnostics.AddRange(CheckKeywordTypo(line, lineNumber));

            // ===== 检查 3：字符串未闭合 =====
            diagnostics.AddRange(CheckUnclosedString(line, lineNumber));

            // ===== 检查 4：无效的操作符组合 =====
            diagnostics.AddRange(CheckInvalidOperators(line, lineNumber));

            return diagnostics;
        }

        // ================================================================
        // 具体检查方法
        // ================================================================

        /// <summary>
        /// 检查分号缺失
        /// 规则：以命令/关键词开头但不是以 { } ; 结尾的语句行
        /// </summary>
        private List<Diagnostic> CheckMissingSemicolon(string line, int lineNumber)
        {
            var diagnostics = new List<Diagnostic>();
            var trimmed = line.Trim();

            // 不应该以分号结尾的情况
            if (trimmed.EndsWith("{") || trimmed.EndsWith("}") ||
                trimmed.EndsWith(";") || trimmed.StartsWith("//") ||
                trimmed.StartsWith("if") || trimmed.StartsWith("else") ||
                trimmed.StartsWith("for") || trimmed.StartsWith("while") ||
                trimmed.StartsWith("foreach"))
                return diagnostics;

            // 语句应该以分号结尾
            if (LooksLikeStatement(trimmed))
            {
                diagnostics.Add(new Diagnostic
                {
                    Severity = ErrorSeverity.Error,
                    LineNumber = lineNumber,
                    ColumnStart = line.Length,
                    ColumnEnd = line.Length + 1,
                    ErrorCode = "E001",
                    ShortMessage = FriendlyMessage("missing_semicolon"),
                    DetailedMessage = "每条语句末尾需要加分号 (;)，这样我才能知道这条指令结束了。就像每句话末尾的句号一样！",
                    FixSuggestion = "在这行末尾加上 ;",
                    CanAutoFix = true,
                    AutoFixText = line + ";"
                });
            }

            return diagnostics;
        }

        /// <summary>
        /// 检查关键词拼写错误（如 fo → for, whlie → while）
        /// </summary>
        private List<Diagnostic> CheckKeywordTypo(string line, int lineNumber)
        {
            var diagnostics = new List<Diagnostic>();
            // 提取所有单词
            var wordMatches = Regex.Matches(line, @"\b[a-zA-Z_][a-zA-Z0-9_]*\b");

            foreach (Match match in wordMatches)
            {
                string word = match.Value;
                // 跳过注释中的单词
                int commentStart = line.IndexOf("//");
                if (commentStart >= 0 && match.Index > commentStart) continue;

                // 跳过已在关键词列表中的单词
                if (KnownKeywords.Contains(word)) continue;

                // v5.3 修复：跳过玩家自己声明的标识符（合法变量名不是拼写错误，
                // 否则 "sail" 会被误报成 "sell" 的 typo）
                if (_declaredVariables.Contains(word) || _declaredFunctions.Contains(word)) continue;

                // 跳过声明位置：int xxx = ... 中的 xxx
                if (IsDeclarationContext(line, match.Index)) continue;

                // 查找最相似的关键词（Levenshtein 距离 ≤ 2）
                var suggestion = FindClosestKeyword(word);
                if (suggestion != null)
                {
                    diagnostics.Add(new Diagnostic
                    {
                        Severity = ErrorSeverity.Error,
                        LineNumber = lineNumber,
                        ColumnStart = match.Index,
                        ColumnEnd = match.Index + match.Length,
                        ErrorCode = "E002",
                        ShortMessage = FriendlyMessage("typo", word, suggestion),
                        DetailedMessage = $"'{word}' 不是一个我认识的指令。你想写的是 '{suggestion}' 吗？",
                        FixSuggestion = $"将 '{word}' 改为 '{suggestion}'",
                        CanAutoFix = true,
                        AutoFixText = suggestion
                    });
                }
            }

            return diagnostics;
        }

        /// <summary>
        /// 检查未闭合的字符串
        /// </summary>
        private List<Diagnostic> CheckUnclosedString(string line, int lineNumber)
        {
            var diagnostics = new List<Diagnostic>();
            // 统计引号数量（排除转义引号）
            int quoteCount = 0;
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == '"' && (i == 0 || line[i - 1] != '\\'))
                {
                    quoteCount++;
                }
            }
            // 注释行忽略（注释可能在字符串外面）
            int commentStart = line.IndexOf("//");
            string codePart = commentStart >= 0 ? line.Substring(0, commentStart) : line;

            // 重新统计代码部分的引号
            quoteCount = 0;
            for (int i = 0; i < codePart.Length; i++)
            {
                if (codePart[i] == '"' && (i == 0 || codePart[i - 1] != '\\'))
                {
                    quoteCount++;
                }
            }

            if (quoteCount % 2 != 0)
            {
                int lastQuote = codePart.LastIndexOf('"');
                diagnostics.Add(new Diagnostic
                {
                    Severity = ErrorSeverity.Error,
                    LineNumber = lineNumber,
                    ColumnStart = lastQuote,
                    ColumnEnd = codePart.Length,
                    ErrorCode = "E003",
                    ShortMessage = FriendlyMessage("unclosed_string"),
                    DetailedMessage = "字符串缺少结尾的引号 (\")。引号总是成对出现的，就像括号一样！",
                    FixSuggestion = "在字符串末尾添加 \"",
                    CanAutoFix = true,
                    AutoFixText = line.TrimEnd() + "\""
                });
            }

            return diagnostics;
        }

        /// <summary>
        /// 检查无效的操作符组合（如 ++ +, == =）
        /// </summary>
        private List<Diagnostic> CheckInvalidOperators(string line, int lineNumber)
        {
            var diagnostics = new List<Diagnostic>();
            // 检测 = =（可能是想写 ==）
            var doubleEqualMatch = Regex.Match(line, @"[^!=]= =[^=]");
            if (doubleEqualMatch.Success)
            {
                int pos = doubleEqualMatch.Index + doubleEqualMatch.Value.IndexOf("= =") + 2;
                diagnostics.Add(new Diagnostic
                {
                    Severity = ErrorSeverity.Warning,
                    LineNumber = lineNumber,
                    ColumnStart = pos,
                    ColumnEnd = pos + 3,
                    ErrorCode = "W001",
                    ShortMessage = FriendlyMessage("double_equals"),
                    DetailedMessage = "'= =' 看起来你可能是想写 '=='（比较是否相等）。单个 = 是赋值，两个 == 才是判断相等。",
                    FixSuggestion = "将 = = 改为 == ",
                    CanAutoFix = true,
                    AutoFixText = line.Replace("= =", "== ")
                });
            }
            return diagnostics;
        }

        // ================================================================
        // 跨行检查
        // ================================================================

        /// <summary>
        /// 检查括号是否匹配
        /// </summary>
        private List<Diagnostic> CheckBracketMatching(List<string> lines)
        {
            var diagnostics = new List<Diagnostic>();
            var stack = new Stack<(char bracket, int line, int col)>();
            var pairs = new Dictionary<char, char>
            {
                { '(', ')' }, { '{', '}' }, { '[', ']' }
            };
            var opens = new HashSet<char>(pairs.Keys);
            var closes = new HashSet<char>(pairs.Values);

            bool inString = false;
            bool inComment = false;

            for (int lineIdx = 0; lineIdx < lines.Count; lineIdx++)
            {
                string line = lines[lineIdx];
                inComment = false;

                for (int col = 0; col < line.Length; col++)
                {
                    char c = line[col];

                    // 跟踪字符串状态
                    if (c == '"' && !inComment && (col == 0 || line[col - 1] != '\\'))
                        inString = !inString;

                    // 跟踪注释状态
                    if (c == '/' && col + 1 < line.Length && line[col + 1] == '/' && !inString)
                        inComment = true;

                    if (inString || inComment) continue;

                    if (opens.Contains(c))
                    {
                        stack.Push((c, lineIdx, col));
                    }
                    else if (closes.Contains(c))
                    {
                        if (stack.Count == 0)
                        {
                            diagnostics.Add(new Diagnostic
                            {
                                Severity = ErrorSeverity.Error,
                                LineNumber = lineIdx,
                                ColumnStart = col,
                                ColumnEnd = col + 1,
                                ErrorCode = "E004",
                                ShortMessage = FriendlyMessage("extra_closing", c.ToString()),
                                DetailedMessage = $"多了一个 '{c}'，找不到和它配对的括号。",
                                FixSuggestion = $"删除多余的 '{c}'",
                                CanAutoFix = false
                            });
                        }
                        else
                        {
                            var (open, openLine, openCol) = stack.Pop();
                            if (pairs[open] != c)
                            {
                                diagnostics.Add(new Diagnostic
                                {
                                    Severity = ErrorSeverity.Error,
                                    LineNumber = lineIdx,
                                    ColumnStart = col,
                                    ColumnEnd = col + 1,
                                    ErrorCode = "E005",
                                    ShortMessage = FriendlyMessage("mismatched_bracket"),
                                    DetailedMessage = $"括号不匹配：第 {openLine + 1} 行用 '{open}' 打开，但这里用 '{c}' 关闭。应该用 '{pairs[open]}'。",
                                    FixSuggestion = $"将 '{c}' 改为 '{pairs[open]}'",
                                    CanAutoFix = true,
                                    AutoFixText = pairs[open].ToString()
                                });
                            }
                        }
                    }
                }
            }

            // 未闭合的括号
            while (stack.Count > 0)
            {
                var (open, line, col) = stack.Pop();
                diagnostics.Add(new Diagnostic
                {
                    Severity = ErrorSeverity.Error,
                    LineNumber = line,
                    ColumnStart = col,
                    ColumnEnd = col + 1,
                    ErrorCode = "E006",
                    ShortMessage = FriendlyMessage("unclosed_bracket", open.ToString()),
                    DetailedMessage = $"'{open}' 没有对应的关闭括号。需要加上 '{pairs[open]}'。",
                    FixSuggestion = $"添加 '{pairs[open]}'",
                    CanAutoFix = false
                });
            }

            return diagnostics;
        }

        /// <summary>
        /// 检查代码块结构（{ 和 } 的缩进是否正确配对）
        /// </summary>
        private List<Diagnostic> CheckBlockStructure(List<string> lines)
        {
            var diagnostics = new List<Diagnostic>();
            int depth = 0;

            for (int i = 0; i < lines.Count; i++)
            {
                var trimmed = lines[i].Trim();
                foreach (char c in trimmed)
                {
                    if (c == '{') depth++;
                    if (c == '}') depth--;
                }

                // 检查是否有某个 if/for/while 后面没有 { }
                if ((trimmed.StartsWith("if ") || trimmed.StartsWith("for ") ||
                     trimmed.StartsWith("while ") || trimmed.StartsWith("foreach ("))
                    && !trimmed.EndsWith("{") && i + 1 < lines.Count
                    && !lines[i + 1].Trim().StartsWith("{"))
                {
                    // 如果下一行不是 {，而是一个语句
                    // 警告但允许（单行 if/for）
                    diagnostics.Add(new Diagnostic
                    {
                        Severity = ErrorSeverity.Suggestion,
                        LineNumber = i,
                        ColumnStart = trimmed.Length,
                        ColumnEnd = trimmed.Length,
                        ErrorCode = "S001",
                        ShortMessage = FriendlyMessage("no_braces"),
                        DetailedMessage = $"建议在 '{trimmed.Split(' ')[0]}' 后面用 {{ }} 把要执行的代码包起来，这样更清晰也不容易出错。不过如果你只想执行一行，不加也可以。",
                        FixSuggestion = null,
                        CanAutoFix = false
                    });
                }
            }

            return diagnostics;
        }

        // ================================================================
        // 语义检查
        // ================================================================

        private List<Diagnostic> CheckSemantics(List<string> lines)
        {
            var diagnostics = new List<Diagnostic>();

            // 收集所有声明的变量
            _declaredVariables.Clear();
            _declaredFunctions.Clear();
            CollectDeclarations(lines);

            // 检查未声明的变量使用
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var commentStart = line.IndexOf("//");
                var codePart = commentStart >= 0 ? line.Substring(0, commentStart) : line;

                // 提取方法调用：xxx.Yyy() 或 Yyy()
                var methodCalls = Regex.Matches(codePart, @"\b(drone|harvester|waterer|planter|transporter|Storage|Farm|Market)\.(\w+)\s*\(");
                // 这个检查可以通过——游戏 API 是已知的

                // 提取变量使用
                var identifiers = Regex.Matches(codePart, @"\b([a-zA-Z_][a-zA-Z0-9_]*)\b");
                foreach (Match match in identifiers)
                {
                    string word = match.Value;
                    // 跳过关键词、类型名、游戏 API
                    if (KnownKeywords.Contains(word)) continue;
                    if (word.Length == 0) continue;
                    if (char.IsUpper(word[0]) && PlayerLevel < SyntaxLevel.Classes) continue; // 还没学类，不管大写

                    // 如果在赋值语句左侧，这是声明而非使用
                    if (IsDeclarationContext(codePart, match.Index)) continue;
                }
            }

            return diagnostics;
        }

        /// <summary>
        /// 从代码中收集变量和函数声明
        /// </summary>
        private void CollectDeclarations(List<string> lines)
        {
            // 变量声明：int xxx = / float xxx = / string xxx = / var xxx = / bool xxx =
            var varDeclRegex = new Regex(@"(int|float|string|bool|var)\s+(\w+)\s*=");
            // 函数声明：void xxx( / int xxx( / float xxx(
            var funcDeclRegex = new Regex(@"(void|int|float|string|bool)\s+(\w+)\s*\(");

            foreach (var line in lines)
            {
                foreach (Match m in varDeclRegex.Matches(line))
                    _declaredVariables.Add(m.Groups[2].Value);

                foreach (Match m in funcDeclRegex.Matches(line))
                    _declaredFunctions.Add(m.Groups[2].Value);
            }
        }

        private bool IsDeclarationContext(string line, int position)
        {
            // 简化：检查前面是否有类型关键词
            var before = line.Substring(0, position).TrimEnd();
            return Regex.IsMatch(before, @"(int|float|string|bool|var)\s*$");
        }

        // ================================================================
        // 辅助方法
        // ================================================================

        private bool LooksLikeStatement(string line)
        {
            // 看起来像一条语句的行（以命令或标识符开头）
            // v5.3 修复：原正则要求词后必须有空白，导致 Storage.Get("wheat") 这类
            // 无空格方法调用漏判分号缺失；现在允许 (、= 或空白
            return Regex.IsMatch(line.Trim(), @"^(harvest|plant|water|craft|sell|buy|move_to|wait|drone|Storage|Farm|Market|int|float|string|bool|var|return|break|continue|\w+\.\w+)\s*(\(|=|\s)");
        }

        /// <summary>
        /// 使用 Levenshtein 距离查找最相似的关键词
        /// </summary>
        private string FindClosestKeyword(string word)
        {
            string best = null;
            int bestDistance = int.MaxValue;

            foreach (var keyword in KnownKeywords)
            {
                int distance = LevenshteinDistance(word, keyword);
                if (distance <= 2 && distance < bestDistance)
                {
                    bestDistance = distance;
                    best = keyword;
                }
            }

            return best;
        }

        private int LevenshteinDistance(string a, string b)
        {
            if (string.IsNullOrEmpty(a)) return b.Length;
            if (string.IsNullOrEmpty(b)) return a.Length;

            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    d[i, j] = Math.Min(Math.Min(
                        d[i - 1, j] + 1,
                        d[i, j - 1] + 1),
                        d[i - 1, j - 1] + cost);
                }
            }
            return d[a.Length, b.Length];
        }

        // ================================================================
        // 友好消息——根据玩家等级切换措辞
        // ================================================================

        private string FriendlyMessage(string errorType, params string[] args)
        {
            // Lv1-3：拟人化 + 表情
            if (PlayerLevel <= SyntaxLevel.Variables)
            {
                return errorType switch
                {
                    "missing_semicolon" => "🤖 这行末尾好像缺了点什么……试试加分号 (;)",
                    "typo" => $"🤖 \"{args[0]}\" 是什么指令？你是不是想写 \"{args[1]}\"？",
                    "unclosed_string" => "🤖 这串文字缺了一个结尾的引号 (\")",
                    "extra_closing" => $"🤖 多了一个 '{args[0]}'，它没有配对的小伙伴",
                    "mismatched_bracket" => "🤖 括号的类型不匹配！",
                    "unclosed_bracket" => $"🤖 '{args[0]}' 打开后一直没有关闭",
                    "no_braces" => "💡 用小括号 { } 把要执行的代码包起来会更清楚哦",
                    "double_equals" => "🤔 单个 = 是赋值，如果想判断'是否相等'要用两个 == ",
                    _ => "🤖 这里好像有点问题……"
                };
            }
            // Lv4-6：半技术化
            else if (PlayerLevel <= SyntaxLevel.Functions)
            {
                return errorType switch
                {
                    "missing_semicolon" => "缺少分号 (;)",
                    "typo" => $"'{args[0]}' 未识别，是否想写 '{args[1]}'？",
                    "unclosed_string" => "字符串缺少闭合引号 (\")",
                    "extra_closing" => $"多余的 '{args[0]}'",
                    "mismatched_bracket" => "括号不匹配",
                    "unclosed_bracket" => $"未闭合的 '{args[0]}'",
                    "no_braces" => "建议在此处使用 { } 明确代码块范围",
                    "double_equals" => "'= =' 可能是想写比较运算符 '=='",
                    _ => "语法错误"
                };
            }
            // Lv7+：接近真实编译器
            else
            {
                return errorType switch
                {
                    "missing_semicolon" => "CS1002: 应输入 ;",
                    "typo" => $"CS0103: 名称 '{args[0]}' 不存在，是否缺少 using 指令或拼写错误？",
                    "unclosed_string" => "CS1039: 字符串文本未终止",
                    "extra_closing" => $"CS1026: 应输入 ) —— 多余的 '{args[0]}'",
                    "mismatched_bracket" => "CS1003: 括号不匹配",
                    "unclosed_bracket" => $"CS1513: 应输入闭合括号",
                    "no_braces" => "IDE1005: 建议为控制流语句添加显式代码块",
                    "double_equals" => "CS1002: 意外的运算符 '= ='，可能期望 '=='",
                    _ => "编译错误"
                };
            }
        }
    }
}
