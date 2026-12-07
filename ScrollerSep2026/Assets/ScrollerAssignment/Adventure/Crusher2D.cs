using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>A stone block that slams down from the ceiling and slowly rises again.</summary>
    public sealed class Crusher2D : MonoBehaviour
    {
        public float drop = 3.5f, wait = 1.8f, phase; public int damage = 3;
        Vector3 home; float t;
        void Awake() { home = transform.localPosition; t = phase; }
        void Update()
        {
            t += Time.deltaTime; float cycle = wait + .18f + .5f + 1.4f; float k = t % cycle; float y;
            if (k < wait) y = 0; else if (k < wait + .18f) y = (k - wait) / .18f; else if (k < wait + .68f) y = 1; else y = 1 - (k - wait - .68f) / 1.4f;
            transform.localPosition = home + Vector3.down * drop * Mathf.Clamp01(y);
        }
        void OnCollisionEnter2D(Collision2D c) { var l = TrapUtil.PlayerOf(c.collider); if (l && l.transform.position.y < transform.position.y) TrapUtil.Hurt(l, damage, transform.position + Vector3.up * 2f); }
    }
}
