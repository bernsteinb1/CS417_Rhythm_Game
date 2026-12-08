using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrianRhythm
{
    public class LaneChart : MonoBehaviour
    {
        [Serializable]
        class ChartNote
        {
            public float beat;
            public int lane;
            public string type;
            public float length;
            public string sound;
        }

        [Serializable]
        class ChartFile
        {
            public string title, song;
            public float bpm, offset;
            public List<ChartNote> notes = new List<ChartNote>();
        }

        public TextAsset chart;

        Level level;
        double end;
        bool started, ended;

        void Start()
        {
            level = FindAnyObjectByType<Level>(FindObjectsInactive.Include);
        }

        void Update()
        {
            if (level == null || !level.Started || chart == null) return;
            if (!started)
            {
                started = true;
                Begin();
            }
            if (!ended && level.SongTime > end + 1.0)
            {
                ended = true;
                level.EndLevel();
            }
        }

        void Begin()
        {
            ChartFile file = JsonUtility.FromJson<ChartFile>(chart.text);
            double beat = 60.0 / file.bpm;
            file.notes.Sort((a, b) => a.beat.CompareTo(b.beat));
            int[] lanes = Arrange(file.notes);
            var notes = new List<LoadSong.Note>();
            for (int i = 0; i < file.notes.Count; i++)
            {
                ChartNote c = file.notes[i];
                var n = new LoadSong.Note
                {
                    startTime = file.offset + c.beat * beat,
                    holdTime = c.type == "hold" ? c.length * beat : 0.0,
                    audioIdx = lanes[i],
                    kind = c.type,
                    sound = c.sound,
                };
                notes.Add(n);
                end = Math.Max(end, n.startTime + n.holdTime);
            }
            level.AddNotes(notes);

            AudioClip clip = Resources.Load<AudioClip>("Songs/" + file.song);
            if (clip == null) return;
            AudioSource music = gameObject.AddComponent<AudioSource>();
            music.clip = clip;
            music.volume = (float)Game.Instance.GetMusicVolume();
            music.PlayScheduled(AudioSettings.dspTime - level.SongTime - Game.Instance.GetLatency());
        }

        static int[] Arrange(List<ChartNote> notes)
        {
            const int count = 5;
            var lanes = new int[notes.Count];
            for (int i = 0; i < notes.Count; i++) lanes[i] = notes[i].lane;

            if (Unlocks.ModOn("Mirror"))
            {
                for (int i = 0; i < lanes.Length; i++) lanes[i] = count - 1 - lanes[i];
            }
            else if (Unlocks.ModOn("Random"))
            {
                int[] map = { 0, 1, 2, 3, 4 };
                for (int i = count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (map[i], map[j]) = (map[j], map[i]);
                }
                for (int i = 0; i < lanes.Length; i++) lanes[i] = map[lanes[i]];
            }
            else if (Unlocks.ModOn("Full Random"))
            {
                var busyUntil = new float[count];
                for (int i = 0; i < count; i++) busyUntil[i] = float.MinValue;
                var free = new List<int>();
                for (int i = 0; i < notes.Count; i++)
                {
                    ChartNote c = notes[i];
                    free.Clear();
                    for (int lane = 0; lane < count; lane++)
                        if (busyUntil[lane] < c.beat - 0.001f) free.Add(lane);
                    lanes[i] = free.Count > 0 ? free[UnityEngine.Random.Range(0, free.Count)] : c.lane;
                    busyUntil[lanes[i]] = c.beat + (c.type == "hold" ? c.length : 0f);
                }
            }
            return lanes;
        }

    }
}
