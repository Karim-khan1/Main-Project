using System;
using UnityEngine;

namespace ScrollerAssignment
{

/// <summary>The exit opens only when every explicitly assigned enemy has been defeated.</summary>
[DisallowMultipleComponent]
public sealed class EnemyEncounter2D : MonoBehaviour
{
    [SerializeField] private StompEnemy2D[] enemies = Array.Empty<StompEnemy2D>();
    public int TotalCount => enemies != null ? enemies.Length : 0;
    public int RemainingCount { get; private set; }
    public bool IsCleared => TotalCount > 0 && RemainingCount == 0;
    public event Action<int, int> CountChanged;
    public event Action Cleared;
    private bool clearAnnounced;

    public void Configure(StompEnemy2D[] assignedEnemies)
    {
        Unsubscribe();
        enemies = assignedEnemies ?? Array.Empty<StompEnemy2D>();
        if (isActiveAndEnabled) Subscribe();
        RefreshCount();
    }

    private void OnEnable() { Subscribe(); RefreshCount(); }
    private void OnDisable() => Unsubscribe();

    private void Subscribe()
    {
        if (enemies == null) return;
        foreach (StompEnemy2D enemy in enemies)
            if (enemy != null) { enemy.Defeated -= OnDefeated; enemy.Defeated += OnDefeated; }
    }

    private void Unsubscribe()
    {
        if (enemies == null) return;
        foreach (StompEnemy2D enemy in enemies)
            if (enemy != null) enemy.Defeated -= OnDefeated;
    }

    private void OnDefeated(StompEnemy2D enemy) => RefreshCount();

    public void RefreshCount()
    {
        int remaining = 0;
        if (enemies != null)
            foreach (StompEnemy2D enemy in enemies)
                // A missing reference never silently unlocks an encounter.
                if (enemy == null || !enemy.IsDefeated) remaining++;
        RemainingCount = remaining;
        CountChanged?.Invoke(RemainingCount, TotalCount);
        if (!IsCleared) clearAnnounced = false;
        else if (!clearAnnounced) { clearAnnounced = true; Cleared?.Invoke(); }
    }

    public void ResetEncounter()
    {
        if (enemies != null)
            foreach (StompEnemy2D enemy in enemies) if (enemy != null) enemy.ResetEnemy();
        clearAnnounced = false;
        RefreshCount();
    }
}

}

