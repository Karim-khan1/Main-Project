using UnityEngine;

namespace ScrollerAssignment
{

/// <summary>Floor spikes. Touching them costs 1 health and throws the player up and away.
/// With <see cref="returnToSafeGround"/> the player is also put back on the last solid ledge they stood on
/// (for long spike floors that cannot be climbed out of).</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class SpikeHazard2D : MonoBehaviour
{
    [Min(1)] public int damage = 1;
    public bool returnToSafeGround;
    [Min(0f)] public float returnDelay = .18f;

    private float returnAt = -1f;
    private PlayerLife2D pending;

    private void Reset()
    {
        var box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
    }

    private void Awake() => GetComponent<BoxCollider2D>().isTrigger = true;

    private void OnTriggerEnter2D(Collider2D other) => Touch(other);
    private void OnTriggerStay2D(Collider2D other) => Touch(other);

    private void Touch(Collider2D other)
    {
        if (Time.timeScale <= 0f || PauseMenuUI.IsAnyMenuOpen) return;
        PlayerLife2D life = other.GetComponentInParent<PlayerLife2D>();
        if (life == null || life.IsDead) return;
        if (returnToSafeGround) SafeGroundTracker2D.Ensure(life.gameObject);
        bool hurt = life.TryTakeDamage(damage);
        if (hurt && !life.IsDead)
        {
            Player controller = life.GetComponent<Player>();
            Vector2 source = new Vector2(transform.position.x, other.bounds.min.y - 1f);
            if (controller != null) controller.KnockBack(source);
            else if (life.TryGetComponent(out Rigidbody2D body)) body.linearVelocity = new Vector2(body.linearVelocity.x, 9f);
        }
        // Standing in a spike floor always sends you back to safe footing, even while still flashing from a hit.
        if (returnToSafeGround && !life.IsDead && returnAt < 0f)
        {
            pending = life;
            returnAt = Time.time + returnDelay;
        }
    }

    private void Update()
    {
        if (returnAt < 0f || Time.time < returnAt) return;
        returnAt = -1f;
        if (pending == null || pending.IsDead) { pending = null; return; }
        var tracker = pending.GetComponent<SafeGroundTracker2D>();
        if (tracker != null) tracker.ReturnToSafeGround();
        pending = null;
    }
}

}
