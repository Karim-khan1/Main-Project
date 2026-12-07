using System;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// Experience and levels, saved on this computer and carried between stages. Each level up raises the
    /// player's maximum health by one heart (and refills it). Clearing a stage for the first time is worth a
    /// full level up.
    /// </summary>
    public static class PlayerProgress
    {
        public enum XpKind { Combat, Explorer, Bonus, Treasure, StageClear }
        const string KLevel = "Scroller.Level", KXp = "Scroller.Xp";
        static int level = -1, xp = -1;

        public static event Action<int, XpKind, string> XpGained;   // amount, kind, reason
        public static event Action<int> LeveledUp;                   // new level
        public static event Action Changed;

        public static int Level { get { if (level < 0) level = Mathf.Max(1, PlayerPrefs.GetInt(KLevel, 1)); return level; } }
        public static int Xp { get { if (xp < 0) xp = PlayerPrefs.GetInt(KXp, 0); return xp; } }
        public static int XpToNext => 100 + 50 * (Level - 1);
        /// <summary>Extra hearts from levels: one per level above 1.</summary>
        public static int HealthBonus => Level - 1;

        public static void Gain(int amount, XpKind kind, string reason)
        {
            if (amount <= 0) return;
            xp = Xp + amount;
            XpGained?.Invoke(amount, kind, reason);
            while (xp >= XpToNext) { xp -= XpToNext; LevelUp(); }
            Save();
        }

        /// <summary>First clear of a stage: a full level, whatever the bar shows (progress on the bar is kept).</summary>
        public static bool CompleteStage(string stageId)
        {
            string key = "Scroller.Cleared." + stageId;
            if (PlayerPrefs.GetInt(key, 0) == 1) { Gain(40, XpKind.StageClear, "Stage cleared again"); return false; }
            PlayerPrefs.SetInt(key, 1);
            XpGained?.Invoke(XpToNext, XpKind.StageClear, "Stage clear!  Full level up");
            LevelUp();
            Save();
            return true;
        }

        static void LevelUp()
        {
            level = Level + 1;
            var life = UnityEngine.Object.FindAnyObjectByType<PlayerLife2D>();
            if (life && life.GetComponent<Player>()) life.RaiseMaxHealth(1, true);
            LeveledUp?.Invoke(level);
        }

        static void Save() { PlayerPrefs.SetInt(KLevel, Level); PlayerPrefs.SetInt(KXp, Xp); PlayerPrefs.Save(); Changed?.Invoke(); }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(KLevel); PlayerPrefs.DeleteKey(KXp); PlayerPrefs.DeleteKey("Scroller.Coins");
            level = xp = -1; Changed?.Invoke();
        }

        /// <summary>XP for a defeated enemy, by what kind of enemy it is.</summary>
        public static (int, string) EnemyReward(string enemyName)
        {
            string n = enemyName.ToLowerInvariant();
            if (n.Contains("spear")) return (30, "Skeleton spearman defeated");
            if (n.Contains("skeleton")) return (35, "Skeleton knight defeated");
            if (n.Contains("golem")) return (25, "Ice golem defeated");
            if (n.Contains("spider")) return (20, "Cave spider squashed");
            if (n.Contains("slime")) return (12, "Slime popped");
            return (15, "Enemy defeated");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { level = xp = -1; XpGained = null; LeveledUp = null; Changed = null; }
    }
}
