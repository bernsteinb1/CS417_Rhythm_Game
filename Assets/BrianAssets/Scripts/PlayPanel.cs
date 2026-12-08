using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BrianRhythm
{
    public class PlayPanel : MonoBehaviour
    {
        const int perPage = 5;
        static readonly Color selected = new Color(0.75f, 0.85f, 1f);

        public Button[] judges;
        public Button[] mods;
        public TextMeshProUGUI hint;
        public Slider noteSpeed;
        public TextMeshProUGUI noteSpeedValue;
        public Button achievements;

        public GameObject mainPage, achievementsPage;
        public TextMeshProUGUI achievementCount, achievementList;
        public Button previous, next, back;

        public GameObject card;
        public TextMeshProUGUI cardTitle, cardBody;
        public Button cardOk;

        int page;
        Unlock shown;
        float changedAt = -1f;

        void Start()
        {
            for (int i = 0; i < judges.Length; i++)
            {
                int judge = i;
                judges[i].onClick.AddListener(() =>
                {
                    JudgeSettings.Preset = judge;
                    Refresh();
                });
            }
            for (int i = 0; i < mods.Length; i++)
            {
                string mod = Unlocks.Mods[i];
                mods[i].onClick.AddListener(() =>
                {
                    Unlocks.SetMod(mod, !Unlocks.ModOn(mod));
                    Refresh();
                });
            }
            noteSpeed.minValue = 1f;
            noteSpeed.maxValue = 3f;
            noteSpeed.SetValueWithoutNotify(JudgeSettings.Current.noteSpeed);
            noteSpeed.onValueChanged.AddListener(v =>
            {
                JudgeSettings.Current.noteSpeed = Mathf.Round(v * 20f) / 20f;
                changedAt = Time.time;
                Refresh();
            });
            achievements.onClick.AddListener(() => ShowAchievements(true));
            back.onClick.AddListener(() => ShowAchievements(false));
            previous.onClick.AddListener(() => ShowPage(page - 1));
            next.onClick.AddListener(() => ShowPage(page + 1));
            cardOk.onClick.AddListener(() =>
            {
                Unlocks.Revealed(shown);
                ShowNextCard();
            });

            ShowAchievements(false);
            ShowNextCard();
        }

        void Refresh()
        {
            for (int i = 0; i < judges.Length; i++)
            {
                judges[i].interactable = JudgeSettings.Unlocked(i);
                judges[i].image.color = i == JudgeSettings.Preset ? selected : Color.white;
            }
            for (int i = 0; i < mods.Length; i++)
            {
                mods[i].interactable = Unlocks.IsUnlocked(Unlocks.Mods[i]);
                mods[i].image.color = Unlocks.ModOn(Unlocks.Mods[i]) ? selected : Color.white;
            }
            noteSpeedValue.text = $"{JudgeSettings.Current.noteSpeed:0.00}×";
            string lure = Unlocks.NextLure();
            hint.text = lure == "" ? "" : "Next: " + lure;
        }

        void Update()
        {
            if (changedAt >= 0f && Time.time - changedAt > 0.5f)
            {
                JudgeSettings.Save();
                changedAt = -1f;
            }
        }

        void OnDestroy()
        {
            if (changedAt >= 0f) JudgeSettings.Save();
        }

        void ShowAchievements(bool show)
        {
            mainPage.SetActive(!show);
            achievementsPage.SetActive(show);
            if (show) ShowPage(0);
            else Refresh();
        }

        void ShowPage(int index)
        {
            int total = AchievementInfo.Titles.Length;
            int pages = (total + perPage - 1) / perPage;
            page = (index + pages) % pages;

            SaveState store = Game.Instance != null ? Game.Instance.ss : null;
            int earned = 0;
            for (int i = 0; i < total; i++)
                if (store != null && store.HasAchievement(i)) earned++;
            achievementCount.text = $"{earned} / {total} earned   ·   page {page + 1} / {pages}";

            string list = "";
            for (int i = page * perPage; i < Mathf.Min(total, (page + 1) * perPage); i++)
            {
                bool have = store != null && store.HasAchievement(i);
                string alpha = have ? "FF" : "66";
                list += $"<alpha=#{alpha}>{AchievementInfo.Titles[i]}\n<size=16>{AchievementInfo.Descriptions[i]}</size>\n";
            }
            achievementList.text = list;
        }

        void ShowNextCard()
        {
            shown = Unlocks.NextReveal();
            card.SetActive(shown != null);
            if (shown == null) return;
            cardTitle.text = "Unlocked: " + shown.name;
            cardBody.text = shown.reveal;
        }
    }
}
