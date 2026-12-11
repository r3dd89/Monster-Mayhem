
using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Manages player health, armor, incoming damage,
/// healing, armor restoration, and death.
/// Notifies the HUD when health or armor changes
/// and disables player controls when health reaches zero.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    #region Serialized Fields

    [Header("Health Settings")]
    [SerializeField, Min(1f)]
    private float maxHealth = 100f;

    [Header("Armor Settings")]
    [SerializeField, Min(1f)]
    private float maxArmor = 100f;

    [SerializeField, Min(0f)]
    private float startingArmor = 0f;

    #endregion

    #region Private Fields

    private float currentHealth;
    private float currentArmor;
    private bool isDead;

    #endregion

    #region Public Properties

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    public float CurrentArmor => currentArmor;
    public float MaxArmor => maxArmor;

    public bool IsDead => isDead;
    public bool HasArmor => currentArmor > 0f;

    #endregion

    #region Events

    /// <summary>
    /// Notifies listeners when the player's health changes.
    /// Provides the current health and maximum health.
    /// </summary>
    public event Action<float, float> HealthChanged;

    /// <summary>
    /// Notifies listeners when the player's armor changes.
    /// Provides the current armor and maximum armor.
    /// </summary>
    public event Action<float, float> ArmorChanged;

    /// <summary>
    /// Notifies listeners when the player receives damage,
    /// including damage absorbed entirely by armor.
    /// </summary>
    public event Action<float> DamageReceived;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Initialize the player's health and armor.
        currentHealth = maxHealth;

        currentArmor = Mathf.Clamp(
            startingArmor,
            0f,
            maxArmor
        );

        isDead = false;
    }

    #endregion

    #region Damage Handling

    /// <summary>
    /// Applies incoming damage to armor first.
    /// Any remaining damage is applied to health.
    /// Additional damage is ignored after death.
    /// </summary>
    /// <param name="damageAmount">
    /// Amount of incoming damage.
    /// </param>
    public void TakeDamage(float damageAmount)
    {
        // Ignore damage if the player is dead
        // or the damage amount is invalid.
        if (isDead || damageAmount <= 0f)
        {
            return;
        }

        float remainingDamage = damageAmount;

        // Armor absorbs incoming damage before health.
        if (currentArmor > 0f)
        {
            float absorbedDamage = Mathf.Min(
                currentArmor,
                remainingDamage
            );

            currentArmor = Mathf.Max(
                currentArmor - absorbedDamage,
                0f
            );

            remainingDamage -= absorbedDamage;

            // Update the armor HUD.
            NotifyArmorChanged();
        }

        // Apply any damage that armor could not absorb.
        if (remainingDamage > 0f)
        {
            currentHealth = Mathf.Max(
                currentHealth - remainingDamage,
                0f
            );

            // Update the health HUD.
            NotifyHealthChanged();
        }

        // Notify damage feedback systems even when
        // armor absorbs all incoming damage.
        DamageReceived?.Invoke(damageAmount);

        // Trigger death when health is depleted.
        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    #endregion

    #region Healing

    /// <summary>
    /// Restores player health without exceeding maximum health.
    /// Dead players cannot be healed by regular health pickups.
    /// </summary>
    /// <param name="healingAmount">
    /// Amount of health to restore.
    /// </param>
    public void Heal(float healingAmount)
    {
        // Prevent invalid healing and healing after death.
        if (isDead || healingAmount <= 0f)
        {
            return;
        }

        // Restore health without exceeding the maximum.
        currentHealth = Mathf.Min(
            currentHealth + healingAmount,
            maxHealth
        );

        // Update the health bar and numerical display.
        NotifyHealthChanged();
    }

    #endregion

    #region Armor Restoration

    /// <summary>
    /// Restores player armor without exceeding maximum armor.
    /// Dead players cannot collect armor pickups.
    /// </summary>
    /// <param name="armorAmount">
    /// Amount of armor to restore.
    /// </param>
    public void AddArmor(float armorAmount)
    {
        // Prevent invalid armor restoration and
        // armor collection after death.
        if (isDead || armorAmount <= 0f)
        {
            return;
        }

        // Restore armor without exceeding the maximum.
        currentArmor = Mathf.Min(
            currentArmor + armorAmount,
            maxArmor
        );

        // Update the armor bar and numerical display.
        NotifyArmorChanged();
    }

    #endregion

    #region Health Events

    /// <summary>
    /// Notifies subscribed HUD components
    /// that the player's health has changed.
    /// </summary>
    private void NotifyHealthChanged()
    {
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    #endregion

    #region Armor Events

    /// <summary>
    /// Notifies subscribed HUD components
    /// that the player's armor has changed.
    /// </summary>
    private void NotifyArmorChanged()
    {
        ArmorChanged?.Invoke(currentArmor, maxArmor);
    }

    #endregion

    #region Death Handling

    /// <summary>
    /// Handles player death by disabling gameplay controls.
    /// </summary>
    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        Debug.Log("Player has been defeated.");

        // Disable player movement.
        if (TryGetComponent(out PlayerController movement))
        {
            movement.enabled = false;
        }

        // Disable camera movement.
        if (TryGetComponent(out PlayerLook playerLook))
        {
            playerLook.enabled = false;
        }

        // Prevent the player from firing or reloading.
        if (TryGetComponent(out WeaponController weapon))
        {
            weapon.enabled = false;
        }

        // Disable player input processing.
        if (TryGetComponent(out PlayerInput input))
        {
            input.enabled = false;
        }

        // Death camera and game-over presentation
        // are handled by the existing death system.
    }

    #endregion
}
