using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class PauseMenuUI : MonoBehaviour
{
    [Header("Pause Menu")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private UnityEngine.UI.Button resumeButton;
    [SerializeField] private UnityEngine.UI.Button restartButton;
    [SerializeField] private UnityEngine.UI.Button quitButton;
    [Header("Settings Menu")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private UnityEngine.UI.Button settingsButton;
    [SerializeField] private UnityEngine.UI.Button backButton;
    [Header("Player")]
    [SerializeField] private PlayerLife2D player;
    private bool isPaused;
    private bool settingsOpen;
    private float previousTimeScale = 1f;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private PlayerLife2D subscribedPlayer;
    private static PauseMenuUI activeMenu;
    public bool IsPaused => isPaused;
    public bool IsSettingsOpen => settingsOpen;
    public static bool IsAnyMenuOpen => activeMenu != null && activeMenu.isPaused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState() => activeMenu = null;

    private void Awake()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
        if (restartButton != null) restartButton.onClick.AddListener(RestartLevel);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (backButton != null) backButton.onClick.AddListener(CloseSettings);
    }
    private void OnEnable() => Bind(player != null ? player : FindAnyObjectByType<PlayerLife2D>());
    private void Start() { if (player == null) Bind(FindAnyObjectByType<PlayerLife2D>()); }

    public void Bind(PlayerLife2D source)
    {
        if (subscribedPlayer != null) subscribedPlayer.Died -= HandlePlayerDeath;
        subscribedPlayer = null;
        player = source;
        if (Application.isPlaying && isActiveAndEnabled && player != null)
        {
            subscribedPlayer = player;
            player.Died += HandlePlayerDeath;
        }
    }
    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (settingsOpen) CloseSettings();
        else if (isPaused) ResumeGame();
        else PauseGame();
    }
    public void PauseGame()
    {
        if (isPaused || pausePanel == null || (player != null && player.IsDead) || Time.timeScale <= 0f) return;
        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        isPaused = true;
        settingsOpen = false;
        activeMenu = this;
        if (settingsPanel != null) settingsPanel.SetActive(false);
        pausePanel.SetActive(true);
        Select(resumeButton);
    }
    public void ResumeGame()
    {
        if (!isPaused) return;
        isPaused = false;
        settingsOpen = false;
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        if (activeMenu == this) activeMenu = null;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
    public void OpenSettings()
    {
        if (!isPaused || settingsOpen || settingsPanel == null) return;
        settingsOpen = true;
        pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
        Select(backButton);
    }
    public void CloseSettings()
    {
        if (!settingsOpen) return;
        settingsOpen = false;
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(true);
        Select(settingsButton);
    }
    public void RestartLevel()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex < 0) { Debug.LogError("The current level is not in the Build Profile scene list.", this); return; }
        ResumeGame();
        SceneManager.LoadScene(scene.buildIndex);
    }
    public void QuitGame()
    {
        ResumeGame();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    private static void Select(UnityEngine.UI.Button button)
    {
        if (button != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
    private void HandlePlayerDeath() { if (isPaused) ResumeGame(); }
    private void OnDisable()
    {
        if (subscribedPlayer != null) subscribedPlayer.Died -= HandlePlayerDeath;
        subscribedPlayer = null;
        if (isPaused) ResumeGame();
        if (activeMenu == this) activeMenu = null;
    }
    private void OnDestroy()
    {
        if (resumeButton != null) resumeButton.onClick.RemoveListener(ResumeGame);
        if (restartButton != null) restartButton.onClick.RemoveListener(RestartLevel);
        if (quitButton != null) quitButton.onClick.RemoveListener(QuitGame);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
        if (backButton != null) backButton.onClick.RemoveListener(CloseSettings);
    }
}

