using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ember.Table;
using Ember.Table.Editor;
using Game.Farm.Table.Editor;
using Game.Table.Generated;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Farm.Table.Tests
{
    public sealed class FarmTableEditTests
    {
        private const string CropDefinitionPath = "Assets/Game/Table/Definitions/FarmCrops.asset";
        private const string RulesDefinitionPath = "Assets/Game/Table/Definitions/FarmRules.asset";

        private EmberTableDefinition Definition(string path)
        {
            var definition = AssetDatabase.LoadAssetAtPath<EmberTableDefinition>(path);
            Assert.That(definition, Is.Not.Null, path);
            return definition;
        }

        private EmberTableValidationResult Validate()
        {
            var result = EmberTableValidationService.ValidateAll(new[]
            { Definition(CropDefinitionPath), Definition(RulesDefinitionPath) });
            Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
            return result;
        }

        private Dictionary<string, byte[]> BakedBytes(EmberTableValidationResult validation)
        {
            var bytes = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (EmberTableValidatedData table in validation.Tables)
            {
                Assert.That(EmberTableBaker.TryBake(table, out var artifact, out var error), Is.True, error?.ToString());
                bytes.Add(table.Schema.TableId, artifact.FileBytes);
            }
            return bytes;
        }

        private IEmberTableCatalog Catalog()
        {
            var catalog = GameTables.CreateCatalog();
            Assert.That(catalog.Entries.Any(x => x.TableId == FarmTableIds.Crops && x.Required), Is.True,
                "尚未生成农场 Catalog：请在 Ember/配置表中心导出全部表并重新编译。");
            Assert.That(catalog.Entries.Any(x => x.TableId == FarmTableIds.Rules && x.Required), Is.True);
            return catalog;
        }

        [Test]
        public void Definitions_RowSchemas_AndProjectValuesAreValid()
        {
            EmberTableValidationResult result = Validate();
            Assert.That(result.Tables.Count, Is.EqualTo(2));
            Assert.That(FarmTableValidation.Validate(result).Succeeded);
            Assert.That(result.Tables.Single(x => x.Schema.TableId == FarmTableIds.Crops).Schema.RowTypeId,
                Is.EqualTo("Game.Farm.Table.Runtime:Game.Farm.Table.CropRow"));
        }

        [Test]
        public void BakeAndCodeGeneration_AreDeterministic()
        {
            EmberTableValidationResult validation = Validate();
            var first = BakedBytes(validation); var second = BakedBytes(validation);
            foreach (string key in first.Keys) Assert.That(second[key], Is.EqualTo(first[key]));
            var firstCode = EmberTableCodeGenerator.Generate(validation.Tables);
            var secondCode = EmberTableCodeGenerator.Generate(validation.Tables);
            Assert.That(firstCode.Select(x => x.AssetPath), Is.EqualTo(secondCode.Select(x => x.AssetPath)));
            for (int i = 0; i < firstCode.Count; i++) Assert.That(firstCode[i].Bytes, Is.EqualTo(secondCode[i].Bytes));
        }

        [Test]
        public void GeneratedCatalogBindingManifestAndBytes_AreCurrent()
        {
            var validation = Validate();
            Catalog();
            foreach (var code in EmberTableCodeGenerator.Generate(validation.Tables))
            {
                Assert.That(File.Exists(code.AssetPath), Is.True, code.AssetPath);
                Assert.That(File.ReadAllBytes(code.AssetPath), Is.EqualTo(code.Bytes), code.AssetPath);
            }
            foreach (var table in validation.Tables)
                Assert.That(EmberTablePipeline.IsArtifactCurrent(table, out string reason), Is.True, reason);
            Assert.That(EmberTableArtifactBatch.TryCheckOwnedArtifactsCurrent(
                EmberTableCodeGenerator.Generate(validation.Tables).ToList(), out var diagnostic),
                Is.True, diagnostic?.ToString());
        }

        [Test]
        public void GeneratedCatalog_LoadsActualResourcesAndAdapterPublishesCompleteConfiguration()
        {
            var catalog = Catalog();
            var bytes = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (var entry in catalog.Entries)
            {
                TextAsset asset = Resources.Load<TextAsset>(entry.ResourcePath);
                Assert.That(asset, Is.Not.Null, entry.ResourcePath);
                bytes.Add(entry.TableId, asset.bytes);
            }
            using (var engine = new EmberTableEngine())
            {
                var result = engine.Load(catalog, bytes);
                Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
                var adapter = new FarmTableAdapter();
                Assert.That(adapter.TryPublish(engine.Database).Succeeded);
                Assert.That(adapter.Current.Crops.Count, Is.EqualTo(3));
                Assert.That(adapter.Current.Rules.WetDurationSeconds, Is.GreaterThan(0));
            }
        }

        [Test]
        public void CsvCropValuesAndBoost_MatchFrozenDesignWithoutDuplicatedProductNumbers()
        {
            using (var engine = new EmberTableEngine())
            {
                Assert.That(engine.Load(Catalog(), BakedBytes(Validate())).Succeeded);
                var adapter = new FarmTableAdapter();
                Assert.That(adapter.TryPublish(engine.Database).Succeeded);
                string design = File.ReadAllText("docs/MVP1-执行方案.md");
                // 测试的期望值取自冻结策划表，不另建一份产品数值常量。
                var rows = Regex.Matches(design,
                    @"\|\s*(?<name>小麦|胡萝卜)\s*\|\s*\x60(?<id>wheat|carrot)\x60\s*\|\s*(?<time>[0-9.]+)s\s*\|\s*(?<yield>[0-9]+)\s*\|\s*(?<price>[0-9]+)g");
                Assert.That(rows.Count, Is.EqualTo(2));
                foreach (Match row in rows)
                {
                    Assert.That(adapter.Current.TryGetCrop(new FarmId(row.Groups["id"].Value), out var crop));
                    Assert.That(crop.DisplayName, Is.EqualTo(row.Groups["name"].Value));
                    Assert.That(crop.GrowthSeconds, Is.EqualTo(decimal.Parse(row.Groups["time"].Value, CultureInfo.InvariantCulture)));
                    Assert.That(crop.YieldAmount, Is.EqualTo(long.Parse(row.Groups["yield"].Value, CultureInfo.InvariantCulture)));
                    Assert.That(crop.UnitPrice, Is.EqualTo(long.Parse(row.Groups["price"].Value, CultureInfo.InvariantCulture)));
                    Assert.That(crop.Unlocked);
                }
                Match boost = Regex.Match(design, @"湿润期间生长速度固定提高 (?<boost>[0-9]+)%");
                Assert.That(boost.Success);
                decimal expected = 1m + decimal.Parse(boost.Groups["boost"].Value, CultureInfo.InvariantCulture) / 100m;
                Assert.That(adapter.Current.Rules.WetGrowthMultiplier, Is.EqualTo(expected));
            }
        }

        [TestCase("duplicate-id", EmberTableErrorCode.DuplicatePrimaryKey)]
        [TestCase("missing-column", EmberTableErrorCode.MissingColumn)]
        [TestCase("invalid-number", EmberTableErrorCode.InvalidValue)]
        public void InvalidCsv_IsStrictlyRejected(string fixture, EmberTableErrorCode expected)
        {
            var clone = UnityEngine.Object.Instantiate(Definition(CropDefinitionPath));
            try
            {
                var serialized = new SerializedObject(clone);
                serialized.FindProperty("_source").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(
                    "Assets/Game/Tests/EditMode/FarmTable/Fixtures/" + fixture + ".etable.csv");
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var result = EmberTableValidationService.Validate(clone);
                Assert.That(result.Succeeded, Is.False);
                Assert.That(result.Diagnostics.Any(x => x.Code == expected), Is.True, string.Join("\n", result.Diagnostics));
            }
            finally { UnityEngine.Object.DestroyImmediate(clone); }
        }

        [Test]
        public void NumericallyParseableButInvalidRange_IsRejectedByProjectValidation()
        {
            var clone = UnityEngine.Object.Instantiate(Definition(CropDefinitionPath));
            try
            {
                var serialized = new SerializedObject(clone);
                serialized.FindProperty("_source").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(
                    "Assets/Game/Tests/EditMode/FarmTable/Fixtures/invalid-range.etable.csv");
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var result = EmberTableValidationService.ValidateAll(new[] { clone, Definition(RulesDefinitionPath) });
                Assert.That(result.Succeeded); // 框架负责数值类型；产品负责数值范围。
                Assert.That(FarmTableValidation.Validate(result).Code, Is.EqualTo(FarmResultCode.InvalidConfiguration));
            }
            finally { UnityEngine.Object.DestroyImmediate(clone); }
        }

        [Test]
        public void MissingRequiredTable_RetainsOldDatabaseAndConfiguration()
        {
            var catalog = Catalog(); var bytes = BakedBytes(Validate());
            using (var engine = new EmberTableEngine())
            {
                Assert.That(engine.Load(catalog, bytes).Succeeded);
                var adapter = new FarmTableAdapter(); Assert.That(adapter.TryPublish(engine.Database).Succeeded);
                var before = engine.Database; var config = adapter.Current;
                bytes.Remove(FarmTableIds.Rules);
                Assert.That(engine.Load(catalog, bytes).Succeeded, Is.False);
                Assert.That(engine.Database, Is.SameAs(before));
                Assert.That(adapter.TryPublish(EmberTableDatabase.Empty).Succeeded, Is.False);
                Assert.That(adapter.Current, Is.SameAs(config));
            }
        }

        [Test]
        public void EmptyCatalogCannotSilentlyInitializeFarm()
        {
            var adapter = new FarmTableAdapter();
            Assert.That(adapter.TryPublish(EmberTableDatabase.Empty).Code, Is.EqualTo(FarmResultCode.ConfigurationMissing));
            Assert.That(adapter.Current, Is.Null);
        }

        [TestCase("schema")]
        [TestCase("duplicate")]
        [TestCase("range")]
        public void InvalidBinaryOrRows_RetainOldRequiredSnapshot(string corruption)
        {
            var validation = Validate(); var bytes = BakedBytes(validation);
            var catalog = Catalog();
            using (var engine = new EmberTableEngine())
            {
                Assert.That(engine.Load(catalog, bytes).Succeeded);
                var old = engine.Database;
                var table = validation.Tables.Single(x => x.Schema.TableId == FarmTableIds.Crops);
                if (corruption == "schema")
                {
                    Assert.That(EmberTableBaker.TryBake(table, out var artifact, out _));
                    bytes[FarmTableIds.Crops] = EmberTableBinaryFormat.BuildFile(table.Schema.TableId,
                        table.Schema.RowTypeId, new byte[32], table.SourceHashBytes, table.Rows.Count, artifact.Payload);
                }
                else
                {
                    // 故意构造不可信 ETBL 输入，测试真正的生成 Binding 与 Row 构造约束。
                    var rows = table.Rows.Select(x => (object[])x.Clone()).ToList();
                    int column = table.Schema.Columns.ToList().FindIndex(x => x.ColumnName ==
                        (corruption == "duplicate" ? "id" : "growth_seconds"));
                    if (corruption == "duplicate") rows[1][column] = rows[0][column];
                    else rows[0][column] = 0m;
                    var altered = new EmberTableValidatedData(table.Definition, table.Schema, rows,
                        table.SourceCells.ToList(), table.SourceHashBytes);
                    Assert.That(EmberTableBaker.TryBake(altered, out var artifact, out _));
                    bytes[FarmTableIds.Crops] = artifact.FileBytes;
                }
                var result = engine.Load(catalog, bytes);
                Assert.That(result.Succeeded, Is.False);
                Assert.That(engine.Database, Is.SameAs(old));
                if (corruption == "schema") Assert.That(result.Diagnostics.Any(x => x.Code == EmberTableErrorCode.SchemaHashMismatch));
                if (corruption == "duplicate") Assert.That(result.Diagnostics.Any(x => x.Code == EmberTableErrorCode.DuplicatePrimaryKey));
            }
        }

        [Test]
        public void AdapterRejectsDuplicateNullMissingAndAmbiguousRows_WithoutReplacingSnapshot()
        {
            using (var engine = new EmberTableEngine())
            {
                Assert.That(engine.Load(Catalog(), BakedBytes(Validate())).Succeeded);
                Assert.That(engine.Database.TryGetTable<CropRow>(FarmTableIds.Crops, out var crops));
                Assert.That(engine.Database.TryGetTable<FarmRulesRow>(FarmTableIds.Rules, out var rules));
                var adapter = new FarmTableAdapter(); Assert.That(adapter.TryPublish(engine.Database).Succeeded);
                var saved = adapter.Current;
                Assert.That(adapter.TryPublish(new[] { crops[0], crops[0] }, rules).Succeeded, Is.False);
                Assert.That(adapter.TryPublish(new CropRow[] { null }, rules).Succeeded, Is.False);
                Assert.That(adapter.TryPublish(crops, Array.Empty<FarmRulesRow>()).Succeeded, Is.False);
                Assert.That(adapter.TryPublish(crops, new[] { rules[0], rules[0] }).Succeeded, Is.False);
                Assert.That(adapter.TryPublish(null, rules).Succeeded, Is.False);
                Assert.That(adapter.Current, Is.SameAs(saved));
                adapter.Clear(); Assert.That(adapter.Current, Is.Null);
            }
        }

        [Test]
        public void LoadedDomainConfig_DrivesGrowthBoostAndSettlement()
        {
            using (var engine = new EmberTableEngine())
            {
                Assert.That(engine.Load(Catalog(), BakedBytes(Validate())).Succeeded);
                var adapter = new FarmTableAdapter(); Assert.That(adapter.TryPublish(engine.Database).Succeeded);
                var world = new FarmSessionState(adapter.Current);
                var plot = new FarmId("field_1"); var drone = new FarmId("drone_a");
                var crop = adapter.Current.Crops[0];
                world.RegisterPlot(plot); world.RegisterDrone(drone, plot);
                world.Plant(drone, plot, crop.Id); world.Water(drone, plot);
                decimal step = Math.Min(crop.GrowthSeconds / (2m * adapter.Current.Rules.WetGrowthMultiplier),
                    adapter.Current.Rules.WetDurationSeconds);
                world.Advance(step);
                world.TryGetPlot(plot, out var state);
                Assert.That(state.GrowthRemaining, Is.EqualTo(crop.GrowthSeconds - step * adapter.Current.Rules.WetGrowthMultiplier));
                world.Advance(crop.GrowthSeconds);
                var harvest = world.Harvest(drone, plot, crop.Id);
                Assert.That(harvest.Succeeded);
                Assert.That(harvest.Quantity, Is.EqualTo(crop.YieldAmount));
                Assert.That(harvest.Coins, Is.Zero);
                Assert.That(world.SellCrops().Coins, Is.EqualTo(crop.YieldAmount * crop.UnitPrice));
            }
        }
    }
}
