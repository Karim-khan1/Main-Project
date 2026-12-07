using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Ice and snow: how the ground under the player grips. Ice (low traction) makes the player slide.</summary>
    public sealed class SurfaceTraction2D : MonoBehaviour
    {
        [Range(.02f, 1f)] public float traction = .12f;
        [Range(.3f, 1.5f)] public float speedMultiplier = 1f;
    }
}
