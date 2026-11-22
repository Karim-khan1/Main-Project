using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Moves a background layer with the camera by a fraction, so distant layers drift slower.</summary>
    public sealed class ParallaxLayer2D : MonoBehaviour
    {
        [Tooltip("0 = stays put in the world, 1 = moves with the camera (looks infinitely far away).")]
        [Range(0f, 1f)] public float followX = .5f;
        [Range(0f, 1f)] public float followY = .3f;
        Transform cam; Vector3 start, camStart;
        void Start()
        {
            var c = Camera.main; if (!c) { enabled = false; return; }
            cam = c.transform; start = transform.position; camStart = cam.position;
        }
        void LateUpdate()
        {
            if (!cam) return;
            Vector3 d = cam.position - camStart;
            transform.position = new Vector3(start.x + d.x * followX, start.y + d.y * followY, start.z);
        }
    }
}
