using System;
using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>Why a note left play.</summary>
    public enum NoteEnd
    {
        /// <summary>Judged as hit.</summary>
        Hit,
        /// <summary>Its Hit Window ran out.</summary>
        Missed,
        /// <summary>A Hold note whose Hold Remaining drained to 0.</summary>
        Completed
    }

    /// <summary>
    /// Root component on every note prefab: holds the note's type and stats.
    /// Falling, stat gain and death are in NoteMotion; collisions use NoteHitbox and MissPlane.
    /// </summary>
    [DisallowMultipleComponent]
    public class Note : MonoBehaviour
    {
        /// <summary>Raised once, just before the note is destroyed. Hook juice/feedback here.</summary>
        public event Action<Note, NoteEnd> Ended;

        public bool IsAlive { get; private set; } = true;

        /// <summary>Flag names passed to FlagThrown.</summary>
        public const string FlagEngaged = "Engaged", FlagDropped = "Dropped";

        /// <summary>
        /// Raised once when one of the note's flags is set by the player's actions:
        /// FlagEngaged (Note.Engaged) or FlagDropped (NoteMotion.Dropped). NoteFlagCue shows it.
        /// </summary>
        public event Action<Note, string> FlagThrown;

        /// <summary>Raises FlagThrown. Called by Engage() and by NoteMotion when the note is dropped.</summary>
        public void ThrowFlag(string flag) => FlagThrown?.Invoke(this, flag);

        /// <summary>
        /// Hold, Slide and Trill: true once the player has started the note (judged as hit on the line).
        /// An engaged note stays on the line and drains; one that isn't engaged when its Hit Window runs
        /// out drops through the line to the Miss Plane.
        /// </summary>
        public bool Engaged { get; private set; }

        /// <summary>Marks a duration note as started. Ignored once the note has ended.</summary>
        public void Engage()
        {
            if (!IsAlive || Engaged) return;
            Engaged = true;
            ThrowFlag(FlagEngaged);
        }

        /// <summary>Clears Engaged when the player lets go of a Hold too early. Use NoteMotion.LetGo(), which also drops it.</summary>
        public void Disengage() => Engaged = false;

        /// <summary>Death: removes the note from play and destroys it.</summary>
        public void End(NoteEnd reason, float destroyDelay = 0f)
        {
            if (!IsAlive) return;
            IsAlive = false;
            Ended?.Invoke(this, reason);
            Destroy(gameObject, destroyDelay);
        }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP / HDRP
        static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in

        [SerializeField] NoteType type;
        [SerializeField] NoteStats stats = new NoteStats();

        [Tooltip("Renderers tinted by SetColor (e.g. by the note colour sliders).")]
        [SerializeField] Renderer[] visuals = new Renderer[0];

        MaterialPropertyBlock block;

        public NoteType Type => type;
        public NoteStats Stats => stats;

        [NonSerialized] int[] memberKeys = new int[0];
        [NonSerialized] float[] memberOffsets = new float[0];

        /// <summary>Slide / Trill standing for several chart notes: each one's key, in time order. Empty otherwise.</summary>
        public int[] MemberKeys => memberKeys;
        /// <summary>Seconds after the head reaches the line that each member note is due (first is 0).</summary>
        public float[] MemberOffsets => memberOffsets;

        /// <summary>Called by the rig for grouped notes, so the Slide head and Trill glow follow the chart.</summary>
        public void SetMembers(int[] keys, float[] offsets)
        {
            bool ok = keys != null && offsets != null && keys.Length == offsets.Length;
            memberKeys = ok ? keys : new int[0];
            memberOffsets = ok ? offsets : new float[0];
        }

        /// <summary>Trill notes per second assumed when the chart doesn't say how many notes a trill has.</summary>
        public const float DefaultTrillRate = 8f;

        /// <summary>Called by the spawner with the stats for this chart entry.</summary>
        public void Initialize(NoteStats chartStats)
        {
            stats = chartStats.Clone();
            if (type == NoteType.Chord)
                stats.keysRemaining = 1 + stats.otherKeys.Length;
            if (type == NoteType.Slide)
                stats.slidePosition = 0f;
            if (type == NoteType.Trill && stats.trillNotes <= 0)
                stats.trillNotes = Mathf.Max(2, Mathf.RoundToInt(stats.holdRemaining * DefaultTrillRate));
        }

        /// <summary>Tints this note without creating new materials.</summary>
        public void SetColor(Color color)
        {
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in visuals)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color);
                block.SetColor(ColorId, color);
                r.SetPropertyBlock(block);
            }
        }

#if UNITY_EDITOR
        /// <summary>Used by NotePrefabBuilder to set up prefabs.</summary>
        public void EditorSetup(NoteType noteType, NoteStats defaults, Renderer[] renderers)
        {
            type = noteType;
            stats = defaults.Clone();
            visuals = renderers;
        }
#endif
    }
}
