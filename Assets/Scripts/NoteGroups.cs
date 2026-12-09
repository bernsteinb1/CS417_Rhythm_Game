using System;
using System.Collections.Generic;
using System.Linq;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Several chart notes shown as one Chord, Slide or Trill note. The judge still scores each
    /// chart note on its own (a chord as a chord, slide and trill notes as taps); the group only
    /// changes what falls. The first member leads: it spawns the note on its key's spawner.
    /// </summary>
    public class NoteGroup
    {
        public NoteType type;
        /// <summary>The chart notes, in time order.</summary>
        public readonly List<LoadSong.Note> members = new List<LoadSong.Note>();

        public LoadSong.Note Leader => members[0];
        public LoadSong.Note Last => members[members.Count - 1];
        public double StartTime => Leader.startTime;
        public double EndTime => members.Max(m => m.startTime + m.holdTime);

        /// <summary>Chord: the other keys. Slide: the end key. Trill: the alternate key.</summary>
        public int[] OtherKeys()
        {
            switch (type)
            {
                case NoteType.Chord: return members.Skip(1).Select(m => m.audioIdx).ToArray();
                case NoteType.Slide: return new[] { Last.audioIdx };
                case NoteType.Trill: return new[] { members[1].audioIdx };
                default: return Array.Empty<int>();
            }
        }

        /// <summary>Each member's key, in time order.</summary>
        public int[] MemberKeys() => members.Select(m => m.audioIdx).ToArray();

        /// <summary>Seconds from the first member to each member.</summary>
        public float[] MemberOffsets() => members.Select(m => (float)(m.startTime - StartTime)).ToArray();

        /// <summary>
        /// How long the note stays on the line. A Slide's head reaches the end key as the last key comes
        /// due and rests there briefly; a Trill lasts until its last note is over.
        /// </summary>
        public double Duration()
        {
            switch (type)
            {
                case NoteType.Slide: return Last.startTime + Math.Min(Last.holdTime, 0.2) - StartTime;
                case NoteType.Trill: return Last.startTime + Last.holdTime - StartTime;
                default: return 0;
            }
        }
    }

    /// <summary>
    /// Finds Chord, Slide and Trill patterns in a chart's notes, so charts in the normal format
    /// (LoadSong) can show them without extra fields:
    /// - Chord: 2 to maxChordKeys taps on different keys at the same time (same gap ComboJudge uses).
    /// - Trill: at least minRun taps in a row alternating between two keys at most 2 lanes apart.
    /// - Slide: at least minRun taps in a row stepping 1-2 lanes in one direction (a glissando run).
    /// Taps in a run must be at most maxGap seconds apart. Holds and chords break runs.
    /// Only use this on charts written for it (e.g. the special notes lesson): a fast scale in a
    /// song would become a Slide too.
    /// </summary>
    public static class NoteGroups
    {
        public const double ChordGap = 0.01;   // ComboJudge.chordGap
        public const double MinHoldSeconds = 0.5; // ComboJudge / NoteSpawnerRig hold cut-off

        public static List<NoteGroup> Find(IReadOnlyList<LoadSong.Note> notes, int maxChordKeys = 2,
                                           int minRun = 4, double maxGap = 0.5)
        {
            var groups = new List<NoteGroup>();
            List<LoadSong.Note> sorted = notes.OrderBy(n => n.startTime).ToList(); // stable

            // 1. Chords. Notes at the same time that can't be a chord still break runs below.
            var inChord = new HashSet<LoadSong.Note>();
            for (int i = 0; i < sorted.Count;)
            {
                int j = i + 1;
                while (j < sorted.Count && sorted[j].startTime - sorted[i].startTime <= ChordGap) j++;
                List<LoadSong.Note> cluster = sorted.GetRange(i, j - i);
                foreach (LoadSong.Note n in cluster) if (cluster.Count > 1) inChord.Add(n);

                bool chord = cluster.Count >= 2 && cluster.Count <= maxChordKeys
                             && cluster.All(IsTap)
                             && cluster.Select(n => n.audioIdx).Distinct().Count() == cluster.Count;
                if (chord)
                {
                    var g = new NoteGroup { type = NoteType.Chord };
                    g.members.AddRange(cluster.OrderBy(n => n.audioIdx));
                    groups.Add(g);
                }
                i = j;
            }

            // 2. Trills and Slides, from the remaining single notes in time order.
            for (int i = 0; i < sorted.Count;)
            {
                int trill = RunLength(sorted, i, inChord, maxGap, TrillStep);
                int slide = trill >= minRun ? 0 : RunLength(sorted, i, inChord, maxGap, SlideStep);
                int run = Math.Max(trill, slide);
                if (run < minRun)
                {
                    i++;
                    continue;
                }

                var g = new NoteGroup { type = trill >= minRun ? NoteType.Trill : NoteType.Slide };
                g.members.AddRange(sorted.GetRange(i, run));
                groups.Add(g);
                i += run;
            }

            return groups;
        }

        static bool IsTap(LoadSong.Note n) => n.holdTime < MinHoldSeconds;

        // How many notes from start form a run where every consecutive pair passes step(prev2, prev, next).
        static int RunLength(List<LoadSong.Note> s, int start, HashSet<LoadSong.Note> inChord, double maxGap,
                             Func<LoadSong.Note, LoadSong.Note, LoadSong.Note, bool> step)
        {
            if (!Single(s[start], inChord)) return 0;
            int length = 1;
            for (int k = start + 1; k < s.Count; k++)
            {
                LoadSong.Note prev = s[k - 1], next = s[k];
                double gap = next.startTime - prev.startTime;
                if (!Single(next, inChord) || gap <= ChordGap || gap > maxGap) break;
                if (!step(length >= 2 ? s[k - 2] : null, prev, next)) break;
                length++;
            }
            return length;
        }

        static bool Single(LoadSong.Note n, HashSet<LoadSong.Note> inChord) => IsTap(n) && !inChord.Contains(n);

        // a b a b ...: the first step picks the two keys; after that each note repeats the one two back.
        static bool TrillStep(LoadSong.Note prev2, LoadSong.Note prev, LoadSong.Note next)
        {
            if (prev2 == null)
            {
                int d = Math.Abs(next.audioIdx - prev.audioIdx);
                return d >= 1 && d <= 2;
            }
            return next.audioIdx == prev2.audioIdx;
        }

        // Steps of 1-2 lanes, all in the direction of the first step.
        static bool SlideStep(LoadSong.Note prev2, LoadSong.Note prev, LoadSong.Note next)
        {
            int d = next.audioIdx - prev.audioIdx;
            if (Math.Abs(d) < 1 || Math.Abs(d) > 2) return false;
            return prev2 == null || Math.Sign(d) == Math.Sign(prev.audioIdx - prev2.audioIdx);
        }
    }
}
