using System;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerLife2D : MonoBehaviour
{
    [Header("Player Health")]
    [SerializeField, Min(1)] private int maxHealth = 5;
    [SerializeField, Min(0f)] private float invulnerabilitySeconds = .85f;
    [Header("Respawn")]
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private bool freezePhysicsOnDeath = true;

    public int MaxHealth => Mathf.Max(1, maxHealth);
    public int CurrentHealth => initialized ? currentHealth : MaxHealth;
    public bool IsDead { get; private set; }
    public bool IsInvulnerable => !IsDead && Time.time < invulnerableUntil;
    public Transform RespawnPoint => respawnPoint;
    public event Action<int, int> HealthChanged;
    public event Action Died;
    public event Action Respawned;
    public event Action Damaged;

    private int currentHealth;
    private bool initialized;
    private Rigidbody2D rb;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private bool wasSimulatedBeforeDeath;
    private float invulnerableUntil;
    private SpriteRenderer[] sprites;
    private Color[] originalColors;
    private bool damageTint;

    private void Awake()
    {
        maxHealth = MaxHealth;
        // level-ups add hearts (ScrollerAssignment.PlayerProgress), carried from stage to stage
        if (GetComponent<Player>()) { baseMaxHealth = maxHealth; maxHealth += ScrollerAssignment.PlayerProgress.HealthBonus; }
        currentHealth = maxHealth;
        initialized = true;
        rb = GetComponent<Rigidbody2D>();
        originalPosition = transform.position;
        originalRotation = transform.rotation;
        sprites = GetComponentsInChildren<SpriteRenderer>(true);
        originalColors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) originalColors[i] = sprites[i].color;
    }

    private void Start() => HealthChanged?.Invoke(CurrentHealth, MaxHealth);

    public bool TryTakeDamage(int damage)
    {
        if (IsDead || damage <= 0 || IsInvulnerable || Time.timeScale <= 0f) return false;
        if (GetComponent<Player>())
        {
            // shop upgrades: defense softens heavy hits, armour plates soak hits before health
            damage = ScrollerAssignment.PlayerStats.Absorb(damage);
            if (damage <= 0) { invulnerableUntil = Time.time + invulnerabilitySeconds; Damaged?.Invoke(); return true; }
        }
        currentHealth = Mathf.Max(0, CurrentHealth - damage);
        invulnerableUntil = Time.time + invulnerabilitySeconds;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        Damaged?.Invoke();
        if (currentHealth == 0) Die();
        return true;
    }

    public void TakeDamage(int damage) => TryTakeDamage(damage);

    private int baseMaxHealth = -1;
    /// <summary>Raises the maximum health (a level up); optionally fills health to the new maximum.</summary>
    public void RaiseMaxHealth(int amount, bool refill)
    {
        if (amount <= 0) return;
        maxHealth = MaxHealth + amount;
        if (refill && !IsDead) currentHealth = maxHealth;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        currentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    public void Kill()
    {
        if (IsDead) return;
        currentHealth = 0;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        Die();
    }

    private void Die()
    {
        IsDead = true;
        invulnerableUntil = 0f;
        SetDamageTint(false);
        if (rb != null && freezePhysicsOnDeath)
        {
            wasSimulatedBeforeDeath = rb.simulated;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = false;
        }
        Died?.Invoke();
    }

    public void Respawn()
    {
        if (!IsDead) return;
        Vector3 position = respawnPoint != null ? respawnPoint.position : originalPosition;
        Quaternion rotation = respawnPoint != null ? respawnPoint.rotation : originalRotation;
        RestoreBody(position, rotation);
        currentHealth = MaxHealth;
        IsDead = false;
        invulnerableUntil = Time.time + invulnerabilitySeconds;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        Respawned?.Invoke();
    }

    public void RestoreFromSave(int savedHealth, Vector3 savedPosition)
    {
        RestoreBody(savedPosition, transform.rotation);
        currentHealth = Mathf.Clamp(savedHealth, 1, MaxHealth);
        IsDead = false;
        invulnerableUntil = Time.time + invulnerabilitySeconds;
        SetDamageTint(false);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        Respawned?.Invoke();
    }

    private void RestoreBody(Vector3 position, Quaternion rotation)
    {
        if (rb == null)
        {
            transform.SetPositionAndRotation(position, rotation);
            return;
        }
        bool simulation = IsDead && freezePhysicsOnDeath ? wasSimulatedBeforeDeath : rb.simulated;
        rb.simulated = false;
        transform.SetPositionAndRotation(position, rotation);
        rb.position = position;
        rb.rotation = rotation.eulerAngles.z;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.simulated = simulation;
    }

    public void SetRespawnPoint(Transform newPoint)
    {
        if (newPoint != null) respawnPoint = newPoint;
    }

    private void Update()
    {
        SetDamageTint(IsInvulnerable && Mathf.FloorToInt(Time.time * 16f) % 2 == 0);
    }

    private void SetDamageTint(bool bright)
    {
        if (bright == damageTint || sprites == null) return;
        damageTint = bright;
        for (int i = 0; i < sprites.Length; i++)
            if (sprites[i]) sprites[i].color = bright
                ? Color.Lerp(originalColors[i], new Color(1f, .48f, .48f, originalColors[i].a), .6f)
                : originalColors[i];
    }

    private void OnDisable() => SetDamageTint(false);
}
