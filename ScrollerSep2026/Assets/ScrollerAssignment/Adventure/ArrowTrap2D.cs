using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>A slot in the wall that fires arrows across the room on a timer.</summary>
    public sealed class ArrowTrap2D : MonoBehaviour
    {
        public Sprite arrowSprite; public float interval = 2.6f, speed = 11f, range = 18f, direction = 1f, firstDelay; public int damage = 1;
        float next;
        void Start() => next = Time.time + firstDelay;
        void Update()
        {
            if (TrapUtil.Paused || Time.time < next) return; next = Time.time + interval;
            var go = new GameObject("Arrow"); go.transform.position = transform.position;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = arrowSprite; sr.flipX = direction < 0; sr.sortingLayerName = "Traps"; sr.sortingOrder = 5;
            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(.8f, .2f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.linearVelocity = new Vector2(speed * direction, 0);
            var a = go.AddComponent<Arrow2D>(); a.damage = damage; Destroy(go, range / speed);
        }
    }
}
