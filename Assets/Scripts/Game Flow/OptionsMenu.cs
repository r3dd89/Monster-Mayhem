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

    [Header("Sensitivity Settings")]

    [Tooltip("Slider used to adjust mouse and controller sensitivity.")]
    [SerializeField] private Slider sensitivitySlider;

    #endregion

    #region Settings Constants

    private const string VolumePreferenceKey = "MasterVolume";

    private const float DefaultVolume = 1f;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Load saved settings before connecting slider events.
        LoadSettings();

        // Connect the master volume slider.
        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.AddListener(
                SetMasterVolume
            );
        }

        // Connect the look sensitivity slider.
        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.AddListener(
                SetLookSensitivity
            );
        }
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

        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveListener(
                SetLookSensitivity
            );
        }

        // Save preferences before leaving the menu.
        SaveSettings();
    }

    private void OnApplicationQuit()
    {
        // Preserve settings when closing the application.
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
        // Load the saved master volume.
        float savedVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                VolumePreferenceKey,
                DefaultVolume
            )
        );

        // Load the saved look sensitivity multiplier.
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

        // Apply the volume immediately.
        AudioListener.volume = volume;

        // Store the player's selected volume.
        PlayerPrefs.SetFloat(
            VolumePreferenceKey,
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