using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnityEngine;

public class SaveState : MonoBehaviour
{
    const int MaxScores = 10;
    const int NumAchievements = 22;
    const int NumUnlocks = 9;

    class SaveData
    {
        public Dictionary<string, int[]> Scoreboards { get; set; } = new();
        public Dictionary<string, string> BestRanks { get; set; } = new(); // scene name -> best rank
        public bool[] Unlocks { get; set; } = new bool[NumUnlocks];
        public bool[] Achievements { get; set; } = new bool[NumAchievements];
        public Dictionary<string, object> Settings { get; set; } = new();
    }

    SaveData data = new();
    bool loaded;

    string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

    void Awake()
    {
        Load();
    }

    // ---------- Scoreboards ----------

    public bool AddScore(string levelName, int score)
    {
        if (levelName == "Tutorial") return false;
        bool highScore = false;
        if (!data.Scoreboards.TryGetValue(levelName, out int[] scores))
        {
            scores = new int[MaxScores];
            data.Scoreboards[levelName] = scores;
        }

        for (int i = 0; i < scores.Length; i++)
        {
            if (score > scores[i])
            {
                for (int j = scores.Length - 1; j > i; j--)
                    scores[j] = scores[j - 1];
                scores[i] = score;
                if (i == 0) highScore = true;
                break;
            }
        }
        Save();
        return highScore;
    }

    public int[] GetScores(string levelName)
    {
        if (levelName == "Tutorial") return null;
        if (data.Scoreboards.TryGetValue(levelName, out int[] scores)) return scores;
        return new int[MaxScores];
    }

    // ---------- Best Ranks ----------

    public static readonly string[] RankOrder = { "F", "D", "C", "B", "A", "S", "SS", "V" };
    public static int RankValue(string rank) => Array.IndexOf(RankOrder, rank);

    public bool SubmitRank(string sceneName, string rank)
    {
        if (RankValue(rank) < 0) return false;
        if (RankValue(rank) <= RankValue(GetBestRank(sceneName))) return false;
        data.BestRanks[sceneName] = rank;
        Save();
        return true;
    }

    public string GetBestRank(string sceneName)
    {
        return data.BestRanks.TryGetValue(sceneName, out string rank) ? rank : null;
    }

    public void ResetBestRanks()
    {
        data.BestRanks.Clear();
        Save();
    }

    // ---------- Unlocks ----------

    public bool IsUnlocked(int index)
    {
        return index >= 0 && index < data.Unlocks.Length && data.Unlocks[index];
    }

    public void SetUnlocked(int index, bool unlocked = true)
    {
        if (index < 0 || index >= data.Unlocks.Length) return;
        data.Unlocks[index] = unlocked;
        Save();
    }

    public void ResetUnlocks()
    {
        for (int index = 0; index < NumUnlocks; index++)
        data.Unlocks[index] = false;
        Save();
    }

    // ---------- Achievements ----------
    public void UnlockAchievement(int index)
    {
        if (index < 0 || index >= data.Achievements.Length) return;
        data.Achievements[index] = true;
        Save();
    }

    public void ResetAchievement(int index)
    {
        if (index < 0 || index >= data.Achievements.Length) return;
        data.Achievements[index] = false;
        Save();
    }
    public void ResetAllAchievements()
    {
        for (int index = 0; index < NumAchievements; index++)
        data.Achievements[index] = false;
        Save();
    }

    public bool HasAchievement(int index)
    {
        return index >= 0 && index < data.Achievements.Length && data.Achievements[index];
    }

    public IReadOnlyList<bool> GetUnlocks() => data.Unlocks;

    // ---------- Settings ----------

    public void SetSetting(string key, int value) => SetSettingInternal(key, value);
    public void SetSetting(string key, double value) => SetSettingInternal(key, value);
    public void SetSetting(string key, bool value) => SetSettingInternal(key, value);

    void SetSettingInternal(string key, object value)
    {
        data.Settings[key] = value;
        Save();
    }

    public bool HasSetting(string key) => data.Settings.ContainsKey(key);

    public int GetInt(string key, int defaultValue = 0)
    {
        if (data.Settings.TryGetValue(key, out object value))
        {
            if (value is int i) return i;
            if (value is double d) return (int)d;
        }
        return defaultValue;
    }

    public double GetDouble(string key, double defaultValue = 0)
    {
        if (data.Settings.TryGetValue(key, out object value))
        {
            if (value is double d) return d;
            if (value is int i) return i; // whole-number doubles reload as ints
        }
        return defaultValue;
    }

    public bool GetBool(string key, bool defaultValue = false)
    {
        if (data.Settings.TryGetValue(key, out object value) && value is bool b) return b;
        return defaultValue;
    }

    // ---------- Persistence ----------

    void Save()
    {
        string json = JsonSerializer.Serialize(data);
        File.WriteAllText(SavePath, json);
    }

    static bool[] Resize(bool[] arr, int size)
    {
        var result = new bool[size];
        if (arr != null) Array.Copy(arr, result, Math.Min(arr.Length, size));
        return result;
    }


    // Safe to call multiple times; lets other scripts read settings in their own Awake
    // without depending on script execution order.
    public void Load()
    {
        if (loaded) return;
        loaded = true;
        if (!File.Exists(SavePath)) return;

        string json = File.ReadAllText(SavePath);
        data = JsonSerializer.Deserialize<SaveData>(json) ?? new SaveData();
        data.Scoreboards ??= new();
        data.BestRanks ??= new();
        if (data.Unlocks?.Length != NumUnlocks) data.Unlocks = Resize(data.Unlocks, NumUnlocks);
        data.Settings ??= new();
        if (data.Achievements?.Length != NumAchievements) data.Achievements = Resize(data.Achievements, NumAchievements);

        // System.Text.Json deserializes `object` values as JsonElement; convert them back to int/double/bool.
        var settings = new Dictionary<string, object>();
        foreach (var pair in data.Settings)
        {
            if (pair.Value is not JsonElement element) continue;
            switch (element.ValueKind)
            {
                case JsonValueKind.True:
                case JsonValueKind.False:
                    settings[pair.Key] = element.GetBoolean();
                    break;
                case JsonValueKind.Number:
                    settings[pair.Key] = element.TryGetInt32(out int i) ? i : element.GetDouble();
                    break;
            }
        }
        data.Settings = settings;
    }
}
