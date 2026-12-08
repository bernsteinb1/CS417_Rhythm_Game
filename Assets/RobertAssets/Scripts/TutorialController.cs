using System;
using System.Collections;
using System.Collections.Generic;
using BrianRhythm;
using PianoMasters.Notes;
using TMPro;
using UnityEngine;

namespace PianoMasters.Tutorial
{
    public enum TutorialStep { Welcome, Tap, Hold, BlackKeys, Combo, Song, Chord, Slide, Trill, Special, Done }

    public enum AttemptResult
    {
        /// <summary>Right key, within the Good window (and held long enough, for holds).</summary>
        Good,
        TooEarly,
        TooLate,
        /// <summary>A different key was pressed and the right one never was.</summary>
        WrongNote,
        /// <summary>Nothing was pressed near the note.</summary>
        NotPlayed,
        /// <summary>Hold note let go too soon.</summary>
        ReleasedEarly,
    }

    /// <summary>One judged tutorial note, for error/feedback pop-ups.</summary>
    public class TutorialAttempt
    {
        public TutorialStep step;
        public LoadSong.Note note;
        public AttemptResult result;
        /// <summary>Key the chart wanted (Piano.keys index).</summary>
        public int expectedKey;
        /// <summary>Wrong key that was pressed, or -1.</summary>
        public int wrongKey = -1;
        /// <summary>Seconds from the note's time to the press (negative = early). 0 if not pressed.</summary>
        public double offset;
        /// <summary>Hold notes: seconds released too early (beyond the release window). 0 otherwise.</summary>
        public double releasedEarlyBy;
        public bool Success => result == AttemptResult.Good;
    }

    /// <summary>
    /// Runs the tutorial level: free play, then tap / hold / black-key / combo lessons that repeat until passed,
    /// then Hot Cross Buns and the results screen. With a Special Chart assigned (the Extended
    /// Tutorial scene), Chord, Slide and Trill lessons and a mixed combo lesson follow Hot Cross Buns; the
    /// shipping Tutorial scene leaves it empty and runs exactly as before. Each lesson chart is appended to the Level's
    /// timeline (Level.AppendChart), so the note spawner and judge run exactly as in a song.
    ///
    /// Pop-ups hook in through the events: StepStarted (step messages), AttemptJudged (per-note
    /// feedback, e.g. too early / too late / wrong note), ThresholdCleared, and the progress events.
    /// A pop-up's "OK" button can call Continue() to start the step before Message Seconds run out.
    ///
    /// Scene setup: Level with Auto Start off, No Fail on, Counts For Unlocks off.
    /// </summary>
    public class TutorialController : MonoBehaviour
    {
        public static readonly Dictionary<TutorialStep, string> DefaultMessages = new Dictionary<TutorialStep, string>
        {
            [TutorialStep.Welcome] = "Welcome to Piano Masters! You are a pianist playing some of the world's most difficult repertoire. " +
                                     "First let's learn to play the piano. Tap the piano keys with your controllers to play a note. Try playing some notes!",
            [TutorialStep.Tap] = "Great! Now let's try playing in tempo. You will hear four clicks, then play the key indicated by the falling note as it hits the white line in front of you.",
            [TutorialStep.Hold] = "There are also different types of notes. You have just seen tap notes, but there are also hold notes, indicated by a different color and a long tail." +
                                  "This time, press down as the head of the note hits the white line and HOLD at the key until the tail of the note has passed through the white line as well. ",
            [TutorialStep.BlackKeys] = "Notes over the black keys look a little different: they are narrower and slightly darker in color. " +
                                       "You play them the same way. Tap the indicated black key for the short note, and hold the black key for the one with a tail.",
            [TutorialStep.Combo] = "When you get more keys right in a row, you build a combo, which gives you more points for each note you hit. " +
                                   "Your combo breaks if you miss a note.",
            [TutorialStep.Chord] = "Some notes use more than one key. A CHORD has two heads joined by a bar: " +
                                   "hit both keys at the same time, one with each hand.",
            [TutorialStep.Slide] = "A SLIDE is a slanted ribbon that sweeps across the keys. When its head reaches the white line, " +
                                   "keep your controller low over the keys and glide it along with the head. No need to press: just stay over each key as the head passes it.",
            [TutorialStep.Trill] = "A TRILL has two heads sharing one body. Tap the key whose head is lit, one hand on each key, " +
                                   "switching back and forth until the body has passed through the white line.",
            [TutorialStep.Special] = "Now put them together! Chords, slides and trills are mixed in this one. Every key counts toward your combo.",
            [TutorialStep.Song] = "Now let's try playing a song!",
            [TutorialStep.Done] = "Each time you clear a song, you will get a rank for how many points you got. Have fun!",
        };

