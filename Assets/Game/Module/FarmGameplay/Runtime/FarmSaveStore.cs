using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using Game.Farm;
using Game.FarmWorkbench;
using UnityEngine;

namespace Game.FarmGameplay
{
    [Serializable] public sealed class FarmPlayerSave
    {
        public int version = 3;
        public long savedUtcTicks;
        public bool tutorialCompleted;
        public double playSeconds;
        public int automationLevel = 1;
        public FarmLearningProgress learning;
        public int learningVersion;
        public FarmWorldSave world;
        public FarmProgramSave program;
        public FarmGuideSave guide;
    }
    [Serializable] internal sealed class FarmSaveEnvelope { public string payload, checksum; }

    /// <summary>五槽文件仓库。临时文件写完后替换；保留上一版以恢复写入中断。</summary>
    public sealed class FarmSaveStore
    {
        public const int SlotCount = 5;
        private readonly string _directory;
        public FarmSaveStore(string directory) { _directory = directory ?? throw new ArgumentNullException(nameof(directory)); }
        private string PathFor(int slot)
        {
            if (slot < 0 || slot >= SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(_directory, "slot-" + (slot + 1) + ".json");
        }
        private static string Hash(string text)
        { using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text))); }
        public bool TryRead(int slot, out FarmPlayerSave save, out string error)
        {
            string path = PathFor(slot);
            if (Read(path, out save, out error)) return true;
            string primaryError = error;
            if (Read(path + ".bak", out save, out _)) { error = "已从上一版备份恢复。"; return true; }
            error = primaryError; return false;
        }
        public bool TryReadValidated(int slot, out FarmPlayerSave save, out string error)
        {
            string primary = PathFor(slot); string failure = null;
            foreach (string candidate in new[] { primary, primary + ".bak" })
            {
                if (!Read(candidate, out var current, out var readError)) { failure = failure ?? readError; continue; }
                if (!FarmSaveMigration.Validate(current, out var invalid)) { failure = failure ?? invalid; continue; }
                try
                {
                    if (current.version < 3 || current.world.version < 3 || current.learningVersion < 2)
                    {
                        string backup = primary + ".pre-v3.json";
                        if (!File.Exists(backup)) File.Copy(candidate, backup);
                    }
                    save = current; error = candidate == primary ? null : "主档无效，已从完整验证的备份恢复。"; return true;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                { save = null; error = "迁移前备份失败：" + ex.Message; return false; }
            }
            save = null; error = failure; return false;
        }
        private static bool Read(string path, out FarmPlayerSave save, out string error)
        {
            save = null; error = null;
            try
            {
                if (!File.Exists(path)) return false;
                if (new FileInfo(path).Length > 4 * 1024 * 1024) throw new InvalidDataException("存档超出大小限制。");
                var envelope = JsonUtility.FromJson<FarmSaveEnvelope>(File.ReadAllText(path, Encoding.UTF8));
                if (envelope == null || string.IsNullOrEmpty(envelope.payload) || Hash(envelope.payload) != envelope.checksum)
                    throw new InvalidDataException("存档校验失败。");
                save = JsonUtility.FromJson<FarmPlayerSave>(envelope.payload);
                if (save == null || (save.version != 2 && save.version != 3) || save.world == null || save.program == null
                    || save.world.plots == null || save.world.crops == null
                    || save.program.start == null || save.program.update == null || save.program.definitions == null
                    || double.IsNaN(save.playSeconds) || double.IsInfinity(save.playSeconds) || save.playSeconds < 0 || save.playSeconds > 315576000000d
                    || save.automationLevel < 0 || save.automationLevel > 6
                    || save.learningVersion < 0 || save.learningVersion > 2
                    || (save.learningVersion >= 1 && (save.learning == null || !save.learning.IsValid))
                    || save.savedUtcTicks <= 0 || save.savedUtcTicks > DateTime.MaxValue.Ticks)
                    throw new InvalidDataException("不支持的存档格式。");
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException || ex is ArgumentException)
            { save = null; error = ex.Message; return false; }
        }
        public void Write(int slot, FarmPlayerSave save)
        {
            string path = PathFor(slot); Directory.CreateDirectory(_directory);
            save.savedUtcTicks = DateTime.UtcNow.Ticks;
            string payload = JsonUtility.ToJson(save);
            string json = JsonUtility.ToJson(new FarmSaveEnvelope { payload = payload, checksum = Hash(payload) });
            string temp = path + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            { var bytes = Encoding.UTF8.GetBytes(json); stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }
        public bool Occupied(int slot) => File.Exists(PathFor(slot)) || File.Exists(PathFor(slot) + ".bak");
    }

    /// <summary>主菜单与 Gameplay 的显式交接；不会在读取目录时改写存档。</summary>
    public static class FarmSaveManager
    {
#if UNITY_EDITOR
        internal static string TestDirectory;
#endif
        public static FarmSaveStore Store => new FarmSaveStore(
#if UNITY_EDITOR
            TestDirectory ??
#endif
            Path.Combine(Application.persistentDataPath, "FarmSaves"));
        public static int ActiveSlot { get; private set; } = -1;
        public static string UiPreferenceScope { get; private set; } = "preview";
        private static string UiScopeKey(int slot) => "Farm.UI3.Scope." +
#if UNITY_EDITOR
            (TestDirectory ?? "player") + "." +
#endif
            slot;
        private static void SelectUiScope(int slot, bool fresh)
        {
            string key = UiScopeKey(slot);
            string generation = fresh ? Guid.NewGuid().ToString("N") : PlayerPrefs.GetString(key, "legacy");
            if (fresh) { PlayerPrefs.SetString(key, generation); PlayerPrefs.Save(); }
            UiPreferenceScope = key + "." + generation;
        }
        public static FarmPlayerSave Pending { get; private set; }
        public static string LastError { get; private set; }
        public static int LatestSlot
        {
            get { long time = 0; int latest = -1; for (int i = 0; i < FarmSaveStore.SlotCount; i++)
                if (Store.TryRead(i, out var save, out _) && save.savedUtcTicks > time) { time = save.savedUtcTicks; latest = i; } return latest; }
        }
        public static void NewGame(int slot)
        { if (slot < 0 || slot >= FarmSaveStore.SlotCount) throw new ArgumentOutOfRangeException(nameof(slot)); ActiveSlot = slot; SelectUiScope(slot, true); Pending = null; LastError = null; }
        public static bool Load(int slot)
        {
            if (!Store.TryReadValidated(slot, out var save, out var error)) { LastError = error ?? "存档不存在。"; return false; }
            ActiveSlot = slot; SelectUiScope(slot, false); Pending = save; LastError = error; return true;
        }
        public static bool Save(FarmPlayerSave save)
        {
            if (ActiveSlot < 0) return false;
            try { Store.Write(ActiveSlot, save); LastError = null; return true; }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            { LastError = "保存失败：" + error.Message; Ember.Basic.EmberDebug.LogError("Game.Farm.Save", LastError); return false; }
        }
        public static void ClearPending() { Pending = null; }
    }
}
