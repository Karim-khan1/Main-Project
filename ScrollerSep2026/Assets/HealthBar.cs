using UnityEngine;

[DisallowMultipleComponent]
public class HealthBar : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Image healthFill;
    [SerializeField] private PlayerLife2D player;
    private PlayerLife2D subscribedPlayer;

    public PlayerLife2D Player => player;
    public UnityEngine.UI.Image FillImage => healthFill;

    private void OnEnable() => Bind(player != null ? player : FindAnyObjectByType<PlayerLife2D>());
    private void Start() { if (player == null) Bind(FindAnyObjectByType<PlayerLife2D>()); }
    private void OnDisable() => Unsubscribe();

    public void Configure(PlayerLife2D source, UnityEngine.UI.Image fill)
    {
        healthFill = fill;
        Bind(source);
    }

    public void Bind(PlayerLife2D source)
    {
        Unsubscribe();
        player = source;
        if (Application.isPlaying && isActiveAndEnabled && player != null)
        {
            subscribedPlayer = player;
            subscribedPlayer.HealthChanged += Refresh;
        }
        if (player != null) Refresh(player.CurrentHealth, player.MaxHealth);
    }

    private void Unsubscribe()
    {
        if (subscribedPlayer != null) subscribedPlayer.HealthChanged -= Refresh;
        subscribedPlayer = null;
    }

    public void Refresh(int current, int maximum)
    {
        if (healthFill != null) healthFill.fillAmount = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
    }

    // Preserve calls from the old demo component, but mutate only the player's health.
    public void TakeDamage(float damage) { if (player != null && damage > 0f) player.TakeDamage(Mathf.CeilToInt(damage)); }
    public void Heal(float amount) { if (player != null && amount > 0f) player.Heal(Mathf.CeilToInt(amount)); }
}

