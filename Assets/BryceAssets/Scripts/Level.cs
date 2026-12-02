using System.Collections.Generic;
using PianoMasters.Notes;
using UnityEngine;

public class Level : MonoBehaviour
{
    public LoadSong song;
    List<LoadSong.Note> noteList;
    double startTime;
    int comboLength;
    int goodHits, perfectHits, greatHits, misses;
    double accuracyPercent;
    int maxCombo;
    int health;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        noteList = song.CompileToNoteList();
        startTime = AudioSettings.dspTime + 1;
        song.StartPlayback(startTime);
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
        LoadSong.Note target = before.Count > 0 ? before[0] : after[0];
        if (!target.hit && noteIdx == target.audioIdx)
        {
            
        }
        if (after.Count > 0)
        {
            if (!after[0].hit && noteIdx == after[0].audioIdx)
            {
                
            }
        }
    }
}
