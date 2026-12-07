using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Loops a few sprites (torch flames and the like).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Flipbook2D : MonoBehaviour
    {
        public Sprite[] frames; public float fps = 10f;
        SpriteRenderer sr; float offset;
        void Awake() { sr = GetComponent<SpriteRenderer>(); offset = Random.value; }
        void Update() { if (frames != null && frames.Length > 0) sr.sprite = frames[Mathf.FloorToInt((Time.time + offset) * fps) % frames.Length]; }
    }
}
