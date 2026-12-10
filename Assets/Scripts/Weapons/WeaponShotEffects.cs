using UnityEngine;

/// <summary>
/// Handles visual and audio effects for weapon firing.
///
/// Automatically selects assault rifle or shotgun effects
/// based on the player's currently equipped weapon.
///
/// Does not calculate damage or consume ammunition.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class WeaponShotEffects : MonoBehaviour
{
    #region Serialized Fields

    [Header("Game References")]
    [SerializeField]
    private WeaponController weaponController;

    [Header("Muzzle Flash Settings")]
    [SerializeField]
    private Transform muzzlePoint;

    [SerializeField]
    private GameObject muzzleFlashPrefab;

    [SerializeField, Range(0.1f, 3f)]
    private float muzzleFlashLifetime = 0.5f;

    [Header("Bullet Tracer Settings")]
    [SerializeField]
    private bool showBulletTracer = true;

    [SerializeField]
    private Material tracerMaterial;

    [SerializeField]
    private Color tracerColor = Color.cyan;

    [SerializeField, Range(0.005f, 0.1f)]
    private float tracerWidth = 0.025f;

    [SerializeField, Range(0.02f, 0.5f)]
    private float tracerLifetime = 0.08f;

    [Header("Bullet Impact Settings")]
    [SerializeField]
    private GameObject impactEffectPrefab;

    [SerializeField, Range(0.1f, 10f)]
    private float impactEffectLifetime = 2f;

    [Header("Audio Settings")]
    [SerializeField]
    private AudioSource effectsAudioSource;

    [SerializeField]
    private AudioClip gunshotSound;

    [SerializeField]
    private AudioClip reloadSound;

    [SerializeField]
    private AudioClip emptySound;

    [SerializeField]
    private AudioClip impactSound;

    [Header("Audio Volume Settings")]
    [SerializeField, Range(0f, 1f)]
    private float gunshotVolume = 0.8f;

    [SerializeField, Range(0f, 1f)]
    private float reloadVolume = 0.8f;

    [SerializeField, Range(0f, 1f)]
    private float impactVolume = 0.6f;

    [Space(10)]
    [Header("Shotgun Audio Settings")]
    [SerializeField]
    private AudioClip shotgunFireSound;

    [SerializeField]
    private AudioClip shotgunReloadSound;

    [SerializeField]
    private AudioClip shotgunEmptySound;

    [Header("Shotgun Audio Volume Settings")]
    [SerializeField, Range(0f, 1f)]
    private float shotgunFireVolume = 0.9f;

    [SerializeField, Range(0f, 1f)]
    private float shotgunReloadVolume = 0.8f;

    [SerializeField, Range(0f, 1f)]
    private float shotgunEmptyVolume = 0.8f;

    [Header("Shotgun Muzzle Flash Settings")]
    [Tooltip("Leave empty to reuse the existing muzzle point.")]
    [SerializeField]
    private Transform shotgunMuzzlePoint;

    [SerializeField]
    private GameObject shotgunMuzzleFlashPrefab;

    [SerializeField, Range(0.1f, 3f)]
    private float shotgunMuzzleFlashLifetime = 0.15f;

    [Header("Shotgun Tracer Settings")]
    [SerializeField]
    private bool showShotgunTracer = false;

    #endregion

    #region Public Properties

    /// <summary>
    /// Determines whether the shotgun is currently equipped.
    /// </summary>
    private bool IsShotgunEquipped =>
        weaponController != null &&
        weaponController.CurrentWeapon ==
        WeaponController.WeaponType.Shotgun;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Use the existing AudioSource when one
        // has not been assigned.
        if (effectsAudioSource == null)
        {
            effectsAudioSource =
                GetComponent<AudioSource>();
        }

        // Automatically locate the player's weapon controller.
        if (weaponController == null)
        {
            weaponController =
                GetComponentInParent<WeaponController>();
        }
    }

    #endregion

    #region Weapon Firing Effects

    /// <summary>
    /// Plays the appropriate firing sound, muzzle flash,
    /// tracer, and impact effects.
    /// </summary>
    public void PlayShot(
        Vector3 hitPosition,
        Vector3 hitNormal,
        bool hasHit)
    {
        // Select effects based on the equipped weapon.
        if (IsShotgunEquipped)
        {
            PlayShotgunEffects(hitPosition);
        }
        else
        {
            PlayAssaultRifleEffects(hitPosition);
        }

        // Both weapons share the existing impact effects.
        if (hasHit)
        {
            SpawnImpactEffect(
                hitPosition,
                hitNormal
            );

            if (impactSound != null)
            {
                AudioSource.PlayClipAtPoint(
                    impactSound,
                    hitPosition,
                    impactVolume
                );
            }
        }
    }

    /// <summary>
    /// Plays the original assault rifle effects.
    /// </summary>
    private void PlayAssaultRifleEffects(
        Vector3 hitPosition)
    {
        PlaySound(
            gunshotSound,
            gunshotVolume
        );

        SpawnMuzzleFlash(
            muzzlePoint,
            muzzleFlashPrefab,
            muzzleFlashLifetime
        );

        if (showBulletTracer)
        {
            SpawnBulletTracer(
                muzzlePoint,
                hitPosition
            );
        }
    }

    /// <summary>
    /// Plays the shotgun's independent firing effects.
    /// </summary>
    private void PlayShotgunEffects(
        Vector3 hitPosition)
    {
        // Use the AR sound as a fallback when
        // no shotgun sound has been assigned.
        AudioClip selectedFireSound =
            shotgunFireSound != null
                ? shotgunFireSound
                : gunshotSound;

        PlaySound(
            selectedFireSound,
            shotgunFireVolume
        );

        // Reuse the original muzzle point unless
        // a separate shotgun muzzle is assigned.
        Transform selectedMuzzlePoint =
            shotgunMuzzlePoint != null
                ? shotgunMuzzlePoint
                : muzzlePoint;

        // Reuse the original flash if necessary.
        GameObject selectedMuzzleFlash =
            shotgunMuzzleFlashPrefab != null
                ? shotgunMuzzleFlashPrefab
                : muzzleFlashPrefab;

        SpawnMuzzleFlash(
            selectedMuzzlePoint,
            selectedMuzzleFlash,
            shotgunMuzzleFlashLifetime
        );

        if (showShotgunTracer)
        {
            SpawnBulletTracer(
                selectedMuzzlePoint,
                hitPosition
            );
        }
    }

    #endregion

    #region Muzzle Flash

    /// <summary>
    /// Spawns a muzzle flash at the selected weapon's barrel.
    /// </summary>
    private void SpawnMuzzleFlash(
        Transform selectedMuzzlePoint,
        GameObject selectedMuzzleFlash,
        float lifetime)
    {
        if (selectedMuzzlePoint == null ||
            selectedMuzzleFlash == null)
        {
            return;
        }

        GameObject flash = Instantiate(
            selectedMuzzleFlash,
            selectedMuzzlePoint.position,
            selectedMuzzlePoint.rotation,
            selectedMuzzlePoint
        );

        // Start particle systems even when
        // Play On Awake is disabled.
        ParticleSystem[] particles =
            flash.GetComponentsInChildren
            <ParticleSystem>(true);

        foreach (ParticleSystem particle in particles)
        {
            particle.Play();
        }

        Destroy(flash, lifetime);
    }

    #endregion

    #region Bullet Tracer

    /// <summary>
    /// Creates a short-lived visual tracer.
    /// Damage continues to use the existing raycast.
    /// </summary>
    private void SpawnBulletTracer(
        Transform selectedMuzzlePoint,
        Vector3 targetPosition)
    {
        if (selectedMuzzlePoint == null ||
            tracerMaterial == null)
        {
            return;
        }

        GameObject tracerObject =
            new GameObject("Bullet Tracer");

        LineRenderer line =
            tracerObject.AddComponent<LineRenderer>();

        line.sharedMaterial = tracerMaterial;

        line.positionCount = 2;
        line.useWorldSpace = true;

        line.startWidth = tracerWidth;
        line.endWidth = tracerWidth * 0.5f;

        line.startColor = tracerColor;
        line.endColor = tracerColor;

        line.shadowCastingMode =
            UnityEngine.Rendering
            .ShadowCastingMode.Off;

        line.receiveShadows = false;

        // Start the tracer at the selected barrel.
        line.SetPosition(
            0,
            selectedMuzzlePoint.position
        );

        // End the tracer at the raycast destination.
        line.SetPosition(
            1,
            targetPosition
        );

        Destroy(
            tracerObject,
            tracerLifetime
        );
    }

    #endregion

    #region Impact Effects

    /// <summary>
    /// Spawns an impact effect where the shot lands.
    /// </summary>
    private void SpawnImpactEffect(
        Vector3 hitPosition,
        Vector3 hitNormal)
    {
        if (impactEffectPrefab == null)
        {
            return;
        }

        GameObject impact = Instantiate(
            impactEffectPrefab,
            hitPosition + hitNormal * 0.01f,
            Quaternion.LookRotation(hitNormal)
        );

        Destroy(
            impact,
            impactEffectLifetime
        );
    }

    #endregion

    #region Audio Management

    /// <summary>
    /// Plays the reload sound for the equipped weapon.
    /// </summary>
    public void PlayReload()
    {
        if (IsShotgunEquipped)
        {
            AudioClip selectedReloadSound =
                shotgunReloadSound != null
                    ? shotgunReloadSound
                    : reloadSound;

            PlaySound(
                selectedReloadSound,
                shotgunReloadVolume
            );

            return;
        }

        PlaySound(
            reloadSound,
            reloadVolume
        );
    }

    /// <summary>
    /// Plays the empty magazine sound for
    /// the currently equipped weapon.
    /// </summary>
    public void PlayEmpty()
    {
        if (IsShotgunEquipped)
        {
            AudioClip selectedEmptySound =
                shotgunEmptySound != null
                    ? shotgunEmptySound
                    : emptySound;

            PlaySound(
                selectedEmptySound,
                shotgunEmptyVolume
            );

            return;
        }

        PlaySound(
            emptySound,
            gunshotVolume
        );
    }

    /// <summary>
    /// Plays audio through the existing AudioSource.
    /// </summary>
    private void PlaySound(
        AudioClip clip,
        float volume)
    {
        if (effectsAudioSource == null ||
            clip == null)
        {
            return;
        }

        effectsAudioSource.PlayOneShot(
            clip,
            volume
        );
    }

    #endregion
}