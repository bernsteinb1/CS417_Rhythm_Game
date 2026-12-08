using TMPro;
using UnityEngine;

namespace BrianRhythm
{
    public class TimingStats : MonoBehaviour
    {
        ComboJudge judge;
        TextMeshProUGUI text;
        string judgeLine;

        void Start()
        {
            judge = transform.root.GetComponentInChildren<ComboJudge>();
            if (judge == null) judge = FindAnyObjectByType<ComboJudge>();
            text = GetComponentInChildren<TextMeshProUGUI>();
            judgeLine = JudgeSettings.JudgeNames[JudgeSettings.Preset];
            foreach (string mod in Unlocks.Mods)
                if (Unlocks.ModOn(mod) && (judge == null || judge.Lanes || !Unlocks.IsLaneMod(mod))) judgeLine += " + " + mod;
        }

        void Update()
        {
            if (judge == null) return;
            double mean = judge.meanOffset;
            string color = mean < 0 ? "#73A6FF" : mean > 0 ? "#FFB359" : "#FFFFFF";
            string stats = $"Judge\n{judgeLine}\n\nEarly\n{judge.earlyCount}\n\nLate\n{judge.lateCount}\n\nMean\n<color={color}>{mean:+0;-0;0} ms</color>";
            if (judge.Finished && judge.Results.Count > 0) stats += "\n\n<size=24>" + string.Join("\n", judge.Results) + "</size>";
            text.text = stats;
        }
    }
}
