namespace BrianRhythm
{
    public enum NoteKind { Tap, Hold, Slide }

    public class JudgeNote
    {
        public LoadSong.Note source;
        public int note;
        public double time;
        public double length;
        public NoteKind kind;
        public int chord = -1;

        public bool judged;
        public bool holding;
        public bool reached;
        public double leftAt = -1;
        public KeyPress press;
    }
}
