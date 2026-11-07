using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class PlayerLifeUI : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private PlayerLife2D player;
    [Header("Health UI")]
    [SerializeField] private UnityEngine.UI.Image healthFill;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private HealthBar healthBar;
    [Header("Death UI")]
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private UnityEngine.UI.Button respawnButton;
    private PlayerLife2D subscribedPlayer;

    private void Awake()
    {
        if (healthBar == null) healthBar = GetComponent<HealthBar>();
        if (respawnButton != null) respawnButton.onClick.AddListener(OnRespawnClicked);
    }
    private void OnEnable() => Bind(player != null ? player : FindAnyObjectByType<PlayerLife2D>());
    private void Start() { if (player == null) Bind(FindAnyObjectByType<PlayerLife2D>()); }
    private void OnDisable() => Unsubscribe();
    private void OnDestroy() { if (respawnButton != null) respawnButton.onClick.RemoveListener(OnRespawnClicked); }

    public void Bind(PlayerLife2D source)
    {
        Unsubscribe();
        player = source;
        if (healthBar != null) healthBar.Configure(player, healthFill);
        if (Application.isPlaying && isActiveAndEnabled && player != null)
        {
            subscribedPlayer = player;
            player.HealthChanged += UpdateHealth;
            player.Died += ShowDeath;
            player.Respawned += HideDeath;
        }
        if (player != null)
        {
            UpdateHealth(player.CurrentHealth, player.MaxHealth);
            SetDeathPanelVisible(player.IsDead);
        }
    }
    private void Unsubscribe()
    {
        if (subscribedPlayer == null) return;
        subscribedPlayer.HealthChanged -= UpdateHealth;
        subscribedPlayer.Died -= ShowDeath;
        subscribedPlayer.Respawned -= HideDeath;
        subscribedPlayer = null;
    }
    private void UpdateHealth(int current, int maximum)
    {
        if (healthBar == null && healthFill != null) healthFill.fillAmount = maximum > 0 ? (float)current / maximum : 0f;
        if (healthText != null) healthText.text = $"{current} / {maximum}";
    }
    private void ShowDeath() => SetDeathPanelVisible(true);
    private void HideDeath() => SetDeathPanelVisible(false);
    private void SetDeathPanelVisible(bool visible)
    {
        if (deathPanel != null) deathPanel.SetActive(visible);
        if (visible && respawnButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(respawnButton.gameObject);
    }
    private void OnRespawnClicked() { if (player != null) player.Respawn(); }
}

