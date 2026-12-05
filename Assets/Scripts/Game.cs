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
    private double musicVolume;
    private double keyVolume;
    private int maxCombo;
    public SaveState ss;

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
    }

    public void SetKeyVolume(double v)
    {
        keyVolume = v;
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

        DontDestroyOnLoad(gameObject);
        SceneManager.LoadScene("MainScene");
    }

}
