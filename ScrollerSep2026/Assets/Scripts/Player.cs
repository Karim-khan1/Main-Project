using System;
using System.Collections;
using UnityEngine;

public class Player : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator anim;
    private PlayerLife2D life;
    private Collider2D bodyCollider;
    public Vector2 PrePhysicsVelocity { get; private set; }
    public float PrePhysicsFeetY { get; private set; }
    public bool IsKnockedBack => isKnocked;

    [Header("Movement")]
    [SerializeField] private float moveSpeed;
    [SerializeField] private float jumpForce;
    [SerializeField] private float doubleJumpForce;
    private bool canDoubleJump;

    [Header("Buffer and Coyote jump")]
    [SerializeField] private float bufferJumpWindow = 0.25f;
    private float bufferJumpActivated = -1;
    [SerializeField] private float coyoteJumpWindow = 0.5f;
    private float coyoteJumpActivated = -1;

    [Header("Wall interactions")]
    [SerializeField] private float wallJumpDuration = 0.6f;
    [SerializeField] private Vector2 wallJumpForce;
    private bool isWallJumping;

    [Header("Knockback")]
    [SerializeField] private float knockBackDuration = 1;
    [SerializeField] private Vector2 knockBackPower;
    private bool isKnocked;

    [Header("Collision")]
    [SerializeField] private float groundCheckDistance;
    [SerializeField] private float wallCheckDistance;
    [SerializeField] private LayerMask whatIsGround;
    private bool isGrounded;
    // ice and snow (ScrollerAssignment.SurfaceTraction2D on the ground underfoot)
    public float Traction { get; private set; } = 1f;
    private float surfaceSpeed = 1f;
    private bool isAirborne;
    private bool isWallDetected;

    private float xInput;
    private float yInput;

    private bool facingRight = true;
    private int facingDir = 1;
#if UNITY_EDITOR
    private bool testInputEnabled;
    private float testX, testY;
    private bool testJump;
    public void SetTestInput(float horizontal, float vertical, bool jumpPressed)
    {
        testInputEnabled = true;
        testX = Mathf.Clamp(horizontal, -1f, 1f);
        testY = Mathf.Clamp(vertical, -1f, 1f);
        testJump |= jumpPressed;
    }
    public void ClearTestInput()
    {
        testInputEnabled = testJump = false;
        testX = testY = xInput = yInput = 0f;
    }