        [Header("Scene (found automatically if left empty)")]
        [SerializeField] Level level;
        [SerializeField] ComboJudge judge;

        [Header("Charts")]
        [SerializeField] TextAsset tapChart;
        [SerializeField] TextAsset holdChart;
        [Tooltip("Black-key notes lesson (tutorial_black.json). Left empty, the lesson is skipped.")]
        [SerializeField] TextAsset blackKeyChart;
        [SerializeField] TextAsset comboChart;
        [SerializeField] TextAsset songChart;
        [Header("Extended Tutorial (leave empty in the shipping Tutorial)")]
        [Tooltip("Chord lesson after Hot Cross Buns (special_chord.json). Left empty, the lesson is skipped.")]
        [SerializeField] TextAsset chordChart;
        [Tooltip("Slide lesson (special_slide.json). Left empty, the lesson is skipped.")]
        [SerializeField] TextAsset slideChart;
        [Tooltip("Trill lesson (special_trill.json). Left empty, the lesson is skipped.")]
        [SerializeField] TextAsset trillChart;
        [Tooltip("Mixed Chord / Slide / Trill combo lesson (special_notes.json). Left empty, the lesson is skipped.")]
        [SerializeField] TextAsset specialChart;
        [Tooltip("Chords to pass (both keys good) in the chord lesson.")]
        [SerializeField, Min(1)] int chordPassesNeeded = 3;
        [Tooltip("Slides to pass (at most one key missed) in the slide lesson.")]
        [SerializeField, Min(1)] int slidePassesNeeded = 2;
        [Tooltip("Trills to pass (at most one note missed) in the trill lesson.")]
        [SerializeField, Min(1)] int trillPassesNeeded = 2;
        [Tooltip("Tries at each chord / slide / trill lesson before the tutorial moves on anyway. 0 = repeat until passed.")]
        [SerializeField, Min(0)] int introMaxAttempts = 0;

        [Header("Thresholds")]
        [Tooltip("Key presses needed in free play.")]
        [SerializeField, Min(1)] int freePlayPresses = 10;
        [Tooltip("Good-or-better taps needed to pass the tap lesson.")]
        [SerializeField, Min(1)] int tapPassesNeeded = 3;
        [Tooltip("Good-or-better holds needed to pass the hold lesson.")]
        [SerializeField, Min(1)] int holdPassesNeeded = 2;
        [Tooltip("Good black-key notes needed to pass the black-key lesson.")]
        [SerializeField, Min(1)] int blackKeyPassesNeeded = 2;
        [Tooltip("Good-or-better notes in a row needed to pass the combo lesson.")]
        [SerializeField, Min(1)] int comboNeeded = 6;
        [Tooltip("Good-or-better notes in a row needed to pass the special notes lesson (each key of a chord, slide or trill counts).")]
        [SerializeField, Min(1)] int specialComboNeeded = 8;
        [Tooltip("Tries at the special notes lesson before the tutorial moves on anyway. 0 = repeat until passed.")]
        [SerializeField, Min(0)] int specialMaxAttempts = 0;

        [Header("Pacing")]
        [Tooltip("Optional text that shows each step's message. Left empty, a floating text is made above the hit line (stand-in until pop-ups are hooked up).")]
        [SerializeField] TMP_Text messageText;
        [Tooltip("Make a floating text when Message Text is empty.")]
        [SerializeField] bool fallbackText = true;
        [Tooltip("Seconds a step message shows before the step starts, unless Continue() is called first. 0 = wait for Continue().")]
        [SerializeField, Min(0f)] float messageSeconds = 6f;
        [Tooltip("Seconds between a lesson attempt and the next one.")]
        [SerializeField, Min(0f)] float retryPause = 1.5f;
        [Tooltip("Seconds from queuing a chart to its first (count-in) beat. Must cover the notes' fall time.")]
        [SerializeField, Min(0f)] float leadIn = 1.0f;
        [Tooltip("A press counts towards a note if it lands within this many seconds of it (capped at half the gap to the next note).")]
        [SerializeField, Min(0.05f)] float pressAttribution = 0.6f;

