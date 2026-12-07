using TMPro;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Shows the coin purse in the corner, with a little pop when it changes.</summary>
    public sealed class CoinHUD : MonoBehaviour
    {
        public TMP_Text label;
        public RectTransform icon;
        float poppedAt = -10f;

        void OnEnable() { CoinBank.Changed += OnChanged; Show(CoinBank.Coins); }
        void OnDisable() => CoinBank.Changed -= OnChanged;
        void OnChanged(int c) { Show(c); poppedAt = Time.unscaledTime; }
        void Show(int c) { if (label) label.text = "x " + c; }

        void Update()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - poppedAt) / .25f);
            float s = 1f + .25f * Mathf.Sin(t * Mathf.PI);
            if (icon) icon.localScale = Vector3.one * s;
        }
    }
}
