using System.Collections.Generic;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Keys picked up in this run of the level.</summary>
    public static class KeyRing
    {
        static readonly HashSet<string> keys = new HashSet<string>();
        public static bool Has(string id) => keys.Contains(id);
        public static void Add(string id) => keys.Add(id);
        public static string Name(string id) => id.Replace('_', ' ');
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void R() => keys.Clear();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => keys.Clear(); }
    }
}