        [Header("Count-in")]
        [Tooltip("Metronome click for the count-in. Leave empty for a silent count-in.")]
        [SerializeField] AudioClip click;
        [SerializeField, Range(0f, 1f)] float clickVolume = 0.8f;
        [Tooltip("Clicks before a lesson's first note (the lesson charts open with one empty 4-beat measure).")]
        [SerializeField, Min(0)] int countInBeats = 4;

        /// <summary>A step begins; the string is its message.</summary>
        public event Action<TutorialStep, string> StepStarted;
        /// <summary>A lesson or song note has been judged.</summary>
        public event Action<TutorialAttempt> AttemptJudged;
        /// <summary>A lesson's pass condition was met (Mastery Threshold).</summary>
        public event Action<TutorialStep> ThresholdCleared;
        /// <summary>Free play: presses so far, presses needed.</summary>
        public event Action<int, int> FreePlayProgress;
        /// <summary>Lesson: step, progress (passes, or best streak for Combo), needed.</summary>
        public event Action<TutorialStep, int, int> LessonProgress;

        public TutorialStep Step { get; private set; }

        class PressRecord
        {
            public bool correct;
            public double correctOffset = double.MaxValue;
            public int wrongKey = -1;
        }

        readonly List<LoadSong.Note> active = new List<LoadSong.Note>();
        readonly Dictionary<LoadSong.Note, PressRecord> presses = new Dictionary<LoadSong.Note, PressRecord>();
        readonly Dictionary<LoadSong.Note, double> releases = new Dictionary<LoadSong.Note, double>();
        readonly List<AudioSource> clicks = new List<AudioSource>();
        readonly List<Piano> pianos = new List<Piano>();
        NoteSpawnerRig rig;
        List<NoteGroup> chartGroups = new List<NoteGroup>(); // groups of the chart last played
        readonly HashSet<LoadSong.Note> glideNotes = new HashSet<LoadSong.Note>(); // slide keys, judged by hovering
        int freePlayCount;
        bool continued;
        bool perfect = true; 
        string stepMessage = "", progressLine = "", feedbackLine = "";
        float feedbackUntil;
        bool ownText;

        JudgeSettings S => JudgeSettings.Current;

        void Awake()
        {
            for (int i = 0; i < countInBeats; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                clicks.Add(source);
            }
        }

        void Start()
        {
            if (level == null) level = FindAnyObjectByType<Level>(FindObjectsInactive.Include);
            if (judge == null) judge = FindAnyObjectByType<ComboJudge>();
            rig = FindAnyObjectByType<NoteSpawnerRig>();
            // Listen to every Piano: the Level prefab carries its own Piano for chart sounds,
            // while player presses arrive on the Piano Assembly's one.
            pianos.AddRange(FindObjectsByType<Piano>(FindObjectsSortMode.None));
            if (level == null || pianos.Count == 0)
            {
                Debug.LogError("TutorialController: needs a Level and a Piano in the scene.", this);
                enabled = false;
                return;
            }
            if (messageText == null && fallbackText) MakeFallbackText();
            if (level.autoStart)
                Debug.LogWarning("TutorialController: turn off Auto Start on the Level, or its Song File plays over the tutorial.", this);

            foreach (Piano p in pianos) p.Pressed += OnPressed;
            if (judge != null) judge.HoldReleased += OnHoldReleased;
            // Stand-in feedback until the pop-ups take over. Progress and per-note feedback are
            // separate lines: the lesson's progress arrives the same frame as its last note's result.
            FreePlayProgress += (n, needed) => { progressLine = $"{n} / {needed}"; RefreshText(); };
            LessonProgress += (step, n, needed) =>
            {
                progressLine = step == TutorialStep.Combo || step == TutorialStep.Special ? $"Best streak {n} / {needed}" : $"Passed {n} / {needed}";
                RefreshText();
            };
            AttemptJudged += a =>
            {
                if (!a.Success) perfect = false;
                feedbackLine = Describe(a);
                feedbackUntil = Time.time + 2f;
                RefreshText();
            };
            StartCoroutine(Run());
        }

        void OnDestroy()
        {
            foreach (Piano p in pianos) if (p != null) p.Pressed -= OnPressed;
            if (judge != null) judge.HoldReleased -= OnHoldReleased;
        }

        /// <summary>Starts the current step now instead of waiting out its message (e.g. a pop-up's OK button).</summary>
        public void Continue() => continued = true;

