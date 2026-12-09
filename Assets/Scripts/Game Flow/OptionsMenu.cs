using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the player's audio and look sensitivity settings.
/// Saves preferences between game sessions using PlayerPrefs.
/// </summary>
public class OptionsMenu : MonoBehaviour
{
    #region Serialized Fields

    [Header("Audio Settings")]

    [Tooltip("Slider used to adjust the game's master volume.")]
    [SerializeField] private Slider volumeSlider;

    [Header("Gameplay Music Settings")]

    [Tooltip("Slider used to adjust gameplay music volume.")]
    [SerializeField] private Slider gameplayMusicSlider;

    [Header("Sensitivity Settings")]

    [Tooltip("Slider used to adjust mouse and controller sensitivity.")]
    [SerializeField] private Slider sensitivitySlider;

    #endregion

    #region Settings Constants

    private const string VolumePreferenceKey = "MasterVolume";

    private const float DefaultVolume = 0.5f;

    public const string GameplayMusicPreferenceKey =
        "GameplayMusicVolume";

    public const float DefaultGameplayMusicVolume = 0.15f;

    #endregion

    #region Startup Settings

    /// <summary>
    /// Applies the saved master volume before the first scene loads.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeMasterVolume()
    {
        AudioListener.volume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                VolumePreferenceKey,
                DefaultVolume
            )
        );
    }

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Load saved settings before connecting slider events.
        LoadSettings();

        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.AddListener(
                SetMasterVolume
            );
        }

        if (gameplayMusicSlider != null)
        {
            gameplayMusicSlider.onValueChanged.AddListener(
                SetGameplayMusicVolume
            );
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.AddListener(
                SetLookSensitivity
            );
        }
    }

    private void OnEnable()
    {
        // Refresh settings whenever the Options menu opens.
        LoadSettings();
    }

    private void OnDestroy()
    {
        // Remove slider callbacks when leaving the scene.
        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveListener(
                SetMasterVolume
            );
        }

        if (gameplayMusicSlider != null)
        {
            gameplayMusicSlider.onValueChanged.RemoveListener(
                SetGameplayMusicVolume
            );
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveListener(
                SetLookSensitivity
            );
        }

        SaveSettings();
    }

    private void OnApplicationQuit()
    {
        SaveSettings();
    }

    #endregion

    #region Load Settings

    /// <summary>
    /// Loads saved preferences and updates the sliders.
    /// Uses default values when no preferences exist.
    /// </summary>
    private void LoadSettings()
    {
        float savedVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                VolumePreferenceKey,
                DefaultVolume
            )
        );

        float savedMusicVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                GameplayMusicPreferenceKey,
                DefaultGameplayMusicVolume
            )
        );

        float savedSensitivity = Mathf.Clamp(
            PlayerPrefs.GetFloat(
                PlayerLook.SensitivityPreferenceKey,
                PlayerLook.DefaultSensitivityMultiplier
            ),
            PlayerLook.MinSensitivityMultiplier,
            PlayerLook.MaxSensitivityMultiplier
        );

        // Apply the saved master volume globally.
        AudioListener.volume = savedVolume;

        // Update sliders without triggering their callbacks.
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(
                savedVolume
            );
        }

        if (gameplayMusicSlider != null)
        {
            gameplayMusicSlider.SetValueWithoutNotify(
                savedMusicVolume
            );
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.SetValueWithoutNotify(
                savedSensitivity
            );
        }
    }

    #endregion

    #region Audio Settings

    /// <summary>
    /// Adjusts the game's global audio volume.
    /// </summary>
    public void SetMasterVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);

        AudioListener.volume = volume;

        PlayerPrefs.SetFloat(
            VolumePreferenceKey,
            volume
        );
    }

    #endregion

    #region Gameplay Music Settings

    /// <summary>
    /// Stores the player's preferred gameplay music volume.
    /// GameplayMusicController applies this value.
    /// </summary>
    public void SetGameplayMusicVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);

        PlayerPrefs.SetFloat(
            GameplayMusicPreferenceKey,
            volume
        );
    }

    #endregion

    #region Sensitivity Settings

    /// <summary>
    /// Stores the player's preferred look sensitivity.
    /// PlayerLook applies this multiplier during gameplay.
    /// </summary>
    public void SetLookSensitivity(float sensitivity)
    {
        sensitivity = Mathf.Clamp(
            sensitivity,
            PlayerLook.MinSensitivityMultiplier,
            PlayerLook.MaxSensitivityMultiplier
        );

        PlayerPrefs.SetFloat(
            PlayerLook.SensitivityPreferenceKey,
            sensitivity
        );
    }

    #endregion

    #region Save Settings

    /// <summary>
    /// Writes the current preferences to persistent storage.
    /// </summary>
    public void SaveSettings()
    {
        PlayerPrefs.Save();
    }

    #endregion
}