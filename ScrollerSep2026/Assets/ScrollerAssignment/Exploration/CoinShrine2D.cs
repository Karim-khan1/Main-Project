using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Spend coins here: E trades coins for one point of health.</summary>
    public sealed class CoinShrine2D : Interactable2D
    {
        [Min(1)] public int price = 10;
        [Min(1)] public int heal = 1;
        float flashUntil; string flash;
        protected override string PromptText => Time.time < flashUntil ? flash
            : (visitor && visitor.CurrentHealth >= visitor.MaxHealth ? $"Health is full  ({price} coins per heart)" : $"E  Spend {price} coins for a heart   (you have {CoinBank.Coins})");
        public override void Use(PlayerLife2D player)
        {
            if (player.CurrentHealth >= player.MaxHealth) return;
            if (CoinBank.TrySpend(price)) { player.Heal(heal); flash = "+1 heart!"; }
            else flash = $"Not enough coins ({CoinBank.Coins} / {price})";
            flashUntil = Time.time + 1.4f;
        }
    }
}