        IEnumerator Run()
        {
            // 1. Free play
            ShowStep(TutorialStep.Welcome);
            freePlayCount = 0;
            FreePlayProgress?.Invoke(0, freePlayPresses);
            yield return new WaitUntil(() => freePlayCount >= freePlayPresses);
            ThresholdCleared?.Invoke(TutorialStep.Welcome);

            // The lessons need the song clock (DelayedActivate may still be holding the Level back).
            yield return new WaitUntil(() => level.isActiveAndEnabled && level.Started);
            yield return null; // the judge starts listening one frame after the Level turns on

            // 2-4. Lessons, each repeated until passed
            yield return Lesson(TutorialStep.Tap, tapChart, tapPassesNeeded, streak: false);
            yield return Lesson(TutorialStep.Hold, holdChart, holdPassesNeeded, streak: false);
            if (blackKeyChart != null)
                yield return Lesson(TutorialStep.BlackKeys, blackKeyChart, blackKeyPassesNeeded, streak: false);
            yield return Lesson(TutorialStep.Combo, comboChart, comboNeeded, streak: true);

            // 5. Hot Cross Buns, scored from zero
            ShowStep(TutorialStep.Song);
            yield return WaitForContinue();
            level.ResetStats();
            yield return PlayChart(TutorialStep.Song, songChart, null);
            ThresholdCleared?.Invoke(TutorialStep.Song);
            bool corePerfect = perfect; // the achievement only covers the shipping tutorial's steps

            // 6. Extended Tutorial only: Chord, Slide and Trill notes one at a time, then mixed as a combo challenge
            if (chordChart != null)
                yield return Lesson(TutorialStep.Chord, chordChart, chordPassesNeeded, streak: false, maxAttempts: introMaxAttempts);
            if (slideChart != null)
                yield return Lesson(TutorialStep.Slide, slideChart, slidePassesNeeded, streak: false, maxAttempts: introMaxAttempts);
            if (trillChart != null)
                yield return Lesson(TutorialStep.Trill, trillChart, trillPassesNeeded, streak: false, maxAttempts: introMaxAttempts);
            if (specialChart != null)
                yield return Lesson(TutorialStep.Special, specialChart, specialComboNeeded, streak: true, maxAttempts: specialMaxAttempts);

            // 7. Rank and back to the menu (Level.EndLevel shows the results screen first)
            ShowStep(TutorialStep.Done);
            if (corePerfect && !Game.Instance.ss.HasAchievement((int)Achievement.TutorialMaster)) Game.Instance.ss.UnlockAchievement((int)Achievement.TutorialMaster);
            level.EndLevel();
        }

        IEnumerator Lesson(TutorialStep step, TextAsset chart, int needed, bool streak, int maxAttempts = 0)
        {
            ShowStep(step);
            yield return WaitForContinue();

            int progress = 0, attempts = 0;
            var results = new List<TutorialAttempt>();
            while (true)
            {
                attempts++;
                results.Clear();
                yield return PlayChart(step, chart, results);

                if (streak) progress = Math.Max(progress, BestStreak(results));
                else if (UsesGroups(step)) progress += GroupPasses(results);
                else foreach (TutorialAttempt a in results) if (a.Success) progress++;
                progress = Math.Min(progress, needed);
                LessonProgress?.Invoke(step, progress, needed);

                if (progress >= needed) break;
                if (maxAttempts > 0 && attempts >= maxAttempts) yield break; // move on without clearing the threshold
                yield return new WaitForSeconds(retryPause);
            }
            ThresholdCleared?.Invoke(step);
        }

        static bool UsesGroups(TutorialStep step) =>
            step == TutorialStep.Chord || step == TutorialStep.Slide || step == TutorialStep.Trill || step == TutorialStep.Special;

        // A chord passes with every key good; a slide or trill with at most one slip.
        int GroupPasses(List<TutorialAttempt> results)
        {
            var good = new HashSet<LoadSong.Note>();
            foreach (TutorialAttempt a in results) if (a.Success) good.Add(a.note);
            int passes = 0;
            foreach (NoteGroup g in chartGroups)
            {
                int missed = g.members.FindAll(m => !good.Contains(m)).Count;
                if (missed <= (g.type == NoteType.Chord ? 0 : 1)) passes++;
            }
            return passes;
        }

