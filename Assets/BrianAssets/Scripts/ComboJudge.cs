using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BrianRhythm
{
    [RequireComponent(typeof(PressDetector))]
    public class ComboJudge : MonoBehaviour
    {
        const double minHold = 0.5;
        const double chordGap = 0.01;

        public int earlyCount, lateCount;
        public double meanOffset;
        public bool HasLevel => level != null;
        public bool Lanes => GetComponent<KeyboardRegions>() is KeyboardRegions k && k.lanes;

        public event Action<KeyPress, double> NoteHit;
        public event Action<KeyPress, double> HoldReleased;

        public IEnumerable<JudgeNote> Holds
        {
            get
            {
                foreach (JudgeNote n in notes)
                    if (n.holding) yield return n;
            }
        }

        PressDetector detector;
        KeyboardRegions keyboard;
        Piano piano;
        bool lanes;
        Level level;
        int levelActiveFrame = -1;
        int misses;
        bool allPerfect = true;

        public bool Finished { get; private set; }
        public List<string> Results { get; private set; } = new List<string>();
        /// <summary>Chart notes to judge as Slide notes (hand over the key on time, no press needed), e.g. glissando keys.</summary>
        public static readonly HashSet<LoadSong.Note> SlideNotes = new HashSet<LoadSong.Note>();

        readonly List<JudgeNote> notes = new List<JudgeNote>();
        readonly HashSet<LoadSong.Note> seen = new HashSet<LoadSong.Note>();
        int chords, hits;

        JudgeSettings S => detector.settings;

        void Start()
        {
            detector = GetComponent<PressDetector>();
            keyboard = GetComponent<KeyboardRegions>();
            lanes = keyboard != null && keyboard.lanes;
            level = FindAnyObjectByType<Level>(FindObjectsInactive.Include);
            piano = PianoInput.FindPiano(transform);
            if (piano != null && !lanes) piano.Pressed += OnPianoPress;
            else detector.Pressed += OnPress;
        }

        void OnDestroy()
        {
            if (piano != null && !lanes) piano.Pressed -= OnPianoPress;
            else if (detector != null) detector.Pressed -= OnPress;
        }

        void OnPianoPress(int note, KeyPress press)
        {
            OnPress(press);
        }

        bool Running()
        {
            if (level == null || !level.isActiveAndEnabled)
            {
                levelActiveFrame = -1;
                return false;
            }
            if (levelActiveFrame < 0) levelActiveFrame = Time.frameCount;
            return Time.frameCount > levelActiveFrame;
        }

        void Track()
        {
            foreach (LoadSong.Note n in level.GetUpcomingNotes(S.missWindow + 1.0))
            {
                if (!seen.Add(n)) continue;
                var j = new JudgeNote
                {
                    source = n,
                    note = n.audioIdx,
                    time = n.startTime,
                    length = n.holdTime,
                    kind = SlideNotes.Contains(n) || n.kind == "slide" ? NoteKind.Slide
                        : n.kind == "hold" ? NoteKind.Hold : n.kind == "tap" ? NoteKind.Tap
                        : n.holdTime >= minHold ? NoteKind.Hold : NoteKind.Tap,
                };
                if (j.kind != NoteKind.Slide) foreach (JudgeNote other in notes)
                {
                    if (other.kind == NoteKind.Slide || other.note == j.note || Math.Abs(other.time - j.time) > chordGap) continue;
                    if (other.chord < 0) other.chord = chords++;
                    j.chord = other.chord;
                    j.time = other.time;
                    break;
                }
                notes.Add(j);
            }
        }

        void OnPress(KeyPress press)
        {
            if (!Running()) return;
            double t = level.SongTime - (Time.timeAsDouble - press.time);
            JudgeNote pick = Pick(press, t);
            if (pick != null) Hit(pick, press, t);
        }

        JudgeNote Pick(KeyPress press, double t)
        {
            var options = new List<JudgeNote>();
            foreach (JudgeNote n in notes)
            {
                if (n.judged || n.source.hit || n.source.missed || n.kind == NoteKind.Slide) continue;
                if (Math.Abs(t - n.time) > S.missWindow) continue;
                if (!press.candidates.Exists(k => k.note == n.note) && !SwapAllows(n, press)) continue;
                if (n.chord >= 0 && ChordUsedBy(n.chord, press.hand)) continue;
                options.Add(n);
            }
            if (options.Count == 0) return null;

            int exact = press.key.note;
            JudgeNote best = null;
            foreach (JudgeNote n in options)
            {
                if (Math.Abs(t - n.time) > S.goodWindow) continue;
                if (best == null || n.time < best.time || (n.time == best.time && n.note == exact && best.note != exact))
                    best = n;
            }
            if (best != null) return best;

            foreach (JudgeNote n in options)
            {
                double d = Math.Abs(t - n.time), bd = best == null ? double.MaxValue : Math.Abs(t - best.time);
                if (best == null || d < bd || (d == bd && n.note == exact)) best = n;
            }
            return best;
        }

        bool ChordUsedBy(int chord, Transform hand)
        {
            foreach (JudgeNote n in notes)
                if (n.chord == chord && n.press != null && n.press.hand == hand) return true;
            return false;
        }

        bool SwapAllows(JudgeNote n, KeyPress press)
        {
            if (n.chord < 0) return false;
            foreach (JudgeNote taken in notes)
            {
                if (taken.chord != n.chord || taken.press == null || taken.press.hand == press.hand) continue;
                bool iCouldTakeTheirs = press.candidates.Exists(k => k.note == taken.note);
                bool theyCouldTakeThis = taken.press.candidates.Exists(k => k.note == n.note);
                if (iCouldTakeTheirs && theyCouldTakeThis) return true;
            }
            return false;
        }

        void Hit(JudgeNote n, KeyPress press, double t)
        {
            n.judged = true;
            n.press = press;

            foreach (JudgeNote earlier in notes)
                if (!earlier.judged && earlier.kind != NoteKind.Slide && earlier.note == n.note && earlier.time < n.time)
                    Miss(earlier);

            double offset = t - n.time;
            if (Math.Abs(offset) > S.badWindow)
            {
                misses++;
                level.MissNote(n.source);
                return;
            }
            if (Math.Abs(offset) > S.perfectWindow) allPerfect = false;

            n.holding = n.kind == NoteKind.Hold;
            level.HitNote(n.source, time: t);
            Sound(n, press.hand, !n.holding);
            NoteHit?.Invoke(press, offset);
            hits++;
            meanOffset += (offset * 1000.0 - meanOffset) / hits;
            if (Math.Abs(offset) > S.perfectWindow)
            {
                if (offset < 0) earlyCount++;
                else lateCount++;
            }
        }

        void Miss(JudgeNote n)
        {
            n.judged = true;
            misses++;
            level.MissNote(n.source);
        }

        void Release(JudgeNote n, double time)
        {
            n.holding = false;
            level.ReleaseNote(n.source, time: time);
            if (lanes && !string.IsNullOrEmpty(n.source.sound) && piano != null) piano.Release(LoadSong.ParseNote(n.source.sound), n.press.hand);
            double early = n.source.startTime + n.source.holdTime - time - S.holdReleaseWindow;
            if (early > 0) allPerfect = false;
            if (early > S.badWindow) misses++;
            HoldReleased?.Invoke(n.press, early);
        }

        void Update()
        {
            if (!Running()) return;
            Track();
            double t = level.SongTime;

            if (!Finished && notes.TrueForAll(n => n.judged && !n.holding) && level.GetUpcomingNotes(1e6).Count == 0)
            {
                Finished = true;
                if (level.countsForUnlocks) Results = Unlocks.SongFinished(new SongResult
                {
                    judge = JudgeSettings.Preset,
                    hidden = Unlocks.ModOn("Hidden"),
                    sudden = Unlocks.ModOn("Sudden"),
                    lanes = lanes,
                    fullRandom = Unlocks.ModOn("Full Random"),
                    fullCombo = misses == 0,
                    allPerfect = allPerfect && misses == 0,
                    hits = hits,
                    accuracy = level.Accuracy,
                    meanOffset = meanOffset,
                    maxCombo = level.MaxCombo,
                    recovered = level.Recovered,
                    rank = level.Rank,
                    levelName = SceneManager.GetActiveScene().name,
                });
            }

            for (int i = notes.Count - 1; i >= 0; i--)
            {
                JudgeNote n = notes[i];
                double end = n.time + n.length;

                if (n.holding)
                {
                    if (detector.IsOver(n.press.hand, n.note)) n.leftAt = -1;
                    else if (n.leftAt < 0) n.leftAt = t;

                    if (t >= end) Release(n, n.leftAt >= 0 ? n.leftAt : end);
                    else if (n.leftAt >= 0 && t - n.leftAt > S.holdGrace) Release(n, n.leftAt);
                    continue;
                }

                if (!n.judged && n.kind == NoteKind.Slide)
                {
                    Transform hand = t >= n.time - S.slideWindow ? HandOver(n.note) : null;
                    if (hand != null && !n.reached)
                    {
                        n.reached = true;
                        n.press = new KeyPress { hand = hand };
                    }
                    if (n.reached && t >= n.time)
                    {
                        n.judged = true;
                        level.HitNote(n.source, time: n.time);
                        Sound(n, n.press.hand, true);
                    }
                    else if (t > n.time + S.slideWindow) Miss(n);
                }
                else if (!n.judged && t > n.time + S.badWindow) Miss(n);

                if (n.judged && t > end + 1.0) notes.RemoveAt(i);
            }
        }

        Transform HandOver(int note)
        {
            foreach (Transform hand in detector.hands)
                if (lanes ? detector.IsNear(hand, note, S.slideLaneAllowance) : detector.IsOver(hand, note)) return hand;
            return null;
        }

        void Sound(JudgeNote n, Transform hand, bool release)
        {
            if (!lanes || piano == null || string.IsNullOrEmpty(n.source.sound)) return;
            KeyRegion key = keyboard.Note(n.note);
            if (key == null) return;
            int sample = LoadSong.ParseNote(n.source.sound);
            piano.PlayAt(sample, hand, keyboard.ToWorld(new Vector3(key.center, key.top, (key.front + key.back) / 2f)));
            if (release) piano.Release(sample, hand);
        }
    }
}
