
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Manages weapon ownership, switching, ammunition,
/// firing, aiming, reloading, recoil, and laser energy.
/// </summary>
[RequireComponent(typeof(PlayerInput))]
public class WeaponController : MonoBehaviour
{
    #region Weapon Types

    public enum WeaponType
    {
        AssaultRifle,
        Shotgun,
        LaserGun
    }

    [Serializable]
    private class WeaponView
    {
        public GameObject weaponRoot;
        public Transform aimTransform;
        public Animator animator;
        public WeaponShotEffects shotEffects;

        public Vector3 aimPosition =
            new Vector3(-0.035f, -1.262f, 0.152f);

        public Vector3 aimRotation = Vector3.zero;
    }

    #endregion

    #region Serialized Fields

    [Header("Game References")]
    [SerializeField] private WaveSpawner waveSpawner;
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Assault Rifle Settings")]
    [SerializeField, Range(1f, 100f)]
    private float damage = 20f;

    [SerializeField, Range(10f, 250f)]
    private float fireRange = 100f;

    [SerializeField, Range(0.05f, 2f)]
    private float fireInterval = 0.15f;

    [Header("Assault Rifle Ammunition")]
    [SerializeField, Min(1)]
    private int magazineSize = 30;

    [SerializeField, Min(0)]
    private int startingReserveAmmo = 90;

    [SerializeField, Min(0)]
    private int maxReserveAmmo = 200;

    [SerializeField, Range(0.1f, 5f)]
    private float reloadDuration = 1.5f;

    [Header("Reload Settings")]
    [SerializeField] private bool automaticReload = true;

    [Header("Shotgun Settings")]
    [SerializeField, Min(1f)]
    private float shotgunPelletDamage = 15f;

    [SerializeField, Range(1, 20)]
    private int shotgunPelletCount = 8;

    [SerializeField, Range(1f, 30f)]
    private float shotgunSpread = 8f;

    [SerializeField, Range(1f, 20f)]
    private float shotgunAimSpread = 4f;

    [SerializeField, Min(1f)]
    private float shotgunRange = 25f;

    [SerializeField, Min(0.05f)]
    private float shotgunFireInterval = 0.85f;

    [Header("Shotgun Ammunition")]
    [SerializeField, Min(1)]
    private int shotgunMagazineSize = 6;

    [SerializeField, Min(0)]
    private int shotgunStartingReserveAmmo = 24;

    [SerializeField, Min(0)]
    private int shotgunMaxReserveAmmo = 60;

    [SerializeField, Min(0.1f)]
    private float shotgunReloadDuration = 2f;

    [Header("Laser Gun Settings")]
    [SerializeField, Min(1)]
    private int laserStartingWave = 4;

    [SerializeField, Min(1)]
    private int laserFinalWave = 5;

    [SerializeField, Min(1f)]
    private float laserEnergyDuration = 50f;

    [SerializeField, Min(1f)]
    private float laserRange = 150f;

    [SerializeField, Min(0.05f)]
    private float laserFireInterval = 0.8f;

    [Space(10)]
    [Header("Recoil Settings")]
    [SerializeField] private bool enableRecoil = true;

    [SerializeField, Range(0f, 1f)]
    private float adsRecoilMultiplier = 0.65f;

    [Header("Assault Rifle Recoil")]
    [SerializeField, Range(0f, 0.2f)]
    private float assaultRifleRecoilDistance = 0.025f;

    [SerializeField, Range(0f, 15f)]
    private float assaultRifleRecoilRotation = 1.5f;

    [SerializeField, Range(1f, 30f)]
    private float assaultRifleRecoilRecovery = 15f;

    [Header("Shotgun Recoil")]
    [SerializeField, Range(0f, 0.2f)]
    private float shotgunRecoilDistance = 0.065f;

    [SerializeField, Range(0f, 15f)]
    private float shotgunRecoilRotation = 4f;

    [SerializeField, Range(1f, 30f)]
    private float shotgunRecoilRecovery = 10f;

    [Header("Laser Gun Recoil")]
    [SerializeField, Range(0f, 0.2f)]
    private float laserRecoilDistance = 0.015f;

    [SerializeField, Range(0f, 15f)]
    private float laserRecoilRotation = 0.5f;

    [SerializeField, Range(1f, 30f)]
    private float laserRecoilRecovery = 18f;

    [Space(10)]
    [Header("Weapon Switching")]
    [SerializeField]
    private GameObject assaultRifleWeaponRoot;

    [SerializeField]
    private WeaponView shotgunView = new WeaponView();

    [SerializeField]
    private WeaponView laserView = new WeaponView();

    [SerializeField, Min(0f)]
    private float weaponSwitchDelay = 0.2f;

    [Header("Weapon Inventory - Runtime Status")]
    [SerializeField] private bool ownsAssaultRifle = true;
    [SerializeField] private bool ownsShotgun;
    [SerializeField] private bool ownsLaserGun;

    [Header("Animation Settings")]
    [SerializeField] private Animator soldierAnimator;

    [Header("FPS Animation Settings")]
    [SerializeField] private Animator fpsAnimator;

