using UnityEngine;

namespace ScrollerAssignment
{

    static class TrapUtil
    {
        public static PlayerLife2D PlayerOf(Collider2D c) { var l = c ? c.GetComponentInParent<PlayerLife2D>() : null; return l && l.GetComponent<Player>() ? l : null; }
        public static bool Paused => Time.timeScale <= 0f || PauseMenuUI.IsAnyMenuOpen;
        public static void Hurt(PlayerLife2D life, int damage, Vector2 from, float extraKnock = 0f)
        {
            if (!life || life.IsDead) return;
            if (!life.TryTakeDamage(damage) || life.IsDead) return;
            var p = life.GetComponent<Player>(); if (p) p.KnockBack(from);
            if (extraKnock > 0f && life.TryGetComponent(out Rigidbody2D rb))
                rb.linearVelocity += new Vector2(Mathf.Sign(rb.position.x - from.x) * extraKnock, extraKnock * .45f);
        }
    }
    /// <summary>Anything that falls in here is gone: the player dies at once (the abyss under trap doors).</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class KillZone2D : MonoBehaviour
    {
        void Awake() => GetComponent<BoxCollider2D>().isTrigger = true;
        void OnTriggerEnter2D(Collider2D c) { var l = TrapUtil.PlayerOf(c); if (l && !l.IsDead) l.Kill(); }
    }
}
