using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Door into (or out of) a bonus room. Press E while standing at it.</summary>
    public sealed class BonusDoor2D : Interactable2D
    {
        public BonusRoom2D room;
        public bool isExit;
        public SpriteRenderer marker;
        protected override string PromptText => isExit ? "E  Leave the bonus room"
            : (CoinBank.IsBonusClaimed(room ? room.bonusId : "") ? "E  Bonus room (prize claimed)" : "E  Enter the bonus room");
        protected override void Update()
        {
            base.Update();
            if (marker && !isExit && room) marker.color = CoinBank.IsBonusClaimed(room.bonusId) ? new Color(.75f, 1f, .8f) : Color.white;
        }
        public override void Use(PlayerLife2D player)
        {
            if (!room) return;
            if (isExit) room.Leave();
            else room.Enter(player, transform.position + Vector3.up * .2f);
        }
    }
}
