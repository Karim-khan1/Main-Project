
using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameSaveUI : MonoBehaviour
{
    [Serializable]
    private class SaveData
    {
        public int version = 1;
        public string sceneName;
        public Vector3 playerPosition;
        public int currentHealth;
        public Vector3 checkpointPosition;
        public int progressCount;
    }

    [Header("Player")]
    [SerializeField] private PlayerLife2D player;

    [Header("Pause Menu")]
    [SerializeField] private PauseMenuUI pauseMenu;

    [Header("Save and Load Buttons")]
    [SerializeField] private Button saveButton;
    [SerializeField] private Button loadButton;

    [Header("Optional Status Text")]
    [SerializeField] private TMP_Text statusText;

    [Header("Demo Progress Counter")]
    [SerializeField, Min(0)]
    private int progressCount;

    private Transform loadedCheckpoint;

    private string SavePath =>
        Path.Combine(
            Application.persistentDataPath,
            "gameplay_save.json"
        );

    public int ProgressCount => progressCount;

    private void Awake()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerLife2D>();

        if (pauseMenu == null)
            pauseMenu = FindFirstObjectByType<PauseMenuUI>();

        if (saveButton != null)
            saveButton.onClick.AddListener(SaveGame);

        if (loadButton != null)
            loadButton.onClick.AddListener(LoadGame);

        if (statusText != null)
            statusText.text = "";
    }

    public void SaveGame()
    {
        if (player == null)
        {
            Report("Save failed: Player not assigned.", true);
            return;
        }

        if (player.IsDead)
        {
            Report("Cannot save while dead.", true);
            return;
        }

        Transform checkpoint = player.RespawnPoint;

        SaveData data = new SaveData
        {
            version = 1,

            sceneName = SceneManager
                .GetActiveScene().name,

            playerPosition = player.transform.position,

            currentHealth = player.CurrentHealth,

            checkpointPosition = checkpoint != null
                ? checkpoint.position
                : player.transform.position,

            progressCount = progressCount
        };

        try
        {
            string json = JsonUtility.ToJson(data, true);

            File.WriteAllText(SavePath, json);

            Report("Game Saved!");
        }
        catch (Exception exception)
        {
            Report("Save failed: " + exception.Message, true);
        }
    }

    public void LoadGame()
    {
        if (player == null)
        {
            Report("Load failed: Player not assigned.", true);
            return;
        }

        if (!File.Exists(SavePath))
        {
            Report("No saved game found.", true);
            return;
        }

        try
        {
            string json = File.ReadAllText(SavePath);

            SaveData data =
                JsonUtility.FromJson<SaveData>(json);

            if (data == null || data.version != 1)
            {
                Report("Save file is invalid or unsupported.", true);
                return;
            }

            string currentScene =
                SceneManager.GetActiveScene().name;

            if (data.sceneName != currentScene)
            {
                Report(
                    "Save belongs to scene: " + data.sceneName,
                    true
                );
                return;
            }

            if (loadedCheckpoint == null)
            {
                GameObject checkpointObject =
                    new GameObject("LoadedCheckpoint");

                loadedCheckpoint = checkpointObject.transform;
            }

            loadedCheckpoint.position = data.checkpointPosition;

            player.SetRespawnPoint(loadedCheckpoint);

            player.RestoreFromSave(
                data.currentHealth,
                data.playerPosition
            );

            progressCount = Mathf.Max(0, data.progressCount);

            Report(
                "Game Loaded! Progress: " + progressCount
            );

            // Resume gameplay after successful loading.
            if (pauseMenu != null)
                pauseMenu.ResumeGame();
        }
        catch (Exception exception)
        {
            Report("Load failed: " + exception.Message, true);
        }
    }

    public void AddProgress(int amount)
    {
        if (amount <= 0)
            return;

        progressCount += amount;

        Debug.Log("Progress: " + progressCount);
    }

    [ContextMenu("TEST - Add 1 Progress")]
    private void TestProgress()
    {
        if (Application.isPlaying)
            AddProgress(1);
    }

    private void Report(string message, bool isError = false)
    {
        if (statusText != null)
            statusText.text = message;

        if (isError)
            Debug.LogWarning("[Game Save] " + message);
        else
            Debug.Log("[Game Save] " + message);
    }

    private void OnDestroy()
    {
        if (saveButton != null)
            saveButton.onClick.RemoveListener(SaveGame);

        if (loadButton != null)
            loadButton.onClick.RemoveListener(LoadGame);
    }
}
