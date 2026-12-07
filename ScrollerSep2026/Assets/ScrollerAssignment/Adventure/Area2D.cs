using System.Collections.Generic;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// One section of a big level (a hall, a cavern, the battlements...). The camera keeps to the section the
    /// player is in, so sections can sit far apart in the scene and be joined by doors, yet the level stays one
    /// continuous place. Outdoor sections switch on the sky.
    /// </summary>
    public sealed class Area2D : MonoBehaviour
    {
        public string title = "Area";
        public Rect bounds;
        public bool outdoors;
        public GameObject[] showWhenInside;
        static readonly List<Area2D> all = new List<Area2D>();
        public static IReadOnlyList<Area2D> All => all;
        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);
        public bool Contains(Vector2 p) => bounds.Contains(p);
        public static Area2D At(Vector2 p)
        {
            Area2D best = null;
            foreach (var a in all) if (a.Contains(p) && (best == null || a.bounds.width * a.bounds.height < best.bounds.width * best.bounds.height)) best = a;
            return best;
        }
        void OnDrawGizmos() { Gizmos.color = outdoors ? new Color(.4f, .7f, 1f, .5f) : new Color(1f, .8f, .3f, .4f); Gizmos.DrawWireCube(bounds.center, bounds.size); }
    }
}
