using System.Collections.Generic;
using PianoMasters.Notes;
using UnityEngine;

public class Level : MonoBehaviour
{
    public LoadSong song;
    List<LoadSong.Note> noteList;
    double startTime;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        noteList = song.CompileToNoteList();
        startTime = AudioSettings.dspTime + 1;
        song.StartPlayback(startTime);
    }

    public List<LoadSong.Note> GetNearbyNotes(int prevNotes=5, int nextNotes=5)
    {
        List<LoadSong.Note> output = new();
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
            if (low - i >= 0) output.Add(noteList[low - i]);
        }
        for (int i = 0; i < nextNotes; i++)
        {
            if (low + i < noteList.Count) output.Add(noteList[low + i]);
        }

        return output;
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
}
