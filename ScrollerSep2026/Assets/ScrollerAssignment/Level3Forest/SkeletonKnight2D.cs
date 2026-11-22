using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// Sword (or spear) attack for a skeleton enemy. Works alongside StompEnemy2D, which still handles patrolling,
    /// contact damage and the two stomps that defeat it. When the player comes within reach in front or behind,
    /// the skeleton turns, stops, winds up and swings; only the swing frames can hurt.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(StompEnemy2D))]
    public sealed class SkeletonKnight2D : MonoBehaviour
    {
        [Header("Animation")]
        public Sprite[] attackFrames;
        [Min(1f)] public float attackFramesPerSecond = 12f;
        [Tooltip("First and last frame (inclusive) where the weapon can hit.")]
        public int activeFrom = 3, activeTo = 4;

        [Header("Reach")]
        [Tooltip("Horizontal distance at which the skeleton decides to attack.")]
        [Min(.2f)] public float triggerRange = 1.9f;
        [Min(.1f)] public float verticalTolerance = 1.4f;
        [Tooltip("Weapon hit area, measured from the skeleton's feet toward the side it faces.")]
        public Vector2 hitCenter = new Vector2(1.2f, 1.0f);
        public Vector2 hitSize = new Vector2(1.5f, 1.6f);

        [Header("Combat")]
        [Min(1)] public int damage = 1;
        [Min(0f)] public float cooldown = 1.1f;

        StompEnemy2D enemy;
        Player player;
        PlayerLife2D playerLife;
        bool attacking, landed;
        float startedAt, readyAt;

        public bool IsAttacking => attacking;

        void Awake()
        {
            enemy = GetComponent<StompEnemy2D>();
        }
        void OnEnable() { if (enemy) enemy.Damaged += OnStomped; }
        void OnDisable() { if (enemy) enemy.Damaged -= OnStomped; CancelAttack(); }

        void OnStomped(StompEnemy2D _) { CancelAttack(); readyAt = Time.time + cooldown; }

        void CancelAttack()
        {
            attacking = false;
            if (enemy) enemy.StopAction();
        }

        float Duration => attackFrames != null && attackFrames.Length > 0 ? attackFrames.Length / attackFramesPerSecond : .5f;

        void Update()
        {
            if (!enemy || enemy.IsDefeated) { if (attacking) CancelAttack(); return; }
            if (Time.timeScale <= 0f || PauseMenuUI.IsAnyMenuOpen) return;
            if (!player) { player = FindAnyObjectByType<Player>(); if (player) playerLife = player.GetComponent<PlayerLife2D>(); }
            if (!player || !playerLife) return;

            if (attacking)
            {
                float t = Time.time - startedAt;
                int frame = Mathf.FloorToInt(t * attackFramesPerSecond);
                if (!landed && frame >= activeFrom && frame <= activeTo) TryHit();
                if (t >= Duration) { CancelAttack(); readyAt = Time.time + cooldown; }
                return;
            }

            if (Time.time < readyAt || enemy.WasHitRecently || playerLife.IsDead) return;
            Vector2 me = transform.position, them = player.transform.position;
            float dx = them.x - me.x, dy = them.y - me.y;
            if (Mathf.Abs(dx) <= triggerRange && dy > -verticalTolerance && dy < verticalTolerance + 1f) StartAttack(dx);
        }

        void StartAttack(float towards)
        {
            enemy.Face(towards);
            attacking = true; landed = false; startedAt = Time.time;
            enemy.HoldPosition(Duration + .05f);
            enemy.PlayAction(attackFrames, attackFramesPerSecond);
        }

        void TryHit()
        {
            Vector2 centre = (Vector2)transform.position + new Vector2(hitCenter.x * enemy.FacingDirection, hitCenter.y);
            var hits = Physics2D.OverlapBoxAll(centre, hitSize, 0f);
            foreach (var h in hits)
            {
                var life = h.GetComponentInParent<PlayerLife2D>();
                if (!life || life != playerLife || life.IsDead) continue;
                landed = true;
                if (life.TryTakeDamage(damage)) player.KnockBack(transform.position);
                return;
            }
        }

        void OnDrawGizmosSelected()
        {
            float dir = Application.isPlaying && enemy ? enemy.FacingDirection : -1f;
            Gizmos.color = new Color(1f, .3f, .2f, .6f);
            Gizmos.DrawWireCube(transform.position + new Vector3(hitCenter.x * dir, hitCenter.y), hitSize);
        }
    }
}