        static int BestStreak(List<TutorialAttempt> results)
        {
            int best = 0, run = 0;
            foreach (TutorialAttempt a in results)
            {
                run = a.Success ? run + 1 : 0;
                best = Math.Max(best, run);
            }
            return best;
        }

        IEnumerator PlayChart(TutorialStep step, TextAsset chart, List<TutorialAttempt> results)
        {
            double start = level.AppendChart(chart, out List<LoadSong.Note> notes, leadIn);
            ScheduleCountIn(start, level.song.FirstBeatSeconds);
            // Same frame as AppendChart, so the rig groups the notes before it queues any of them.
            chartGroups = UsesGroups(step) ? NoteGroups.Find(notes) : new List<NoteGroup>();
            if (rig != null && chartGroups.Count > 0) rig.RegisterGroups(chartGroups);
            // Slide keys are judged by gliding over them (ComboJudge's Slide notes), not by presses.
            foreach (NoteGroup g in chartGroups)
                if (g.type == NoteType.Slide) glideNotes.UnionWith(g.members);
            ComboJudge.SlideNotes.UnionWith(glideNotes);

            active.Clear();
            active.AddRange(notes);
            foreach (LoadSong.Note n in notes) presses[n] = new PressRecord();

            foreach (LoadSong.Note n in notes)
            {
                yield return new WaitUntil(() => Resolved(n));
                TutorialAttempt attempt = Judge(step, n);
                results?.Add(attempt);
                AttemptJudged?.Invoke(attempt);
                active.Remove(n);
            }

            foreach (LoadSong.Note n in notes)
            {
                presses.Remove(n);
                releases.Remove(n);
                glideNotes.Remove(n);
                ComboJudge.SlideNotes.Remove(n);
            }
        }

        bool IsHold(LoadSong.Note n) => n.holdTime >= 0.5; // same cut-off as ComboJudge / NoteSpawnerRig

        bool Resolved(LoadSong.Note n)
        {
            double t = level.SongTime;
            double end = n.startTime + n.holdTime;
            if (n.missed) return true;
            if (!n.hit) return t > end + 1.0; // safety net; the judge normally marks it missed first
            if (!IsHold(n)) return true;
            return n.released || t > end + S.holdGrace + 0.5;
        }

        TutorialAttempt Judge(TutorialStep step, LoadSong.Note n)
        {
            PressRecord p = presses[n];
            var a = new TutorialAttempt
            {
                step = step,
                note = n,
                expectedKey = n.audioIdx,
                wrongKey = p.wrongKey,
                offset = p.correct ? p.correctOffset : 0,
            };

            if (glideNotes.Contains(n))
                a.result = n.hit ? AttemptResult.Good : AttemptResult.NotPlayed; // the judge only hits these on time
            else if (!p.correct)
                a.result = p.wrongKey >= 0 ? AttemptResult.WrongNote : AttemptResult.NotPlayed;
            else if (!n.hit || Math.Abs(p.correctOffset) > S.goodWindow)
                a.result = p.correctOffset < 0 ? AttemptResult.TooEarly : AttemptResult.TooLate;
            else if (IsHold(n) && releases.TryGetValue(n, out double early) && early > S.goodWindow)
            {
                a.result = AttemptResult.ReleasedEarly;
                a.releasedEarlyBy = early;
            }
            else
                a.result = AttemptResult.Good;
            return a;
        }

        void OnPressed(int key, KeyPress press)
        {
            if (Step == TutorialStep.Welcome)
            {
                if (freePlayCount < freePlayPresses)
                {
                    freePlayCount++;
                    FreePlayProgress?.Invoke(freePlayCount, freePlayPresses);
                }
                return;
            }
            if (active.Count == 0 || level == null) return;

            // Same conversion ComboJudge uses: press timestamp -> song time.
            double t = level.SongTime - (Time.timeAsDouble - press.time);

            // Credit the press to the nearest note still in play, if it's close enough. Chord keys share
            // a time, so between notes at the same time the one this key plays (and still needs) wins.
            LoadSong.Note best = null;
            double bestDist = double.MaxValue;
            bool bestMatches = false;
            for (int i = 0; i < active.Count; i++)
            {
                LoadSong.Note n = active[i];
                if (glideNotes.Contains(n)) continue;
                double d = Math.Abs(t - n.startTime);
                if (d > Math.Min(pressAttribution, HalfGapAround(i))) continue;
                bool matches = key == n.audioIdx && presses.TryGetValue(n, out PressRecord rec) && !rec.correct;
                bool sameTime = best != null && Math.Abs(n.startTime - best.startTime) <= NoteGroups.ChordGap;
                if (best == null || (sameTime ? matches && !bestMatches : d < bestDist))
                {
                    best = n;
                    bestDist = d;
                    bestMatches = matches;
                }
            }
            if (best == null || !presses.TryGetValue(best, out PressRecord p)) return;

            double offset = t - best.startTime;
            if (key == best.audioIdx)
            {
                // Keep the first correct press (the one the judge acted on).
                if (!p.correct)
                {
                    p.correct = true;
                    p.correctOffset = offset;
                }
            }
            else if (!p.correct) p.wrongKey = key;
        }

