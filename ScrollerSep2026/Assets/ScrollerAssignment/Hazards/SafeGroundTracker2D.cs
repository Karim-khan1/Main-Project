using UnityEngine;

namespace ScrollerAssignment
{

/// <summary>Remembers the last spot where the player stood squarely on solid ground that is not next to spikes.</summary>
[DisallowMultipleComponent]
public sealed class SafeGroundTracker2D : MonoBehaviour
{
    public LayerMask groundMask;
    public Vector2 LastSafePosition { get; private set; }
    public bool HasSafePosition { get; private set; }

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private PlayerLife2D life;
    private readonly Collider2D[] overlaps = new Collider2D[8];

    public static SafeGroundTracker2D Ensure(GameObject player)
    {
        var t = player.GetComponent<SafeGroundTracker2D>();
        if (t == null) t = player.AddComponent<SafeGroundTracker2D>();
        return t;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        life = GetComponent<PlayerLife2D>();
        if (groundMask.value == 0) groundMask = LayerMask.GetMask("Ground");
        if (body != null) { LastSafePosition = body.position; HasSafePosition = true; }
    }

    private void FixedUpdate()
    {
        if (body == null || bodyCollider == null || (life != null && life.IsDead)) return;
        if (Mathf.Abs(body.linearVelocity.y) > .05f) return;
        Bounds b = bodyCollider.bounds;
        float feet = b.min.y;
        // squarely on top of something: centre and both sides of the feet find ground just below
        for (int i = -1; i <= 1; i++)
        {
            Vector2 from = new Vector2(b.center.x + i * b.extents.x * .8f, feet + .05f);
            if (!Physics2D.Raycast(from, Vector2.down, .2f, groundMask)) return;
        }
        // ...and not standing in or right beside spikes
        var filter = new ContactFilter2D { useTriggers = true };
        filter.NoFilter();
        int n = Physics2D.OverlapBox(new Vector2(b.center.x, feet), new Vector2(b.size.x + 1.2f, .6f), 0f, filter, overlaps);
        for (int i = 0; i < n; i++)
            if (overlaps[i] != null && overlaps[i].GetComponentInParent<SpikeHazard2D>() != null) return;
        LastSafePosition = body.position;
        HasSafePosition = true;
    }

    public void ReturnToSafeGround()
    {
        if (!HasSafePosition || body == null) return;
        body.linearVelocity = Vector2.zero;
        body.position = LastSafePosition;
        transform.position = LastSafePosition;
    }
}

}
