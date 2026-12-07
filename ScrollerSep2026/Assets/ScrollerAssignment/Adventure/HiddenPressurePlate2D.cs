using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// A pressure plate hidden in the floor. You cannot see it until your weight presses it down, then it clicks into
    /// view and, a heartbeat later, the linked fire spikes erupt.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class HiddenPressurePlate2D : MonoBehaviour
    {
        public SpriteRenderer plate; public FireSpikes2D[] spikes; public float fireDelay = .35f; public float rearm = 3.5f;
        float pressedAt = -10f; bool fired;
        void Awake() { GetComponent<BoxCollider2D>().isTrigger = true; if (plate) plate.color = new Color(1, 1, 1, 0); }
        void OnTriggerEnter2D(Collider2D c) { if (TrapUtil.PlayerOf(c) && Time.time - pressedAt > rearm) { pressedAt = Time.time; fired = false; } }
        void Update()
        {
            float since = Time.time - pressedAt;
            if (plate) { var col = plate.color; col.a = since < rearm ? 1f : Mathf.MoveTowards(col.a, .0f, Time.deltaTime * .5f); plate.color = col; plate.transform.localPosition = new Vector3(0, since < .25f ? -.06f : 0, 0); }
            if (!fired && since >= fireDelay && since < rearm) { fired = true; if (spikes != null) foreach (var s in spikes) if (s) s.Erupt(); }
        }
    }
}