#endif

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
        life = GetComponent<PlayerLife2D>();
        bodyCollider = GetComponent<Collider2D>();
        PrePhysicsFeetY = bodyCollider != null ? bodyCollider.bounds.min.y : transform.position.y;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || PauseMenuUI.IsAnyMenuOpen || (life != null && life.IsDead))
        {
            xInput = yInput = 0f;
            return;
        }

        UpdateAirborneStatus();

        if (isKnocked)
            return;

        HandleInput();
        HandleWallSlide();
        HandleMovement();
        HandleFlip();
        HandleCollision();
        HandleAnimations();
    }

    private void OnEnable()
    {
        if (life == null) life = GetComponent<PlayerLife2D>();
        if (life != null) life.Respawned += ResetAfterRespawn;
    }

    private void OnDisable()
    {
        if (life != null) life.Respawned -= ResetAfterRespawn;
    }

    private void FixedUpdate()
    {
        if (rb == null) return;
        PrePhysicsVelocity = rb.linearVelocity;
        PrePhysicsFeetY = bodyCollider != null ? bodyCollider.bounds.min.y : transform.position.y;
    }

    private void ResetAfterRespawn()
    {
        StopAllCoroutines();
        isKnocked = isWallJumping = false;
        canDoubleJump = true;
        isAirborne = true;
        bufferJumpActivated = coyoteJumpActivated = float.NegativeInfinity;
        xInput = yInput = 0f;
    }

    public void KnockBack() => ApplyKnockBack(-facingDir);

    public void KnockBack(Vector2 damageSource)
    {
        ApplyKnockBack(transform.position.x >= damageSource.x ? 1f : -1f);
    }

    private void ApplyKnockBack(float direction)
    {
        if (isKnocked || rb == null || (life != null && life.IsDead)) return;
        StartCoroutine(KnockBackRoutine());
        if (anim != null) anim.SetTrigger("knockBack");
        rb.linearVelocity = new Vector2(Mathf.Abs(knockBackPower.x) * direction, Mathf.Max(0f, knockBackPower.y));
    }

    public void StompBounce(float minimumSpeed = 10.5f)
    {
        if (rb == null || (life != null && life.IsDead)) return;
        StopAllCoroutines();
        isKnocked = isWallJumping = false;
        canDoubleJump = true;
        isGrounded = false;
        isAirborne = true;
        bufferJumpActivated = coyoteJumpActivated = float.NegativeInfinity;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(minimumSpeed, jumpForce * .8f));
    }

    private void HandleWallSlide()
    {
        bool canWallSlide = isWallDetected && rb.linearVelocity.y < 0;
        float yModifier = yInput < 0 ? 1: .05f;

        if (canWallSlide == false)
            return;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * yModifier);
    }

    private void UpdateAirborneStatus()
    {
        if (isGrounded && isAirborne)
            HandleLanding();
        if (!isGrounded && !isAirborne)
            BecomeAirborne();
    }

    private void BecomeAirborne()
    {
        isAirborne = true;
        if (rb.linearVelocity.y < 0)
            ActivateCoyoteJump();
    }

    private void HandleLanding()
    {
        isAirborne = false;
        canDoubleJump = true;
        AttemptBufferJump();
    }

    private void HandleInput()
    {
#if UNITY_EDITOR
        if (testInputEnabled)
        {
            xInput = testX;
            yInput = testY;
            if (testJump) { testJump = false; JumpButton(); RequestBufferJump(); }
            return;
        }
#endif
        xInput = Input.GetAxisRaw("Horizontal");
        yInput = Input.GetAxisRaw("Vertical");

        if (Input.GetKeyDown(KeyCode.Space))
        {
            JumpButton();
            RequestBufferJump();
        }
    }

    private void RequestBufferJump()
    {
        if (isAirborne)
            bufferJumpActivated = Time.time;
    }

    private void AttemptBufferJump()
    {
        if (Time.time < bufferJumpActivated + bufferJumpWindow)
        {
            bufferJumpActivated = Time.time - 1;
            Jump();
        }
    }

    private void ActivateCoyoteJump() => coyoteJumpActivated = Time.time;

    private void CancelCoyoteJump() => coyoteJumpActivated = Time.time - 1;

    private void JumpButton()
    {
        bool coyoteJumpAvailable = Time.time < coyoteJumpActivated + coyoteJumpWindow;

        if (isGrounded || coyoteJumpAvailable)
            Jump();
        else if (isWallDetected && !isGrounded)
            WallJump();
        else if (canDoubleJump)
            DoubleJump();

        CancelCoyoteJump();
    }

    private void Jump() => rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

    private void DoubleJump()
    {
        isWallJumping = false;
        canDoubleJump = false;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, doubleJumpForce);
    }

    private void WallJump()
    {
        canDoubleJump = true;
        rb.linearVelocity = new Vector2(wallJumpForce.x * -facingDir, wallJumpForce.y);
        Flip();
        StopAllCoroutines();
        StartCoroutine(WallJumpRoutine());
    }

    private IEnumerator WallJumpRoutine()
    {
        isWallJumping = true;
        yield return new WaitForSeconds(wallJumpDuration);
        isWallJumping = false;
    }

    private IEnumerator KnockBackRoutine()
    {
        isKnocked = true;
        yield return new WaitForSeconds(knockBackDuration);
        isKnocked = false;
    }

    private void HandleCollision()
    {
        RaycastHit2D groundHit = Physics2D.Raycast(transform.position, Vector2.down, groundCheckDistance, whatIsGround);
        isGrounded = groundHit;
        if (isGrounded)
        {
            var surface = groundHit.collider.GetComponentInParent<ScrollerAssignment.SurfaceTraction2D>();
            Traction = surface != null ? surface.traction : 1f;
            surfaceSpeed = surface != null ? surface.speedMultiplier : 1f;
        }
        isWallDetected = Physics2D.Raycast(transform.position, Vector2.right * facingDir, wallCheckDistance, whatIsGround);
    }

    private void HandleAnimations()
    {
        if (anim == null) return;
        anim.SetFloat("xVelocity", rb.linearVelocity.x);
        anim.SetFloat("yVelocity", rb.linearVelocity.y);
        anim.SetBool("isGrounded", isGrounded);
        anim.SetBool("isWallDetected", isWallDetected);
    }

    private void HandleMovement()
    {
        if (isWallDetected)
            return;

        if (isWallJumping)
            return;

        float target = xInput * moveSpeed * surfaceSpeed;
        // on ice the feet slip: speed changes slowly, so the frog slides on after letting go
        float vx = !isGrounded || Traction >= .99f ? target
            : Mathf.MoveTowards(rb.linearVelocity.x, target, moveSpeed * Mathf.Lerp(.6f, 12f, Traction) * Time.deltaTime);
        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    private void HandleFlip()
    {
        if (xInput < 0 && facingRight || xInput > 0 && !facingRight)
            Flip();
    }

    private void Flip()
    {
        facingDir *= -1;
        transform.Rotate(0, 180, 0);
        facingRight = !facingRight;
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawLine(transform.position, new Vector2(transform.position.x, transform.position.y - groundCheckDistance));
        Gizmos.DrawLine(transform.position, new Vector2(transform.position.x + (wallCheckDistance * facingDir), transform.position.y));
    }

}
