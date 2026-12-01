using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using UnityEngine;

public class SaveState : MonoBehaviour
{
    const int MaxScores = 10;
    Dictionary<string, int[]> scoreboards = new();

    string SavePath => Path.Combine(Application.persistentDataPath, "scores.json");

    void Awake()
    {
        Load();
    }

    public void AddScore(string levelName, int score)
    {
        if (!scoreboards.TryGetValue(levelName, out int[] scores))
        {
            scores = new int[MaxScores];
            scoreboards[levelName] = scores;
        }

        for (int i = 0; i < scores.Length; i++)
        {
            if (score > scores[i])
            {
                for (int j = scores.Length - 1; j > i; j--)
                    scores[j] = scores[j - 1];
                scores[i] = score;
                break;
            }
        }
        Save();
    }

    public int[] GetScores(string levelName)
    {
        if (scoreboards.ContainsKey(levelName)) return scoreboards[levelName];
        return new int[MaxScores];
    }

    void Save()
    {
        string json = JsonSerializer.Serialize(scoreboards);
        File.WriteAllText(SavePath, json);
    }

    void Load()
    {
        if (!File.Exists(SavePath)) return;

        string json = File.ReadAllText(SavePath);
        scoreboards = JsonSerializer.Deserialize<Dictionary<string, int[]>>(json);
    }
}