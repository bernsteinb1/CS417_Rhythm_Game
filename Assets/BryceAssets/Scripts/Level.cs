using System;
using System.Collections.Generic;
using BrianRhythm;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Level : MonoBehaviour
{
    public LoadSong song;
    List<LoadSong.Note> noteList;
    double startTime;
    int comboLength;
    double score;
    double maxScore;
    int goodHits, perfectHits, greatHits, badHits, misses;
    int goodRelease, perfectRelease, greatRelease, badRelease, missRelease;
    int maxCombo;
    double health = 5;
    double minHealth;
    public TextMeshProUGUI statsScreen;
    public LevelResults results;
    bool recovered = false;

    [Tooltip("Play Song File as soon as the level starts. Off for scenes that start charts themselves (the tutorial uses AppendChart).")]
    public bool autoStart = true;
    [Tooltip("Misses never fail the level (tutorial).")]
    public bool noFail = false;
    [Tooltip("Finishing this level can earn unlocks (judge presets, mods). Off for the tutorial.")]
    public bool countsForUnlocks = true;

    bool levelEnded = false;
    public bool failed = false;

    public int MaxCombo => maxCombo;
    public bool Recovered => recovered;
    public bool Passed => !failed;
    public string Rank => GetRank(true);
    public double Accuracy => score / maxScore;

    /// <summary>Seconds since the chart started (negative during the lead-in).</summary>
    public double SongTime => AudioSettings.dspTime - startTime;
    /// <summary>True once Start has run and SongTime is valid.</summary>
    public bool Started { get; private set; }
    public int Combo => comboLength;
    public double Score => score;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Lead-in must exceed the latency shift, or audio gets scheduled in the past and starts immediately (desync).
        startTime = AudioSettings.dspTime + 1 + Math.Max(0, Game.Instance.GetLatency());
        if (autoStart && song.SongFile != null)
        {
            noteList = song.CompileToNoteList();
            song.StartPlayback(startTime);
        }
        else noteList = new();
        maxScore = ComputeMaxScore(noteList);
        Started = true;
        minHealth = health;
    }

    /// <summary>
    /// Loads a chart and schedules it after everything already queued, without restarting the
    /// song clock (so the judge and note spawner carry on unchanged).
    /// </summary>
    /// <param name="leadIn">Seconds from now (or from the end of the last queued note) before the chart starts.</param>
    /// <param name="notes">The chart's notes, in song time.</param>
    /// <returns>The song time at which the chart starts.</returns>
    public void AddNotes(List<LoadSong.Note> notes)
    {
        noteList.AddRange(notes);
        noteList.Sort((a, b) => a.startTime.CompareTo(b.startTime));
        maxScore += ComputeMaxScore(notes);
    }

    public double AppendChart(TextAsset chart, out List<LoadSong.Note> notes, double leadIn = 1.0)
    {
        double chartStart = SongTime;
        if (noteList.Count > 0)
        {
            LoadSong.Note last = noteList[noteList.Count - 1];
            chartStart = Math.Max(chartStart, last.startTime + last.holdTime);
        }
        chartStart += leadIn;

        song.Load(chart);
        notes = song.CompileToNoteList();
        foreach (LoadSong.Note n in notes) n.startTime += chartStart;
        noteList.AddRange(notes);
        maxScore += ComputeMaxScore(notes);
        song.StartPlayback(startTime + chartStart);
        return chartStart;
    }

    /// <summary>Clears score, combo, hit counts and health (e.g. before the tutorial's final song).</summary>
    public void ResetStats()
    {
        score = 0;
        maxScore = 0;
        comboLength = maxCombo = 0;
        goodHits = perfectHits = greatHits = badHits = misses = 0;
        goodRelease = perfectRelease = greatRelease = badRelease = missRelease = 0;
        health = 5;
    }

    public void ResetStartTime(double pauseDuration)
    {
        startTime += pauseDuration;
    }

    public (List<LoadSong.Note>, List<LoadSong.Note>) GetNearbyNotes(int prevNotes=5, int nextNotes=5)
    {
        List<LoadSong.Note> before = new();
        List<LoadSong.Note> after = new();
        double target = AudioSettings.dspTime - startTime;
        int low = 0;
        int high = noteList.Count;
        // use binary search to find the next note
        while(low < high)
        {
            int mid = (low + high) / 2;
            if (noteList[mid].startTime > target) high = mid;
            else low = mid + 1;
        }

        for(int i = prevNotes; i > 0; i--)
        {
            if (low - i >= 0) before.Add(noteList[low - i]);
        }
        for (int i = 0; i < nextNotes; i++)
        {
            if (low + i < noteList.Count) after.Add(noteList[low + i]);
        }

        return (before, after);
    }

    /// <summary>
    /// Get the upcoming notes in the song.
    /// </summary>
    /// <param name="lookahead_secs">How far into the distance to look</param>
    /// <returns>A sorted list of upcoming notes, including notes that have not finished yet</returns>
    public List<LoadSong.Note> GetUpcomingNotes(double lookahead_secs=5)
    {
        double currentTime = AudioSettings.dspTime - startTime;
        List<LoadSong.Note> output = new();
        // binary search cannot work as notes are not sorted by end times only start times
        foreach (LoadSong.Note n in noteList)
        {
            if (n.startTime > currentTime + lookahead_secs) break;
            if (n.startTime + n.holdTime >= currentTime) output.Add(n);
        }
        return output;
    }

    // public void inputNote(int noteIdx)
    // {
    //     double currentTime = AudioSettings.dspTime - startTime;
    //     // make optimistic assumption (true in all tracks so far) that no notes overlap
    //     (List<LoadSong.Note> before, List<LoadSong.Note> after) = GetNearbyNotes(1, 1);
    //     LoadSong.Note target = before.Count > 0 ? before[0] : after[0]; // won't ever crash assuming song has at least one note
    //     if (after.Count > 0)
    //     {
    //         if (target.hit || target.audioIdx != noteIdx) target = after[0];
    //     }

    //     if (target.audioIdx == noteIdx && !target.hit)
    //     {
    //         comboLength += 1;
    //         maxCombo = comboLength > maxCombo ? comboLength : maxCombo;
    //         target.hit = true;
    //         double timeDelta = currentTime - target.startTime;
    //         timeDelta = Math.Abs(timeDelta);
    //         if (timeDelta < 0.05) perfectHits++;
    //         else if (timeDelta < 0.1) greatHits++;
    //         else if (timeDelta < 0.3) goodHits++;
    //         else badHits++;
    //     }
    //     else
    //     {
    //         comboLength = 0;
    //         misses += 1;
    //     }
    // }

    double ComboMultiplier()
    {
        if (comboLength > 16) return 8;
        if (comboLength > 8) return 4;
        if (comboLength > 4) return 2;
        return 1;
    }

    public void HitNote(LoadSong.Note n, double basePoints=1.0, double? time=null)
    {
        if (n.hit) return;
        n.hit = true;
        JudgeSettings windows = JudgeSettings.Current;
        double hitOffset = Math.Abs((time ?? SongTime) - n.startTime);
        if (hitOffset <= windows.perfectWindow) {
            score += basePoints * 5 * ComboMultiplier();
            perfectHits += 1;
            comboLength += 1;
            health += 1;
        }
        else if (hitOffset <= windows.greatWindow)
        {
            score += basePoints * 4 * ComboMultiplier();
            greatHits += 1;
            comboLength += 1;
            health += 0.8;
        }
        else if (hitOffset <= windows.goodWindow)
        {
            score += basePoints * 3 * ComboMultiplier();
            goodHits += 1;
            comboLength += 1;
            health += 0.6;
        }
        // no points for a bad hit and no increase in combo, but the combo does not break
        else if (hitOffset <= windows.badWindow)
        {
            badHits += 1;
            health += 0.2;
        }
        else
        {
            comboLength = 0;
            misses += 1;
            MissNote();
        }
        health = Math.Min(health, 10);
        maxCombo = Math.Max(maxCombo, comboLength);
    }

    public void ReleaseNote(LoadSong.Note n, double basePoints = 1.0, double? time = null)
    {
        if (n.released || !n.hit) return;
        n.released = true;
        JudgeSettings windows = JudgeSettings.Current;
        double releaseOffset = n.startTime + n.holdTime - (time ?? SongTime) - windows.holdReleaseWindow;
        // Holding full length or very close gives full points. The earlier you release the worse it is otherwise.
        // also releasing notes on time is worth less than hitting them in the first place.
        // Does not add to combo, but can break it if held too short.
        if (releaseOffset <= 0) {
            score += basePoints * 3 * ComboMultiplier();
            perfectRelease += 1;
            health += 0.5;
        }
        else if (releaseOffset <= windows.greatWindow)
        {
            score += basePoints * 2 * ComboMultiplier();
            greatRelease += 1;
            health += 0.3;
        }
        else if (releaseOffset <= windows.goodWindow)
        {
            score += basePoints * 1 * ComboMultiplier();
            goodRelease += 1;
            health += 0.1;
        }
        // no points for a bad hit and no increase in combo, but the combo does not break
        else if (releaseOffset <= windows.badWindow)
        {
            badRelease += 1;
        }
        else
        {
            comboLength = 0;
            missRelease += 1;
            MissNote();
        }
        health = Math.Min(health, 10);    
    }

    public void MissNote(LoadSong.Note n = null)
    {
        if (n != null)
        {
            if (n.hit || n.missed) return;
            n.missed = true;
            comboLength = 0;
            misses += 1;
        }
        health -= 1;
        minHealth = Math.Min(health, minHealth);
        if (noFail) health = Math.Max(health, 1);
        if (!noFail && health <= 1 + 1e-6) recovered = true;
        if (health <= 0)
        {
            FailLevel();
        }
    }

    static double ComputeMaxScore(List<LoadSong.Note> notes)
    {
        var events = new List<(double time, bool isRelease)>();
        foreach (var n in notes)
        {
            events.Add((n.startTime, false));
            if (n.holdTime >= 0.5f) events.Add((n.startTime + n.holdTime, true));
        }
        events.Sort((a, b) => a.time.CompareTo(b.time));

        double total = 0;
        int combo = 0;
        foreach (var e in events)
        {
            double mult = combo > 16 ? 8 : combo > 8 ? 4 : combo > 4 ? 2 : 1;
            if (e.isRelease) total += 3 * mult;
            else { total += 5 * mult; combo++; }
        }
        return total;
}


    public void FailLevel()
    {
        if (perfectHits + greatHits + goodHits + badHits == 0 && !Game.Instance.ss.HasAchievement((int)Achievement.AreYouEvenTrying))
            Game.Instance.ss.UnlockAchievement((int)Achievement.AreYouEvenTrying);
        levelEnded = true;
        failed = true;
        Game.Instance.lastLevelScene = SceneManager.GetActiveScene().name;
        double totalNotes = perfectHits + greatHits + goodHits + badHits + misses;
        LevelResults.ShowResults(results, score, GetRank(false), HitsSummary(), ReleasesSummary(), maxCombo, false, false, () =>
        {
            Game.Instance.SetLevel(null);
            SceneManager.LoadScene("Failed");
        });
    }

    public string GetRank(bool passed)
    {
        if (!passed) return "F";
        double ratio = maxScore > 0 ? score / maxScore : 0;
        
        if (ratio >= 0.8 && misses == 0 && missRelease == 0) return "V";
        if (ratio >= 0.75) return "SS";
        if (ratio >= 0.7) return "S";
        if (ratio >= 0.6) return "A";
        if (ratio >= 0.5) return "B";
        if (ratio >= 0.4) return "C";
        if (ratio >= 0.3) return "D";
        return "F";
    }

    string HitsSummary() =>
        $"Perfect Hits: {perfectHits}\nGreat Hits: {greatHits}\nOK Hits: {goodHits}\nBad Hits: {badHits}\nMisses: {misses}";

    string ReleasesSummary() =>
        $"Perfect Releases: {perfectRelease}\nGreat Releases: {greatRelease}\nOK Releases: {goodRelease}\nBad Releases: {badRelease}\nMissed Releases: {missRelease}";

    public void EndLevel()
    {
        double totalNotes = perfectHits + greatHits + goodHits + badHits + misses;
        string hits = HitsSummary();
        string releases = ReleasesSummary();
        string rank = GetRank(true);

        if (SceneManager.GetActiveScene().name == "Tutorial") Thresholds.UnlockThreshold(0);
        if (SceneManager.GetActiveScene().name == "OdetoJoy") Thresholds.UnlockThreshold(1);
        if (SceneManager.GetActiveScene().name == "OdetoJoy" && maxCombo >= 20) Thresholds.UnlockThreshold(2);
        if (SceneManager.GetActiveScene().name == "Tetris") Thresholds.UnlockThreshold(3);
        if (SceneManager.GetActiveScene().name == "Tetris" && perfectHits >= 80) Thresholds.UnlockThreshold(4);
        if (SceneManager.GetActiveScene().name == "JingleBells") Thresholds.UnlockThreshold(5);
        if (SceneManager.GetActiveScene().name == "JingleBells" && minHealth >= 3 - 1e-6) Thresholds.UnlockThreshold(6);
        if (SceneManager.GetActiveScene().name == "Pokemon") Thresholds.UnlockThreshold(7);
        if (SceneManager.GetActiveScene().name == "Pokemon" && SaveState.RankValue(rank) >= SaveState.RankValue("B")) Thresholds.UnlockThreshold(8);
        

        bool counts = JudgeSettings.Preset != JudgeSettings.Custom;
        bool highScore = counts && Game.Instance.ss.AddScore(SceneManager.GetActiveScene().name, (int)score);
        if (counts) Game.Instance.ss.SubmitRank(SceneManager.GetActiveScene().name, rank);

        LevelResults.ShowResults(results, score, rank, hits, releases, maxCombo, true, highScore, () =>
        {
            Game.Instance.SetLevel(null);
            SceneManager.LoadScene("MainScene");
        });

    }

    void Update()
    {
        if (statsScreen != null)
            statsScreen.text = $"Score\n{score}\n\nCombo\n{comboLength}\n\nCombo Multiplier\n{ComboMultiplier()}x\n\nHealth\n{health:F1}";
        // // TODO reconsider missing notes simply as not having been hit.
        double currentTime = AudioSettings.dspTime - startTime;
        // (List<LoadSong.Note> before, List<LoadSong.Note> after) = GetNearbyNotes(2, 0);
        // foreach(LoadSong.Note n in before)
        // {
        //     if (n.startTime + n.holdTime < currentTime && !n.hit) {
        //         n.hit = true;
        //         comboLength = 0;
        //         misses += 1;
        //     }
        // }

        // Only auto-end levels that play a single chart; the tutorial appends charts and calls EndLevel itself.
        if (autoStart && !levelEnded && noteList.Count > 0)
        {
            LoadSong.Note lastNote = noteList[noteList.Count - 1];
            double songEndTime = lastNote.startTime + lastNote.holdTime;
            if (currentTime >= songEndTime)
            {
                levelEnded = true;
                EndLevel();
            }
        }
    }
}
