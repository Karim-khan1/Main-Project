using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>An iron maiden standing against the wall. When the player steps in front, it snaps open and shut.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class IronMaiden2D : MonoBehaviour
    {
        public SpriteRenderer visual; public Sprite closedSprite, openSprite, snapSprite; public int damage = 3; public float cooldown = 2.2f;
        public Vector2 grabSize = new Vector2(1.6f, 2.4f);
        float firedAt = -10f; bool hit;
        void Awake() => GetComponent<BoxCollider2D>().isTrigger = true;
        void OnTriggerStay2D(Collider2D c) { if (TrapUtil.PlayerOf(c) && Time.time - firedAt > cooldown) { firedAt = Time.time; hit = false; } }
        void Update()
        {
            float t = Time.time - firedAt;
            if (!visual) return;
            visual.sprite = t < .22f ? openSprite : t < .6f ? snapSprite : closedSprite;
            visual.transform.localPosition = t >= .22f && t < .32f ? new Vector3(Random.Range(-.05f, .05f), 0, 0) : Vector3.zero;
            if (!hit && t >= .22f && t < .4f)
            {
                foreach (var h in Physics2D.OverlapBoxAll((Vector2)transform.position + new Vector2(0, grabSize.y * .5f), grabSize, 0f))
                { var l = TrapUtil.PlayerOf(h); if (l) { hit = true; TrapUtil.Hurt(l, damage, (Vector2)transform.position + Vector2.down, 6f); break; } }
            }
        }
    }
}
