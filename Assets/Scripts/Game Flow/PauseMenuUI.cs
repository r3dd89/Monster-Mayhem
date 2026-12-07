using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays the pause menu and handles Resume,
/// Options, Restart, and Main Menu buttons.
/// Keeps gameplay paused while adjusting settings.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    #region Serialized Fields

    [Header("Game References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PlayerPauseInput playerPauseInput;

    [Header("Pause Menu UI")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Options Menu UI")]

    [Tooltip("Panel containing the pause menu settings.")]
    [SerializeField] private GameObject optionsPanel;

    [Tooltip("Button used to open the Options panel.")]
    [SerializeField] private Button optionsButton;

    [Tooltip("Button used to return to the Pause panel.")]
    [SerializeField] private Button optionsBackButton;

    [Tooltip("Component responsible for saving game settings.")]
    [SerializeField] private OptionsMenu optionsMenu;

    #endregion

    #region Public Properties

    /// <summary>
    /// Indicates whether the pause Options panel is open.
    /// </summary>
    public bool IsOptionsOpen =>
        optionsPanel != null &&
        optionsPanel.activeInHierarchy;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Hide both panels when gameplay begins.
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }

        // Register the existing pause menu callbacks.
        if (resumeButton != null)
        {
            resumeButton.onClick.AddListener(
                OnResumeClicked
            );
        }

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(
                OnRestartClicked
            );
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(
                OnMainMenuClicked
            );
        }

        // Register the Options menu callbacks.
        if (optionsButton != null)
        {
            optionsButton.onClick.AddListener(
                OnOptionsClicked
            );
        }

        if (optionsBackButton != null)
        {
            optionsBackButton.onClick.AddListener(
                OnOptionsBackClicked
            );
        }
    }

    private void OnEnable()
    {
        // Listen for changes to the current game state.
        if (gameManager != null)
        {
            gameManager.GameStateChanged +=
                HandleGameStateChanged;
        }
    }

    private void Start()
    {
        // Synchronize the pause panels with the game state.
        if (gameManager != null)
        {
            HandleGameStateChanged(
                gameManager.CurrentState
            );
        }
    }

    private void OnDisable()
    {
        // Remove the game-state listener.
        if (gameManager != null)
        {
            gameManager.GameStateChanged -=
                HandleGameStateChanged;
        }
    }

    private void OnDestroy()
    {
        // Remove button callbacks when the scene closes.
        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveListener(
                OnResumeClicked
            );
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(
                OnRestartClicked
            );
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveListener(
                OnMainMenuClicked
            );
        }

        if (optionsButton != null)
        {
            optionsButton.onClick.RemoveListener(
                OnOptionsClicked
            );
        }

        if (optionsBackButton != null)
        {
            optionsBackButton.onClick.RemoveListener(
                OnOptionsBackClicked
            );
        }
    }

    #endregion

    #region Game State Handling

    /// <summary>
    /// Displays the Pause panel when gameplay is paused.
    /// Hides both panels when gameplay resumes or ends.
    /// </summary>
    private void HandleGameStateChanged(GameState newState)
    {
        // Close Options whenever the game state changes.
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }

        // Display the Pause panel only while paused.
        if (pausePanel != null)
        {
            pausePanel.SetActive(
                newState == GameState.Paused
            );
        }
    }

    #endregion

    #region Options Navigation

    /// <summary>
    /// Opens the Options panel without resuming gameplay.
    /// </summary>
    public void OnOptionsClicked()
    {
        // Options can only be opened while paused.
        if (gameManager == null ||
            gameManager.CurrentState != GameState.Paused ||
            pausePanel == null ||
            optionsPanel == null)
        {
            return;
        }

        // Switch between the two menu panels.
        pausePanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    /// <summary>
    /// Saves the selected settings and returns to
    /// the Pause panel without resuming gameplay.
    /// </summary>
    public void OnOptionsBackClicked()
    {
        if (gameManager == null ||
            gameManager.CurrentState != GameState.Paused ||
            pausePanel == null ||
            optionsPanel == null)
        {
            return;
        }

        // Save the player's selected settings.
        if (optionsMenu != null)
        {
            optionsMenu.SaveSettings();
        }

        // Return to the Pause panel.
        optionsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    #endregion

    #region Button Callbacks

    /// <summary>
    /// Resumes gameplay through the Player's pause controller.
    /// </summary>
    public void OnResumeClicked()
    {
        if (playerPauseInput == null)
        {
            return;
        }

        playerPauseInput.ResumeFromMenu();
    }

    /// <summary>
    /// Restarts the current gameplay scene.
    /// </summary>
    public void OnRestartClicked()
    {
        if (gameManager == null)
        {
            return;
        }

        gameManager.RestartGame();
    }

    /// <summary>
    /// Returns the player to the main menu scene.
    /// </summary>
    public void OnMainMenuClicked()
    {
        if (gameManager == null)
        {
            return;
        }

        gameManager.ReturnToMainMenu();
    }

    #endregion
}