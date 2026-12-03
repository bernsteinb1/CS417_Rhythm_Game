using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrianRhythm
{
    [RequireComponent(typeof(PressDetector))]
    public class ComboJudge : MonoBehaviour
    {
        public bool noFail;

        public event Action<Judgement> Judged;
        public event Action<KeyPress> Ghost;
        public event Action Failed;
        public event Action Finished;

        public int combo, maxCombo, earlyCount, lateCount;
        public double meanOffset;
        public float health = 100f;
        public float style;
        public bool failed;
        public bool running;

        PressDetector detector;
        Piano piano;
        List<JudgeNote> notes = new List<JudgeNote>();
        double startTime;
        int hits;

        JudgeSettings S => detector.settings;
        public double SongTime => Time.timeAsDouble - startTime;

        void Start()
        {
            detector = GetComponent<PressDetector>();
            piano = FindAnyObjectByType<Piano>();
            if (piano != null) piano.Pressed += OnPianoPress;
            else detector.Pressed += OnPress;
        }

        void OnDestroy()
        {
            if (piano != null) piano.Pressed -= OnPianoPress;
            else if (detector != null) detector.Pressed -= OnPress;
        }

        void OnPianoPress(int note, KeyPress press)
        {
            OnPress(press);
        }

        public void Play(List<JudgeNote> chart, double start)
        {
            notes = new List<JudgeNote>(chart);
            notes.Sort((a, b) => a.time.CompareTo(b.time));
            GroupChords();

            startTime = start;
            combo = maxCombo = earlyCount = lateCount = hits = 0;
            meanOffset = 0;
            health = 100f;
            style = 0f;
            failed = false;
            running = true;
        }

        void GroupChords()
        {
            int id = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                if (notes[i].chord >= 0 || notes[i].kind == NoteKind.Slide) continue;
                for (int j = i + 1; j < notes.Count && notes[j].time - notes[i].time <= 0.01; j++)
                {
                    if (notes[j].kind == NoteKind.Slide || notes[j].note == notes[i].note) continue;
                    notes[i].chord = id;
                    notes[j].chord = id;
                    notes[j].time = notes[i].time;
                }
                if (notes[i].chord == id) id++;
            }
        }

        void OnPress(KeyPress press)
        {
            if (!running) return;
            double t = press.time - startTime;

            JudgeNote pick = Pick(press, t);
            if (pick == null)
            {
                Ghost?.Invoke(press);
                return;
            }
            Hit(pick, press, t);
        }

        JudgeNote Pick(KeyPress press, double t)
        {
            var options = new List<JudgeNote>();
            foreach (JudgeNote n in notes)
            {
                if (n.judged || n.kind == NoteKind.Slide) continue;
                if (Math.Abs(t - n.time) > S.missWindow) continue;
                if (!press.candidates.Exists(k => k.note == n.note) && !SwapAllows(n, press)) continue;
                if (n.chord >= 0 && ChordUsedBy(n.chord, press.hand))
                {
                    continue;
                }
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
                if (n.chord == chord && n.judged && n.press != null && n.press.hand == hand) return true;
            return false;
        }

        bool SwapAllows(JudgeNote n, KeyPress press)
        {
            if (n.chord < 0) return false;
            foreach (JudgeNote taken in notes)
            {
                if (taken.chord != n.chord || !taken.judged || taken.press == null) continue;
                if (taken.press.hand == press.hand) continue;
                bool iCouldTakeTheirs = press.candidates.Exists(k => k.note == taken.note);
                bool theyCouldTakeThis = taken.press.candidates.Exists(k => k.note == n.note);
                if (iCouldTakeTheirs && theyCouldTakeThis) return true;
            }
            return false;
        }

        void Hit(JudgeNote n, KeyPress press, double t)
        {
            double offset = t - n.time;
            double a = Math.Abs(offset);
            Tier tier = a <= S.perfectWindow ? Tier.Perfect : a <= S.greatWindow ? Tier.Great : a <= S.goodWindow ? Tier.Good : Tier.Miss;

            n.judged = true;
            n.press = press;
            n.tier = tier;
            n.holding = n.kind == NoteKind.Hold && tier != Tier.Miss;

            foreach (JudgeNote earlier in notes)
                if (!earlier.judged && earlier.kind != NoteKind.Slide && earlier.note == n.note && earlier.time < n.time)
                    Resolve(earlier, Tier.Miss, 0, 0f, "overtaken");

            float gain = 0f;
            if (tier != Tier.Miss)
            {
                float timing = 1f - (float)(a / S.goodWindow);
                float halfWidth = (press.key.right - press.key.left) / 2f;
                float centre = 1f - Mathf.Clamp01(Mathf.Abs(press.offset) / halfWidth);
                float upright = 1f - Mathf.Clamp01(press.angle / S.pressAngle);
                gain = (timing + centre + upright) / 3f * 100f;
            }

            Record(n, tier, offset, gain, n.kind == NoteKind.Hold ? "hold start" : "");
        }

        void Resolve(JudgeNote n, Tier tier, double offset, float gain, string detail)
        {
            n.judged = true;
            n.holding = false;
            n.tier = tier;
            Record(n, tier, offset, gain, detail);
        }

        void Record(JudgeNote n, Tier tier, double offset, float gain, string detail)
        {
            if (tier == Tier.Miss)
            {
                combo = 0;
                health -= 10f;
            }
            else
            {
                combo++;
                maxCombo = Math.Max(maxCombo, combo);
                health = Mathf.Min(100f, health + 2f);
                style += gain;

                if (detail != "hold end" && detail != "slide")
                {
                    hits++;
                    meanOffset += (offset * 1000.0 - meanOffset) / hits;
                    if (Math.Abs(offset) > S.perfectWindow)
                    {
                        if (offset < 0) earlyCount++;
                        else lateCount++;
                    }
                }
            }

            Judged?.Invoke(new Judgement { note = n, tier = tier, offset = offset, style = gain, detail = detail });

            if (health <= 0f && !noFail && !failed)
            {
                failed = true;
                running = false;
                Failed?.Invoke();
            }
        }

        void Update()
        {
            if (!running) return;
            double t = SongTime;
            bool pending = false;

            foreach (JudgeNote n in notes)
            {
                if (n.holding)
                {
                    pending = true;
                    double end = n.time + n.length;
                    if (detector.IsOver(n.press.hand, n.note))
                    {
                        n.leftAt = -1;
                        if (t >= end) Resolve(n, Tier.Perfect, 0, 0f, "hold end");
                    }
                    else
                    {
                        if (n.leftAt < 0) n.leftAt = t;
                        if (t >= end || t - n.leftAt > 0.15)
                        {
                            if (n.leftAt < end - S.holdReleaseWindow) Resolve(n, Tier.Miss, 0, 0f, "released too early");
                            else Resolve(n, Tier.Perfect, 0, 0f, "hold end");
                        }
                    }
                    continue;
                }

                if (n.judged) continue;
                pending = true;

                if (n.kind == NoteKind.Slide)
                {
                    if (t >= n.time - S.slideWindow && AnyHandOver(n.note))
                        Resolve(n, Tier.Perfect, t - n.time, 0f, "slide");
                    else if (t > n.time + S.slideWindow)
                        Resolve(n, Tier.Miss, 0, 0f, "slide missed");
                }
                else if (t > n.time + S.missWindow)
                {
                    Resolve(n, Tier.Miss, 0, 0f, "not pressed");
                }
                if (!running) return;
            }

            if (!pending)
            {
                running = false;
                Finished?.Invoke();
            }
        }

        bool AnyHandOver(int note)
        {
            foreach (Transform hand in detector.hands)
                if (detector.IsOver(hand, note)) return true;
            return false;
        }
    }
}
