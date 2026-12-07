using TMPro;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// A hidden nook. The rock (or wall) sprites that cover it fade away once the player steps inside, and stay
    /// see-through afterwards so the nook can be found again. Shows a short "Secret found" message the first time.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class SecretArea2D : MonoBehaviour
    {
        public SpriteRenderer[] covers;
        [Range(0f, 1f)] public float revealedAlpha = .18f;
        public string message = "Secret found!";
        public TMP_Text toast;
        bool found, inside;
        float alpha = 1f, toastUntil;

        void Awake() { GetComponent<BoxCollider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D other)
        {
            var life = other.GetComponentInParent<PlayerLife2D>();
            if (!life || !life.GetComponent<Player>()) return;
            inside = true;
            if (!found)
            {
                found = true;
                PlayerProgress.Gain(20, PlayerProgress.XpKind.Explorer, "Hidden nook found");
                if (toast) { toast.text = message; toast.gameObject.SetActive(true); toastUntil = Time.time + 2.2f; }
            }
        }
        void OnTriggerExit2D(Collider2D other)
        {
            var life = other.GetComponentInParent<PlayerLife2D>();
            if (life && life.GetComponent<Player>()) inside = false;
        }

        void Update()
        {
            float target = inside ? revealedAlpha : (found ? .55f : 1f);
            alpha = Mathf.MoveTowards(alpha, target, Time.deltaTime * 3f);
            if (covers != null)
                foreach (var c in covers) if (c) { var col = c.color; col.a = alpha; c.color = col; }
            if (toast && toast.gameObject.activeSelf && Time.time > toastUntil && toastUntil > 0) { toast.gameObject.SetActive(false); toastUntil = 0; }
        }
    }
}
