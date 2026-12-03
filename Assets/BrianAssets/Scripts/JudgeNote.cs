using UnityEngine;

namespace BrianRhythm
{
    public enum NoteKind { Tap, Hold, Slide }

    public enum Tier { Perfect, Great, Good, Miss }

    public class JudgeNote
    {
        public int note;
        public double time;
        public double length;
        public NoteKind kind;
        public int chord = -1;

        public bool judged;
        public bool holding;
        public double leftAt = -1;
        public KeyPress press;
        public Tier tier;
    }

    public class Judgement
    {
        public JudgeNote note;
        public Tier tier;
        public double offset;
        public float style;
        public string detail;
    }
}
