using System.Collections.Generic;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>A door to another door in the same level. Press E. Locked doors need a key.</summary>
    public sealed class AreaDoor2D : Interactable2D
    {
        public AreaDoor2D target;
        public string label = "Go through the door";
        public string keyId;
        public SpriteRenderer doorSprite;
        public Sprite openSprite, closedSprite;
        float openUntil;
        protected override string PromptText => !string.IsNullOrEmpty(keyId) && !KeyRing.Has(keyId) ? "Locked  -  find the " + KeyRing.Name(keyId) : "E  " + label;
        public override void Use(PlayerLife2D player)
        {
            if (!target) return;
            if (!string.IsNullOrEmpty(keyId) && !KeyRing.Has(keyId)) return;
            Vector3 p = target.transform.position + Vector3.up * .15f;
            var rb = player.GetComponent<Rigidbody2D>(); if (rb) { rb.position = p; rb.linearVelocity = Vector2.zero; }
            player.transform.position = p;
            openUntil = Time.time + .5f; target.openUntil = Time.time + .5f;
        }
        protected override void Update()
        {
            base.Update();
            if (doorSprite && openSprite && closedSprite) doorSprite.sprite = Time.time < openUntil || (visitor && !visitor.IsDead) ? openSprite : closedSprite;
        }
    }
}
