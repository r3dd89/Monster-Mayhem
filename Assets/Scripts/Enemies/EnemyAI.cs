using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Controls melee enemy navigation, player pursuit, and combat.
/// Automatically finds and pursues the player after spawning.
/// Uses Chase and Attack states with two melee animations.
/// Requires a clear line of sight before attacking.
/// Plays detection and attack sounds during combat.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyHealth))]
public class EnemyAI : MonoBehaviour
{
    #region Enemy States

    private enum EnemyState
    {
        Idle,
        Chase,
        Attack
    }

    #endregion

    #region Serialized Fields

    [Header("Component References")]
    [SerializeField] private NavMeshAgent navAgent;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private Animator enemyAnimator;

    [Space(10)]
    [Header("Target Settings")]
    [SerializeField] private Transform playerTarget;

    [Space(10)]
    [Header("Combat Settings")]

    [SerializeField, Range(0.1f, 15f)]
    private float attackRange = 5f;

    [SerializeField, Range(1f, 50f)]
    private float attackDamage = 20f;

    [SerializeField, Range(0.1f, 5f)]
    private float attackCooldown = 1.5f;

    [SerializeField, Range(0f, 2f)]
    private float attackHitDelay = 0.4f;

    [Space(10)]
    [Header("Line of Sight Settings")]

    [Tooltip("Layers that can block melee attacks.")]
    [SerializeField]
    private LayerMask lineOfSightLayers =
        Physics.DefaultRaycastLayers;

    [Tooltip("Height above the enemy's position used for melee visibility checks.")]
    [SerializeField, Range(0.5f, 3f)]
    private float attackOriginHeight = 1f;

    [Space(10)]
    [Header("Navigation Settings")]

    [SerializeField, Range(0.05f, 1f)]
    private float pathUpdateInterval = 0.2f;

    [SerializeField, Range(90f, 720f)]
    private float rotationSpeed = 360f;

    [Space(10)]
    [Header("Enemy Audio Settings")]

    [SerializeField]
    private AudioSource enemyAudioSource;

    [Space(10)]
    [Header("Detection Audio Settings")]

    [SerializeField]
    private AudioClip[] detectionSounds;

    [SerializeField, Range(0f, 1f)]
    private float detectionVolume = 0.9f;

    [Space(10)]
    [Header("Attack Audio Settings")]

    [SerializeField]
    private AudioClip[] attackSounds;

    [SerializeField, Range(0f, 1f)]
    private float attackVolume = 0.8f;

    #endregion

    #region Private Fields

    private PlayerHealth playerHealth;
    private CharacterController playerCollider;

    private EnemyState currentState = EnemyState.Idle;

    private float nextPathUpdate;
    private float nextAttackTime;
    private float nextPlayerSearchTime;

    // Prevent repeated scene searches every frame.
    private const float PlayerSearchInterval = 1f;

    // Prevent the detection screech from playing
    // repeatedly while chasing the player.
    private bool hasPlayedDetectionSound;

    // Cache Animator parameter IDs.
    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    private static readonly int AttackHash =
        Animator.StringToHash("Attack");

    private static readonly int TypeHash =
        Animator.StringToHash("Type");

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Locate required components if they
        // have not been assigned in the Inspector.
        if (navAgent == null)
        {
            navAgent = GetComponent<NavMeshAgent>();
        }

        if (enemyHealth == null)
        {
            enemyHealth = GetComponent<EnemyHealth>();
        }

        if (enemyAnimator == null)
        {
            enemyAnimator = GetComponent<Animator>();
        }

        // Find an existing AudioSource if available.
        // EnemyHealth may also use this AudioSource.
        if (enemyAudioSource == null)
        {
            enemyAudioSource = GetComponent<AudioSource>();
        }

        // Reset detection audio for this enemy instance.
        hasPlayedDetectionSound = false;

        // Use an assigned target or locate
        // the player automatically.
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
        // Dead enemies must not continue moving or attacking.
        if (enemyHealth.IsDead)
        {
            return;
        }

        // Locate the player if the reference is missing.
        if (playerTarget == null &&
            Time.time >= nextPlayerSearchTime)
        {
            FindPlayer();

            nextPlayerSearchTime =
                Time.time + PlayerSearchInterval;
        }

        // Navigation requires an active NavMesh Agent.
        if (!navAgent.enabled || !navAgent.isOnNavMesh)
        {
            return;
        }

        // Remain idle until a valid player is available.
        if (playerTarget == null)
        {
            HandleIdle();
            UpdateAnimation();
            return;
        }

        // Stop pursuing when the player is defeated.
        if (playerHealth != null && playerHealth.IsDead)
        {
            HandleIdle();
            UpdateAnimation();
            return;
        }

        // Determine whether to chase or attack.
        UpdateEnemyState();

