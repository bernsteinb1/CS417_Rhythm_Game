using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Menu : MonoBehaviour
{
    static JsonDocumentOptions options = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public class MenuEntry
    {
        public string title;
        public string scene;
        public double length;
        public int index;
        public Button b;
    }

    public TextAsset[] songs;
    public GameObject optionPrefab;
    public Transform scrollContent;
    public GameObject playPanel;
    public TextMeshProUGUI scoreboard;
    public Button addScore;
    public Slider keyVolume;
    public Slider musicVolume;
    MenuEntry selected = null;
    List<MenuEntry> entries = new();
    Button playButton;
    TextMeshProUGUI threshold;

    void Select(MenuEntry m)
    {
        if (selected != null) Deselect();
        selected = m;
        m.b.image.color = new(.75f, .75f, .75f);
        threshold.text = Thresholds.ThresholdLure(m);
        if (Thresholds.Unlocked(m)) {
            playButton.interactable = true;
            scoreboard.text = m.scene == "Tutorial" ? "" : string.Join("\n", Game.Instance.ss.GetScores(m.scene)); 
        }
        else
        {
            scoreboard.text = m.scene == "Tutorial" ? "" : "0\n0\n0\n0\n0\n0\n0\n0\n0\n0";
        }
    }

    void Deselect()
    {
        selected.b.image.color = new(1f, 1f, 1f);
        playButton.interactable = false;
        selected = null;
    }

    void Play()
    {
        SceneManager.LoadScene(selected.scene);
    }


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playButton = playPanel.transform.Find("Start").GetComponent<Button>();
        playButton.interactable = false;
        playButton.onClick.AddListener(Play);
        threshold = playPanel.transform.Find("Threshold").GetComponent<TextMeshProUGUI>();
        addScore.onClick.AddListener(AddScore);
        LoadLevelOptions();

        keyVolume.value = (float)Game.Instance.GetKeyVolume();
        keyVolume.onValueChanged.AddListener(SetKeyVolume);
        musicVolume.value = (float)Game.Instance.GetMusicVolume();
        musicVolume.onValueChanged.AddListener(SetMusicVolume);


        int r = 10;
        foreach (MenuEntry e in entries)
        {
            if (e.scene == "Tutorial" || e.scene == "Extended Tutorial") continue; // demo scene: not ranked for achievements
            string bestRank = Game.Instance.ss.GetBestRank(e.scene);
            if (bestRank != null)
                r = Math.Min(r, SaveState.RankValue(bestRank));
            else r = -1;
        }
        if (r >= 0 && !Game.Instance.ss.HasAchievement((int)Achievement.Minimalist))
        {
            Game.Instance.ss.UnlockAchievement((int)Achievement.Minimalist);
        }
        if (r >= 1 && !Game.Instance.ss.HasAchievement((int)Achievement.Delightful))
        {
            Game.Instance.ss.UnlockAchievement((int)Achievement.Delightful);
        }
        if (r >= 2 && !Game.Instance.ss.HasAchievement((int)Achievement.Creative))
        {
            Game.Instance.ss.UnlockAchievement((int)Achievement.Creative);
        }
        if (r >= 3 && !Game.Instance.ss.HasAchievement((int)Achievement.Beautiful))
        {
            Game.Instance.ss.UnlockAchievement((int)Achievement.Beautiful);
        }
        if (r >= 4 && !Game.Instance.ss.HasAchievement((int)Achievement.Amazing))
        {
            Game.Instance.ss.UnlockAchievement((int)Achievement.Amazing);
        }
        if (r >= 5 && !Game.Instance.ss.HasAchievement((int)Achievement.Spectacular))
        {
            Game.Instance.ss.UnlockAchievement((int)Achievement.Spectacular);
        }
        if (r >= 6 && !Game.Instance.ss.HasAchievement((int)Achievement.SuperblySpectacular))
        {
            Game.Instance.ss.UnlockAchievement((int)Achievement.SuperblySpectacular);
        }
        if (r >= 7 && !Game.Instance.ss.HasAchievement((int)Achievement.Virtuoso))
        {
            Game.Instance.ss.UnlockAchievement((int)Achievement.Virtuoso);
        }

        if (entries[1].b.gameObject.activeInHierarchy && Game.Instance.ss.GetScores(entries[1].scene)[0] == 0) threshold.text = "You completed the tutorial and unlocked Ode to Joy. Select it in the menu to play it!";
        if (entries[2].b.gameObject.activeInHierarchy && Game.Instance.ss.GetScores(entries[1].scene)[0] != 0 && Game.Instance.ss.GetScores(entries[1].scene)[1] == 0 && Game.Instance.ss.GetScores(entries[2].scene)[0] == 0) threshold.text = "Completing a level will reveal the next one, but it may or may not unlock it. Select the level to see if it's unlocked.";
    }

    private void SetKeyVolume(float arg0)
    {
        Game.Instance.SetKeyVolume(arg0);
    }

    private void SetMusicVolume(float arg0)
    {
        Game.Instance.SetMusicVolume(arg0);
    }

    void LoadLevelOptions()
    {
        for (int i = 0; i < songs.Length; i++)
        {
            MenuEntry e = new();
            var config = JsonDocument.Parse(songs[i].text, options);
            var dict = config.RootElement;
            e.title = dict.GetProperty("title").ToString();
            e.length = dict.GetProperty("length").GetDouble();
            e.scene = dict.GetProperty("scene").ToString();
            GameObject button = Instantiate(optionPrefab, scrollContent);
            button.transform.localPosition = button.transform.localPosition + new Vector3(0, -i * 30, 0);
            button.transform.Find("Title").GetComponent<TextMeshProUGUI>().text = e.title;
            e.b = button.GetComponent<Button>();
            e.b.onClick.AddListener(() => Select(e));
            e.index = i;
            if (!Thresholds.IsVisible(e)) e.b.gameObject.SetActive(false);
            entries.Add(e);
        }
    }

    void AddScore()
    {
        Game.Instance.ss.AddScore(selected.scene, 30);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
