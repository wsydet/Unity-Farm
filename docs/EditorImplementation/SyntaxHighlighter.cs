// ============================================================
// SyntaxHighlighter.cs — 游戏内代码编辑器的语法高亮引擎
// ============================================================
// 设计思路：
//   在游戏中实现语法高亮，不能像 VS Code 那样用 Language Server Protocol，
//   也不能每帧对整个文档做完整的词法分析。核心取舍：
//
//   1. 脏行增量更新：每次文本变更只重新高亮被修改的那一行。
//      → 文档有 50 行时，每次按键只处理 1 行，性能无忧。
//
//   2. 正则 + 优先级匹配：
//      对每一行按优先级依次匹配：注释 → 字符串 → 关键词 → 类型 → 数字 → 普通文本
//      → 先匹配高优先级的（如注释里的关键词不应该被高亮）
//
//   3. 与玩家等级关联：
//      SyntaxLevel 决定了哪些 Token 类型参与高亮。
//      Lv1 玩家只看到命令词高亮，Lv5 玩家才能看到 class/interface 等关键词。
//
//   4. 输出为 RichToken 列表（而非 Rich Text 字符串）：
//      → UI 层可以是 UI Toolkit 的 Label（每个 token 一个标签）
//        也可以是自定义 TextMeshPro 的富文本字符串
//      → 数据与表现分离
//
//   5. 颜色方案内嵌在 TokenType 的 Color 属性中，可通过 Theme 替换。
// ============================================================

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace FarmCodeEditor
{
    /// <summary>
    /// 玩家当前解锁的语法等级（对应科技树进度）
    /// </summary>
    public enum SyntaxLevel
    {
        Commands   = 1,  // Lv1-2: 只有 harvest/plant/water 等命令词高亮
        Variables  = 2,  // Lv3:   int/string/float 等类型
        Keywords   = 3,  // Lv4-5: for/while/if/else
        Functions  = 4,  // Lv6:   函数定义与调用
        Classes    = 5,  // Lv7+:  class/interface/override/public/private
        Full       = 99  // 所有语法
    }

    /// <summary>
    /// Token 类型枚举
    /// </summary>
    public enum TokenType
    {
        Normal,      // 普通文本
        Keyword,     // for, while, if, else, return, new, void, class, using, namespace
        TypeName,    // int, string, float, bool, double, var, FarmMachine, Plot, Crop
        Command,     // harvest, plant, water, move_to, craft, sell, buy
        String,      // "hello"
        Number,      // 42, 3.14, 0xFF
        Comment,     // // 注释 或 /* 块注释 */
        Operator,    // + - * / = > < ! & | .
        Bracket,     // ( ) { } [ ]
        MemberAccess,// . drone.Harvest 中的点
        Error        // 语法错误的 token
    }

    /// <summary>
    /// 一个被高亮的文本片段
    /// </summary>
    public struct RichToken
    {
        public string Text;
        public TokenType Type;
        public int StartIndex;  // 在该行中的起始位置
        public int Length => Text.Length;

        public RichToken(string text, TokenType type, int startIndex)
        {
            Text = text;
            Type = type;
            StartIndex = startIndex;
        }
    }

    /// <summary>
    /// 单行的高亮结果
    /// </summary>
    public class HighlightedLine
    {
        public int LineNumber;
        public string RawText;
        public List<RichToken> Tokens;
        public bool IsDirty; // 是否需要重新高亮
    }

    /// <summary>
    /// 颜色主题（可被不同主题覆盖）
    /// </summary>
    [System.Serializable]
    public class SyntaxTheme
    {
        public Color Normal    = new Color(0.2f, 0.15f, 0.1f);   // 深棕色
        public Color Keyword   = new Color(0.9f, 0.45f, 0.1f);   // 橙色
        public Color TypeName  = new Color(0.2f, 0.5f, 0.9f);    // 蓝色
        public Color Command   = new Color(0.6f, 0.2f, 0.8f);    // 紫色
        public Color String    = new Color(0.2f, 0.7f, 0.3f);    // 绿色
        public Color Number    = new Color(0.9f, 0.7f, 0.1f);    // 金色
        public Color Comment   = new Color(0.5f, 0.5f, 0.5f);    // 灰色
        public Color Operator  = new Color(0.8f, 0.3f, 0.3f);    // 暗红
        public Color Bracket   = new Color(0.4f, 0.3f, 0.2f);    // 棕色
        public Color Error     = new Color(0.95f, 0.2f, 0.2f);   // 红色

        public Color GetColor(TokenType type) => type switch
        {
            TokenType.Normal       => Normal,
            TokenType.Keyword      => Keyword,
            TokenType.TypeName     => TypeName,
            TokenType.Command      => Command,
            TokenType.String       => String,
            TokenType.Number       => Number,
            TokenType.Comment      => Comment,
            TokenType.Operator     => Operator,
            TokenType.Bracket      => Bracket,
            TokenType.MemberAccess => Operator,
            TokenType.Error        => Error,
            _                      => Normal
        };
    }

    /// <summary>
    /// 语法高亮引擎
    /// </summary>
    public class SyntaxHighlighter
    {
        // ===== 关键词列表（按等级分组） =====
        private static readonly HashSet<string> Commands = new HashSet<string>
        {
            "harvest", "plant", "water", "craft", "sell", "buy",
            "move_to", "wait", "scan", "store", "load", "charge"
        };

        private static readonly HashSet<string> Level1Keywords = new HashSet<string> { }; // Lv4-5
        private static readonly HashSet<string> Level2Keywords = new HashSet<string>
        {
            "for", "while", "if", "else", "foreach", "in", "break", "continue"
        };
        private static readonly HashSet<string> Level3Keywords = new HashSet<string>
        {
            "void", "return", "new", "true", "false", "null",
            "public", "private", "protected", "static", "virtual", "override",
            "abstract", "class", "interface", "struct", "using", "namespace"
        };

        private static readonly HashSet<string> TypeNames = new HashSet<string>
        {
            "int", "float", "double", "bool", "string", "char",
            "var", "void", "object", "Task"
        };

        // ===== 正则定义 =====
        // 注释: // ... 直到行尾
        private static readonly Regex CommentRegex = new Regex(@"//.*$", RegexOptions.Compiled);

        // 字符串: "..." 支持转义引号
        private static readonly Regex StringRegex = new Regex(@"""(?:[^""\\]|\\.)*""", RegexOptions.Compiled);

        // 数字: 整数、小数、0x十六进制
        private static readonly Regex NumberRegex = new Regex(@"\b(?:0x[0-9a-fA-F]+|\d+\.?\d*[fFdD]?)\b", RegexOptions.Compiled);

        // 括号
        private static readonly Regex BracketRegex = new Regex(@"[\(\)\{\}\[\]]", RegexOptions.Compiled);

        // 操作符
        private static readonly Regex OperatorRegex = new Regex(@"[+\-*/%=<>!&|^~.]+", RegexOptions.Compiled);

        // ===== 状态 =====
        public SyntaxLevel CurrentLevel { get; set; } = SyntaxLevel.Commands;
        public SyntaxTheme Theme { get; set; } = new SyntaxTheme();

        // 缓存每行的高亮结果
        private Dictionary<int, HighlightedLine> _lineCache = new Dictionary<int, HighlightedLine>();

        // ================================================================
        // 公共接口
        // ================================================================

        /// <summary>
        /// 高亮单行（用于增量更新）
        /// </summary>
        public HighlightedLine HighlightLine(int lineNumber, string text)
        {
            // 检查缓存
            if (_lineCache.TryGetValue(lineNumber, out var cached))
            {
                if (cached.RawText == text && !cached.IsDirty)
                    return cached; // 缓存命中
            }

            var tokens = TokenizeLine(text);
            var result = new HighlightedLine
            {
                LineNumber = lineNumber,
                RawText = text,
                Tokens = tokens,
                IsDirty = false
            };
            _lineCache[lineNumber] = result;
            return result;
        }

        /// <summary>
        /// 标记某行为脏（文本被修改后调用）
        /// </summary>
        public void MarkDirty(int lineNumber)
        {
            if (_lineCache.TryGetValue(lineNumber, out var cached))
                cached.IsDirty = true;
        }

        /// <summary>
        /// 标记从某行开始所有行为脏（用于插入/删除行后的级联更新）
        /// </summary>
        public void MarkDirtyFrom(int startLine)
        {
            foreach (var kv in _lineCache)
            {
                if (kv.Key >= startLine)
                    kv.Value.IsDirty = true;
            }
        }

        /// <summary>
        /// 清除所有高亮缓存（文档重载时调用）
        /// </summary>
        public void ClearCache()
        {
            _lineCache.Clear();
        }

        /// <summary>
        /// 生成整行带 Rich Text 标签的字符串（可直接赋给 TextMeshPro 或 UI Toolkit Label）
        /// </summary>
        public string GenerateRichTextLine(int lineNumber, string text)
        {
            var highlighted = HighlightLine(lineNumber, text);
            var result = new System.Text.StringBuilder();

            foreach (var token in highlighted.Tokens)
            {
                var color = Theme.GetColor(token.Type);
                string hex = ColorUtility.ToHtmlStringRGB(color);
                // 转义 HTML 特殊字符
                string escaped = System.Net.WebUtility.HtmlEncode(token.Text);
                result.Append($"<color=#{hex}>{escaped}</color>");
            }

            return result.ToString();
        }

        // ================================================================
        // 核心：Tokenize 单行
        // ================================================================

        private List<RichToken> TokenizeLine(string text)
        {
            var tokens = new List<RichToken>();

            if (string.IsNullOrEmpty(text))
                return tokens;

            int pos = 0;
            while (pos < text.Length)
            {
                // 优先匹配——注释
                if (pos < text.Length - 1 && text[pos] == '/' && text[pos + 1] == '/')
                {
                    tokens.Add(new RichToken(text.Substring(pos), TokenType.Comment, pos));
                    break; // 注释到行尾，后面不用再处理
                }

                // 字符串
                if (text[pos] == '"')
                {
                    var match = StringRegex.Match(text, pos);
                    if (match.Success && match.Index == pos)
                    {
                        tokens.Add(new RichToken(match.Value, TokenType.String, pos));
                        pos += match.Length;
                        continue;
                    }
                    else
                    {
                        // 未闭合的字符串——标记为错误
                        tokens.Add(new RichToken(text.Substring(pos), TokenType.Error, pos));
                        break;
                    }
                }

                // 空白
                if (char.IsWhiteSpace(text[pos]))
                {
                    int start = pos;
                    while (pos < text.Length && char.IsWhiteSpace(text[pos])) pos++;
                    tokens.Add(new RichToken(text.Substring(start, pos - start), TokenType.Normal, start));
                    continue;
                }

                // 括号
                if ("(){}[]".Contains(text[pos]))
                {
                    tokens.Add(new RichToken(text[pos].ToString(), TokenType.Bracket, pos));
                    pos++;
                    continue;
                }

                // 数字
                if (char.IsDigit(text[pos]))
                {
                    var match = NumberRegex.Match(text, pos);
                    if (match.Success && match.Index == pos)
                    {
                        tokens.Add(new RichToken(match.Value, TokenType.Number, pos));
                        pos += match.Length;
                        continue;
                    }
                }

                // 操作符（需要特殊检查，避免把 => 的 = 和 > 分开）
                if ("+-*/%=<>!&|^~.".Contains(text[pos]))
                {
                    int start = pos;
                    // 处理双字符操作符: == != <= >= && || += -= => ++ --
                    if (pos + 1 < text.Length)
                    {
                        string two = text.Substring(pos, 2);
                        if (two == "==" || two == "!=" || two == "<=" || two == ">=" ||
                            two == "&&" || two == "||" || two == "+=" || two == "-=" ||
                            two == "=>" || two == "++" || two == "--" || two == "->")
                        {
                            tokens.Add(new RichToken(two, TokenType.Operator, pos));
                            pos += 2;
                            continue;
                        }
                    }
                    tokens.Add(new RichToken(text[pos].ToString(),
                        text[pos] == '.' ? TokenType.MemberAccess : TokenType.Operator, pos));
                    pos++;
                    continue;
                }

                // 标识符/单词
                if (char.IsLetter(text[pos]) || text[pos] == '_')
                {
                    int start = pos;
                    while (pos < text.Length && (char.IsLetterOrDigit(text[pos]) || text[pos] == '_'))
                        pos++;
                    string word = text.Substring(start, pos - start);

                    TokenType type = ClassifyWord(word);
                    tokens.Add(new RichToken(word, type, start));
                    continue;
                }

                // 无法识别的字符
                tokens.Add(new RichToken(text[pos].ToString(), TokenType.Normal, pos));
                pos++;
            }

            return tokens;
        }

        /// <summary>
        /// 分类一个单词/标识符
        /// </summary>
        private TokenType ClassifyWord(string word)
        {
            // 检查已解锁的命令词
            if (CurrentLevel >= SyntaxLevel.Commands && Commands.Contains(word.ToLower()))
                return TokenType.Command;

            // 检查已解锁的关键词
            if (CurrentLevel >= SyntaxLevel.Keywords)
            {
                if (Level2Keywords.Contains(word))
                    return TokenType.Keyword;
            }
            if (CurrentLevel >= SyntaxLevel.Functions)
            {
                if (Level3Keywords.Contains(word))
                    return TokenType.Keyword;
            }

            // 检查类型名
            if (CurrentLevel >= SyntaxLevel.Variables && TypeNames.Contains(word))
                return TokenType.TypeName;

            // 检查常见游戏 API 类型名（大写开头）
            if (CurrentLevel >= SyntaxLevel.Classes && word.Length > 0 && char.IsUpper(word[0]))
            {
                // 游戏 API 中的类型（FarmMachine, Plot, Crop, Drone, Storage...）
                if (IsGameTypeName(word))
                    return TokenType.TypeName;
            }

            // 检查是否为布尔字面量
            if (word == "true" || word == "false")
                return TokenType.Keyword;

            return TokenType.Normal;
        }

        /// <summary>
        /// 判断是否为游戏 API 中的类名
        /// </summary>
        private static readonly HashSet<string> KnownGameTypes = new HashSet<string>
        {
            "FarmMachine", "HarvesterDrone", "WateringDrone", "PlanterDrone",
            "FarmPlot", "Plot", "Crop", "Storage", "Market", "Weather",
            "Battery", "Motor", "CropSensor", "MoistureSensor",
            "FarmCoordinator", "List", "Array", "Dictionary", "IEnumerator",
            "Task", "Action", "Func", "MonoBehaviour", "GameObject", "Transform"
        };

        private bool IsGameTypeName(string word)
        {
            // 简化版本：静态 HashSet O(1) 查询（v5.3：原为数组线性查找）。
            // 完整实现应读取 ScriptableObject 中的 API 注册表
            return KnownGameTypes.Contains(word);
        }
    }
}
