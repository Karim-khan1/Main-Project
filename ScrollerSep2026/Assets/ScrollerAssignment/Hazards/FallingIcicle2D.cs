using UnityEngine;

namespace ScrollerAssignment
{

/// <summary>An icicle that hangs from the ceiling, now and then shakes loose, drops, and shatters on whatever it hits,
/// then grows back. Hitting the player costs 1 health.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
public sealed class FallingIcicle2D : MonoBehaviour
{
    public SpriteRenderer visual;
    [Min(1)] public int damage = 1;
    public Vector2 waitRange = new Vector2(2.5f, 7f);
    [Min(0f)] public float shakeSeconds = .7f;
    [Min(1f)] public float gravity = 30f;
    [Min(.1f)] public float regrowSeconds = 1.2f;
    public LayerMask groundMask;
    public float firstDelay = -1f;   // < 0: random

    enum State { Hanging, Shaking, Falling, Shattering, Regrowing }
    State state;
    float timer, speed;
    Vector3 home, visualHome, visualScale;
    Color tint;
    BoxCollider2D hitbox;
    Rigidbody2D body;

    private void Awake()
    {
        hitbox = GetComponent<BoxCollider2D>();
        hitbox.isTrigger = true;
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        if (groundMask.value == 0) groundMask = LayerMask.GetMask("Ground");
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        home = transform.position;
        if (visual != null) { visualHome = visual.transform.localPosition; visualScale = visual.transform.localScale; tint = visual.color; }
        state = State.Hanging;
        timer = firstDelay >= 0f ? firstDelay : Random.Range(waitRange.x * .3f, waitRange.y);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || PauseMenuUI.IsAnyMenuOpen) return;
        float dt = Time.deltaTime;
        switch (state)
        {
            case State.Hanging:
                timer -= dt;
                if (timer <= 0f) { state = State.Shaking; timer = shakeSeconds; }
                break;
            case State.Shaking:
                timer -= dt;
                if (visual != null)
                {
                    float wobble = Mathf.Sin(Time.time * 60f) * .05f;
                    visual.transform.localPosition = visualHome + new Vector3(wobble, 0, 0);
                    visual.color = Color.Lerp(tint, Color.white, .5f + .5f * Mathf.Sin(Time.time * 30f));
                }
                if (timer <= 0f)
                {
                    if (visual != null) { visual.transform.localPosition = visualHome; visual.color = tint; }
                    state = State.Falling; speed = 0f;
                }
                break;
            case State.Falling:
                speed += gravity * dt;
                float step = speed * dt;
                Bounds b = hitbox.bounds;
                // stop on the first solid thing below the tip
                RaycastHit2D hit = Physics2D.BoxCast(new Vector2(b.center.x, b.min.y + .05f), new Vector2(b.size.x * .6f, .1f), 0f, Vector2.down, step, groundMask);
                if (hit.collider != null)
                {
                    transform.position += Vector3.down * Mathf.Max(0f, hit.distance);
                    Shatter();
                }
                else
                {
                    transform.position += Vector3.down * step;
                    if (transform.position.y < home.y - 40f) Shatter();
                }
                break;
            case State.Shattering:
                timer -= dt;
                if (visual != null)
                {
                    float p = 1f - Mathf.Clamp01(timer / .25f);
                    visual.transform.localScale = new Vector3(visualScale.x * (1f + p * .8f), visualScale.y * (1f - p * .8f), 1f);
                    visual.color = new Color(tint.r, tint.g, tint.b, 1f - p);
                }
                if (timer <= 0f)
                {
                    transform.position = home;
                    state = State.Regrowing; timer = regrowSeconds;
                    if (visual != null) visual.transform.localScale = new Vector3(visualScale.x, 0f, 1f);
                }
                break;
            case State.Regrowing:
                timer -= dt;
                if (visual != null)
                {
                    float p = 1f - Mathf.Clamp01(timer / regrowSeconds);
                    visual.transform.localScale = new Vector3(visualScale.x, visualScale.y * p, 1f);
                    visual.color = tint;
                }
                if (timer <= 0f)
                {
                    if (visual != null) visual.transform.localScale = visualScale;
                    state = State.Hanging; timer = Random.Range(waitRange.x, waitRange.y);
                }
                break;
        }
    }

    private void Shatter()
    {
        state = State.Shattering;
        timer = .25f;
    }

    private void OnTriggerEnter2D(Collider2D other) => Touch(other);
    private void OnTriggerStay2D(Collider2D other) => Touch(other);

    private void Touch(Collider2D other)
    {
        if (state != State.Falling || Time.timeScale <= 0f || PauseMenuUI.IsAnyMenuOpen) return;
        PlayerLife2D life = other.GetComponentInParent<PlayerLife2D>();
        if (life == null || life.IsDead) return;
        if (life.TryTakeDamage(damage) && !life.IsDead)
        {
            Player controller = life.GetComponent<Player>();
            if (controller != null) controller.KnockBack(transform.position);
        }
        Shatter();
    }
}

}
