using UnityEngine;

namespace ScrollerAssignment
{
    public sealed class Arrow2D : MonoBehaviour
    {
        public int damage = 1;
        void OnTriggerEnter2D(Collider2D c)
        {
            var l = TrapUtil.PlayerOf(c);
            if (l) { TrapUtil.Hurt(l, damage, transform.position); Destroy(gameObject); }
            else if (c.gameObject.layer == LayerMask.NameToLayer("Ground") && !c.isTrigger) Destroy(gameObject);
        }
    }
}