    [Header("Assault Rifle Aim Settings")]
    [SerializeField] private Transform fpsWeaponTransform;

    [SerializeField, Range(1f, 30f)]
    private float aimTransitionSpeed = 12f;

    [SerializeField]
    private Vector3 aimPosition =
        new Vector3(-0.035f, -1.262f, 0.152f);

    [SerializeField]
    private Vector3 aimRotation = Vector3.zero;

    [Header("Assault Rifle Weapon Effects")]
    [SerializeField]
    private WeaponShotEffects weaponShotEffects;

    [Header("Hitmarker Settings")]
    [SerializeField] private CanvasGroup hitmarkerGroup;

    [SerializeField, Range(0.05f, 1f)]
    private float hitmarkerDuration = 0.15f;

    [SerializeField] private Color hitmarkerColor = Color.white;
    [SerializeField] private Color killHitmarkerColor = Color.red;

    [Header("Hitmarker Audio Settings")]
    [SerializeField] private AudioSource hitmarkerAudioSource;
    [SerializeField] private AudioClip hitmarkerSound;

    [SerializeField, Range(0f, 1f)]
    private float hitmarkerVolume = 0.4f;

    [SerializeField] private AudioClip killHitmarkerSound;

    [SerializeField, Range(0f, 1f)]
    private float killHitmarkerVolume = 0.6f;

    #endregion

    #region Private Fields

    private PlayerInput playerInput;
    private Camera playerCamera;

    private InputAction attackAction;
    private InputAction aimAction;

    private WeaponType currentWeapon =
        WeaponType.AssaultRifle;

    private readonly int[] weaponAmmo = new int[2];
    private readonly int[] weaponReserve = new int[2];

    private readonly Vector3[] hipFirePositions =
        new Vector3[3];

    private readonly Quaternion[] hipFireRotations =
        new Quaternion[3];

    // Store the base weapon pose separately from recoil.
    private readonly Vector3[] baseWeaponPositions =
        new Vector3[3];

    private readonly Quaternion[] baseWeaponRotations =
        new Quaternion[3];

    private float currentRecoilDistance;
    private float currentRecoilRotation;

    private float nextFireTime;

    private bool isReloading;
    private bool isAiming;
    private bool isFiringHeld;
    private bool waitForAttackRelease;

    private int laserChargeWave;
    private bool laserTimerStarted;
    private float laserExpirationTime;
    private int lastDisplayedLaserSeconds = -1;

    private Graphic[] hitmarkerGraphics;
    private float hitmarkerTimeRemaining;

    #endregion

    #region Public Properties

    public WeaponType CurrentWeapon => currentWeapon;

    public bool OwnsAssaultRifle => ownsAssaultRifle;
    public bool OwnsShotgun => ownsShotgun;
    public bool OwnsLaserGun => ownsLaserGun;

    public bool IsReloading => isReloading;
    public bool IsAiming => isAiming;

    public bool IsLaserEquipped =>
        currentWeapon == WeaponType.LaserGun;

    public string CurrentWeaponName
    {
        get
        {
            switch (currentWeapon)
            {
                case WeaponType.Shotgun:
                    return "Shotgun";

                case WeaponType.LaserGun:
                    return "Laser Gun";

                default:
                    return "Assault Rifle";
            }
        }
    }

    public int CurrentAmmo => IsLaserEquipped
        ? Mathf.CeilToInt(LaserSecondsRemaining)
        : weaponAmmo[(int)currentWeapon];

    public int ReserveAmmo => IsLaserEquipped
        ? 0
        : weaponReserve[(int)currentWeapon];

    public int MagazineSize => IsLaserEquipped
        ? Mathf.CeilToInt(laserEnergyDuration)
        : currentWeapon == WeaponType.Shotgun
            ? shotgunMagazineSize
            : magazineSize;

    public bool IsLaserUnlocked =>
        ownsLaserGun &&
        laserChargeWave >= laserStartingWave;

    public bool IsLaserAvailable =>
        ownsLaserGun &&
        LaserSecondsRemaining > 0f;

    public float LaserSecondsRemaining
    {
        get
        {
            if (!ownsLaserGun ||
                waveSpawner == null ||
                !waveSpawner.IsWaveFighting ||
                waveSpawner.CurrentWave != laserChargeWave ||
                laserChargeWave < laserStartingWave ||
                laserChargeWave > laserFinalWave)
            {
                return 0f;
            }

            if (!laserTimerStarted)
            {
                return laserEnergyDuration;
            }

            return Mathf.Max(
                0f,
                laserExpirationTime - Time.time
            );
        }
    }

    #endregion

    #region Events

