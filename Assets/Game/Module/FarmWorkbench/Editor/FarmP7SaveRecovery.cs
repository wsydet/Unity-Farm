using System;
using System.IO;
using Ember.Basic;
using UnityEditor;
using UnityEngine;

namespace Game.FarmWorkbench.Editor
{
    /// <summary>按指定版本恢复自动测试留下的本项目单键备份；正常测试在 TearDown 自动恢复。</summary>
    internal static class FarmP7SaveRecovery
    {
        #region 内部参数
        [Serializable] private sealed class SavedKey { public bool existed; public string value; }
        #endregion

        // --------------------------------------------------------
        #region 内部方法
        [MenuItem("Ember/UnityFarm/MVP1/P7/Restore Interrupted Test Save")]
        private static void Restore() { RestoreVersion("P7"); }

        [MenuItem("Ember/UnityFarm/MVP1.2/Restore Interrupted Test Save")]
        private static void RestoreMvp12() { RestoreVersion("MVP1.2"); }

        [MenuItem("Ember/UnityFarm/MVP1.3/Restore Interrupted Test Save")]
        private static void RestoreMvp13() { RestoreVersion("MVP1.3"); }

        private static void RestoreVersion(string version)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请先退出 Play Mode，防止旧会话覆写恢复结果。");
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../docs/validation/" + version + "/runtime"));
            string pointer = Path.Combine(directory, "automated-save.pending");
            if (!File.Exists(pointer)) throw new InvalidOperationException("没有中断的 " + version + " 自动测试存档。");
            string path = Path.GetFullPath(File.ReadAllText(pointer).Trim());
            if (!path.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(path).StartsWith("automated-save-", StringComparison.Ordinal)
                || !path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("备份路径不属于本项目 " + version + " 测试。");
            var backup = JsonUtility.FromJson<SavedKey>(File.ReadAllText(path));
            if (backup == null) throw new InvalidOperationException("备份无法读取；未修改存档。");
            const string key = "UnityFarm.MVP1.Progress.v1";
            File.WriteAllText(path + ".recovery-before-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".json",
                JsonUtility.ToJson(new SavedKey { existed = PlayerPrefs.HasKey(key), value = PlayerPrefs.GetString(key) }, true));
            if (backup.existed) PlayerPrefs.SetString(key, backup.value); else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            File.Move(pointer, path + ".recovered-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".txt");
            EmberDebug.Log("Game.FarmWorkbench.P7", "已恢复中断测试前的 M1 单键存档：" + path);
        }
        #endregion
    }
}
