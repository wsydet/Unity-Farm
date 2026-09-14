using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Ember.Core.Editor;
using Ember.Table.Editor;
using UnityEditor;

namespace Game.Farm.Table.Editor
{
    /// <summary>补充项目数值语义验证，不复制 Ember 的 CSV、Schema、烘焙或加载实现。</summary>
    public static class FarmTableValidation
    {
        #region 外部方法
        public static FarmOperationResult ValidateProject()
            => Validate(EmberTablePipeline.ValidateAll());

        public static FarmOperationResult Validate(EmberTableValidationResult validation)
        {
            if (validation == null || !validation.Succeeded)
                return new FarmOperationResult(FarmResultCode.InvalidConfiguration,
                    validation == null ? "No validation result." : string.Join("\n", validation.Diagnostics));
            var crops = new List<CropRow>();
            var rules = new List<FarmRulesRow>();
            try
            {
                foreach (EmberTableValidatedData table in validation.Tables)
                {
                    bool isCrop = table.Schema.TableId == FarmTableIds.Crops;
                    bool isRules = table.Schema.TableId == FarmTableIds.Rules;
                    if (!isCrop && !isRules) continue;
                    if ((isCrop && table.Schema.RowType != typeof(CropRow)) || (isRules && table.Schema.RowType != typeof(FarmRulesRow)))
                        return new FarmOperationResult(FarmResultCode.InvalidConfiguration, "Farm table Row type mismatch.");
                    for (int rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
                    {
                        object[] row = table.Rows[rowIndex];
                        object[] args = table.Schema.ConstructorColumns.Select(column =>
                            row[table.Schema.Columns.ToList().IndexOf(column)]).ToArray();
                        object instance;
                        try { instance = table.Schema.Constructor.Invoke(args); }
                        catch (TargetInvocationException ex)
                        {
                            return new FarmOperationResult(FarmResultCode.InvalidConfiguration,
                                AssetDatabase.GetAssetPath(table.Definition.Source) + ": row " + (rowIndex + 2)
                                + ": " + (ex.InnerException?.Message ?? ex.Message));
                        }
                        if (isCrop) crops.Add((CropRow)instance);
                        else rules.Add((FarmRulesRow)instance);
                    }
                }
                return new FarmTableAdapter().TryCreate(crops, rules, out _);
            }
            catch (ArgumentException ex) { return new FarmOperationResult(FarmResultCode.InvalidConfiguration, ex.Message); }
            catch (OverflowException ex) { return new FarmOperationResult(FarmResultCode.InvalidConfiguration, ex.Message); }
        }
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        [MenuItem("Ember/UnityFarm/MVP1/P2/校验农场配置并打开配置表中心")]
        private static void ValidateAndOpen()
        {
            FarmOperationResult result = ValidateProject();
            if (!result.Succeeded)
            {
                EditorUtility.DisplayDialog("农场配置校验失败", result.Detail ?? result.Code.ToString(), "关闭");
                return;
            }
            EditorApplication.ExecuteMenuItem("Ember/配置表中心");
            EditorUtility.DisplayDialog("农场配置语义校验通过",
                "首次接入请在配置表中心执行“校验全部 → 预览全部变更 → 导出全部表”。\n"
                + "生成后重新编译，再运行两个 Farm EditMode 测试程序集。", "确定");
        }
        #endregion
    }

    public sealed class FarmConfigurationProjectValidator : IEmberProjectValidator
    {
        public string DisplayName => "UnityFarm 配置数值";

        public void Validate(EmberProjectValidationReport report)
        {
            FarmOperationResult result = FarmTableValidation.ValidateProject();
            report.Add(result.Succeeded ? EmberValidationSeverity.Passed : EmberValidationSeverity.Error,
                "UnityFarm 配置数值", result.Succeeded ? "作物与湿润配置可完整转换为领域快照。" : result.Detail,
                "Assets/Game/Table/Definitions", "修复项目 CSV 后重新校验并导出。");
        }
    }
}
