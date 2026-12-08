using System.Collections.Generic;
using UnityEngine;

namespace BrianRhythm
{
    public class PracticeLoop : MonoBehaviour
    {
        const double beat = 0.5;
        const int beatsPerBar = 4;
        const int firstBar = 1;
        const double lookahead = 4.0;

        Level level;
        int nextBar = firstBar;
        int nextClick;
        readonly List<AudioSource> clicks = new List<AudioSource>();
        AudioClip high, low;

        void Start()
        {
            level = FindAnyObjectByType<Level>(FindObjectsInactive.Include);
            high = Tone(1600f);
            low = Tone(1100f);
            for (int i = 0; i < 4; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.volume = 0.35f;
                clicks.Add(source);
            }
            nextClick = firstBar * beatsPerBar;
        }

        void Update()
        {
            if (level == null || !level.Started) return;
            double now = level.SongTime;

            while (nextBar * beatsPerBar * beat < now + lookahead)
            {
                double start = nextBar * beatsPerBar * beat;
                level.AddNotes(new List<LoadSong.Note>
                {
                    new LoadSong.Note { startTime = start, audioIdx = 7, kind = "tap" },
                    new LoadSong.Note { startTime = start + beat, holdTime = beat, audioIdx = 12, kind = "hold" },
                    new LoadSong.Note { startTime = start + 2 * beat, audioIdx = 19, kind = "slide" },
                });
                nextBar++;
            }

            double songStart = AudioSettings.dspTime - now - Game.Instance.GetLatency();
            while (nextClick * beat < now + 0.5)
            {
                AudioSource source = clicks[nextClick % clicks.Count];
                source.clip = nextClick % beatsPerBar == 0 ? high : low;
                source.PlayScheduled(songStart + nextClick * beat);
                nextClick++;
            }
        }

        static AudioClip Tone(float frequency)
        {
            const int rate = 44100;
            int length = rate / 25;
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / rate;
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t * 90f);
            }
            AudioClip clip = AudioClip.Create("Click", length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
