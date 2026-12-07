
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Manages the Monster Mayhem main menu.
/// Handles starting the game and quitting the application.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    #region Serialized Fields

    [Header("Scene Settings")]
    [SerializeField] private string gameplaySceneName = "SampleScene";

    [Space(10)]
    [Header("Menu Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button quitButton;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Restore normal game time when entering the menu.
        Time.timeScale = 1f;

        // Unlock the cursor for menu interaction.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Connect the Start Game button.
        if (startButton != null)
        {
            startButton.onClick.AddListener(StartGame);
        }

        // Connect the Quit Game button.
        if (quitButton != null)
        {
            quitButton.onClick.AddListener(QuitGame);
        }
    }

    private void OnDestroy()
    {
        // Remove the Start Game callback when the menu closes.
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(StartGame);
        }

        // Remove the Quit Game callback when the menu closes.
        if (quitButton != null)
        {
            quitButton.onClick.RemoveListener(QuitGame);
        }
    }

    #endregion

    #region Scene Management

    /// <summary>
    /// Starts a new game by loading the configured
    /// gameplay scene.
    /// </summary>
    public void StartGame()
    {
        // Verify that the scene is available for loading.
        if (!Application.CanStreamedLevelBeLoaded(gameplaySceneName))
        {
            Debug.LogError(
                "Gameplay scene is unavailable: " +
                gameplaySceneName
            );

            return;
        }

        // Ensure gameplay starts at normal speed.
        Time.timeScale = 1f;

        // Restore the FPS cursor configuration.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Load the gameplay scene.
        SceneManager.LoadScene(gameplaySceneName);
    }

    #endregion

    #region Application Management

    /// <summary>
    /// Closes Monster Mayhem when Quit Game is selected.
    /// Stops Play Mode when testing inside the Unity Editor.
    /// </summary>
    public void QuitGame()
    {
#if UNITY_EDITOR
        // Stop Play Mode when testing inside Unity.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // Close the standalone application.
        Application.Quit();
#endif
    }

    #endregion
}
