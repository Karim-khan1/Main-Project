using System;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// Upgrades bought in the shop, saved on this computer.
    /// Defense: each point takes 1 off every hit stronger than 1 (a knight's 3-damage swing becomes 2, then 1).
    /// Armour: a shield bar that soaks up hits before health is touched; refills at the start of each stage and at
    /// checkpoints.
    /// </summary>
    public static class PlayerStats
    {
        public const int MaxDefense = 3, MaxArmorCap = 6;
        const string KDef = "Scroller.Defense", KArm = "Scroller.ArmorMax";
        static int defense = -1, armorMax = -1, armor = -1;
        public static event Action Changed;

        public static int Defense { get { if (defense < 0) defense = PlayerPrefs.GetInt(KDef, 0); return defense; } }
        public static int ArmorMax { get { if (armorMax < 0) armorMax = PlayerPrefs.GetInt(KArm, 0); return armorMax; } }
        public static int Armor { get { if (armor < 0) armor = ArmorMax; return armor; } }

        public static void AddDefense() { defense = Mathf.Min(MaxDefense, Defense + 1); Save(); }
        public static void AddArmorSlot() { armorMax = Mathf.Min(MaxArmorCap, ArmorMax + 1); armor = Mathf.Min(armorMax, Armor + 1); Save(); }
        public static void RefillArmor() { armor = ArmorMax; Changed?.Invoke(); }

        /// <summary>Returns the damage that still reaches health after defense and armour.</summary>
        public static int Absorb(int damage)
        {
            if (damage <= 0) return 0;
            if (damage > 1) damage = Mathf.Max(1, damage - Defense);
            int soak = Mathf.Min(Armor, damage);
            if (soak > 0) { armor = Armor - soak; damage -= soak; Changed?.Invoke(); }
            return damage;
        }

        static void Save() { PlayerPrefs.SetInt(KDef, Defense); PlayerPrefs.SetInt(KArm, ArmorMax); PlayerPrefs.Save(); Changed?.Invoke(); }
        public static void ResetAll() { PlayerPrefs.DeleteKey(KDef); PlayerPrefs.DeleteKey(KArm); defense = armorMax = armor = -1; Changed?.Invoke(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { defense = armorMax = armor = -1; Changed = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => RefillArmor(); }
    }
}
