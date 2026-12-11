using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays the player's current armor through
/// a horizontal blue armor bar.
/// Updates automatically when armor changes.
/// </summary>
public class ArmorUI : MonoBehaviour
{
    #region Serialized Fields

    [Header("Player Reference")]
    [SerializeField]
    private PlayerHealth playerHealth;

    [Header("UI References")]
    [SerializeField]
    private Image armorBarFill;

    [SerializeField]
    private GameObject armorBackground;

    [Header("Display Settings")]
    [Tooltip("Hide the armor bar when armor is depleted.")]
    [SerializeField]
    private bool hideWhenEmpty = true;

    #endregion

    #region Unity Lifecycle Methods

    private void OnEnable()
    {
        if (playerHealth == null)
        {
            return;
        }

        // Subscribe to armor changes.
        playerHealth.ArmorChanged += UpdateArmorUI;
    }

    private void Start()
    {
        if (playerHealth == null)
        {
            return;
        }

        // Initialize the armor display.
        UpdateArmorUI(
            playerHealth.CurrentArmor,
            playerHealth.MaxArmor
        );
    }

    private void OnDisable()
    {
        if (playerHealth == null)
        {
            return;
        }

        // Remove the event subscription.
        playerHealth.ArmorChanged -= UpdateArmorUI;
    }

    #endregion

    #region Armor Display

    /// <summary>
    /// Updates the armor bar whenever armor
    /// is collected or damage is absorbed.
    /// </summary>
    private void UpdateArmorUI(
        float currentArmor,
        float maxArmor)
    {
        // Calculate the remaining armor percentage.
        float armorPercentage = maxArmor > 0f
            ? Mathf.Clamp01(currentArmor / maxArmor)
            : 0f;

        // Update the horizontal fill amount.
        if (armorBarFill != null)
        {
            armorBarFill.fillAmount = armorPercentage;
        }

        // Show or hide the armor bar.
        if (armorBackground != null)
        {
            armorBackground.SetActive(
                !hideWhenEmpty || currentArmor > 0f
            );
        }
    }

    #endregion
}