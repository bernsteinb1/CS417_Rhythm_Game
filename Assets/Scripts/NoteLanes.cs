using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Where other keys' lanes are, relative to a note. Used by notes that span several keys
    /// (Chord, Slide, Trill). Inside a NoteSpawnerRig it uses the real lane positions;
    /// otherwise (e.g. previewing the prefab) lanes are evenly spaced.
    /// </summary>
    public static class NoteLanes
    {
        public const float DefaultSpacing = 0.035f;

        /// <summary>Local X offset (in the note's space) from the note's own lane to <paramref name="key"/>'s lane.</summary>
        public static float OffsetX(Note note, int key, float fallbackSpacing = DefaultSpacing)
        {
            int own = note.Stats.targetKey;
            var spawner = note.transform.parent != null ? note.transform.parent.GetComponent<NoteSpawner>() : null;
            var rig = note.GetComponentInParent<NoteSpawnerRig>();
            if (spawner != null && rig != null && key >= 0 && key < rig.Spawners.Count)
            {
                Vector3 world = rig.Spawners[key].transform.position;
                return note.transform.InverseTransformPoint(world).x;
            }
            return (key - own) * fallbackSpacing;
        }
    }
}
