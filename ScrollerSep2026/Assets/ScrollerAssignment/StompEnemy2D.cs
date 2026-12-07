using System;
using UnityEngine;

namespace ScrollerAssignment
{

/// <summary>A platform-bound enemy. Only a descending top contact is a stomp.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class StompEnemy2D : MonoBehaviour
{
    [Header("Patrol")]
    public float leftLimit;
    public float rightLimit;
    [Min(0f)] public float speed = 1.1f;
    public bool startMovingRight = true;
    public LayerMask terrainMask = 1 << 3;

    [Header("Presentation")]
    public SpriteRenderer visual;
    public Sprite[] moveFrames;
    public Sprite[] hitFrames;
    public Color tint = Color.white;
    [Min(1f)] public float framesPerSecond = 10f;

    [Header("Combat")]
    [Min(.05f)] public float stompSeparationSeconds = .22f;
    [Min(1f)] public float bounceSpeed = 10.5f;
    [Min(1)] public int contactDamage = 1;

    public const int HitsToDefeat = 2;
    [Tooltip("Stomps needed to defeat it (armoured knights take more).")]
    [Min(1)] public int hitsNeeded = HitsToDefeat;
    public int RemainingHits { get; private set; } = HitsToDefeat;
    public bool IsDefeated => RemainingHits == 0;
    public event Action<StompEnemy2D> Defeated;
    public event Action<StompEnemy2D> Damaged;

    private Rigidbody2D body;
    private BoxCollider2D hitbox;
    private readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
    private float direction;
    private float stunnedUntil;
    private float lastHitAt = float.NegativeInfinity;
    private float nextStompAt;
    private float defeatedAt;
    private Rigidbody2D lastStomper;
    private bool awaitingSeparation;
    private Vector2 spawnPosition;
    private Vector3 visualScale;

    // Hooks for enemies with their own actions (e.g. a skeleton's sword swing): hold position, face a side,
    // and play another animation in place of the walk cycle. The stomp hit flash still takes priority.
    private Sprite[] actionFrames;
    private float actionStartedAt;
    private float actionFramesPerSecond;
    public float FacingDirection => direction;
    public bool WasHitRecently => Time.time - lastHitAt < .32f;
    public void HoldPosition(float seconds) => stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds);
    public void Face(float sign) { if (Mathf.Abs(sign) > .01f) direction = Mathf.Sign(sign); }
    public void PlayAction(Sprite[] frames, float fps) { actionFrames = frames; actionFramesPerSecond = Mathf.Max(1f, fps); actionStartedAt = Time.time; }
    public void StopAction() => actionFrames = null;

    public void Configure(SpriteRenderer renderer, Sprite[] moving, Sprite[] hit,
        float patrolLeft, float patrolRight, float patrolSpeed, Color bodyTint)
    {
        visual = renderer;
        moveFrames = moving;
        hitFrames = hit;
        leftLimit = Mathf.Min(patrolLeft, patrolRight);
        rightLimit = Mathf.Max(patrolLeft, patrolRight);
        speed = Mathf.Max(0f, patrolSpeed);
        tint = bodyTint;
        if (visual != null)
        {
            visualScale = visual.transform.localScale;
            visual.color = tint;
            if (moveFrames != null && moveFrames.Length > 0) visual.sprite = moveFrames[0];
        }
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<BoxCollider2D>();
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.useFullKinematicContacts = true;
        hitbox.isTrigger = false;
        spawnPosition = body.position;
        RemainingHits = Mathf.Max(1, hitsNeeded);
        direction = startMovingRight ? 1f : -1f;
        if (visual != null) visualScale = visual.transform.localScale;
    }

    private void FixedUpdate()
    {
        if (IsDefeated || Time.time < stunnedUntil || PauseMenuUI.IsAnyMenuOpen) return;
        float x = body.position.x;
        float low = Mathf.Min(leftLimit, rightLimit);
        float high = Mathf.Max(leftLimit, rightLimit);
        if (x <= low + .01f) direction = 1f;
        else if (x >= high - .01f) direction = -1f;
        Bounds bounds = hitbox.bounds;
        Vector2 ahead = new Vector2(direction > 0f ? bounds.max.x + .03f : bounds.min.x - .03f, bounds.center.y);
        if (Physics2D.Raycast(ahead, Vector2.right * direction, .10f, terrainMask)) direction *= -1f;
        x = Mathf.Clamp(x + direction * speed * Time.fixedDeltaTime, low, high);
        body.MovePosition(new Vector2(x, body.position.y));
    }