        // Half the gap to the nearest active note at a different time (chord partners don't count).
        double HalfGapAround(int i)
        {
            double t = active[i].startTime, gap = double.MaxValue;
            for (int k = i + 1; k < active.Count; k++)
                if (active[k].startTime - t > NoteGroups.ChordGap) { gap = Math.Min(gap, active[k].startTime - t); break; }
            for (int k = i - 1; k >= 0; k--)
                if (t - active[k].startTime > NoteGroups.ChordGap) { gap = Math.Min(gap, t - active[k].startTime); break; }
            return gap / 2;
        }

        void OnHoldReleased(KeyPress press, double early)
        {
            foreach (LoadSong.Note n in active)
            {
                if (n.audioIdx != press.key.note || !IsHold(n) || releases.ContainsKey(n)) continue;
                releases[n] = early;
                return;
            }
        }

        void ScheduleCountIn(double chartStart, double beatSeconds)
        {
            if (click == null) return;
            // Song time -> DSP time.
            double dspStart = AudioSettings.dspTime + (chartStart - level.SongTime);
            for (int i = 0; i < clicks.Count; i++)
            {
                AudioSource source = clicks[i];
                source.Stop();
                source.clip = click;
                source.volume = clickVolume * (i == 0 ? 1f : 0.7f); // accent the first beat
                source.PlayScheduled(dspStart + i * beatSeconds);
            }
        }

        void ShowStep(TutorialStep step)
        {
            Step = step;
            continued = false;
            string message = DefaultMessages[step];
            stepMessage = message;
            progressLine = feedbackLine = "";
            RefreshText();
            StepStarted?.Invoke(step, message);
        }

        void RefreshText()
        {
            if (messageText == null) return;
            string text = stepMessage;
            if (feedbackLine != "") text += $"\n\n<b>{feedbackLine}</b>";
            if (progressLine != "") text += $"\n{progressLine}";
            messageText.text = text;
        }

        static string Describe(TutorialAttempt a)
        {
            switch (a.result)
            {
                case AttemptResult.Good: return "Nice!";
                case AttemptResult.TooEarly: return $"Too early by {-a.offset * 1000:0} ms: try to hit later!";
                case AttemptResult.TooLate: return $"Too late by {a.offset * 1000:0} ms: try to hit earlier!";
                case AttemptResult.WrongNote: return "Wrong key: watch which key the note is falling toward!";
                case AttemptResult.ReleasedEarly: return "Released too early: hold until the note tail is through!";
                default: return "Missed: hit the key as the note reaches the line!";
            }
        }

        void Update()
        {
            if (feedbackLine != "" && Time.time > feedbackUntil)
            {
                feedbackLine = "";
                RefreshText();
            }
        }

        void LateUpdate()
        {
            // Keep the stand-in text facing the player.
            if (!ownText || messageText == null || Camera.main == null) return;
            Transform t = messageText.transform;
            t.rotation = Quaternion.LookRotation(t.position - Camera.main.transform.position, Vector3.up);
        }

        void MakeFallbackText()
        {
            HitLineCountdown line = FindAnyObjectByType<HitLineCountdown>();
            Vector3 anchor = line != null ? line.transform.position : pianos[0].transform.position;

            var go = new GameObject("Tutorial Message");
            go.transform.position = anchor + Vector3.up * 0.75f;
            var text = go.AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = new Vector2(1.2f, 0.5f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.2f;
            text.fontSizeMax = 0.5f;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.color = Color.white;
            messageText = text;
            ownText = true;
        }

        IEnumerator WaitForContinue()
        {
            float shown = 0f;
            while (!continued && (messageSeconds <= 0f || shown < messageSeconds))
            {
                shown += Time.deltaTime;
                yield return null;
            }
            continued = false;
        }
    }
}
