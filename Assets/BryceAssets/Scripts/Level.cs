using System;
using System.Collections.Generic;
using PianoMasters.Notes;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Level : MonoBehaviour
{
    public LoadSong song;
    List<LoadSong.Note> noteList;
    double startTime;
    int comboLength;
    int goodHits, perfectHits, greatHits, badHits, misses;
    int goodRelease, perfectRelease, greatRelease, badRelease, missRelease;
    int maxCombo;
    int health;

    bool levelEnded = false;
    /// <summary>Seconds since the chart started (negative during the lead-in).</summary>
    public double SongTime => AudioSettings.dspTime - startTime;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        noteList = song.CompileToNoteList();
        startTime = AudioSettings.dspTime + 1;
        song.StartPlayback(startTime);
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

    public void inputNote(int noteIdx)
    {
        double currentTime = AudioSettings.dspTime - startTime;
        // make optimistic assumption (true in all tracks so far) that no notes overlap
        (List<LoadSong.Note> before, List<LoadSong.Note> after) = GetNearbyNotes(1, 1);
        LoadSong.Note target = before.Count > 0 ? before[0] : after[0]; // won't ever crash assuming song has at least one note
        if (after.Count > 0)
        {
            if (target.hit || target.audioIdx != noteIdx) target = after[0];
        }

        if (target.audioIdx == noteIdx && !target.hit)
        {
            comboLength += 1;
            maxCombo = comboLength > maxCombo ? comboLength : maxCombo;
            target.hit = true;
            double timeDelta = currentTime - target.startTime;
            timeDelta = Math.Abs(timeDelta);
            if (timeDelta < 0.05) perfectHits++;
            else if (timeDelta < 0.1) greatHits++;
            else if (timeDelta < 0.3) goodHits++;
            else badHits++;
        }
        else
        {
            comboLength = 0;
            misses += 1;
        }
    }

    public void HitNote(LoadSong.Note n)
    {
        n.hit = true;
    }

    public void MissNote()
    {
        health -= 1;
        if (health <= 0)
        {
            FailLevel();
        }
    }

    public void FailLevel()
    {
        Game.Instance.lastLevelScene = SceneManager.GetActiveScene().name;
        Game.Instance.SetLevel(null);
        SceneManager.LoadScene("Failed");
    }

    double Accuracy(double totalNotes)
    {
        double score = perfectHits * 1.0 + greatHits * 0.8 + goodHits * 0.5 + badHits * 0.2;
        return score / totalNotes;
    }


    public string GetRank(double totalNotes)
    {
        double acc = Accuracy(totalNotes);
        
        if (acc >= 0.98 && misses == 0) return "SSS";
        if (acc >= 0.95) return "SS";
        if (acc >= 0.9) return "S";
        if (acc >= 0.8) return "A";
        if (acc >= 0.7) return "B";
        if (acc >= 0.6) return "C";
        if (acc >= 0.5) return "D";
        return "F";
    }

    public string EndLevel()
    {
        double totalNotes = perfectHits + greatHits + goodHits + badHits + misses;
        double accuracy = Accuracy(totalNotes);

        Game.Instance.SetLevel(null);
        SceneManager.LoadScene("MainScene");

        return $"Perfect: {perfectHits}\nGreat: {greatHits}\nOK: {goodHits}\nBad: {badHits}\nMisses: {misses}\nAccuracy: {accuracy}\nMax Combo: {maxCombo}\nRank: {GetRank(totalNotes)}";
    }

    void Update()
    {
        double currentTime = AudioSettings.dspTime - startTime;
        (List<LoadSong.Note> before, List<LoadSong.Note> after) = GetNearbyNotes(2, 0);
        foreach(LoadSong.Note n in before)
        {
            if (n.startTime + n.holdTime < currentTime && !n.hit) {
                n.hit = true;
                comboLength = 0;
                misses += 1;
            }
        }

        if (!levelEnded && noteList.Count > 0)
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
