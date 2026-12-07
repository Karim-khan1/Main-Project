using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Spikes wreathed in fire that shoot up out of the floor for a moment. Can also erupt on a timer.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class FireSpikes2D : MonoBehaviour
    {
        public SpriteRenderer visual; public Sprite[] frames; public int damage = 2; public float upSeconds = 1.3f;
        public float autoInterval;   // 0 = only when triggered
        public UnityEngine.Rendering.Universal.Light2D glow;
        BoxCollider2D hurt; float upAt = -10f, nextAuto; Vector3 home;
        void Awake() { hurt = GetComponent<BoxCollider2D>(); hurt.isTrigger = true; hurt.enabled = false; if (visual) home = visual.transform.localPosition; nextAuto = Time.time + autoInterval * Random.Range(.3f, 1f); }
        public void Erupt() { upAt = Time.time; }
        void Update()
        {
            if (autoInterval > 0f && Time.time > nextAuto) { nextAuto = Time.time + autoInterval; Erupt(); }
            float t = Time.time - upAt; bool up = t >= 0f && t < upSeconds;
            float rise = up ? Mathf.Clamp01(t / .08f) * Mathf.Clamp01((upSeconds - t) / .15f) : 0f;
            hurt.enabled = rise > .5f;
            if (visual)
            {
                visual.enabled = rise > .01f;
                visual.transform.localPosition = home + Vector3.down * (1f - rise) * 1.2f;
                if (frames != null && frames.Length > 0) visual.sprite = frames[Mathf.FloorToInt(Time.time * 14f) % frames.Length];
            }
            if (glow) glow.intensity = rise * 1.4f;
        }
        void OnTriggerStay2D(Collider2D c) { var l = TrapUtil.PlayerOf(c); if (l) TrapUtil.Hurt(l, damage, new Vector2(l.transform.position.x, transform.position.y - 1f)); }
    }
}
