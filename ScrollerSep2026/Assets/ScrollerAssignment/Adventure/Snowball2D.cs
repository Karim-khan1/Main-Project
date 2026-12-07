using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>A big rolling snowball. Hurts and throws the player hard; breaks apart when it hits a wall.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class Snowball2D : MonoBehaviour
    {
        public int damage = 1; public float knock = 9f; public float speed = 6f; public float life = 14f;
        public SpriteRenderer visual;
        Rigidbody2D rb; float born; float dir;
        public void Launch(float direction) { dir = Mathf.Sign(direction); }
        void Awake() { rb = GetComponent<Rigidbody2D>(); born = Time.time; }
        void FixedUpdate()
        {
            if (Mathf.Abs(rb.linearVelocity.x) < speed) rb.linearVelocity = new Vector2(Mathf.MoveTowards(rb.linearVelocity.x, dir * speed, 20f * Time.fixedDeltaTime), rb.linearVelocity.y);
            if (visual) visual.transform.Rotate(0, 0, -rb.linearVelocity.x * 40f * Time.fixedDeltaTime / Mathf.Max(.3f, transform.localScale.x));
            if (Time.time - born > life) Destroy(gameObject);
        }
        void OnCollisionEnter2D(Collision2D c)
        {
            var l = TrapUtil.PlayerOf(c.collider);
            if (l) { TrapUtil.Hurt(l, damage, transform.position, knock); return; }
            foreach (var ct in c.contacts) if (Mathf.Abs(ct.normal.x) > .8f && Time.time - born > .3f) { Destroy(gameObject); return; }
        }
    }
}
