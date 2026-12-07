using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// A sky or far-off layer that stays behind the camera wherever it goes in a big level (even after doors),
    /// drifting slightly for depth. The sprite should be tiled at least three tiles wide.
    /// </summary>
    public sealed class SkyLayer2D : MonoBehaviour
    {
        [Range(0f, 1f)] public float parallax = .05f;
        public float tileWidth = 20f;
        public float yOffset;
        [Range(0f, 1f)] public float followY = 1f;
        public float baseY;
        Transform cam;
        void LateUpdate()
        {
            if (!cam) { var c = Camera.main; if (!c) return; cam = c.transform; }
            var p = cam.position;
            float ox = Mathf.Repeat(p.x * parallax, tileWidth);
            float y = Mathf.Lerp(baseY, p.y, followY) + yOffset;
            transform.position = new Vector3(p.x - ox, y, 0f);
        }
    }
}
