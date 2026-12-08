using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Provides visual feedback when the player takes
/// damage or reaches low health.
/// </summary>
public class PlayerDamageFeedback : MonoBehaviour
{
    #region Serialized Fields

    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Image damageFlash;
    [SerializeField] private RawImage lowHealthVignette;

    [Header("Damage Flash Settings")]
    [SerializeField] private Color flashColor = Color.red;

    [SerializeField, Range(0f, 1f)]
    private float flashOpacity = 0.3f;

    [SerializeField, Min(0.01f)]
    private float flashDuration = 0.25f;

    [Header("Low Health Vignette Settings")]
    [SerializeField]
    private Color vignetteColor = new Color(0.7f, 0f, 0f);

    [SerializeField, Range(0.01f, 1f)]
    private float lowHealthThreshold = 0.4f;

    [SerializeField, Range(0f, 1f)]
    private float minimumVignetteOpacity = 0.15f;

    [SerializeField, Range(0f, 1f)]
    private float maximumVignetteOpacity = 0.85f;

    #endregion

    #region Private Fields

    private float previousHealth;
    private float currentFlashOpacity;
    private Texture2D vignetteTexture;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        CreateVignetteTexture();
        ClearEffects();

        // Prevent visual effects from blocking UI input.
        if (damageFlash != null)
        {
            damageFlash.raycastTarget = false;
        }

        if (lowHealthVignette != null)
        {
            lowHealthVignette.raycastTarget = false;
        }
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.HealthChanged += HandleHealthChanged;
            SynchronizeHealth();
        }
    }

    private void Start()
    {
        // Synchronize after PlayerHealth has initialized.
        SynchronizeHealth();
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.HealthChanged -= HandleHealthChanged;
        }

        ClearEffects();
    }

    private void Update()
    {
        UpdateDamageFlash();
    }

    private void OnDestroy()
    {
        // Release the generated texture from memory.
        if (vignetteTexture != null)
        {
            Destroy(vignetteTexture);
        }
    }

    #endregion

    #region Health Event Handling

    private void SynchronizeHealth()
    {
        if (playerHealth == null)
        {
            return;
        }

        previousHealth = playerHealth.CurrentHealth;

        UpdateVignette(
            playerHealth.CurrentHealth,
            playerHealth.MaxHealth
        );
    }

    /// <summary>
    /// Responds to damage, healing, and death.
    /// </summary>
    private void HandleHealthChanged(
        float currentHealth,
        float maxHealth)
    {
        // Clear visual effects when the player dies.
        if (currentHealth <= 0f)
        {
            ClearEffects();
            previousHealth = currentHealth;
            return;
        }

        // Trigger the flash only when health decreases.
        if (currentHealth < previousHealth)
        {
            currentFlashOpacity = flashOpacity;
            SetFlashOpacity(currentFlashOpacity);
        }

        UpdateVignette(currentHealth, maxHealth);

        previousHealth = currentHealth;
    }

    #endregion

    #region Damage Flash

    /// <summary>
    /// Gradually fades the damage flash.
    /// </summary>
    private void UpdateDamageFlash()
    {
        if (currentFlashOpacity <= 0f)
        {
            return;
        }

        currentFlashOpacity = Mathf.MoveTowards(
            currentFlashOpacity,
            0f,
            (flashOpacity / flashDuration) * Time.deltaTime
        );

        SetFlashOpacity(currentFlashOpacity);
    }

    private void SetFlashOpacity(float opacity)
    {
        if (damageFlash == null)
        {
            return;
        }

        Color color = flashColor;
        color.a = opacity;

        damageFlash.color = color;
    }

    #endregion

    #region Low Health Vignette

    /// <summary>
    /// Increases vignette intensity as health decreases.
    /// </summary>
    private void UpdateVignette(
        float currentHealth,
        float maxHealth)
    {
        if (lowHealthVignette == null || maxHealth <= 0f)
        {
            return;
        }

        float healthPercentage = currentHealth / maxHealth;
        float opacity = 0f;

        if (currentHealth > 0f &&
            healthPercentage <= lowHealthThreshold)
        {
            float intensity = Mathf.InverseLerp(
                lowHealthThreshold,
                0.1f,
                healthPercentage
            );

            opacity = Mathf.Lerp(
                minimumVignetteOpacity,
                maximumVignetteOpacity,
                intensity
            );
        }

        Color color = vignetteColor;
        color.a = opacity;

        lowHealthVignette.color = color;
    }

    /// <summary>
    /// Generates a transparent-centered vignette texture
    /// with gradually darkening screen edges.
    /// </summary>
    private void CreateVignetteTexture()
    {
        if (lowHealthVignette == null)
        {
            return;
        }

        const int textureSize = 128;

        vignetteTexture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false
        );

        vignetteTexture.wrapMode = TextureWrapMode.Clamp;
        vignetteTexture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[textureSize * textureSize];

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float normalizedX =
                    (x / (textureSize - 1f)) * 2f - 1f;

                float normalizedY =
                    (y / (textureSize - 1f)) * 2f - 1f;

                float distance = Mathf.Sqrt(
                    normalizedX * normalizedX +
                    normalizedY * normalizedY
                );

                float alpha = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(0.55f, 1.1f, distance)
                );

                pixels[y * textureSize + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        vignetteTexture.SetPixels(pixels);
        vignetteTexture.Apply();

        lowHealthVignette.texture = vignetteTexture;
    }

    #endregion

    #region Effect Reset

    /// <summary>
    /// Removes all damage-related screen effects.
    /// </summary>
    private void ClearEffects()
    {
        currentFlashOpacity = 0f;

        SetFlashOpacity(0f);

        if (lowHealthVignette != null)
        {
            Color color = vignetteColor;
            color.a = 0f;

            lowHealthVignette.color = color;
        }
    }

    #endregion
}