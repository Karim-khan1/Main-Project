using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Lets loose a rolling snowball every few seconds.</summary>
    public sealed class SnowballSpawner2D : MonoBehaviour
    {
        public Snowball2D prefab; public float interval = 4.5f; public float direction = 1f; public float firstDelay = 1f; public float scale = 1f;
        float next;
        void Start() { next = Time.time + firstDelay; if (prefab) prefab.gameObject.SetActive(false); }
        void Update()
        {
            if (TrapUtil.Paused || !prefab || Time.time < next) return;
            next = Time.time + interval;
            var b = Instantiate(prefab, transform.position, Quaternion.identity); b.transform.localScale = Vector3.one * scale; b.gameObject.SetActive(true); b.Launch(direction);
        }
    }
}
