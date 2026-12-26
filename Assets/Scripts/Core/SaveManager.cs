using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DungeonSurvivor
{
    [Serializable]
    public class RoleClearRecord
    {
        public string roleId;
        public int highestDifficulty; // 0 = 未通关
    }

    [Serializable]
    public class SaveData
    {
        public List<string> unlockedRoles = new List<string> { "Almighty" };
        public List<RoleClearRecord> clearRecords = new List<RoleClearRecord>();
        public int totalRuns;
        public int totalWins;
        public int totalKills;
        public float masterVolume = 0.8f;
        public float bgmVolume = 0.5f;
        public float sfxVolume = 0.75f;
        public bool isFullscreen = true;
    }

    /// <summary>
    /// 纯本地 JSON 存档管理器，存储在 Application.persistentDataPath。
    /// </summary>
    public static class SaveManager
    {
        private static SaveData cachedData;
        private static string SavePath => Path.Combine(Application.persistentDataPath, "dungeon_survivor_save.json");

        public static SaveData Data
        {
            get
            {
                if (cachedData == null) Load();
                return cachedData;
            }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    cachedData = JsonUtility.FromJson<SaveData>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] 读取存档失败，将重置默认存档: {ex.Message}");
            }

            if (cachedData == null)
                cachedData = new SaveData();

            if (cachedData.unlockedRoles == null)
                cachedData.unlockedRoles = new List<string>();
            if (!cachedData.unlockedRoles.Contains("Almighty"))
                cachedData.unlockedRoles.Add("Almighty");
            if (cachedData.clearRecords == null)
                cachedData.clearRecords = new List<RoleClearRecord>();
        }

        public static void Save()
        {
            try
            {
                string json = JsonUtility.ToJson(Data, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] 写入存档失败: {ex.Message}");
            }
        }

        public static bool IsRoleUnlocked(string roleId)
        {
            return Data.unlockedRoles.Contains(roleId);
        }

        public static int GetHighestDifficultyCleared(string roleId)
        {
            var rec = Data.clearRecords.Find(r => r.roleId == roleId);
            return rec != null ? rec.highestDifficulty : 0;
        }

        /// <summary>
        /// 记录一次对局结束，并在首次通关时解锁多面手与游侠角色。
        /// </summary>
        public static List<string> RecordRunResult(string roleId, int difficulty, bool victory, int kills)
        {
            var newlyUnlocked = new List<string>();
            Data.totalRuns++;
            Data.totalKills += kills;

            if (victory)
            {
                Data.totalWins++;
                var rec = Data.clearRecords.Find(r => r.roleId == roleId);
                if (rec == null)
                {
                    rec = new RoleClearRecord { roleId = roleId, highestDifficulty = difficulty };
                    Data.clearRecords.Add(rec);
                }
                else if (difficulty > rec.highestDifficulty)
                {
                    rec.highestDifficulty = difficulty;
                }

                // 通关后解锁其余两个角色
                foreach (var unlockId in new[] { "generalist", "knightErrant" })
                {
                    if (!Data.unlockedRoles.Contains(unlockId))
                    {
                        Data.unlockedRoles.Add(unlockId);
                        newlyUnlocked.Add(unlockId);
                    }
                }
            }

            Save();
            return newlyUnlocked;
        }

        public static void ResetProgress()
        {
            var prev = Data;
            cachedData = new SaveData
            {
                masterVolume = prev.masterVolume,
                bgmVolume = prev.bgmVolume,
                sfxVolume = prev.sfxVolume,
                isFullscreen = prev.isFullscreen
            };
            Save();
        }
    }
}
