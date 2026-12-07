using System;
using System.Collections.Generic;

namespace BrianRhythm
{
    public class Unlock
    {
        public string name, condition, reveal;
        public Func<SongResult, bool> met;
    }

    public class SongResult
    {
        public int judge;
        public bool hidden, sudden, fullCombo, allPerfect;
        public int hits;
        public double accuracy, meanOffset;
        public int maxCombo;
        public bool recovered;
        public string rank, levelName;
    }

    public static class Unlocks
    {
        public static readonly Unlock[] All =
        {
            Judge(JudgeSettings.Normal, "Score 80% on Easy", r => r.judge >= JudgeSettings.Easy && r.accuracy >= 0.8),
            Judge(JudgeSettings.Hard, "Score 90% on Normal", r => r.judge >= JudgeSettings.Normal && r.accuracy >= 0.9),
            Judge(JudgeSettings.Expert, "Score 90% on Hard", r => r.judge >= JudgeSettings.Hard && r.accuracy >= 0.9),
            new Unlock
            {
                name = "Hidden",
                condition = "Score 85% on Normal",
                reveal = "Notes vanish before they reach the keys",
                met = r => r.judge >= JudgeSettings.Normal && r.accuracy >= 0.85,
            },
            new Unlock
            {
                name = "Sudden",
                condition = "Score 85% on Normal with Hidden",
                reveal = "Notes appear partway down",
                met = r => r.judge >= JudgeSettings.Normal && r.hidden && r.accuracy >= 0.85,
            },
        };

        public static readonly string[] Mods = { "Hidden", "Sudden" };

        static Unlock Judge(int judge, string condition, Func<SongResult, bool> met) => new Unlock
        {
            name = JudgeSettings.JudgeNames[judge],
            condition = condition,
            reveal = $"Perfect window is now ±{JudgeSettings.PerfectMs(judge)} ms",
            met = met,
        };

        static SaveState Store => Game.Instance != null ? Game.Instance.ss : null;

        public static double AccuracyPlaceholder(ComboJudge judge) => 1.0;

        public static bool IsUnlocked(string name)
        {
            SaveState store = Store;
            return store != null && store.GetBool("unlock." + name);
        }

        public static bool ModOn(string mod)
        {
            SaveState store = Store;
            return store != null && IsUnlocked(mod) && store.GetBool("mod." + mod);
        }

        public static void SetMod(string mod, bool on) => Store?.SetSetting("mod." + mod, on);

        public static string NextLure()
        {
            foreach (Unlock u in All)
                if (!IsUnlocked(u.name)) return $"{u.condition} to unlock {u.name}";
            return "";
        }

        public static Unlock NextReveal()
        {
            SaveState store = Store;
            if (store == null) return null;
            foreach (Unlock u in All)
                if (IsUnlocked(u.name) && !store.GetBool("revealed." + u.name)) return u;
            return null;
        }

        public static void Revealed(Unlock u) => Store?.SetSetting("revealed." + u.name, true);

        public static void ResetAll()
        {
            SaveState store = Store;
            if (store == null) return;
            foreach (Unlock u in All)
            {
                store.SetSetting("unlock." + u.name, false);
                store.SetSetting("revealed." + u.name, false);
            }
            foreach (string mod in Mods) store.SetSetting("mod." + mod, false);
            store.ResetAllAchievements();
            store.ResetBestRanks();
            store.ResetUnlocks();
            if (!JudgeSettings.Unlocked(JudgeSettings.Preset)) JudgeSettings.Preset = JudgeSettings.Easy;
        }

        public static List<string> SongFinished(SongResult r)
        {
            var lines = new List<string>();
            SaveState store = Store;
            if (store == null) return lines;
            if (r.judge == JudgeSettings.Custom)
            {
                lines.Add("Custom judge: no unlocks");
                return lines;
            }

            foreach (Unlock u in All)
            {
                if (IsUnlocked(u.name) || !u.met(r)) continue;
                store.SetSetting("unlock." + u.name, true);
                lines.Add("Unlocked: " + u.name);
            }

            Award(store, lines, Achievement.FullCombo, r.fullCombo);
            Award(store, lines, Achievement.AllPerfect, r.allPerfect);
            Award(store, lines, Achievement.ClearOnHard, r.judge >= JudgeSettings.Hard);
            Award(store, lines, Achievement.ClearOnExpert, r.judge >= JudgeSettings.Expert);
            Award(store, lines, Achievement.ClearWithHidden, r.hidden);
            Award(store, lines, Achievement.ClearWithSudden, r.sudden);
            Award(store, lines, Achievement.OnTheBeat, r.hits > 0 && Math.Abs(r.meanOffset) <= 40.0);
            Award(store, lines, Achievement.ComboBeginner, r.maxCombo >= 10);
            Award(store, lines, Achievement.ComboIntermediate, r.maxCombo >= 20);
            Award(store, lines, Achievement.ComboMaster, r.maxCombo >= 30);
            Award(store, lines, Achievement.RecoveryExpert, r.recovered);

            string lure = NextLure();
            if (lure != "") lines.Add("Next: " + lure);
            return lines;
        }

        static void Award(SaveState store, List<string> lines, Achievement a, bool earned)
        {
            if (!earned || store.HasAchievement((int)a)) return;
            store.UnlockAchievement((int)a);
            lines.Add("Trophy: " + AchievementInfo.Titles[(int)a]);
        }
    }
}