    private void Update()
    {
        if (visual == null || Time.timeScale <= 0f) return;
        bool hitShowing = Time.time - lastHitAt < .32f && hitFrames != null && hitFrames.Length > 0;
        if (!hitShowing && !IsDefeated && actionFrames != null && actionFrames.Length > 0)
        {
            int f = Mathf.FloorToInt(Mathf.Max(0f, Time.time - actionStartedAt) * actionFramesPerSecond);
            visual.sprite = actionFrames[Mathf.Min(f, actionFrames.Length - 1)];
        }
        else
        {
        Sprite[] frames = hitShowing ? hitFrames : moveFrames;
        if (frames != null && frames.Length > 0)
        {
            float elapsed = frames == hitFrames ? Time.time - lastHitAt : Time.time;
            visual.sprite = frames[Mathf.FloorToInt(Mathf.Max(0f, elapsed) * framesPerSecond) % frames.Length];
        }
        }
        visual.flipX = direction > 0f;
        if (IsDefeated)
        {
            float progress = Mathf.Clamp01((Time.time - defeatedAt) / .38f);
            visual.transform.localScale = visualScale * Mathf.Lerp(1f, .65f, progress);
            visual.color = new Color(tint.r, tint.g, tint.b, 1f - progress);
            if (progress >= 1f) gameObject.SetActive(false);
        }
        else
        {
            Color damagedTint = RemainingHits < Mathf.Max(1, hitsNeeded) ? Color.Lerp(tint, new Color(1f, .58f, .62f), .35f) : tint;
            visual.color = Time.time - lastHitAt < .12f ? Color.white : damagedTint;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision) => ResolveContact(collision);
    private void OnCollisionStay2D(Collision2D collision) => ResolveContact(collision);

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (lastStomper != null && collision.rigidbody == lastStomper) awaitingSeparation = false;
    }

    private void ResolveContact(Collision2D collision)
    {
        if (IsDefeated || Time.timeScale <= 0f || PauseMenuUI.IsAnyMenuOpen) return;
        PlayerLife2D life = collision.collider.GetComponentInParent<PlayerLife2D>();
        if (life == null || life.IsDead) return;
        Rigidbody2D playerBody = life.GetComponent<Rigidbody2D>();
        Collider2D playerCollider = life.GetComponent<Collider2D>();
        if (playerBody == null || playerCollider == null) return;

        Player controller = life.GetComponent<Player>();
        Bounds enemyBounds = hitbox.bounds;
        float downwardSpeed = controller != null ? controller.PrePhysicsVelocity.y : playerBody.linearVelocity.y;
        // Include this step's gravity when a fall begins immediately above the head.
        downwardSpeed += Physics2D.gravity.y * playerBody.gravityScale * Time.fixedDeltaTime;
        bool topContact = false;
        int count = collision.GetContacts(contacts);
        for (int i = 0; i < count; i++)
            if (contacts[i].point.y >= enemyBounds.max.y - .12f) topContact = true;
        float previousFeet = controller != null ? controller.PrePhysicsFeetY : playerCollider.bounds.min.y;
        bool fromAbove = playerCollider.bounds.center.y > enemyBounds.center.y && previousFeet >= enemyBounds.max.y - .12f;

        if (topContact && fromAbove && downwardSpeed < -.05f)
        {
            TryStomp(life);
            return;
        }
        // No contact damage is charged during the bounce out of an accepted stomp.
        if (lastStomper == playerBody && Time.time < nextStompAt) return;
        if (!life.TryTakeDamage(contactDamage)) return;
        if (controller != null) controller.KnockBack(transform.position);
        else playerBody.linearVelocity = new Vector2(playerBody.position.x >= body.position.x ? 5f : -5f, 7f);
    }

    /// <summary>Called for an already classified top contact; one hit per separated descent.</summary>
    public bool TryStomp(PlayerLife2D player)
    {
        if (player == null || player.IsDead || IsDefeated || Time.timeScale <= 0f || PauseMenuUI.IsAnyMenuOpen) return false;
        Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();
        if (playerBody == null || Time.time < nextStompAt || (lastStomper == playerBody && awaitingSeparation)) return false;
        lastStomper = playerBody;
        awaitingSeparation = true;
        nextStompAt = Time.time + Mathf.Max(.10f, stompSeparationSeconds);
        lastHitAt = Time.time;
        stunnedUntil = Time.time + .28f;
        RemainingHits = Mathf.Max(0, RemainingHits - 1);
        Player controller = player.GetComponent<Player>();
        if (controller != null) controller.StompBounce(bounceSpeed);
        else playerBody.linearVelocity = new Vector2(playerBody.linearVelocity.x, bounceSpeed);
        Damaged?.Invoke(this);
        if (RemainingHits == 0)
        {
            hitbox.enabled = false;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            defeatedAt = Time.time;
            Defeated?.Invoke(this);
        }
        return true;
    }

    public void ResetEnemy()
    {
        if (body == null) return;
        RemainingHits = Mathf.Max(1, hitsNeeded);
        nextStompAt = stunnedUntil = 0f;
        lastHitAt = float.NegativeInfinity;
        lastStomper = null;
        awaitingSeparation = false;
        direction = startMovingRight ? 1f : -1f;
        actionFrames = null;
        body.position = spawnPosition;
        body.simulated = true;
        hitbox.enabled = true;
        if (visual != null) { visual.transform.localScale = visualScale; visual.color = tint; }
        gameObject.SetActive(true);
    }
}

}

