using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Automatically selects a default UI element whenever
/// a menu panel becomes active.
/// Supports buttons, sliders, keyboard, and controller navigation.
/// </summary>
public class MenuFocus : MonoBehaviour
{
    #region Serialized Fields

    [Header("Menu Navigation")]

    [Tooltip("The first UI element selected when the menu opens.")]
    [SerializeField] private Selectable firstSelectedButton;

    #endregion

    #region Unity Lifecycle Methods

    private void OnEnable()
    {
        // Wait one frame for the menu and UI system
        // to finish enabling before selecting an element.
        StartCoroutine(SelectFirstElement());
    }

    #endregion

    #region Menu Selection

    /// <summary>
    /// Sets the initial selected UI element for this menu.
    /// </summary>
    private IEnumerator SelectFirstElement()
    {
        // Frame-based waiting also works while
        // gameplay is paused with Time.timeScale = 0.
        yield return null;

        // Ignore missing or unavailable UI elements.
        if (firstSelectedButton == null ||
            !firstSelectedButton.IsActive() ||
            !firstSelectedButton.interactable)
        {
            yield break;
        }

        // Find the active Unity UI EventSystem.
        EventSystem eventSystem = EventSystem.current;

        if (eventSystem == null)
        {
            yield break;
        }

        // Clear any selection left from a previous menu.
        eventSystem.SetSelectedGameObject(null);

        // Select the configured UI element.
        eventSystem.SetSelectedGameObject(
            firstSelectedButton.gameObject
        );
    }

    #endregion
}