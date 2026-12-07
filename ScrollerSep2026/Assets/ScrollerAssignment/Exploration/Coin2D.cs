using System;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>A spinning coin (or gem) the player collects by touching it. Adds its value to the coin purse.</summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class Coin2D : MonoBehaviour
    {
        [Min(1)] public int value = 1;
        public Sprite[] frames;
        [Min(1f)] public float framesPerSecond = 10f;
        public float bobHeight = .08f;
        [Tooltip("Optional: also heals the player this much when collected.")]
        [Min(0)] public int heal;
        public event Action<Coin2D> Collected;
        public bool IsCollected { get; private set; }

        SpriteRenderer sr;
        Vector3 home;
        float phase, collectedAt;

        void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
            GetComponent<CircleCollider2D>().isTrigger = true;
            home = transform.localPosition;
            phase = (transform.position.x * .37f + transform.position.y * .21f) % 1f;
        }

        public void ResetCoin()
        {
            IsCollected = false;
            transform.localPosition = home;
            transform.localScale = Vector3.one;
            if (sr) sr.color = Color.white;
            GetComponent<Collider2D>().enabled = true;
            gameObject.SetActive(true);
        }

        void Update()
        {
            if (IsCollected)
            {
                float t = (Time.time - collectedAt) / .35f;
                transform.localPosition = home + Vector3.up * (t * .9f);
                if (sr) sr.color = new Color(1f, 1f, 1f, 1f - t);
                transform.localScale = Vector3.one * (1f + t * .4f);
                if (t >= 1f) gameObject.SetActive(false);
                return;
            }
            if (sr && frames != null && frames.Length > 0)
                sr.sprite = frames[Mathf.FloorToInt((Time.time + phase) * framesPerSecond) % frames.Length];
            transform.localPosition = home + Vector3.up * (Mathf.Sin((Time.time + phase) * 3f) * bobHeight);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (IsCollected) return;
            var life = other.GetComponentInParent<PlayerLife2D>();
            if (!life || life.IsDead || !life.GetComponent<Player>()) return;
            IsCollected = true; collectedAt = Time.time;
            home = transform.localPosition;
            GetComponent<Collider2D>().enabled = false;
            CoinBank.Add(value);
            if (heal > 0) life.Heal(heal);
            if (value >= 5) PlayerProgress.Gain(value >= 20 ? 25 : 8, PlayerProgress.XpKind.Treasure, value >= 20 ? "Bonus gem" : "Gem");
            Collected?.Invoke(this);
        }
    }
}
