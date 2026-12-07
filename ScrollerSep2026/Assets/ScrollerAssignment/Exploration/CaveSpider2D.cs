using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// A spider that waits on its thread up near the ceiling, drops when the player passes beneath, then scuttles
    /// back and forth like any other patrolling enemy (StompEnemy2D handles stomps and contact damage).
    /// </summary>
    [RequireComponent(typeof(StompEnemy2D))]
    public sealed class CaveSpider2D : MonoBehaviour
    {
        public float hangHeight = 4f;
        public float triggerRange = 3.2f;
        public float dropSpeed = 9f;
        public Sprite hangSprite;
        public LineRenderer thread;

        StompEnemy2D enemy;
        Rigidbody2D body;
        SpriteRenderer visual;
        Transform player;
        float groundY, anchorY, y;
        bool dropped;

        void Awake()
        {
            enemy = GetComponent<StompEnemy2D>(); body = GetComponent<Rigidbody2D>();
            visual = enemy.visual ? enemy.visual : GetComponentInChildren<SpriteRenderer>();
            groundY = transform.position.y; anchorY = groundY + hangHeight + 1.2f; y = groundY + hangHeight;
        }
        void Start() { body.position = new Vector2(body.position.x, y); }

        public void ResetSpider() { dropped = false; y = groundY + hangHeight; }

        void FixedUpdate()
        {
            if (enemy.IsDefeated) { if (thread) thread.enabled = false; return; }
            if (!dropped)
            {
                enemy.HoldPosition(.1f);
                if (!player) { var p = FindAnyObjectByType<Player>(); if (p) player = p.transform; }
                if (player && Mathf.Abs(player.position.x - body.position.x) < triggerRange && player.position.y < y + .5f) dropped = true;
                // slow sway while waiting
                float sway = Mathf.Sin(Time.time * 1.6f) * .12f;
                body.MovePosition(new Vector2(body.position.x, y + sway));
                return;
            }
            if (y > groundY)
            {
                enemy.HoldPosition(.1f);
                y = Mathf.Max(groundY, y - dropSpeed * Time.fixedDeltaTime);
                body.MovePosition(new Vector2(body.position.x, y));
            }
        }

        void LateUpdate()
        {
            if (!dropped && visual && hangSprite && !enemy.WasHitRecently) visual.sprite = hangSprite;
            if (thread && thread.enabled)
            {
                thread.SetPosition(0, new Vector3(transform.position.x, anchorY, 0));
                thread.SetPosition(1, new Vector3(transform.position.x, transform.position.y + .55f, 0));
                if (dropped && y <= groundY) thread.enabled = false;
            }
        }
    }
}
