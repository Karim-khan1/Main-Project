using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>A potion on the ground. Press E to drink it: health is filled back up to full. One use.</summary>
    public sealed class HealthPotion2D : Interactable2D
    {
        public SpriteRenderer bottle;
        bool used; float usedAt; Vector3 home;
        protected override void Awake() { base.Awake(); if (bottle) home = bottle.transform.localPosition; }
        protected override bool CanUse => !used;
        protected override string PromptText => visitor && visitor.CurrentHealth >= visitor.MaxHealth ? "Health is already full" : "E  Drink the potion (full health)";
        public override void Use(PlayerLife2D player)
        {
            if (used || player.CurrentHealth >= player.MaxHealth) return;
            used = true; usedAt = Time.time;
            player.Heal(player.MaxHealth);
            PlayerProgress.Gain(5, PlayerProgress.XpKind.Treasure, "Potion found");
        }
        protected override void Update()
        {
            base.Update();
            if (!bottle) return;
            if (!used) { bottle.transform.localPosition = home + Vector3.up * Mathf.Sin(Time.time * 2.4f) * .06f; return; }
            float t = (Time.time - usedAt) / .5f;
            bottle.transform.localPosition = home + Vector3.up * t;
            bottle.color = new Color(1, 1, 1, 1 - t);
            if (t >= 1f) gameObject.SetActive(false);
        }
    }
}
