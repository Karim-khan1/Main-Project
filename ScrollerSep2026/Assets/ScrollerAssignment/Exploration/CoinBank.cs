using System;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// The player's coin purse. Coins carry over between levels and are saved on this computer, so they can be
    /// spent later (coin shrines). Bonus rooms remember whether their prize has been claimed.
    /// </summary>
    public static class CoinBank
    {
        const string Key = "Scroller.Coins";
        static int coins = -1;
        public static event Action<int> Changed;

        public static int Coins { get { if (coins < 0) coins = PlayerPrefs.GetInt(Key, 0); return coins; } }

        public static void Add(int amount)
        {
            if (amount <= 0) return;
            coins = Mathf.Min(99999, Coins + amount);
            PlayerPrefs.SetInt(Key, coins);
            Changed?.Invoke(coins);
        }

        public static bool TrySpend(int amount)
        {
            if (amount <= 0 || Coins < amount) return false;
            coins = Coins - amount;
            PlayerPrefs.SetInt(Key, coins);
            Changed?.Invoke(coins);
            return true;
        }

        public static bool IsBonusClaimed(string id) => PlayerPrefs.GetInt("Scroller.Bonus." + id, 0) == 1;
        public static void ClaimBonus(string id) { PlayerPrefs.SetInt("Scroller.Bonus." + id, 1); PlayerPrefs.Save(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { coins = -1; Changed = null; }
    }
}
