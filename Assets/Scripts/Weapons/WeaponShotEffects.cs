using UnityEngine;

/// <summary>
/// Handles visual and audio effects for the assault rifle,
/// shotgun, and laser gun.
///
/// Automatically selects effects based on the equipped weapon.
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
    [SerializeField]
    private Transform shotgunMuzzlePoint;

    [SerializeField]
    private GameObject shotgunMuzzleFlashPrefab;

    [SerializeField, Range(0.1f, 3f)]
    private float shotgunMuzzleFlashLifetime = 0.15f;

    [Header("Shotgun Tracer Settings")]
    [SerializeField]
    private bool showShotgunTracer = false;

    [Space(10)]
    [Header("Laser Gun Audio Settings")]
    [SerializeField]
    private AudioClip laserFireSound;

    [SerializeField]
    private AudioClip laserDepletedSound;

    [Header("Laser Gun Audio Volume Settings")]
    [SerializeField, Range(0f, 1f)]
    private float laserFireVolume = 0.9f;

    [SerializeField, Range(0f, 1f)]
    private float laserDepletedVolume = 0.6f;

    [Header("Laser Gun Muzzle Flash Settings")]
    [Tooltip("Leave empty to reuse the existing muzzle point.")]
    [SerializeField]
    private Transform laserMuzzlePoint;

    [SerializeField]
    private GameObject laserMuzzleFlashPrefab;

    [SerializeField, Range(0.1f, 3f)]
    private float laserMuzzleFlashLifetime = 0.2f;

    [Header("Laser Beam Settings")]
    [SerializeField]
    private bool showLaserBeam = true;

    [SerializeField]
    private Material laserBeamMaterial;

    [SerializeField]
    private Color laserBeamColor = Color.red;

    [SerializeField, Range(0.005f, 0.2f)]
    private float laserBeamWidth = 0.05f;

    [SerializeField, Range(0.02f, 0.5f)]
    private float laserBeamLifetime = 0.15f;

    [Header("Laser Impact Settings")]
    [SerializeField]
    private GameObject laserImpactEffectPrefab;

    [SerializeField, Range(0.1f, 10f)]
    private float laserImpactEffectLifetime = 1.5f;

    [SerializeField]
    private AudioClip laserImpactSound;

    [SerializeField, Range(0f, 1f)]
    private float laserImpactVolume = 0.6f;

    #endregion

    #region Public Properties

    private bool IsShotgunEquipped =>
        weaponController != null &&
        weaponController.CurrentWeapon ==
        WeaponController.WeaponType.Shotgun;

    private bool IsLaserEquipped =>
        weaponController != null &&
        weaponController.CurrentWeapon ==
        WeaponController.WeaponType.LaserGun;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Locate the existing AudioSource.
        if (effectsAudioSource == null)
        {
            effectsAudioSource =
                GetComponent<AudioSource>();
        }

        // Locate the player's weapon controller.
        if (weaponController == null)
        {
            weaponController =
                GetComponentInParent<WeaponController>();
        }
    }

    #endregion

    #region Weapon Firing Effects

    /// <summary>
    /// Selects firing effects for the equipped weapon.
    /// </summary>
    public void PlayShot(
        Vector3 hitPosition,
        Vector3 hitNormal,
        bool hasHit)
    {
        if (IsLaserEquipped)
        {
            PlayLaserEffects(
                hitPosition,
                hitNormal,
                hasHit
            );

            return;
        }

        if (IsShotgunEquipped)
        {
            PlayShotgunEffects(hitPosition);
        }
        else
        {
            PlayAssaultRifleEffects(hitPosition);
        }

        // AR and shotgun share ballistic impact effects.
        if (hasHit)
        {
            SpawnImpactEffect(
                impactEffectPrefab,
                hitPosition,
                hitNormal,
                impactEffectLifetime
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

    #endregion

    #region Assault Rifle Effects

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
            SpawnTracer(
                "Bullet Tracer",
                muzzlePoint,
                hitPosition,
                tracerMaterial,
                tracerColor,
                tracerWidth,
                tracerLifetime,
                false
            );
        }
    }

    #endregion

    #region Shotgun Effects

    private void PlayShotgunEffects(
        Vector3 hitPosition)
    {
        AudioClip selectedFireSound =
            shotgunFireSound != null
                ? shotgunFireSound
                : gunshotSound;

        PlaySound(
            selectedFireSound,
            shotgunFireVolume
        );

        Transform selectedMuzzlePoint =
            shotgunMuzzlePoint != null
                ? shotgunMuzzlePoint
                : muzzlePoint;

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
            SpawnTracer(
                "Shotgun Tracer",
                selectedMuzzlePoint,
                hitPosition,
                tracerMaterial,
                tracerColor,
                tracerWidth,
                tracerLifetime,
                false
            );
        }
    }

    #endregion

    #region Laser Gun Effects

    /// <summary>
    /// Plays the laser's unique sound, muzzle flash,
    /// energy beam, and impact effects.
    /// </summary>
    private void PlayLaserEffects(
        Vector3 hitPosition,
        Vector3 hitNormal,
        bool hasHit)
    {
        PlaySound(
            laserFireSound,
            laserFireVolume
        );

        // Reuse the existing muzzle point when a
        // dedicated laser muzzle is not assigned.
        Transform selectedMuzzlePoint =
            laserMuzzlePoint != null
                ? laserMuzzlePoint
                : muzzlePoint;

        SpawnMuzzleFlash(
            selectedMuzzlePoint,
            laserMuzzleFlashPrefab,
            laserMuzzleFlashLifetime
        );

        // Display the laser from the barrel
        // to the actual raycast destination.
        if (showLaserBeam)
        {
            Material selectedMaterial =
                laserBeamMaterial != null
                    ? laserBeamMaterial
                    : tracerMaterial;

            SpawnTracer(
                "Laser Beam",
                selectedMuzzlePoint,
                hitPosition,
                selectedMaterial,
                laserBeamColor,
                laserBeamWidth,
                laserBeamLifetime,
                true
            );
        }

        if (hasHit)
        {
            SpawnImpactEffect(
                laserImpactEffectPrefab,
                hitPosition,
                hitNormal,
                laserImpactEffectLifetime
            );

            if (laserImpactSound != null)
            {
                AudioSource.PlayClipAtPoint(
                    laserImpactSound,
                    hitPosition,
                    laserImpactVolume
                );
            }
        }
    }

    #endregion

    #region Muzzle Flash

    /// <summary>
    /// Spawns a temporary muzzle flash at the barrel.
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

    #region Tracer and Laser Beam Effects

    /// <summary>
    /// Creates a temporary visual line between the
    /// weapon muzzle and the raycast destination.
    ///
    /// Laser beams retain a consistent width.
    /// Ballistic tracers taper toward their endpoint.
    /// </summary>
    private void SpawnTracer(
        string effectName,
        Transform selectedMuzzlePoint,
        Vector3 targetPosition,
        Material selectedMaterial,
        Color selectedColor,
        float width,
        float lifetime,
        bool constantWidth)
    {
        if (selectedMuzzlePoint == null ||
            selectedMaterial == null)
        {
            return;
        }

        GameObject tracerObject =
            new GameObject(effectName);

        LineRenderer line =
            tracerObject.AddComponent<LineRenderer>();

        line.sharedMaterial = selectedMaterial;

        line.positionCount = 2;
        line.useWorldSpace = true;

        line.startWidth = width;

        line.endWidth = constantWidth
            ? width
            : width * 0.5f;

        line.startColor = selectedColor;
        line.endColor = selectedColor;

        line.numCapVertices = 4;

        line.alignment = LineAlignment.View;

        line.shadowCastingMode =
            UnityEngine.Rendering
            .ShadowCastingMode.Off;

        line.receiveShadows = false;

        line.SetPosition(
            0,
            selectedMuzzlePoint.position
        );

        line.SetPosition(
            1,
            targetPosition
        );

        Destroy(
            tracerObject,
            lifetime
        );
    }

    #endregion

    #region Impact Effects

    private void SpawnImpactEffect(
        GameObject selectedImpactPrefab,
        Vector3 hitPosition,
        Vector3 hitNormal,
        float lifetime)
    {
        if (selectedImpactPrefab == null)
        {
            return;
        }

        GameObject impact = Instantiate(
            selectedImpactPrefab,
            hitPosition + hitNormal * 0.01f,
            Quaternion.LookRotation(hitNormal)
        );

        Destroy(impact, lifetime);
    }

    #endregion

    #region Audio Management

    /// <summary>
    /// Plays the reload sound for ballistic weapons.
    /// The laser gun does not use manual reloading.
    /// </summary>
    public void PlayReload()
    {
        if (IsLaserEquipped)
        {
            return;
        }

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
    /// Plays the appropriate empty magazine
    /// or depleted energy sound.
    /// </summary>
    public void PlayEmpty()
    {
        if (IsLaserEquipped)
        {
            PlaySound(
                laserDepletedSound,
                laserDepletedVolume
            );

            return;
        }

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