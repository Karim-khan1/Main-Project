using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>An iron portcullis that blocks the way until a lever raises it.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CastleGate2D : MonoBehaviour
    {
        public Transform bars;
        [Min(.5f)] public float liftHeight = 3.6f;
        [Min(.1f)] public float liftSeconds = 1.6f;
        public bool IsOpen { get; private set; }
        BoxCollider2D block;
        Vector3 closedPos;
        float openedAt = -1f;

        void Awake() { block = GetComponent<BoxCollider2D>(); if (bars) closedPos = bars.localPosition; }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true; openedAt = Time.time;
        }

        void Update()
        {
            if (!IsOpen || !bars) return;
            float t = Mathf.Clamp01((Time.time - openedAt) / liftSeconds);
            float eased = t * t * (3f - 2f * t);
            // a little judder as the chains catch
            float shake = t < 1f ? Mathf.Sin(Time.time * 60f) * .02f : 0f;
            bars.localPosition = closedPos + new Vector3(shake, liftHeight * eased, 0f);
            if (t > .55f && block.enabled) block.enabled = false;
        }
    }
}
