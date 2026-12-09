using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Controls ranged enemy navigation, player pursuit,
/// aiming, shooting, and damage.
/// Requires a clear line of sight before firing.
/// Includes detection audio, rifle audio, muzzle flashes,
/// bullet tracers, and optional impact effects.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(EnemyHealth))]
public class RangedEnemyAI : MonoBehaviour
{
    #region Enemy States

    private enum RangedState
    {
        Idle,
        Chase,
        Aim
    }

    #endregion

    #region Serialized Fields

    [Header("Component References")]
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Animator animator;
    [SerializeField] private EnemyHealth enemyHealth;

    [Space(10)]
    [Header("Current State")]
    [SerializeField]
    private RangedState currentState = RangedState.Idle;

    [Space(10)]
    [Header("Target Settings")]
    [SerializeField] private Transform playerTarget;

    [Space(10)]
    [Header("Combat Settings")]
    [SerializeField, Range(0.1f, 30f)]
    private float attackRange = 12f;

    [SerializeField, Range(0f, 50f)]
    private float attackDamage = 10f;

    [SerializeField, Range(0.1f, 5f)]
    private float attackCooldown = 1.5f;

    [Space(10)]
    [Header("Navigation Settings")]
    [SerializeField, Range(0.05f, 1f)]
    private float pathUpdateInterval = 0.2f;

    [SerializeField, Range(90f, 720f)]
    private float rotationSpeed = 360f;

    [Space(10)]
    [Header("Shooting Settings")]
    [SerializeField, Range(0.5f, 3f)]
    private float shotOriginHeight = 1.4f;

    [Space(10)]
    [Header("Line of Sight Settings")]

    [Tooltip("Layers that can block enemy vision and rifle shots.")]
    [SerializeField]
    private LayerMask lineOfSightLayers =
        Physics.DefaultRaycastLayers;

    [Space(10)]
    [Header("Enemy Audio Settings")]
    [SerializeField]
    private AudioSource enemyAudioSource;

    [Space(10)]
    [Header("Detection Audio Settings")]
    [SerializeField]
    private AudioClip[] detectionSounds;

    [SerializeField, Range(0f, 1f)]
    private float detectionVolume = 0.8f;

    [Space(10)]
    [Header("Shooting Audio Settings")]
    [SerializeField]
    private AudioClip[] shootingSounds;

    [SerializeField, Range(0f, 1f)]
    private float shootingVolume = 0.8f;

    [Space(10)]
    [Header("Muzzle Flash Settings")]
    [SerializeField]
    private Transform muzzlePoint;

    [SerializeField]
    private GameObject muzzleFlashPrefab;

    [SerializeField, Min(0.05f)]
    private float muzzleFlashLifetime = 0.25f;

    [SerializeField]
    private Vector3 muzzleFlashRotationOffset =
        Vector3.zero;

    [Space(10)]
    [Header("Bullet Tracer Settings")]
    [SerializeField]
    private bool showBulletTracer = true;

    [SerializeField]
    private Material tracerMaterial;

    [SerializeField]
    private Color tracerColor = Color.red;

    [SerializeField, Min(0.001f)]
    private float tracerWidth = 0.012f;

    [SerializeField, Min(0.01f)]
    private float tracerLifetime = 0.09f;

    [Space(10)]
    [Header("Bullet Impact Settings")]
    [SerializeField]
    private GameObject impactEffectPrefab;

    [SerializeField, Min(0.1f)]
    private float impactEffectLifetime = 1.5f;

    #endregion

    #region Private Fields

    private PlayerHealth playerHealth;
    private CharacterController playerCollider;

    private float nextPathUpdateTime;
    private float nextAttackTime;
    private float nextPlayerSearchTime;

    // Prevent repeated scene searches every frame.
    private const float PlayerSearchInterval = 1f;

    // Play the detection sound once per enemy instance.
    private bool hasPlayedDetectionSound;

    // Cache frequently used Animator parameters.
    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    private static readonly int AimingHash =
        Animator.StringToHash("Aiming");

