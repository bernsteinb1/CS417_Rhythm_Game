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
        public bool hidden, sudden, fullCombo, allPerfect, lanes, fullRandom;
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
            Judge(JudgeSettings.Normal, "Get an A rank on Easy", r => r.judge >= JudgeSettings.Easy && Ranked(r, "A")),
            Judge(JudgeSettings.Hard, "Get an S rank on Normal", r => r.judge >= JudgeSettings.Normal && Ranked(r, "S")),
            Judge(JudgeSettings.Expert, "Get an SS rank on Hard", r => r.judge >= JudgeSettings.Hard && Ranked(r, "SS")),
            new Unlock
            {
                name = "Hidden",
                condition = "Get an A rank on Normal",
                reveal = "Notes vanish before they reach the keys",
                met = r => r.judge >= JudgeSettings.Normal && Ranked(r, "A"),
            },
            new Unlock
            {
                name = "Sudden",
                condition = "Get an A rank on Normal with Hidden",
                reveal = "Notes appear partway down",
                met = r => r.judge >= JudgeSettings.Normal && r.hidden && Ranked(r, "A"),
            },
            new Unlock
            {
                name = "Mirror",
                condition = "Pass a 5K song",
                reveal = "The lanes are flipped left to right (5K songs)",
                met = r => r.lanes && Ranked(r, "D"),
            },
            new Unlock
            {
                name = "Random",
                condition = "Pass a 5K song",
                reveal = "The lanes swap places (5K songs)",
                met = r => r.lanes && Ranked(r, "D"),
            },
            new Unlock
            {
                name = "Full Random",
                condition = "Pass a 5K song",
                reveal = "Every note lands on a random lane (5K songs)",
                met = r => r.lanes && Ranked(r, "D"),
            },
        };

        public static readonly string[] Mods = { "Hidden", "Sudden", "Mirror", "Random", "Full Random" };
        static readonly string[] laneMods = { "Mirror", "Random", "Full Random" };

        public static bool IsLaneMod(string mod) => Array.IndexOf(laneMods, mod) >= 0;

        static Unlock Judge(int judge, string condition, Func<SongResult, bool> met) => new Unlock
        {
            name = JudgeSettings.JudgeNames[judge],
            condition = condition,
            reveal = $"Perfect window is now ±{JudgeSettings.PerfectMs(judge)} ms",
            met = met,
        };

        static SaveState Store => Game.Instance != null ? Game.Instance.ss : null;

        static bool Ranked(SongResult r, string rank) => SaveState.RankValue(r.rank) >= SaveState.RankValue(rank);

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

        public static void SetMod(string mod, bool on)
        {
            SaveState store = Store;
            if (store == null) return;
            if (on && Array.IndexOf(laneMods, mod) >= 0)
                foreach (string other in laneMods) store.SetSetting("mod." + other, false);
            store.SetSetting("mod." + mod, on);
        }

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
            Award(store, lines, Achievement.ClearOnFullRandom, r.lanes && r.fullRandom);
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
