using System;
using System.IO;
using Ember.Basic;
using UnityEditor;
using UnityEngine;

namespace Game.FarmWorkbench.Editor
{
    /// <summary>仅用户主动执行；先备份本项目唯一 M1 键，再清除该键。</summary>
    internal static class FarmP6SaveValidation
    {
        private const string Key = "UnityFarm.MVP1.Progress.v1";
        private static string Project => Directory.GetParent(Application.dataPath).FullName;
        private static string Pointer => Path.Combine(Project, "docs/validation/P6/save-backup-pointer.txt");
        [Serializable] private sealed class Backup { public bool existed; public string value; }

        [MenuItem("Ember/UnityFarm/MVP1/P6/Save Validation/Backup And Start Fresh")]
        private static void StartFresh()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出 Play Mode。");
            if (File.Exists(Pointer)) throw new InvalidOperationException("仍有待恢复备份；先执行 Restore Backup。");
            var backup = new Backup { existed = PlayerPrefs.HasKey(Key), value = PlayerPrefs.GetString(Key) };
            string path = Path.Combine(Project, "docs/backups/P6/save-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(backup, true));
            Directory.CreateDirectory(Path.GetDirectoryName(Pointer));
            File.WriteAllText(Pointer, path);
            PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save();
            EmberDebug.Log("Game.FarmWorkbench", "仅 M1 存档已备份并清除：" + path);
        }

        [MenuItem("Ember/UnityFarm/MVP1/P6/Save Validation/Restore Backup")]
        private static void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出 Play Mode。");
            if (!File.Exists(Pointer)) throw new InvalidOperationException("没有本次备份指针。");
            string path = Path.GetFullPath(File.ReadAllText(Pointer).Trim());
            string allowed = Path.GetFullPath(Path.Combine(Project, "docs/backups/P6")) + Path.DirectorySeparatorChar;
            if (!path.StartsWith(allowed, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("备份不属于本项目。");
            var backup = JsonUtility.FromJson<Backup>(File.ReadAllText(path));
            // 恢复前也保存验证期间的数据，避免静默丢失测试成果。
            File.WriteAllText(path + ".test-result.json", JsonUtility.ToJson(new Backup
                { existed = PlayerPrefs.HasKey(Key), value = PlayerPrefs.GetString(Key) }, true));
            if (backup.existed) PlayerPrefs.SetString(Key, backup.value); else PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save(); File.Move(Pointer, Pointer + ".restored-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            EmberDebug.Log("Game.FarmWorkbench", "M1 原存档已恢复；其它 PlayerPrefs 未改。");
        }
    }
}
