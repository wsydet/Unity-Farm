// ============================================================
// AutoCompleteEngine.cs — 游戏内代码编辑器的智能补全引擎
// ============================================================
// 设计思路：
//   自动补全是降低新手门槛的核心功能。设计原则：
//
//   1. 上下文感知：在字符串内部不提示代码补全；在 . 后面提示成员；在 ( 里面提示参数
//      → 这是让补全"看起来聪明"的关键
//
//   2. 与科技树绑定：补全候选项只包含玩家已解锁的 API
//      → Lv1 玩家只看到 harvest/plant/water
//      → Lv5 玩家看到完整的 for/if/foreach 模板
//      → Lv7+ 玩家看到类成员、方法重载
//
//   3. 模糊匹配 + 优先级：
//      - 精确前缀匹配 > 模糊子串匹配
//      - 最近使用的 API > 较少使用的
//      - 当前上下文相关的 > 全局的
//
//   4. "猫头鹰助手"人格化：
//      每个补全项不只显示方法签名，还显示一行描述和图标。
//      这些数据来自 ScriptableObject 配置，可以热更新。
//
//   5. 模板补全：
//      补全 for → 自动展开为 for (int i = 0; i < count; i++) { }
//      补全 if  → 自动展开为 if (condition) { }
//      这对新手是救命级功能。
// ============================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace FarmCodeEditor
{
    /// <summary>
    /// 补全项的来源类型
    /// </summary>
    public enum SuggestionSource
    {
        Command,       // 游戏 API 命令（harvest, plant）
        Keyword,       // C# 关键词（for, if, while）
        Variable,      // 已声明的变量
        Function,      // 已定义的函数/方法
        TypeName,      // 类型名
        Template,      // 代码模板（自动展开）
        Field,         // 对象的字段/属性
        Method         // 对象的方法
    }

    /// <summary>
    /// 一个补全建议
    /// </summary>
    public class Suggestion
    {
        public string DisplayText;      // 显示在列表中的文本
        public string InsertText;       // 实际插入的文本（可能和显示不同，如模板）
        public string Description;      // 一行中文描述
        public string DetailText;       // 详细签名（如 "void Harvest(string plotName)"）
        public SuggestionSource Source;
        public string IconGlyph;        // 图标字符：🌾 📋 🔧 ⚡ 📦
        public float RelevanceScore;    // 相关性评分（越高越靠前）
        public int RequiredLevel;       // 需要达到的语法等级
    }

    /// <summary>
    /// 补全的上下文信息
    /// </summary>
    public struct CompletionContext
    {
        public string CurrentLine;          // 当前行完整文本
        public string WordAtCursor;         // 光标前的部分单词
        public int CursorColumn;            // 光标在当前行的位置
        public bool IsInString;             // 光标是否在字符串内
        public bool IsAfterDot;             // 光标是否在 . 之后（obj. 状态）
        public bool IsInComment;            // 光标是否在注释内
        public string PreviousWord;         // 光标前一个完整单词
        public List<string> DeclaredVariables;  // 当前文档中已声明的变量名
        public List<string> DeclaredFunctions;  // 当前文档中已定义的函数名
    }

    /// <summary>
    /// 自动补全引擎
    /// </summary>
    public class AutoCompleteEngine
    {
        // ===== 所有补全项的总数据库（按等级分组） =====
        private Dictionary<SyntaxLevel, List<Suggestion>> _suggestionDB;

        // ===== 最近使用的补全项（用于提升优先级） =====
        private Dictionary<string, int> _recentlyUsed = new Dictionary<string, int>();
        private const int RecentBoostScore = 100;

        // ===== 当前等级 =====
        public SyntaxLevel CurrentLevel { get; set; } = SyntaxLevel.Commands;

        // ================================================================
        // 初始化
        // ================================================================

        public AutoCompleteEngine()
        {
            BuildSuggestionDatabase();
        }

        /// <summary>
        /// 构建补全数据库。生产环境中应从 ScriptableObject 读取，
        /// 这里硬编码以展示数据结构。
        /// </summary>
        private void BuildSuggestionDatabase()
        {
            _suggestionDB = new Dictionary<SyntaxLevel, List<Suggestion>>();

            // ===== Lv 1-2: 基本命令 =====
            var lv1 = new List<Suggestion>
            {
                new Suggestion { DisplayText = "Harvest", InsertText = "Harvest(${1:plotName})",
                    Description = "收获指定田地的作物", DetailText = "void Harvest(string plotName)",
                    Source = SuggestionSource.Command, IconGlyph = "🌾", RequiredLevel = 1 },

                new Suggestion { DisplayText = "Plant", InsertText = "Plant(${1:plotName}, ${2:cropType})",
                    Description = "在指定田地播种", DetailText = "void Plant(string plotName, string cropType)",
                    Source = SuggestionSource.Command, IconGlyph = "🌱", RequiredLevel = 1 },

                new Suggestion { DisplayText = "Water", InsertText = "Water(${1:plotName})",
                    Description = "给指定田地浇水", DetailText = "void Water(string plotName)",
                    Source = SuggestionSource.Command, IconGlyph = "💧", RequiredLevel = 1 },

                new Suggestion { DisplayText = "MoveTo", InsertText = "MoveTo(${1:targetName})",
                    Description = "控制无人机移动到目标位置", DetailText = "void MoveTo(string targetName)",
                    Source = SuggestionSource.Command, IconGlyph = "🚶", RequiredLevel = 1 },

                new Suggestion { DisplayText = "Wait", InsertText = "Wait(${1:seconds})",
                    Description = "等待指定秒数", DetailText = "void Wait(float seconds)",
                    Source = SuggestionSource.Command, IconGlyph = "⏸", RequiredLevel = 1 },

                new Suggestion { DisplayText = "Craft", InsertText = "Craft(${1:recipeName}, ${2:count})",
                    Description = "制造指定物品", DetailText = "void Craft(string recipeName, int count)",
                    Source = SuggestionSource.Command, IconGlyph = "🔧", RequiredLevel = 1 },

                new Suggestion { DisplayText = "Sell", InsertText = "Sell(${1:itemName}, ${2:count})",
                    Description = "出售物品获得金币", DetailText = "void Sell(string itemName, int count)",
                    Source = SuggestionSource.Command, IconGlyph = "💰", RequiredLevel = 1 },
            };

            // ===== Lv 3-5: 变量 + 关键词 + 循环 =====
            var lv3 = new List<Suggestion>(lv1)
            {
                new Suggestion { DisplayText = "int", InsertText = "int ${1:name}",
                    Description = "声明一个整数变量", DetailText = "int variableName",
                    Source = SuggestionSource.TypeName, IconGlyph = "🔢", RequiredLevel = 3 },

                new Suggestion { DisplayText = "float", InsertText = "float ${1:name}",
                    Description = "声明一个浮点数变量", DetailText = "float variableName",
                    Source = SuggestionSource.TypeName, IconGlyph = "📏", RequiredLevel = 3 },

                new Suggestion { DisplayText = "string", InsertText = "string ${1:name}",
                    Description = "声明一个字符串变量", DetailText = "string variableName",
                    Source = SuggestionSource.TypeName, IconGlyph = "📝", RequiredLevel = 3 },

                new Suggestion { DisplayText = "bool", InsertText = "bool ${1:name}",
                    Description = "声明一个布尔变量（真/假）", DetailText = "bool variableName",
                    Source = SuggestionSource.TypeName, IconGlyph = "✅", RequiredLevel = 3 },

                // for 循环模板（重点！）
                new Suggestion { DisplayText = "for 循环", InsertText = "for (int ${1:i} = 0; ${1:i} < ${2:count}; ${1:i}++)\n{\n    ${3}\n}",
                    Description = "重复执行一段代码指定次数", DetailText = "for (int i = 0; i < count; i++) { }",
                    Source = SuggestionSource.Template, IconGlyph = "🔄", RequiredLevel = 4 },

                new Suggestion { DisplayText = "foreach 循环", InsertText = "foreach (var ${1:item} in ${2:collection})\n{\n    ${3}\n}",
                    Description = "遍历集合中的每个元素", DetailText = "foreach (var item in collection) { }",
                    Source = SuggestionSource.Template, IconGlyph = "🔁", RequiredLevel = 4 },

                new Suggestion { DisplayText = "while 循环", InsertText = "while (${1:condition})\n{\n    ${2}\n}",
                    Description = "当条件为真时重复执行", DetailText = "while (condition) { }",
                    Source = SuggestionSource.Template, IconGlyph = "⏳", RequiredLevel = 4 },

                // if 模板
                new Suggestion { DisplayText = "if 条件", InsertText = "if (${1:condition})\n{\n    ${2}\n}",
                    Description = "如果条件成立则执行代码", DetailText = "if (condition) { }",
                    Source = SuggestionSource.Template, IconGlyph = "🤔", RequiredLevel = 5 },

                new Suggestion { DisplayText = "if-else", InsertText = "if (${1:condition})\n{\n    ${2}\n}\nelse\n{\n    ${3}\n}",
                    Description = "条件成立执行A，否则执行B", DetailText = "if (condition) { } else { }",
                    Source = SuggestionSource.Template, IconGlyph = "🔀", RequiredLevel = 5 },
            };

            // ===== Lv 6+: 函数 + 类 =====
            var lv6 = new List<Suggestion>(lv3)
            {
                new Suggestion { DisplayText = "void 函数", InsertText = "void ${1:FunctionName}()\n{\n    ${2}\n}",
                    Description = "定义一个无返回值的函数", DetailText = "void FunctionName() { }",
                    Source = SuggestionSource.Template, IconGlyph = "⚙️", RequiredLevel = 6 },

                new Suggestion { DisplayText = "public", InsertText = "public ",
                    Description = "公开访问修饰符", DetailText = "public",
                    Source = SuggestionSource.Keyword, IconGlyph = "🌐", RequiredLevel = 6 },

                new Suggestion { DisplayText = "private", InsertText = "private ",
                    Description = "私有访问修饰符", DetailText = "private",
                    Source = SuggestionSource.Keyword, IconGlyph = "🔒", RequiredLevel = 6 },

                new Suggestion { DisplayText = "return", InsertText = "return ${1:value};",
                    Description = "从函数中返回值", DetailText = "return value;",
                    Source = SuggestionSource.Keyword, IconGlyph = "↩️", RequiredLevel = 6 },

                new Suggestion { DisplayText = "class", InsertText = "class ${1:ClassName}\n{\n    ${2}\n}",
                    Description = "定义一个类", DetailText = "class ClassName { }",
                    Source = SuggestionSource.Template, IconGlyph = "🏗", RequiredLevel = 7 },

                new Suggestion { DisplayText = "override", InsertText = "override ",
                    Description = "重写基类的虚方法", DetailText = "override",
                    Source = SuggestionSource.Keyword, IconGlyph = "🔃", RequiredLevel = 7 },
            };

            _suggestionDB[SyntaxLevel.Commands] = lv1;
            _suggestionDB[SyntaxLevel.Variables] = lv3;
            _suggestionDB[SyntaxLevel.Keywords] = lv3;
            _suggestionDB[SyntaxLevel.Functions] = lv6;
            _suggestionDB[SyntaxLevel.Classes] = lv6;
            _suggestionDB[SyntaxLevel.Full] = lv6;
        }

        // ================================================================
        // 主入口：根据上下文获取补全建议
        // ================================================================

        /// <summary>
        /// 获取补全建议列表（已排序，最佳的在最前面）
        /// </summary>
        public List<Suggestion> GetSuggestions(CompletionContext context, int maxResults = 5)
        {
            // 某些上下文中不应该补全
            if (context.IsInComment) return new List<Suggestion>();
            if (context.IsInString) return new List<Suggestion>();

            // 获取当前等级允许的所有补全项
            var candidates = GetCandidatesForLevel(CurrentLevel);

            // 上下文过滤
            if (context.IsAfterDot)
            {
                // 在 . 后面——应该补全成员（属性/方法）
                candidates = GetMemberSuggestions(context.PreviousWord);
            }

            // 模糊匹配
            string query = context.WordAtCursor?.ToLower() ?? "";
            var scored = new List<(Suggestion, float)>();

            foreach (var sug in candidates)
            {
                float score = CalculateRelevanceScore(sug, query, context);
                if (score > 0)
                {
                    scored.Add((sug, score));
                }
            }

            // 排序并返回 top N
            return scored
                .OrderByDescending(s => s.Item2)
                .Take(maxResults)
                .Select(s => s.Item1)
                .ToList();
        }

        /// <summary>
        /// 记录某个补全项被使用了（用于提升下次的优先级）
        /// </summary>
        public void RecordUsage(string displayText)
        {
            if (_recentlyUsed.ContainsKey(displayText))
                _recentlyUsed[displayText]++;
            else
                _recentlyUsed[displayText] = 1;
        }

        // ================================================================
        // 内部逻辑
        // ================================================================

        private List<Suggestion> GetCandidatesForLevel(SyntaxLevel level)
        {
            // 找到不超过当前等级的最高级别数据库
            var availableLevels = _suggestionDB.Keys
                .Where(k => (int)k <= (int)level)
                .OrderByDescending(k => k);

            var result = new List<Suggestion>();
            // 取最高级别的完整数据库（因为每个高级别数据库都包含了低级别的项）
            var highest = availableLevels.FirstOrDefault();
            if (_suggestionDB.TryGetValue(highest, out var suggestions))
            {
                result.AddRange(suggestions);
            }
            return result;
        }

        private float CalculateRelevanceScore(Suggestion sug, string query, CompletionContext context)
        {
            float score = 0f;

            // 精确前缀匹配
            if (!string.IsNullOrEmpty(query))
            {
                if (sug.DisplayText.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                {
                    score += 100f;
                }
                else if (sug.DisplayText.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    score += 50f; // 子串匹配
                }
                else
                {
                    return 0f; // 完全不匹配，排除
                }
            }
            else
            {
                score += 10f; // 没有输入时给一个基础分
            }

            // 最近使用加分
            if (_recentlyUsed.TryGetValue(sug.DisplayText, out int useCount))
            {
                score += Math.Min(useCount * 10f, RecentBoostScore);
            }

            // 声明过的变量/函数加分（说明用户可能在用它们）
            if (sug.Source == SuggestionSource.Variable &&
                context.DeclaredVariables.Contains(sug.DisplayText))
            {
                score += 30f;
            }

            // 模板在用户输入查询时优先级降低（用户可能只是在打字而非搜索模板）
            if (sug.Source == SuggestionSource.Template && !string.IsNullOrEmpty(query))
            {
                score *= 0.7f;
            }
            // 但如果用户什么都没输入，模板优先级提升（展示有用的模板）
            else if (sug.Source == SuggestionSource.Template && string.IsNullOrEmpty(query))
            {
                score += 20f;
            }

            return score;
        }

        /// <summary>
        /// 获取某个对象/变量后面的成员补全
        /// </summary>
        private List<Suggestion> GetMemberSuggestions(string objectName)
        {
            // 简化实现。生产环境中应查询实际的类型信息。
            // 这里根据常见对象名返回典型成员。

            var members = new List<Suggestion>();

            // drone / harvester / waterer 等机器对象
            if (IsDroneObject(objectName))
            {
                members.Add(new Suggestion { DisplayText = "Harvest", InsertText = "Harvest(${1:plotName})",
                    Description = "收获作物", DetailText = "void Harvest(string plotName)",
                    Source = SuggestionSource.Method, IconGlyph = "🌾", RequiredLevel = 1 });
                members.Add(new Suggestion { DisplayText = "Plant", InsertText = "Plant(${1:plotName}, ${2:cropType})",
                    Description = "播种作物", DetailText = "void Plant(string plotName, string cropType)",
                    Source = SuggestionSource.Method, IconGlyph = "🌱", RequiredLevel = 1 });
                members.Add(new Suggestion { DisplayText = "Water", InsertText = "Water(${1:plotName})",
                    Description = "浇水", DetailText = "void Water(string plotName)",
                    Source = SuggestionSource.Method, IconGlyph = "💧", RequiredLevel = 1 });
                members.Add(new Suggestion { DisplayText = "MoveTo", InsertText = "MoveTo(${1:target})",
                    Description = "移动到目标", DetailText = "void MoveTo(string target)",
                    Source = SuggestionSource.Method, IconGlyph = "🚶", RequiredLevel = 1 });
            }

            // Storage 仓库
            if (objectName.Equals("Storage", StringComparison.OrdinalIgnoreCase))
            {
                members.Add(new Suggestion { DisplayText = "Get", InsertText = "Get(${1:itemName})",
                    Description = "获取库存中的物品数量", DetailText = "int Get(string itemName)",
                    Source = SuggestionSource.Method, IconGlyph = "📦", RequiredLevel = 3 });
                members.Add(new Suggestion { DisplayText = "Add", InsertText = "Add(${1:itemName}, ${2:amount})",
                    Description = "存入物品到仓库", DetailText = "void Add(string itemName, int amount)",
                    Source = SuggestionSource.Method, IconGlyph = "📥", RequiredLevel = 3 });
                members.Add(new Suggestion { DisplayText = "Capacity", InsertText = "Capacity",
                    Description = "仓库总容量", DetailText = "int Capacity { get; }",
                    Source = SuggestionSource.Field, IconGlyph = "📊", RequiredLevel = 3 });
            }

            // Farm / Farm.Plots
            if (objectName.Equals("Farm", StringComparison.OrdinalIgnoreCase))
            {
                members.Add(new Suggestion { DisplayText = "Plots", InsertText = "Plots",
                    Description = "所有田地的列表", DetailText = "List<Plot> Plots { get; }",
                    Source = SuggestionSource.Field, IconGlyph = "🗺", RequiredLevel = 5 });
            }

            return members;
        }

        private bool IsDroneObject(string name)
        {
            string[] droneNames = { "drone", "harvester", "waterer", "planter", "transporter", "harvesterDrone", "wateringDrone" };
            return Array.IndexOf(droneNames, name) >= 0;
        }

        // ================================================================
        // 构建补全上下文（从编辑器状态中提取）
        // ================================================================

        /// <summary>
        /// 从当前编辑器状态构建补全上下文
        /// </summary>
        public static CompletionContext BuildContext(
            EditorCore editor,
            List<string> declaredVariables,
            List<string> declaredFunctions)
        {
            var line = editor.GetLine(editor.Cursor.Line);
            int col = editor.Cursor.Column;

            // 提取光标前的单词
            string wordAtCursor = ExtractWordAtCursor(line, col);

            // 判断光标是否在字符串内
            bool isInString = IsCursorInString(line, col);

            // 判断光标是否在注释内
            bool isInComment = IsCursorInComment(line, col);

            // 判断光标是否在 . 之后
            bool isAfterDot = col > 0 && line.Length > 0 && col <= line.Length && line[col - 1] == '.';

            // 提取 . 前面的单词
            string previousWord = "";
            if (isAfterDot)
            {
                previousWord = ExtractWordBeforeDot(line, col - 1);
            }

            return new CompletionContext
            {
                CurrentLine = line,
                WordAtCursor = wordAtCursor,
                CursorColumn = col,
                IsInString = isInString,
                IsAfterDot = isAfterDot,
                IsInComment = isInComment,
                PreviousWord = previousWord,
                DeclaredVariables = declaredVariables,
                DeclaredFunctions = declaredFunctions,
            };
        }

        private static string ExtractWordAtCursor(string line, int col)
        {
            if (string.IsNullOrEmpty(line) || col <= 0) return "";
            int start = col - 1;
            while (start >= 0 && (char.IsLetterOrDigit(line[start]) || line[start] == '_'))
                start--;
            return line.Substring(start + 1, col - start - 1);
        }

        private static bool IsCursorInString(string line, int col)
        {
            if (col > line.Length) col = line.Length;
            bool inString = false;
            for (int i = 0; i < col && i < line.Length; i++)
            {
                if (line[i] == '"' && (i == 0 || line[i - 1] != '\\'))
                    inString = !inString;
            }
            return inString;
        }

        private static bool IsCursorInComment(string line, int col)
        {
            int commentStart = line.IndexOf("//");
            if (commentStart >= 0 && col > commentStart) return true;
            return false;
        }

        private static string ExtractWordBeforeDot(string line, int dotPos)
        {
            if (dotPos <= 0) return "";
            int start = dotPos - 1;
            while (start >= 0 && (char.IsLetterOrDigit(line[start]) || line[start] == '_'))
                start--;
            return line.Substring(start + 1, dotPos - start - 1);
        }
    }
}