    private static readonly int ShootHash =
        Animator.StringToHash("Shoot");

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Locate required components if they
        // have not been assigned in the Inspector.
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (enemyHealth == null)
        {
            enemyHealth = GetComponent<EnemyHealth>();
        }

        // Reuse the existing enemy AudioSource.
        EnsureAudioSource();

        hasPlayedDetectionSound = false;

        // Retrieve the player when no target is assigned.
        if (playerTarget != null)
        {
            playerHealth =
                playerTarget.GetComponent<PlayerHealth>();

            playerCollider =
                playerTarget.GetComponent<CharacterController>();
        }
        else
        {
            FindPlayer();
        }
    }

    private void Update()
    {
        // Dead enemies cannot pursue or shoot.
        if (enemyHealth.IsDead)
        {
            return;
        }

        // Search periodically if the target is missing.
        if (playerTarget == null &&
            Time.time >= nextPlayerSearchTime)
        {
            FindPlayer();

            nextPlayerSearchTime =
                Time.time + PlayerSearchInterval;
        }

        // Navigation requires an active, valid agent.
        if (!agent.enabled || !agent.isOnNavMesh)
        {
            return;
        }

        // Remain idle when no player is available.
        if (playerTarget == null)
        {
            UpdateIdle();
            UpdateAnimation();
            return;
        }

        // Stop pursuing after player death.
        if (playerHealth != null && playerHealth.IsDead)
        {
            UpdateIdle();
            UpdateAnimation();
            return;
        }

        // Play one screech when the enemy begins engaging.
        if (!hasPlayedDetectionSound)
        {
            PlayRandomSound(
                detectionSounds,
                detectionVolume
            );

            hasPlayedDetectionSound = true;
        }

        float distanceToPlayer = Vector3.Distance(
            transform.position,
            playerTarget.position
        );

        // The enemy must be within shooting range
        // and have a clear view of the player.
        if (distanceToPlayer > attackRange ||
            !HasClearLineOfSight())
        {
            UpdateChase();
        }
        else
        {
            UpdateAim();
        }

        UpdateAnimation();
    }

    #endregion

    #region Player Detection

    /// <summary>
    /// Locates the active player when an enemy
    /// is instantiated from its prefab.
    /// </summary>
    private void FindPlayer()
    {
        PlayerHealth foundPlayer =
            FindFirstObjectByType<PlayerHealth>();

        if (foundPlayer == null)
        {
            return;
        }

        playerHealth = foundPlayer;
        playerTarget = foundPlayer.transform;

        playerCollider =
            playerTarget.GetComponent<CharacterController>();
    }

    #endregion

    #region Line of Sight Handling

    /// <summary>
    /// Returns the enemy's central shooting height.
    /// Used to prevent the rifle muzzle from bypassing
    /// obstacles when the weapon clips into geometry.
    /// </summary>
    private Vector3 GetBodyShotOrigin()
    {
        return transform.position +
               Vector3.up * shotOriginHeight;
    }

    /// <summary>
    /// Uses the actual rifle muzzle when available.
    /// Falls back to the enemy's central shooting height.
    /// </summary>
    private Vector3 GetShotOrigin()
    {
        return muzzlePoint != null
            ? muzzlePoint.position
            : GetBodyShotOrigin();
    }

    /// <summary>
    /// Finds the closest valid collider along a ray.
    /// Ignores the shooting enemy's own colliders
    /// and trigger colliders.
    /// </summary>
    private bool TryGetClosestHit(
        Vector3 origin,
        Vector3 direction,
        float distance,
        out RaycastHit closestHit)
    {
        closestHit = default;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            direction,
            distance,
            lineOfSightLayers,
            QueryTriggerInteraction.Ignore
        );

        bool foundHit = false;
        float closestDistance = float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
            {
                continue;
            }

            // Ignore colliders belonging to this enemy.
            if (hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            // Retain only the nearest valid collision.
            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closestHit = hit;
                foundHit = true;
            }
        }

        return foundHit;
    }

    /// <summary>
    /// Checks whether an obstacle separates the enemy's
    /// body from its rifle muzzle.
    /// </summary>
    private bool IsMuzzleObstructed()
    {
        Vector3 bodyOrigin = GetBodyShotOrigin();
        Vector3 muzzleOrigin = GetShotOrigin();

        Vector3 direction = muzzleOrigin - bodyOrigin;
        float distance = direction.magnitude;

        if (distance <= 0.01f)
        {
            return false;
        }

        return TryGetClosestHit(
            bodyOrigin,
            direction.normalized,
            distance,
            out _
        );
    }

    /// <summary>
    /// Checks whether the closest collider between
    /// the rifle muzzle and target belongs to the player.
    /// Walls, crates, doors, and other solid obstacles
    /// prevent the enemy from acquiring a clear shot.
    /// </summary>
    private bool HasClearLineOfSight()
    {
        if (playerTarget == null ||
            playerHealth == null ||
            playerHealth.IsDead ||
            playerCollider == null ||
            !playerCollider.enabled)
        {
            return false;
        }

        // Prevent shooting when the rifle clips
        // through an obstacle.
        if (IsMuzzleObstructed())
        {
            return false;
        }

        Vector3 shotOrigin = GetShotOrigin();
        Vector3 shotTarget = playerCollider.bounds.center;

        Vector3 direction = shotTarget - shotOrigin;
        float distance = direction.magnitude;

        if (distance <= 0.01f)
        {
            return false;
        }

        bool hasHit = TryGetClosestHit(
            shotOrigin,
            direction.normalized,
            distance + 0.2f,
            out RaycastHit hit
        );

        if (!hasHit)
        {
            return false;
        }

        PlayerHealth hitPlayer =
            hit.collider.GetComponentInParent<PlayerHealth>();

        // The player must be the first valid collider hit.
        return hitPlayer == playerHealth;
    }

    #endregion

    #region Enemy Behaviors

    /// <summary>
    /// Stops moving and lowers the rifle when
    /// no valid player target is available.
    /// </summary>
    private void UpdateIdle()
    {
        currentState = RangedState.Idle;

        StopMoving();

        animator.SetBool(AimingHash, false);
    }

    /// <summary>
    /// Pursues the player until the enemy is within
    /// shooting range and has a clear line of sight.
    /// </summary>
    private void UpdateChase()
    {
        currentState = RangedState.Chase;

        // Lower the rifle while navigating.
        animator.SetBool(AimingHash, false);

        // Resume navigation around obstacles.
        agent.isStopped = false;

        // Refresh the player's destination periodically.
        if (Time.time >= nextPathUpdateTime)
        {
            agent.SetDestination(playerTarget.position);

            nextPathUpdateTime =
                Time.time + pathUpdateInterval;
        }
    }

    /// <summary>
    /// Stops movement, faces the player,
    /// and attempts a ranged attack.
    /// </summary>
    private void UpdateAim()
    {
        currentState = RangedState.Aim;

        StopMoving();
        FacePlayer();

        animator.SetBool(AimingHash, true);

        TryShoot();
    }

    #endregion

    #region Ranged Combat

    /// <summary>
    /// Fires a raycast from the rifle muzzle.
    /// Damage is applied only when the player is
    /// the closest valid collider hit.
    /// </summary>
    private void TryShoot()
    {
        // Do not fire until the cooldown has completed.
        if (Time.time < nextAttackTime)
        {
            return;
        }

        // Validate the player before attempting a shot.
        if (playerHealth == null ||
            playerHealth.IsDead ||
            playerCollider == null ||
            !playerCollider.enabled)
        {
            return;
        }

        // Recheck muzzle obstruction immediately
        // before firing.
        if (IsMuzzleObstructed())
        {
            UpdateChase();
            return;
        }

        // Use the same origin for damage and visuals.
        Vector3 shotOrigin = GetShotOrigin();
        Vector3 shotTarget = playerCollider.bounds.center;

        Vector3 shotDirection = shotTarget - shotOrigin;
        float shotDistance = shotDirection.magnitude;

        if (shotDistance <= 0.01f)
        {
            return;
        }

        // Check the actual shot for environmental obstacles.
        bool hasHit = TryGetClosestHit(
            shotOrigin,
            shotDirection.normalized,
            shotDistance + 0.2f,
            out RaycastHit hit
        );

        if (!hasHit)
        {
            UpdateChase();
            return;
        }

        PlayerHealth hitPlayer =
            hit.collider.GetComponentInParent<PlayerHealth>();

        // Do not shoot if an obstacle or another enemy
        // blocks the intended player target.
        if (hitPlayer != playerHealth ||
            hitPlayer.IsDead)
        {
            UpdateChase();
            return;
        }

        // Schedule the next available shot.
        nextAttackTime = Time.time + attackCooldown;

        // Trigger the existing rifle shooting animation.
        animator.SetTrigger(ShootHash);

        // Apply damage only after confirming a clear hit.
        hitPlayer.TakeDamage(attackDamage);

        // Play the existing laser/gunshot audio.
        PlayRandomSound(
            shootingSounds,
            shootingVolume
        );

        // Display the muzzle flash.
        SpawnMuzzleFlash(
            shotOrigin,
            shotDirection.normalized
        );

        // Display a tracer ending at the actual hit point.
        SpawnBulletTracer(
            shotOrigin,
            hit.point
        );

        // Display the optional impact effect.
        SpawnImpactEffect(
            hit.point,
            hit.normal
        );

        // TODO: Implement ammunition and reloading.
        // TODO: Implement close-range rifle bash combat.
    }

    #endregion

    #region Muzzle Flash Effects

    /// <summary>
    /// Creates a temporary muzzle flash at the
    /// assigned rifle muzzle position.
    /// </summary>
    private void SpawnMuzzleFlash(
        Vector3 visualOrigin,
        Vector3 shotDirection)
    {
        if (muzzleFlashPrefab == null)
        {
            return;
        }

        // Use the muzzle Transform's rotation when available.
        Quaternion baseRotation = muzzlePoint != null
            ? muzzlePoint.rotation
            : Quaternion.LookRotation(shotDirection);

        // Allow prefab orientation adjustments in Inspector.
        Quaternion flashRotation =
            baseRotation *
            Quaternion.Euler(muzzleFlashRotationOffset);

        GameObject flash = Instantiate(
            muzzleFlashPrefab,
            visualOrigin,
            flashRotation
        );

        // Restart particle systems included in the prefab.
        ParticleSystem[] particles =
            flash.GetComponentsInChildren<ParticleSystem>();

        foreach (ParticleSystem particle in particles)
        {
            particle.Play();
        }

        // Remove the temporary effect automatically.
        Destroy(flash, muzzleFlashLifetime);
    }

    #endregion

    #region Bullet Tracer Effects

    /// <summary>
    /// Creates a brief visual line from the muzzle
    /// to the actual raycast hit location.
    /// This does not apply additional damage.
    /// </summary>
    private void SpawnBulletTracer(
        Vector3 startPosition,
        Vector3 endPosition)
    {
        if (!showBulletTracer ||
            tracerMaterial == null)
        {
            return;
        }

        GameObject tracerObject =
            new GameObject("Enemy Bullet Tracer");

        LineRenderer tracer =
            tracerObject.AddComponent<LineRenderer>();

        // Configure the line appearance.
        tracer.material = tracerMaterial;
        tracer.useWorldSpace = true;

        tracer.positionCount = 2;

        tracer.startWidth = tracerWidth;
        tracer.endWidth = tracerWidth;

        tracer.startColor = tracerColor;
        tracer.endColor = tracerColor;

        tracer.alignment = LineAlignment.View;

        // Reduce unnecessary lighting calculations.
        tracer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        tracer.receiveShadows = false;

        // Connect the rifle muzzle to the hit position.
        tracer.SetPosition(0, startPosition);
        tracer.SetPosition(1, endPosition);

        // Keep the tracer visible only briefly.
        Destroy(tracerObject, tracerLifetime);
    }

    #endregion

    #region Bullet Impact Effects

    /// <summary>
    /// Spawns an optional visual effect when
    /// the ranged attack hits a collider.
    /// </summary>
    private void SpawnImpactEffect(
        Vector3 hitPosition,
        Vector3 hitNormal)
    {
        if (impactEffectPrefab == null)
        {
            return;
        }

        Quaternion impactRotation =
            Quaternion.LookRotation(hitNormal);

        GameObject impact = Instantiate(
            impactEffectPrefab,
            hitPosition,
            impactRotation
        );

        // Play any particle systems in the prefab.
        ParticleSystem[] particles =
            impact.GetComponentsInChildren<ParticleSystem>();

        foreach (ParticleSystem particle in particles)
        {
            particle.Play();
        }

        // Remove the temporary effect automatically.
        Destroy(impact, impactEffectLifetime);
    }

    #endregion

    #region Enemy Audio Handling

    /// <summary>
    /// Reuses an existing AudioSource or creates
    /// a 3D AudioSource for the enemy.
    /// </summary>
    private void EnsureAudioSource()
    {
        if (enemyAudioSource == null)
        {
            enemyAudioSource = GetComponent<AudioSource>();
        }

        if (enemyAudioSource != null)
        {
            return;
        }

        enemyAudioSource =
            gameObject.AddComponent<AudioSource>();

        enemyAudioSource.playOnAwake = false;
        enemyAudioSource.loop = false;

        // Enemy sounds should be heard in 3D space.
        enemyAudioSource.spatialBlend = 1f;

        enemyAudioSource.minDistance = 2f;
        enemyAudioSource.maxDistance = 20f;
    }

    /// <summary>
    /// Selects a random nonempty audio clip
    /// and plays it at the assigned volume.
    /// </summary>
    private void PlayRandomSound(
        AudioClip[] sounds,
        float volume)
    {
        if (sounds == null || sounds.Length == 0)
        {
            return;
        }

        int validCount = 0;

        // Count assigned clips.
        foreach (AudioClip sound in sounds)
        {
            if (sound != null)
            {
                validCount++;
            }
        }

        if (validCount == 0)
        {
            return;
        }

        int selectedIndex =
            Random.Range(0, validCount);

        // Select a random assigned clip.
        foreach (AudioClip sound in sounds)
        {
            if (sound == null)
            {
                continue;
            }

            if (selectedIndex == 0)
            {
                PlayEnemySound(sound, volume);
                return;
            }

            selectedIndex--;
        }
    }

    /// <summary>
    /// Plays enemy audio without interrupting
    /// other sounds already playing.
    /// </summary>
    private void PlayEnemySound(
        AudioClip clip,
        float volume)
    {
        if (clip == null)
        {
            return;
        }

        EnsureAudioSource();

        if (enemyAudioSource == null)
        {
            return;
        }

        enemyAudioSource.PlayOneShot(
            clip,
            volume
        );
    }

    #endregion

    #region Movement Helpers

    /// <summary>
    /// Stops the enemy and clears its navigation path.
    /// </summary>
    private void StopMoving()
    {
        agent.isStopped = true;

        if (agent.hasPath)
        {
            agent.ResetPath();
        }
    }

    /// <summary>
    /// Rotates the enemy horizontally toward the player.
    /// </summary>
    private void FacePlayer()
    {
        Vector3 direction =
            playerTarget.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    #endregion

    #region Animation Handling

    /// <summary>
    /// Updates the movement animation to match
    /// the NavMesh Agent's current movement speed.
    /// </summary>
    private void UpdateAnimation()
    {
        animator.SetFloat(
            SpeedHash,
            agent.isStopped ? 0f : agent.velocity.magnitude
        );
    }

    #endregion
}