    public event Action<int, int> AmmoChanged;
    public event Action<bool> ReloadStateChanged;
    public event Action<string> WeaponChanged;
    public event Action<WeaponType> WeaponAcquired;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        playerCamera = playerInput.camera;

        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
        }

        if (playerHealth == null)
        {
            playerHealth = GetComponent<PlayerHealth>();
        }

        // Start with the assault rifle only.
        ownsAssaultRifle = true;
        ownsShotgun = false;
        ownsLaserGun = false;

        weaponAmmo[0] = magazineSize;

        weaponReserve[0] = Mathf.Clamp(
            startingReserveAmmo,
            0,
            Mathf.Max(0, maxReserveAmmo)
        );

        weaponAmmo[1] = 0;
        weaponReserve[1] = 0;

        InitializeHitmarker();

        CacheHipFirePose(WeaponType.AssaultRifle);
        CacheHipFirePose(WeaponType.Shotgun);
        CacheHipFirePose(WeaponType.LaserGun);

        SetWeaponVisuals();
    }

    private void Start()
    {
        if (playerInput.actions != null)
        {
            attackAction =
                playerInput.actions.FindAction("Attack", false);

            aimAction =
                playerInput.actions.FindAction("Aim", false);
        }

        NotifyAmmoChanged();
        UpdateAnimationStates();
    }

    private void Update()
    {
        if (!CanUseWeapons())
        {
            return;
        }

        UpdateLaserEnergy();
        UpdateHitmarker();

        if (attackAction != null)
        {
            isFiringHeld = attackAction.IsPressed();
        }

        if (!isFiringHeld)
        {
            waitForAttackRelease = false;
        }

        if (aimAction != null)
        {
            SetAiming(aimAction.IsPressed());
        }

        // Reload an empty equipped weapon automatically.
        CheckAutomaticReload();

        if (isFiringHeld &&
            !isReloading &&
            !waitForAttackRelease)
        {
            Fire();
        }

        // Apply aiming and recoil without changing the camera.
        UpdateAimPosition();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        HideHitmarker();

        isFiringHeld = false;
        isAiming = false;
        waitForAttackRelease = true;

        if (isReloading)
        {
            isReloading = false;
            ReloadStateChanged?.Invoke(false);
        }

        ResetWeaponPose(currentWeapon);
        UpdateAnimationStates();
    }

    private bool CanUseWeapons()
    {
        if (!isActiveAndEnabled ||
            Time.timeScale <= 0f)
        {
            return false;
        }

        if (playerHealth != null && playerHealth.IsDead)
        {
            return false;
        }

        if (waveSpawner != null && waveSpawner.IsVictory)
        {
            return false;
        }

        return true;
    }

    #endregion

    #region Weapon Inventory

    /// <summary>
    /// Checks whether the player owns the selected weapon.
    /// </summary>
    public bool HasWeapon(WeaponType weapon)
    {
        switch (weapon)
        {
            case WeaponType.AssaultRifle:
                return ownsAssaultRifle;

            case WeaponType.Shotgun:
                return ownsShotgun;

            case WeaponType.LaserGun:
                return ownsLaserGun;

            default:
                return false;
        }
    }

    /// <summary>
    /// Adds a newly collected weapon to the inventory.
    /// </summary>
    public bool TryAcquireWeapon(
        WeaponType weapon,
        bool autoEquip = false)
    {
        if (!CanUseWeapons() || HasWeapon(weapon))
        {
            return false;
        }

        switch (weapon)
        {
            case WeaponType.AssaultRifle:
                ownsAssaultRifle = true;
                weaponAmmo[0] = magazineSize;

                weaponReserve[0] = Mathf.Clamp(
                    startingReserveAmmo,
                    0,
                    Mathf.Max(0, maxReserveAmmo)
                );

                break;

            case WeaponType.Shotgun:
                ownsShotgun = true;
                weaponAmmo[1] = shotgunMagazineSize;

                weaponReserve[1] = Mathf.Clamp(
                    shotgunStartingReserveAmmo,
                    0,
                    Mathf.Max(0, shotgunMaxReserveAmmo)
                );

                break;

            case WeaponType.LaserGun:
                ownsLaserGun = true;
                UpdateLaserEnergy();
                break;

            default:
                return false;
        }

        WeaponAcquired?.Invoke(weapon);

        if (autoEquip)
        {
            EquipWeapon(weapon);
        }

        return true;
    }

    #endregion

    #region Weapon Switching

    public void EquipWeapon(WeaponType weapon)
    {
        if (!CanUseWeapons())
        {
            return;
        }

        UpdateLaserEnergy();

        if (weapon == currentWeapon ||
            !CanEquipWeapon(weapon))
        {
            return;
        }

        // Cancel any unfinished reload.
        if (isReloading)
        {
            StopAllCoroutines();
            isReloading = false;
            ReloadStateChanged?.Invoke(false);
        }

        isAiming = false;

        UpdateAnimationStates();
        ResetWeaponPose(currentWeapon);

        currentWeapon = weapon;

        nextFireTime = Mathf.Max(
            nextFireTime,
            Time.time + weaponSwitchDelay
        );

        // Prevent accidental firing during switching.
        waitForAttackRelease =
            isFiringHeld ||
            (attackAction != null &&
             attackAction.IsPressed());

        SetWeaponVisuals();
        ResetWeaponPose(currentWeapon);
        UpdateAnimationStates();

        WeaponChanged?.Invoke(CurrentWeaponName);
        NotifyAmmoChanged();

        // Reload immediately when switching to an empty weapon.
        CheckAutomaticReload();
    }

    private bool CanEquipWeapon(WeaponType weapon)
    {
        if (!HasWeapon(weapon))
        {
            return false;
        }

        switch (weapon)
        {
            case WeaponType.AssaultRifle:
                return true;

            case WeaponType.Shotgun:
                return assaultRifleWeaponRoot != null &&
                       shotgunView.weaponRoot != null;

            case WeaponType.LaserGun:
                return assaultRifleWeaponRoot != null &&
                       laserView.weaponRoot != null &&
                       IsLaserUnlocked;

            default:
                return false;
        }
    }

    private void SetWeaponVisuals()
    {
        if (assaultRifleWeaponRoot != null)
        {
            assaultRifleWeaponRoot.SetActive(
                currentWeapon == WeaponType.AssaultRifle &&
                ownsAssaultRifle
            );
        }

        if (shotgunView.weaponRoot != null)
        {
            shotgunView.weaponRoot.SetActive(
                currentWeapon == WeaponType.Shotgun &&
                ownsShotgun
            );
        }

        if (laserView.weaponRoot != null)
        {
            laserView.weaponRoot.SetActive(
                currentWeapon == WeaponType.LaserGun &&
                ownsLaserGun
            );
        }
    }

    #endregion

    #region Laser Energy Management

    /// <summary>
    /// Recharges the laser once during each eligible wave.
    /// </summary>
    private void UpdateLaserEnergy()
    {
        if (waveSpawner == null || !ownsLaserGun)
        {
            return;
        }

        int currentWave = waveSpawner.CurrentWave;

        if (waveSpawner.IsWaveFighting &&
            currentWave >= laserStartingWave &&
            currentWave <= laserFinalWave &&
            currentWave > laserChargeWave)
        {
            laserChargeWave = currentWave;

            laserTimerStarted = false;
            laserExpirationTime = 0f;
            lastDisplayedLaserSeconds = -1;
        }

        int remainingSeconds =
            Mathf.CeilToInt(LaserSecondsRemaining);

        if (remainingSeconds != lastDisplayedLaserSeconds)
        {
            lastDisplayedLaserSeconds = remainingSeconds;

            if (IsLaserEquipped)
            {
                NotifyAmmoChanged();
            }
        }
    }

    private void StartLaserTimer()
    {
        if (laserTimerStarted)
        {
            return;
        }

        laserTimerStarted = true;

        laserExpirationTime =
            Time.time + laserEnergyDuration;
    }

    #endregion

    #region Weapon Firing

    private void Fire()
    {
        if (!CanUseWeapons() ||
            !HasWeapon(currentWeapon) ||
            isReloading ||
            waitForAttackRelease ||
            Time.time < nextFireTime ||
            playerCamera == null)
        {
            return;
        }

        switch (currentWeapon)
        {
            case WeaponType.AssaultRifle:
                FireAssaultRifle();
                break;

            case WeaponType.Shotgun:
                FireShotgun();
                break;

            case WeaponType.LaserGun:
                FireLaser();
                break;
        }
    }

    private void FireAssaultRifle()
    {
        if (!ConsumeBallisticRound(
            WeaponType.AssaultRifle,
            fireInterval))
        {
            return;
        }

        bool enemyDamaged = false;
        bool enemyKilled = false;

        ProcessShot(
            GetCameraRay(),
            damage,
            fireRange,
            false,
            out Vector3 hitPosition,
            out Vector3 hitNormal,
            out bool hasHit,
            ref enemyDamaged,
            ref enemyKilled
        );

        PlayShotEffects(hitPosition, hitNormal, hasHit);
        ProcessHitFeedback(enemyDamaged, enemyKilled);

        // Apply recoil after a successful shot.
        ApplyWeaponRecoil();

        FinishBallisticShot();
    }

    private void FireShotgun()
    {
        if (!ConsumeBallisticRound(
            WeaponType.Shotgun,
            shotgunFireInterval))
        {
            return;
        }

        float spread = isAiming
            ? shotgunAimSpread
            : shotgunSpread;

        bool enemyDamaged = false;
        bool enemyKilled = false;

        Vector3 effectPosition = Vector3.zero;
        Vector3 effectNormal = Vector3.up;
        bool effectHit = false;

        // Multiple pellets consume only one shell.
        for (int i = 0; i < shotgunPelletCount; i++)
        {
            Vector2 randomSpread = i == 0
                ? Vector2.zero
                : UnityEngine.Random.insideUnitCircle * spread;

            Quaternion pelletRotation =
                playerCamera.transform.rotation *
                Quaternion.Euler(
                    randomSpread.y,
                    randomSpread.x,
                    0f
                );

            Ray pelletRay = new Ray(
                playerCamera.transform.position,
                pelletRotation * Vector3.forward
            );

            ProcessShot(
                pelletRay,
                shotgunPelletDamage,
                shotgunRange,
                false,
                out Vector3 hitPosition,
                out Vector3 hitNormal,
                out bool hasHit,
                ref enemyDamaged,
                ref enemyKilled
            );

            if (i == 0)
            {
                effectPosition = hitPosition;
                effectNormal = hitNormal;
                effectHit = hasHit;
            }
        }

        // Play one firing effect per shell.
        PlayShotEffects(
            effectPosition,
            effectNormal,
            effectHit
        );

        ProcessHitFeedback(enemyDamaged, enemyKilled);

        // Apply recoil once per shell instead of per pellet.
        ApplyWeaponRecoil();

        FinishBallisticShot();
    }

    private void FireLaser()
    {
        UpdateLaserEnergy();

        nextFireTime =
            Time.time + laserFireInterval;

        if (!IsLaserAvailable)
        {
            GetCurrentShotEffects()?.PlayEmpty();
            return;
        }

        // Start the countdown on the first laser shot.
        StartLaserTimer();

        bool enemyDamaged = false;
        bool enemyKilled = false;

        ProcessShot(
            GetCameraRay(),
            0f,
            laserRange,
            true,
            out Vector3 hitPosition,
            out Vector3 hitNormal,
            out bool hasHit,
            ref enemyDamaged,
            ref enemyKilled
        );

        PlayShotEffects(hitPosition, hitNormal, hasHit);
        ProcessHitFeedback(enemyDamaged, enemyKilled);

        ApplyWeaponRecoil();

        NotifyAmmoChanged();
    }

    private Ray GetCameraRay()
    {
        return new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );
    }

    private void ProcessShot(
        Ray shotRay,
        float shotDamage,
        float shotRange,
        bool instantKill,
        out Vector3 hitPosition,
        out Vector3 hitNormal,
        out bool hasHit,
        ref bool enemyDamaged,
        ref bool enemyKilled)
    {
        hitPosition = shotRay.GetPoint(shotRange);
        hitNormal = Vector3.up;
        hasHit = false;

        if (!Physics.Raycast(
            shotRay,
            out RaycastHit hit,
            shotRange,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            return;
        }

        hasHit = true;
        hitPosition = hit.point;
        hitNormal = hit.normal;

        EnemyHealth enemyHealth =
            hit.collider.GetComponentInParent<EnemyHealth>();

        if (enemyHealth == null || enemyHealth.IsDead)
        {
            return;
        }

        float healthBeforeHit =
            enemyHealth.CurrentHealth;

        // The laser defeats an enemy in one successful hit.
        float appliedDamage = instantKill
            ? Mathf.Max(1f, healthBeforeHit)
            : shotDamage;

        enemyHealth.TakeDamage(appliedDamage);

        if (enemyHealth.CurrentHealth < healthBeforeHit)
        {
            enemyDamaged = true;

            if (enemyHealth.IsDead)
            {
                enemyKilled = true;
            }
        }
    }

    private void ProcessHitFeedback(
        bool enemyDamaged,
        bool enemyKilled)
    {
        if (!enemyDamaged)
        {
            return;
        }

        ShowHitmarker(enemyKilled);
        PlayHitmarkerSound(enemyKilled);
    }

    #endregion

    #region Weapon Effects

    private WeaponShotEffects GetCurrentShotEffects()
    {
        switch (currentWeapon)
        {
            case WeaponType.Shotgun:
                return shotgunView.shotEffects;

            case WeaponType.LaserGun:
                return laserView.shotEffects;

            default:
                return weaponShotEffects;
        }
    }

    private void PlayShotEffects(
        Vector3 hitPosition,
        Vector3 hitNormal,
        bool hasHit)
    {
        WeaponShotEffects effects =
            GetCurrentShotEffects();

        if (effects != null)
        {
            effects.PlayShot(
                hitPosition,
                hitNormal,
                hasHit
            );
        }
    }

    #endregion

    #region Weapon Recoil

    /// <summary>
    /// Retrieves the recoil settings for the equipped weapon.
    /// </summary>
    private void GetRecoilSettings(
        out float distance,
        out float rotation,
        out float recovery)
    {
        switch (currentWeapon)
        {
            case WeaponType.Shotgun:
                distance = shotgunRecoilDistance;
                rotation = shotgunRecoilRotation;
                recovery = shotgunRecoilRecovery;
                break;

            case WeaponType.LaserGun:
                distance = laserRecoilDistance;
                rotation = laserRecoilRotation;
                recovery = laserRecoilRecovery;
                break;

            default:
                distance = assaultRifleRecoilDistance;
                rotation = assaultRifleRecoilRotation;
                recovery = assaultRifleRecoilRecovery;
                break;
        }
    }

    /// <summary>
    /// Adds temporary visual recoil after a successful shot.
    /// </summary>
    private void ApplyWeaponRecoil()
    {
        if (!enableRecoil)
        {
            return;
        }

        GetRecoilSettings(
            out float distance,
            out float rotation,
            out _
        );

        float multiplier = isAiming
            ? adsRecoilMultiplier
            : 1f;

        // Limit accumulation during continuous firing.
        currentRecoilDistance = Mathf.Min(
            currentRecoilDistance + distance * multiplier,
            distance * 2f
        );

        currentRecoilRotation = Mathf.Min(
            currentRecoilRotation + rotation * multiplier,
            rotation * 2f
        );
    }

    /// <summary>
    /// Applies a camera-relative visual recoil offset without
    /// modifying the saved hip-fire or aiming positions.
    /// </summary>
    private void ApplyRecoilOffset(
        Transform weaponTransform,
        ref Vector3 targetPosition,
        ref Quaternion targetRotation)
    {
        if (!enableRecoil || playerCamera == null)
        {
            ResetRecoil();
            return;
        }

        // Prevent recoil from moving the actual player camera.
        if (weaponTransform == playerCamera.transform ||
            playerCamera.transform.IsChildOf(weaponTransform))
        {
            ResetRecoil();
            return;
        }

        Transform weaponParent = weaponTransform.parent;

        Vector3 backwardOffset =
            -playerCamera.transform.forward *
            currentRecoilDistance;

        Vector3 rotationAxis =
            playerCamera.transform.right;

        // Convert camera-relative movement to local space.
        if (weaponParent != null)
        {
            backwardOffset =
                weaponParent.InverseTransformVector(
                    backwardOffset
                );

            rotationAxis =
                weaponParent.InverseTransformDirection(
                    rotationAxis
                );
        }

        targetPosition += backwardOffset;

        Quaternion recoilRotation = Quaternion.AngleAxis(
            -currentRecoilRotation,
            rotationAxis.normalized
        );

        targetRotation =
            recoilRotation * targetRotation;
    }

    /// <summary>
    /// Smoothly returns the weapon to its normal position.
    /// </summary>
    private void UpdateRecoilRecovery()
    {
        if (!enableRecoil)
        {
            ResetRecoil();
            return;
        }

        GetRecoilSettings(
            out _,
            out _,
            out float recovery
        );

        // Use frame-rate-independent recoil recovery.
        float recoveryFactor = Mathf.Exp(
            -Mathf.Max(1f, recovery) * Time.deltaTime
        );

        currentRecoilDistance *= recoveryFactor;
        currentRecoilRotation *= recoveryFactor;

        // Remove extremely small remaining offsets.
        if (currentRecoilDistance < 0.00001f)
        {
            currentRecoilDistance = 0f;
        }

        if (currentRecoilRotation < 0.001f)
        {
            currentRecoilRotation = 0f;
        }
    }

    /// <summary>
    /// Clears recoil when switching or disabling weapons.
    /// </summary>
    private void ResetRecoil()
    {
        currentRecoilDistance = 0f;
        currentRecoilRotation = 0f;
    }

    #endregion

    #region Ammunition Management

    private bool ConsumeBallisticRound(
        WeaponType weapon,
        float interval)
    {
        int index = (int)weapon;

        nextFireTime = Time.time + interval;

        if (weaponAmmo[index] <= 0)
        {
            if (automaticReload &&
                weaponReserve[index] > 0)
            {
                CheckAutomaticReload();
            }
            else
            {
                GetCurrentShotEffects()?.PlayEmpty();
            }

            return false;
        }

        weaponAmmo[index]--;
        NotifyAmmoChanged();

        return true;
    }

    private void FinishBallisticShot()
    {
        // Begin reloading immediately after the last round.
        CheckAutomaticReload();
    }

    /// <summary>
    /// Replenishes ammunition for all owned conventional
    /// weapons without exceeding their reserve limits.
    /// Normal ammunition does not recharge the laser.
    /// </summary>
    public void AddReserveAmmo(int amount)
    {
        if (amount <= 0 || !CanUseWeapons())
        {
            return;
        }

        // Add the full pickup amount to the assault rifle.
        if (ownsAssaultRifle)
        {
            AddCappedReserveAmmo(
                WeaponType.AssaultRifle,
                amount,
                maxReserveAmmo
            );
        }

        // Add half the pickup amount to the shotgun.
        if (ownsShotgun)
        {
            int shotgunAmmoAmount = Mathf.Max(
                1,
                Mathf.CeilToInt(amount * 0.5f)
            );

            AddCappedReserveAmmo(
                WeaponType.Shotgun,
                shotgunAmmoAmount,
                shotgunMaxReserveAmmo
            );
        }

        NotifyAmmoChanged();

        // Reload an empty equipped weapon after collection.
        CheckAutomaticReload();
    }

    /// <summary>
    /// Adds ammunition without exceeding the weapon's
    /// maximum reserve capacity.
    /// </summary>
    private void AddCappedReserveAmmo(
        WeaponType weapon,
        int amount,
        int maximumReserve)
    {
        int index = (int)weapon;
        int capacity = Mathf.Max(0, maximumReserve);

        weaponReserve[index] = Mathf.Clamp(
            weaponReserve[index],
            0,
            capacity
        );

        int availableSpace =
            capacity - weaponReserve[index];

        int ammoToAdd = Mathf.Clamp(
            amount,
            0,
            availableSpace
        );

        weaponReserve[index] += ammoToAdd;
    }

    private void NotifyAmmoChanged()
    {
        AmmoChanged?.Invoke(CurrentAmmo, ReserveAmmo);
    }

    #endregion

    #region Reloading

    /// <summary>
    /// Automatically reloads an empty equipped weapon
    /// when reserve ammunition is available.
    /// </summary>
    private void CheckAutomaticReload()
    {
        if (!automaticReload ||
            !CanUseWeapons() ||
            IsLaserEquipped ||
            isReloading ||
            CurrentAmmo > 0 ||
            ReserveAmmo <= 0)
        {
            return;
        }

        TryReload();
    }

    private void TryReload()
    {
        if (!CanUseWeapons() ||
            !HasWeapon(currentWeapon) ||
            IsLaserEquipped ||
            isReloading ||
            CurrentAmmo >= MagazineSize ||
            ReserveAmmo <= 0)
        {
            return;
        }

        StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        WeaponType reloadingWeapon = currentWeapon;
        int index = (int)reloadingWeapon;

        int targetMagazineSize =
            reloadingWeapon == WeaponType.Shotgun
                ? shotgunMagazineSize
                : magazineSize;

        float duration =
            reloadingWeapon == WeaponType.Shotgun
                ? shotgunReloadDuration
                : reloadDuration;

        isReloading = true;

        ReloadStateChanged?.Invoke(true);
        UpdateAnimationStates();

        GetCurrentShotEffects()?.PlayReload();

        yield return new WaitForSeconds(duration);

        // Cancel the reload if the weapon changed
        // or the game has ended.
        if (currentWeapon != reloadingWeapon ||
            (playerHealth != null && playerHealth.IsDead) ||
            (waveSpawner != null && waveSpawner.IsVictory))
        {
            isReloading = false;

            ReloadStateChanged?.Invoke(false);
            UpdateAnimationStates();

            yield break;
        }

        int ammoNeeded =
            targetMagazineSize - weaponAmmo[index];

        int ammoToLoad = Mathf.Min(
            ammoNeeded,
            weaponReserve[index]
        );

        // Transfer ammunition from reserve to magazine.
        weaponAmmo[index] += ammoToLoad;
        weaponReserve[index] -= ammoToLoad;

        isReloading = false;

        NotifyAmmoChanged();
        ReloadStateChanged?.Invoke(false);
        UpdateAnimationStates();

        // Resume firing through the Update method.
    }

    #endregion

    #region Weapon Aiming

    private Transform GetAimTransform(WeaponType weapon)
    {
        switch (weapon)
        {
            case WeaponType.Shotgun:
                return shotgunView.aimTransform != null
                    ? shotgunView.aimTransform
                    : shotgunView.weaponRoot != null
                        ? shotgunView.weaponRoot.transform
                        : null;

            case WeaponType.LaserGun:
                return laserView.aimTransform != null
                    ? laserView.aimTransform
                    : laserView.weaponRoot != null
                        ? laserView.weaponRoot.transform
                        : null;

            default:
                return fpsWeaponTransform;
        }
    }

    private void CacheHipFirePose(WeaponType weapon)
    {
        Transform weaponTransform =
            GetAimTransform(weapon);

        if (weaponTransform == null)
        {
            return;
        }

        int index = (int)weapon;

        hipFirePositions[index] =
            weaponTransform.localPosition;

        hipFireRotations[index] =
            weaponTransform.localRotation;

        // Store a separate recoil-free weapon pose.
        baseWeaponPositions[index] =
            hipFirePositions[index];

        baseWeaponRotations[index] =
            hipFireRotations[index];
    }

    private void ResetWeaponPose(WeaponType weapon)
    {
        ResetRecoil();

        Transform weaponTransform =
            GetAimTransform(weapon);

        if (weaponTransform == null)
        {
            return;
        }

        int index = (int)weapon;

        baseWeaponPositions[index] =
            hipFirePositions[index];

        baseWeaponRotations[index] =
            hipFireRotations[index];

        weaponTransform.localPosition =
            hipFirePositions[index];

        weaponTransform.localRotation =
            hipFireRotations[index];
    }

    private void SetAiming(bool aiming)
    {
        if (isAiming == aiming)
        {
            return;
        }

        isAiming = aiming;
        UpdateAnimationStates();
    }

    /// <summary>
    /// Smoothly transitions between hip-fire and aiming
    /// while applying temporary visual recoil.
    /// </summary>
    private void UpdateAimPosition()
    {
        Transform weaponTransform =
            GetAimTransform(currentWeapon);

        if (weaponTransform == null)
        {
            UpdateRecoilRecovery();
            return;
        }

        int index = (int)currentWeapon;

        Vector3 selectedAimPosition = aimPosition;
        Vector3 selectedAimRotation = aimRotation;

        switch (currentWeapon)
        {
            case WeaponType.Shotgun:
                selectedAimPosition =
                    shotgunView.aimPosition;

                selectedAimRotation =
                    shotgunView.aimRotation;
                break;

            case WeaponType.LaserGun:
                selectedAimPosition =
                    laserView.aimPosition;

                selectedAimRotation =
                    laserView.aimRotation;
                break;
        }

        Vector3 targetPosition = isAiming
            ? selectedAimPosition
            : hipFirePositions[index];

        Quaternion targetRotation = isAiming
            ? Quaternion.Euler(selectedAimRotation)
            : hipFireRotations[index];

        float transition = Mathf.Clamp01(
            aimTransitionSpeed * Time.deltaTime
        );

        // Update the base aiming pose independently of recoil.
        baseWeaponPositions[index] = Vector3.Lerp(
            baseWeaponPositions[index],
            targetPosition,
            transition
        );

        baseWeaponRotations[index] = Quaternion.Slerp(
            baseWeaponRotations[index],
            targetRotation,
            transition
        );

        Vector3 finalPosition =
            baseWeaponPositions[index];

        Quaternion finalRotation =
            baseWeaponRotations[index];

        // Apply recoil only to the final visual pose.
        ApplyRecoilOffset(
            weaponTransform,
            ref finalPosition,
            ref finalRotation
        );

        weaponTransform.localPosition = finalPosition;
        weaponTransform.localRotation = finalRotation;

        // Recover smoothly without changing the base pose.
        UpdateRecoilRecovery();
    }

    #endregion

    #region Animation Management

    private Animator GetCurrentFPSAnimator()
    {
        switch (currentWeapon)
        {
            case WeaponType.Shotgun:
                return shotgunView.animator;

            case WeaponType.LaserGun:
                return laserView.animator;

            default:
                return fpsAnimator;
        }
    }

    private void UpdateAnimationStates()
    {
        SetAnimatorBool(
            soldierAnimator,
            "Reloading",
            isReloading
        );

        SetAnimatorBool(
            soldierAnimator,
            "Aiming",
            isAiming
        );

        Animator activeAnimator =
            GetCurrentFPSAnimator();

        SetAnimatorBool(
            activeAnimator,
            "reloading",
            isReloading
        );

        SetAnimatorBool(
            activeAnimator,
            "aiming",
            isAiming && !isReloading
        );
    }

    private void SetAnimatorBool(
        Animator animator,
        string parameterName,
        bool value)
    {
        if (animator == null ||
            animator.runtimeAnimatorController == null ||
            !animator.isActiveAndEnabled)
        {
            return;
        }

        foreach (AnimatorControllerParameter parameter
                 in animator.parameters)
        {
            if (parameter.name == parameterName &&
                parameter.type ==
                AnimatorControllerParameterType.Bool)
            {
                animator.SetBool(parameterName, value);
                return;
            }
        }
    }

    #endregion

    #region Hitmarker Feedback

    private void InitializeHitmarker()
    {
        if (hitmarkerGroup == null)
        {
            return;
        }

        hitmarkerGraphics =
            hitmarkerGroup.GetComponentsInChildren<Graphic>(true);

        hitmarkerGroup.interactable = false;
        hitmarkerGroup.blocksRaycasts = false;

        HideHitmarker();
    }

    private void ShowHitmarker(bool enemyKilled)
    {
        if (hitmarkerGroup == null ||
            hitmarkerGraphics == null)
        {
            return;
        }

        Color markerColor = enemyKilled
            ? killHitmarkerColor
            : hitmarkerColor;

        foreach (Graphic graphic in hitmarkerGraphics)
        {
            if (graphic != null)
            {
                graphic.color = markerColor;
            }
        }

        hitmarkerGroup.alpha = 1f;
        hitmarkerTimeRemaining = hitmarkerDuration;
    }

    private void UpdateHitmarker()
    {
        if (hitmarkerTimeRemaining <= 0f)
        {
            return;
        }

        hitmarkerTimeRemaining -= Time.deltaTime;

        if (hitmarkerTimeRemaining <= 0f)
        {
            HideHitmarker();
        }
    }

    private void HideHitmarker()
    {
        hitmarkerTimeRemaining = 0f;

        if (hitmarkerGroup != null)
        {
            hitmarkerGroup.alpha = 0f;
        }
    }

    private void PlayHitmarkerSound(bool enemyKilled)
    {
        if (hitmarkerAudioSource == null)
        {
            return;
        }

        if (enemyKilled && killHitmarkerSound != null)
        {
            hitmarkerAudioSource.PlayOneShot(
                killHitmarkerSound,
                killHitmarkerVolume
            );

            return;
        }

        if (hitmarkerSound != null)
        {
            hitmarkerAudioSource.PlayOneShot(
                hitmarkerSound,
                hitmarkerVolume
            );
        }
    }

    #endregion

    #region Input Callbacks

    public void OnAttack(InputValue value)
    {
        isFiringHeld = value.isPressed;

        if (!isFiringHeld)
        {
            waitForAttackRelease = false;
            return;
        }

        if (CanUseWeapons())
        {
            Fire();
        }
    }

    public void OnReload(InputValue value)
    {
        if (value.isPressed && CanUseWeapons())
        {
            TryReload();
        }
    }

    public void OnAim(InputValue value)
    {
        if (CanUseWeapons())
        {
            SetAiming(value.isPressed);
        }
    }

    public void OnWeapon1(InputValue value)
    {
        if (value.isPressed)
        {
            EquipWeapon(WeaponType.AssaultRifle);
        }
    }

    public void OnWeapon2(InputValue value)
    {
        if (value.isPressed)
        {
            EquipWeapon(WeaponType.Shotgun);
        }
    }

    public void OnWeapon3(InputValue value)
    {
        if (value.isPressed)
        {
            EquipWeapon(WeaponType.LaserGun);
        }
    }

    #endregion
}
