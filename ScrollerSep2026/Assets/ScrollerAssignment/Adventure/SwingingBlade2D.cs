using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>A blade swinging on a chain from the ceiling.</summary>
    public sealed class SwingingBlade2D : MonoBehaviour
    {
        public float arc = 60f, period = 2.4f, phase; public int damage = 2;
        void Update() { transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin((Time.time + phase) * Mathf.PI * 2f / period) * arc); }
        void OnTriggerEnter2D(Collider2D c) { var l = TrapUtil.PlayerOf(c); if (l) TrapUtil.Hurt(l, damage, transform.position, 5f); }
        void OnTriggerStay2D(Collider2D c) => OnTriggerEnter2D(c);
    }
}