        // Synchronize movement with the Animator.
        UpdateAnimation();
    }

    #endregion

    #region Player Detection

    /// <summary>
    /// Finds the active player so instantiated
    /// enemies can acquire their target automatically.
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
    /// Determines whether a solid environmental
    /// obstacle separates the enemy from the player.
    /// Other enemies do not block melee attacks.
    /// </summary>
    private bool HasClearLineOfSight()
    {
        // A valid living player is required.
        if (playerTarget == null ||
            playerHealth == null ||
            playerHealth.IsDead ||
            playerCollider == null ||
            !playerCollider.enabled)
        {
            return false;
        }

        // Start the visibility check near
        // the enemy's torso.
        Vector3 attackOrigin =
            transform.position +
            Vector3.up * attackOriginHeight;

        // Aim toward the center of the player's
        // CharacterController.
        Vector3 attackTarget =
            playerCollider.bounds.center;

        Vector3 direction =
            attackTarget - attackOrigin;

        float distance = direction.magnitude;

        // Allow contact when both positions
        // are effectively overlapping.
        if (distance <= 0.01f)
        {
            return true;
        }

        // Retrieve colliders between the enemy
        // and the player.
        RaycastHit[] hits = Physics.RaycastAll(
            attackOrigin,
            direction.normalized,
            distance,
            lineOfSightLayers,
            QueryTriggerInteraction.Ignore
        );

        float closestDistance = float.PositiveInfinity;
        Collider closestCollider = null;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
            {
                continue;
            }

            // Ignore this enemy's own colliders.
            if (hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            // Allow multiple enemies to surround
            // and attack the player.
            EnemyHealth blockingEnemy =
                hit.collider.GetComponentInParent<EnemyHealth>();

            if (blockingEnemy != null)
            {
                continue;
            }

            // Retain the closest relevant collider.
            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closestCollider = hit.collider;
            }
        }

        // No blocking collider was detected.
        // This also handles close-range overlap
        // with the player's collision capsule.
        if (closestCollider == null)
        {
            return true;
        }

        // The closest relevant collider must
        // belong to the intended player.
        PlayerHealth hitPlayer =
            closestCollider.GetComponentInParent<PlayerHealth>();

        return hitPlayer == playerHealth;
    }

    #endregion

    #region State Management

    /// <summary>
    /// Selects enemy behavior according to
    /// the player's distance and line of sight.
    /// </summary>
    private void UpdateEnemyState()
    {
        float distance = GetDistanceToPlayer();

        // Play one detection screech when the
        // enemy first begins engaging the player.
        if (!hasPlayedDetectionSound)
        {
            PlayDetectionSound();

            hasPlayedDetectionSound = true;
        }

        // Attack only when the player is within
        // melee range and no obstacle blocks the attack.
        if (distance <= attackRange &&
            HasClearLineOfSight())
        {
            currentState = EnemyState.Attack;
        }
        else
        {
            currentState = EnemyState.Chase;
        }

        switch (currentState)
        {
            case EnemyState.Idle:
                HandleIdle();
                break;

            case EnemyState.Chase:
                HandleChase();
                break;

            case EnemyState.Attack:
                HandleAttack();
                break;
        }
    }

    #endregion

    #region Enemy Behaviors

    /// <summary>
    /// Stops navigation when the player is
    /// unavailable or has been defeated.
    /// </summary>
    private void HandleIdle()
    {
        currentState = EnemyState.Idle;
        StopNavigation();
    }

    /// <summary>
    /// Continuously pursues the player
    /// using NavMesh pathfinding.
    /// Continues chasing when obstacles block attacks.
    /// </summary>
    private void HandleChase()
    {
        // Allow the agent to move.
        navAgent.isStopped = false;

        // Refresh the destination periodically.
        if (Time.time >= nextPathUpdate)
        {
            navAgent.SetDestination(playerTarget.position);

            nextPathUpdate =
                Time.time + pathUpdateInterval;
        }
    }

    /// <summary>
    /// Stops movement, faces the player, and
    /// attacks when the cooldown has completed.
    /// </summary>
    private void HandleAttack()
    {
        StopNavigation();
        FacePlayer();

        if (Time.time >= nextAttackTime)
        {
            PerformAttack();
        }
    }

    /// <summary>
    /// Stops movement without clearing
    /// the current navigation path.
    /// </summary>
    private void StopNavigation()
    {
        if (navAgent.enabled && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = true;
        }
    }

    #endregion

    #region Attack Handling

    /// <summary>
    /// Randomly selects one of two melee
    /// animations, plays attack audio,
    /// and starts the damage sequence.
    /// </summary>
    private void PerformAttack()
    {
        // Verify that the player remains accessible
        // before beginning the attack animation.
        if (!HasClearLineOfSight())
        {
            currentState = EnemyState.Chase;
            HandleChase();
            return;
        }

        // Prevent attacks from occurring too frequently.
        nextAttackTime = Time.time + attackCooldown;

        if (enemyAnimator != null)
        {
            // Type 0 selects Melee Attack B.
            // Type 1 selects Melee Attack A.
            int attackType = Random.Range(0, 2);

            enemyAnimator.SetInteger(TypeHash, attackType);
            enemyAnimator.SetTrigger(AttackHash);
        }

        // Play an attack sound when the
        // melee attack animation starts.
        PlayAttackSound();

        // Apply damage after the attack windup.
        StartCoroutine(ApplyMeleeDamage());
    }

    /// <summary>
    /// Damages the player after the attack delay,
    /// provided the player remains in melee range
    /// and no obstacle blocks the attack.
    /// </summary>
    private IEnumerator ApplyMeleeDamage()
    {
        yield return new WaitForSeconds(attackHitDelay);

        // Cancel damage if either character is defeated.
        if (enemyHealth.IsDead ||
            playerTarget == null ||
            playerHealth == null ||
            playerHealth.IsDead)
        {
            yield break;
        }

        // Do not damage a player who escaped melee range.
        if (GetDistanceToPlayer() > attackRange)
        {
            yield break;
        }

        // Recheck line of sight after the attack windup.
        // This prevents damage if the player moves
        // behind cover before the attack connects.
        if (!HasClearLineOfSight())
        {
            yield break;
        }

        playerHealth.TakeDamage(attackDamage);
    }

    #endregion

    #region Enemy Audio Handling

    /// <summary>
    /// Plays a random detection screech when
    /// the enemy first begins pursuing the player.
    /// </summary>
    private void PlayDetectionSound()
    {
        PlayRandomSound(
            detectionSounds,
            detectionVolume
        );
    }

    /// <summary>
    /// Plays a random attack sound whenever
    /// a new melee attack begins.
    /// </summary>
    private void PlayAttackSound()
    {
        PlayRandomSound(
            attackSounds,
            attackVolume
        );
    }

    /// <summary>
    /// Selects a random assigned clip and
    /// plays it using the enemy's AudioSource.
    /// </summary>
    private void PlayRandomSound(
        AudioClip[] sounds,
        float volume)
    {
        if (sounds == null || sounds.Length == 0)
        {
            return;
        }

        // Ignore empty audio slots.
        int validCount = 0;

        for (int i = 0; i < sounds.Length; i++)
        {
            if (sounds[i] != null)
            {
                validCount++;
            }
        }

        if (validCount == 0)
        {
            return;
        }

        // Pick a random valid sound.
        int selectedIndex = Random.Range(
            0,
            validCount
        );

        for (int i = 0; i < sounds.Length; i++)
        {
            if (sounds[i] == null)
            {
                continue;
            }

            if (selectedIndex == 0)
            {
                PlayEnemySound(
                    sounds[i],
                    volume
                );

                return;
            }

            selectedIndex--;
        }
    }

    /// <summary>
    /// Plays enemy audio without interrupting
    /// existing attack, damage, or death sounds.
    /// </summary>
    private void PlayEnemySound(
        AudioClip clip,
        float volume)
    {
        if (clip == null)
        {
            return;
        }

        // EnemyHealth can create an AudioSource
        // during its own Awake method, so search
        // again before creating another source.
        if (enemyAudioSource == null)
        {
            enemyAudioSource =
                GetComponent<AudioSource>();
        }

        // Create a 3D AudioSource only if the
        // enemy still does not have one.
        if (enemyAudioSource == null)
        {
            enemyAudioSource =
                gameObject.AddComponent<AudioSource>();

            enemyAudioSource.playOnAwake = false;
            enemyAudioSource.loop = false;
            enemyAudioSource.spatialBlend = 1f;
            enemyAudioSource.minDistance = 2f;
            enemyAudioSource.maxDistance = 20f;
        }

        enemyAudioSource.PlayOneShot(
            clip,
            volume
        );
    }

    #endregion

    #region Rotation Handling

    /// <summary>
    /// Rotates the enemy horizontally
    /// toward the player.
    /// </summary>
    private void FacePlayer()
    {
        Vector3 direction =
            playerTarget.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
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

    #region Utility Methods

    /// <summary>
    /// Calculates horizontal distance
    /// between the enemy and player.
    /// </summary>
    private float GetDistanceToPlayer()
    {
        Vector3 offset =
            playerTarget.position - transform.position;

        offset.y = 0f;

        return offset.magnitude;
    }

    #endregion

    #region Animation Handling

    /// <summary>
    /// Updates the locomotion animation
    /// based on the NavMesh Agent's velocity.
    /// </summary>
    private void UpdateAnimation()
    {
        if (enemyAnimator == null)
        {
            return;
        }

        float movementSpeed = navAgent.velocity.magnitude;

        enemyAnimator.SetFloat(
            SpeedHash,
            movementSpeed,
            0.1f,
            Time.deltaTime
        );
    }

    #endregion
}