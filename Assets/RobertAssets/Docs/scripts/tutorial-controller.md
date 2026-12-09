# TutorialController

[← Back to contents](../README.md)

**File:** [`Assets/RobertAssets/Scripts/TutorialController.cs`](../../../Assets/RobertAssets/Scripts/TutorialController.cs)
**Namespace:** `PianoMasters.Tutorial`
**Scenes:** `Assets/Scenes/Tutorial.unity`, `Assets/RobertAssets/Scenes/Extended Tutorial.unity`

Runs the tutorial. It starts with free play, then a series of lessons that repeat until passed, then Hot Cross Buns and the results screen. Each lesson chart is added to the running Level with `Level.AppendChart`, so the spawner, judge and scoring work exactly as they do in a song.

The tutorial structure and flow originally proposed by Bryce.

## Flow

| # | Step | Pass condition (Mastery Threshold) | Default |
|---|---|---|---|
| 1 | `Welcome` (free play) | Key presses | 10 |
| 2 | `Tap` | Good-or-better taps | 3 |
| 3 | `Hold` | Good-or-better holds | 2 |
| 4 | `BlackKeys` *(skipped if no chart)* | Good black-key notes | 2 |
| 5 | `Combo` | Best streak of Good-or-better notes | 6 |
| 6 | `Song` (Hot Cross Buns) | Play through; stats reset first | — |
| 7 | `Chord` *(Extended only)* | Chords with both keys Good | 3 |
| 8 | `Slide` *(Extended only)* | Slides with at most one key missed | 2 |
| 9 | `Trill` *(Extended only)* | Trills with at most one note missed | 2 |
| 10 | `Special` *(Extended only)* | Best streak across mixed special notes | 8 |
| 11 | `Done` | `Level.EndLevel()` shows the rank screen | — |

- Each step shows its message for **Message Seconds**, or until `Continue()` is called (e.g. by a pop-up's OK button).
- Lessons replay with a **Retry Pause** between attempts. Steps 7–10 give up and move on after `introMaxAttempts` or `specialMaxAttempts` tries (default 3) **without** clearing their threshold.
- A **count-in** of metronome clicks, scheduled on the DSP clock, plays before each lesson's first note. Lesson charts start with one empty 4-beat measure for this.
- If every judged note from Tap through Hot Cross Buns (steps 2–6) was Good, the **TutorialMaster** achievement unlocks. The Extended Tutorial lessons don't count toward it.

### Tutorial vs Extended Tutorial
Both scenes use the same script. The Extended Tutorial only adds the four **Extended Tutorial** charts. With them left empty, as in the `Tutorial` scene, steps 7–10 are skipped and the tutorial behaves as it did before.

## Per-note feedback

Every lesson note is judged into a `TutorialAttempt` with an `AttemptResult`:

| Result | When | Message shown |
|---|---|---|
| `Good` | Right key within the Good window (and held long enough, for holds) | "Nice!" |
| `TooEarly` | Right key, before the window | "Too early by N ms: try to hit later!" |
| `TooLate` | Right key, after the window | "Too late by N ms: try to hit earlier!" |
| `WrongNote` | Another key was pressed and the right one never was | "Wrong key: watch which key the note is falling toward!" |
| `ReleasedEarly` | Hold let go too soon | "Released too early: hold until the note tail is through!" |
| `NotPlayed` | Nothing pressed near the note | "Missed: hit the key as the note reaches the line!" |

**Press attribution:** each piano press is converted to song time, using the same conversion as ComboJudge, and credited to the nearest unresolved note within `pressAttribution` seconds, capped at half the gap to the neighbouring note. For notes at the same time (chords), the note that the pressed key belongs to wins. Slide members are judged by gliding over the keys (ComboJudge's `SlideNotes`).

## Inspector

| Group | Fields |
|---|---|
| Scene | `Level`, `ComboJudge` (found automatically) |
| Charts | `tapChart`, `holdChart`, `blackKeyChart`, `comboChart`, `songChart` |
| Extended Tutorial | `chordChart`, `slideChart`, `trillChart`, `specialChart`, pass counts, `introMaxAttempts` |
| Thresholds | `freePlayPresses`, `tapPassesNeeded`, `holdPassesNeeded`, `blackKeyPassesNeeded`, `comboNeeded`, `specialComboNeeded`, `specialMaxAttempts` |
| Pacing | `messageText` (a floating text is made if empty and **Fallback Text** is on), `messageSeconds` (6), `retryPause` (1.5), `leadIn` (1.0), `pressAttribution` (0.6) |
| Count-in | `click` (`metronome_click.wav`), `clickVolume`, `countInBeats` (4) |

**Required scene setup:** Level with **Auto Start off**, **No Fail on** and **Counts For Unlocks off**. A warning is logged if Auto Start is on.

## Public API

| Member | Description |
|---|---|
| `TutorialStep Step` | Current step |
| `void Continue()` | Start the current step now instead of waiting out its message |
| `static Dictionary<TutorialStep,string> DefaultMessages` | Step text |

### Events (for pop-ups)

| Event | Args | Raised when |
|---|---|---|
| `StepStarted` | step, message | A step begins |
| `AttemptJudged` | `TutorialAttempt` | A lesson or song note is judged |
| `ThresholdCleared` | step | A lesson's pass condition is met |
| `FreePlayProgress` | presses, needed | Each free-play press |
| `LessonProgress` | step, progress, needed | After each lesson attempt |
