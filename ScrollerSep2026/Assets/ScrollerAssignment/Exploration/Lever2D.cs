using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Pull with E to raise the castle gate it is linked to. Stays pulled.</summary>
    public sealed class Lever2D : Interactable2D
    {
        public CastleGate2D gate;
        public SpriteRenderer handle;
        public Sprite upSprite, downSprite;
        public bool IsPulled { get; private set; }
        protected override bool CanUse => !IsPulled;
        protected override string PromptText => "E  Pull the lever";
        protected override void Awake() { base.Awake(); if (handle && upSprite) handle.sprite = upSprite; }
        public override void Use(PlayerLife2D player)
        {
            if (IsPulled) return;
            IsPulled = true;
            if (handle && downSprite) handle.sprite = downSprite;
            if (gate) gate.Open();
        }
    }
}
