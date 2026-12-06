using UnityEngine;

namespace PianoMasters.Notes
{
    /// <summary>
    /// Gives a note a small trigger box at its head (the leading edge, at the note's pivot) so it can
    /// collide with the Miss Plane. Notes move by script, so the box rides on a kinematic Rigidbody.
    /// The box is a trigger and sits on the Ignore Raycast layer, so it never pushes the player's
    /// hands or blocks XR rays. NoteSpawnerRig adds this to spawned notes that don't have it.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Note))]
    public class NoteHitbox : MonoBehaviour
    {
        const int IgnoreRaycastLayer = 2; // built-in layer

        [Tooltip("Box centre in the note's local space. The pivot is the head's bottom (leading) edge.")]
        [SerializeField] Vector3 center = new Vector3(0f, 0.0105f, 0f);
        [Tooltip("Box size in metres (width across the lane, height along the fall, depth).")]
        [SerializeField] Vector3 size = new Vector3(0.03f, 0.021f, 0.02f);

        public BoxCollider Box { get; private set; }

        void Awake()
        {
            gameObject.layer = IgnoreRaycastLayer;

            var body = GetComponent<Rigidbody>();
            if (body == null) body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            Box = GetComponent<BoxCollider>();
            if (Box == null)
            {
                Box = gameObject.AddComponent<BoxCollider>();
                Box.center = center;
                Box.size = size;
            }
            Box.isTrigger = true;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.8f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(center, size);
        }
    }
}
