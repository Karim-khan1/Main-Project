
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameSettingsUI : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private Slider masterVolumeSlider;

    [Header("Display")]
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Toggle vSyncToggle;

    private readonly List<Vector2Int> availableResolutions =
        new List<Vector2Int>();

    private const string VolumeKey = "GS_MasterVolume";
    private const string FullscreenKey = "GS_Fullscreen";
    private const string QualityKey = "GS_Quality";
    private const string VSyncKey = "GS_VSync";
    private const string WidthKey = "GS_ResolutionWidth";
    private const string HeightKey = "GS_ResolutionHeight";

    private void Awake()
    {
        if (masterVolumeSlider == null ||
            fullscreenToggle == null ||
            qualityDropdown == null ||
            resolutionDropdown == null ||
            vSyncToggle == null)
        {
            Debug.LogError(
                "GameSettingsUI: Assign all UI controls in the Inspector.",
                this
            );

            enabled = false;
            return;
        }

        masterVolumeSlider.minValue = 0f;
        masterVolumeSlider.maxValue = 1f;
        masterVolumeSlider.wholeNumbers = false;

        SetupQualityOptions();
        SetupResolutionOptions();
        LoadSavedSettings();

        masterVolumeSlider.onValueChanged.AddListener(ChangeVolume);
        fullscreenToggle.onValueChanged.AddListener(ChangeFullscreen);
        qualityDropdown.onValueChanged.AddListener(ChangeQuality);
        resolutionDropdown.onValueChanged.AddListener(ChangeResolution);
        vSyncToggle.onValueChanged.AddListener(ChangeVSync);
    }

    private void SetupQualityOptions()
    {
        qualityDropdown.ClearOptions();

        List<string> options =
            new List<string>(QualitySettings.names);

        if (options.Count == 0)
            options.Add("Default");

        qualityDropdown.AddOptions(options);
    }

    private void SetupResolutionOptions()
    {
        availableResolutions.Clear();

        foreach (Resolution resolution in Screen.resolutions)
        {
            Vector2Int size = new Vector2Int(
                resolution.width,
                resolution.height
            );

            if (!availableResolutions.Contains(size))
                availableResolutions.Add(size);
        }

        Vector2Int current = new Vector2Int(
            Screen.width,
            Screen.height
        );

        if (!availableResolutions.Contains(current))
            availableResolutions.Add(current);

        List<string> labels = new List<string>();

        foreach (Vector2Int size in availableResolutions)
            labels.Add($"{size.x} x {size.y}");

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(labels);
    }

    private void LoadSavedSettings()
    {
        float volume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(VolumeKey, 1f)
        );

        masterVolumeSlider.SetValueWithoutNotify(volume);
        AudioListener.volume = volume;

        int quality = Mathf.Clamp(
            PlayerPrefs.GetInt(
                QualityKey,
                QualitySettings.GetQualityLevel()
            ),
            0,
            qualityDropdown.options.Count - 1
        );

        qualityDropdown.SetValueWithoutNotify(quality);

        if (QualitySettings.names.Length > 0)
            QualitySettings.SetQualityLevel(quality);

        bool fullscreen = PlayerPrefs.GetInt(
            FullscreenKey,
            Screen.fullScreen ? 1 : 0
        ) == 1;

        fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
        Screen.fullScreen = fullscreen;

        bool vSync = PlayerPrefs.GetInt(
            VSyncKey,
            QualitySettings.vSyncCount > 0 ? 1 : 0
        ) == 1;

        vSyncToggle.SetIsOnWithoutNotify(vSync);
        QualitySettings.vSyncCount = vSync ? 1 : 0;

        Vector2Int savedResolution = new Vector2Int(
            PlayerPrefs.GetInt(WidthKey, Screen.width),
            PlayerPrefs.GetInt(HeightKey, Screen.height)
        );

        int index = availableResolutions.IndexOf(savedResolution);

        if (index < 0)
            index = availableResolutions.IndexOf(
                new Vector2Int(Screen.width, Screen.height)
            );

        if (index < 0)
            index = 0;

        resolutionDropdown.SetValueWithoutNotify(index);

        if (PlayerPrefs.HasKey(WidthKey) &&
            PlayerPrefs.HasKey(HeightKey) &&
            availableResolutions.Contains(savedResolution))
        {
            Screen.SetResolution(
                savedResolution.x,
                savedResolution.y,
                fullscreen
            );
        }
    }

    private void ChangeVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
        PlayerPrefs.Save();
    }

    private void ChangeFullscreen(bool value)
    {
        Screen.fullScreen = value;
        PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ChangeQuality(int index)
    {
        if (QualitySettings.names.Length == 0)
            return;

        QualitySettings.SetQualityLevel(index);

        // Preserve the user's VSync choice.
        QualitySettings.vSyncCount =
            vSyncToggle.isOn ? 1 : 0;

        PlayerPrefs.SetInt(QualityKey, index);
        PlayerPrefs.Save();
    }

    private void ChangeResolution(int index)
    {
        if (index < 0 || index >= availableResolutions.Count)
            return;

        Vector2Int size = availableResolutions[index];

        Screen.SetResolution(
            size.x,
            size.y,
            Screen.fullScreen
        );

        PlayerPrefs.SetInt(WidthKey, size.x);
        PlayerPrefs.SetInt(HeightKey, size.y);
        PlayerPrefs.Save();
    }

    private void ChangeVSync(bool value)
    {
        QualitySettings.vSyncCount = value ? 1 : 0;

        PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        if (masterVolumeSlider != null)
            masterVolumeSlider.onValueChanged.RemoveListener(ChangeVolume);

        if (fullscreenToggle != null)
            fullscreenToggle.onValueChanged.RemoveListener(ChangeFullscreen);

        if (qualityDropdown != null)
            qualityDropdown.onValueChanged.RemoveListener(ChangeQuality);

        if (resolutionDropdown != null)
            resolutionDropdown.onValueChanged.RemoveListener(ChangeResolution);

        if (vSyncToggle != null)
            vSyncToggle.onValueChanged.RemoveListener(ChangeVSync);
    }
}
