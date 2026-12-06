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
        if (Thresholds.Unlocked(m)) {
            playButton.interactable = true;
            threshold.text = "";
            scoreboard.text = string.Join("\n", Game.Instance.ss.GetScores(m.title)); 
        }
        else
        {
            threshold.text = Thresholds.ThresholdLure(m);
            scoreboard.text = "0\n0\n0\n0\n0\n0\n0\n0\n0\n0";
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
            entries.Add(e);
        }
    }

    void AddScore()
    {
        Game.Instance.ss.AddScore(selected.title, 30);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
