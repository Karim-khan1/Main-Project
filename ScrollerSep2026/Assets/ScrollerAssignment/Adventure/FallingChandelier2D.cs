using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>A chandelier that drops when the player walks underneath, then is hauled back up.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class FallingChandelier2D : MonoBehaviour
    {
        public Transform body; public float dropDistance = 6f; public int damage = 2; public float triggerHalfWidth = 1.2f;
        Vector3 home; float state; float fellAt = -10f; bool falling; Transform player;
        void Awake() { GetComponent<BoxCollider2D>().isTrigger = true; if (body) home = body.localPosition; }
        void Update()
        {
            if (!body) return;
            if (!player) { var p = FindAnyObjectByType<Player>(); if (p) player = p.transform; }
            if (!falling && Time.time - fellAt > 4f && player && Mathf.Abs(player.position.x - transform.position.x) < triggerHalfWidth && player.position.y < transform.position.y) { falling = true; fellAt = Time.time; }
            if (falling)
            {
                float t = Time.time - fellAt;
                float shake = t < .35f ? Mathf.Sin(Time.time * 70f) * .05f : 0f;
                float drop = t < .35f ? 0f : Mathf.Min(dropDistance, .5f * 40f * (t - .35f) * (t - .35f));
                body.localPosition = home + new Vector3(shake, -drop, 0);
                if (t > 2.6f) falling = false;
            }
            else body.localPosition = Vector3.MoveTowards(body.localPosition, home, 3f * Time.deltaTime);
            GetComponent<BoxCollider2D>().offset = body.localPosition + Vector3.down * .4f;
        }
        void OnTriggerEnter2D(Collider2D c) { if (falling && Time.time - fellAt > .35f) { var l = TrapUtil.PlayerOf(c); if (l) TrapUtil.Hurt(l, damage, transform.position + Vector3.up); } }
    }
}
