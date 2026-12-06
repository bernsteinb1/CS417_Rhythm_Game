using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Game : MonoBehaviour
{
    public static Game Instance { get; private set; }
    public XROrigin rig;

    private Level level;
    private double latency;
    private double musicVolume = 1.0;
    private double keyVolume = 1.0;
    private int maxCombo;
    public SaveState ss;
    [HideInInspector] public string lastLevelScene;

    public int GetMaxCombo()
    {
        return maxCombo;
    }

    public void SetMaxCombo(int maxCombo)
    {
        this.maxCombo = Math.Max(maxCombo, this.maxCombo);
    }

    public double GetLatency()
    {
        return latency;
    }

    public void SetLatency(double newLatency)
    {
        latency = newLatency;
        ss.SetSetting("latency", newLatency);
    }

    public void SetLevel(Level l)
    {
        level = l;
    }

    public Level GetLevel()
    {
        return level;
    }

    public void SetMusicVolume(double v)
    {
        musicVolume = v;
        ss.SetSetting("musicVolume", v);
    }

    public void SetKeyVolume(double v)
    {
        keyVolume = v;
        ss.SetSetting("keyVolume", v);
    }

    public double GetMusicVolume()
    {
        return musicVolume;
    }

    public double GetKeyVolume()
    {
        return keyVolume;
    }
    
    private void Awake()
    {
        // If an instance already exists and it's not this one, destroy the duplicate
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        ss.Load(); // SaveState.Awake may not have run yet
        keyVolume = ss.GetDouble("keyVolume", 1.0);
        musicVolume = ss.GetDouble("musicVolume", 1.0);
        latency = ss.GetDouble("latency", 0.0);

        DontDestroyOnLoad(gameObject);
        SceneManager.LoadScene("MainScene");
    }

}
