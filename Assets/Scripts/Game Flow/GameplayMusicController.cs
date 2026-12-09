using UnityEngine;

/// <summary>
/// Controls gameplay background music volume independently
/// of the game's master volume.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class GameplayMusicController : MonoBehaviour
{
    #region Serialized Fields

    [Header("Audio References")]

    [Tooltip("AudioSource responsible for gameplay music.")]
    [SerializeField] private AudioSource musicAudioSource;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Locate the AudioSource if no reference is assigned.
        if (musicAudioSource == null)
        {
            musicAudioSource = GetComponent<AudioSource>();
        }

        ApplyMusicVolume();
    }

    private void Update()
    {
        // Update continues running while Time.timeScale is zero.
        // This allows volume adjustments during the pause menu.
        ApplyMusicVolume();
    }

    #endregion

    #region Music Settings

    /// <summary>
    /// Applies the player's saved gameplay music volume.
    /// </summary>
    private void ApplyMusicVolume()
    {
        if (musicAudioSource == null)
        {
            return;
        }

        float savedVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                OptionsMenu.GameplayMusicPreferenceKey,
                OptionsMenu.DefaultGameplayMusicVolume
            )
        );

        if (!Mathf.Approximately(
            musicAudioSource.volume,
            savedVolume))
        {
            musicAudioSource.volume = savedVolume;
        }
    }

    #endregion
}