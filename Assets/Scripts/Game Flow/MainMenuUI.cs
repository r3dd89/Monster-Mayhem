
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Manages the Monster Mayhem main menu.
/// Handles menu navigation, starting the game,
/// and quitting the application.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    #region Serialized Fields

    [Header("Scene Settings")]
    [SerializeField] private string gameplaySceneName = "MainArena";

    [Space(10)]
    [Header("Menu Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button howToPlayButton;
    [SerializeField] private Button howToPlayBackButton;

    [Space(10)]
    [Header("Menu Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private GameObject howToPlayPanel;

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

        // Display the main menu when the scene loads.
        ShowMainMenu();
    }

    private void OnDestroy()
    {
        // Remove button callbacks when the menu closes.
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(StartGame);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveListener(QuitGame);
        }
    }

    #endregion

    #region Menu Navigation

    /// <summary>
    /// Displays the main menu.
    /// </summary>
    public void ShowMainMenu()
    {
        // Check if the player is returning from How to Play.
        bool returningFromHowToPlay =
            howToPlayPanel != null &&
            howToPlayPanel.activeInHierarchy;

        ShowPanel(mainMenuPanel);

        // Restore controller selection when returning.
        if (returningFromHowToPlay)
        {
            SelectMenuButton(howToPlayButton);
        }
    }

    /// <summary>
    /// Displays the Options panel.
    /// </summary>
    public void ShowOptions()
    {
        ShowPanel(optionsPanel);
    }

    /// <summary>
    /// Displays the Controls panel.
    /// </summary>
    public void ShowControls()
    {
        ShowPanel(controlsPanel);
    }

    /// <summary>
    /// Displays the Credits panel.
    /// </summary>
    public void ShowCredits()
    {
        ShowPanel(creditsPanel);
    }

    /// <summary>
    /// Displays the How to Play panel.
    /// </summary>
    public void ShowHowToPlay()
    {
        ShowPanel(howToPlayPanel);

        // Select the Back button for controller navigation.
        SelectMenuButton(howToPlayBackButton);
    }

    /// <summary>
    /// Displays the selected panel while hiding
    /// all other menu panels.
    /// </summary>
    private void ShowPanel(GameObject selectedPanel)
    {
        // Prevent navigation to an unassigned panel.
        if (selectedPanel == null)
        {
            return;
        }

        SetPanelActive(
            mainMenuPanel,
            mainMenuPanel == selectedPanel
        );

        SetPanelActive(
            optionsPanel,
            optionsPanel == selectedPanel
        );

        SetPanelActive(
            controlsPanel,
            controlsPanel == selectedPanel
        );

        SetPanelActive(
            creditsPanel,
            creditsPanel == selectedPanel
        );

        SetPanelActive(
            howToPlayPanel,
            howToPlayPanel == selectedPanel
        );
    }

    /// <summary>
    /// Safely changes the active state of a menu panel.
    /// </summary>
    private void SetPanelActive(
        GameObject panel,
        bool isActive
    )
    {
        if (panel != null)
        {
            panel.SetActive(isActive);
        }
    }

    /// <summary>
    /// Selects a menu button for keyboard and
    /// controller navigation.
    /// </summary>
    private void SelectMenuButton(Button button)
    {
        if (button == null ||
            EventSystem.current == null ||
            !button.gameObject.activeInHierarchy ||
            !button.IsInteractable())
        {
            return;
        }

        EventSystem.current.SetSelectedGameObject(null);

        EventSystem.current.SetSelectedGameObject(
            button.gameObject
        );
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
