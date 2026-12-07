using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// A floor hatch that looks like the rest of the floor. A moment after the player stands on it, it swings
    /// open and drops them into the abyss below. It closes again after a while.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class TrapDoor2D : MonoBehaviour
    {
        public Transform leftLeaf, rightLeaf;
        [Min(0f)] public float delay = .28f;
        [Min(.5f)] public float reset = 3f;
        BoxCollider2D floor; float steppedAt = -1f, openedAt = -1f; bool open;
        void Awake() { floor = GetComponent<BoxCollider2D>(); }
        void OnCollisionEnter2D(Collision2D c) { if (!open && steppedAt < 0 && TrapUtil.PlayerOf(c.collider)) steppedAt = Time.time; }
        void OnCollisionStay2D(Collision2D c) { if (!open && steppedAt < 0 && TrapUtil.PlayerOf(c.collider)) steppedAt = Time.time; }
        void Update()
        {
            if (!open && steppedAt >= 0 && Time.time - steppedAt >= delay) { open = true; openedAt = Time.time; floor.enabled = false; }
            float target = 0f;
            if (open) { target = 88f; if (Time.time - openedAt > reset) { open = false; steppedAt = -1f; floor.enabled = true; } }
            if (leftLeaf) leftLeaf.localRotation = Quaternion.RotateTowards(leftLeaf.localRotation, Quaternion.Euler(0, 0, -target), 900f * Time.deltaTime);
            if (rightLeaf) rightLeaf.localRotation = Quaternion.RotateTowards(rightLeaf.localRotation, Quaternion.Euler(0, 0, target), 900f * Time.deltaTime);
        }
    }
}
