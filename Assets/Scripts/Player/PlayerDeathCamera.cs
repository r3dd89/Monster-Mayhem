using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles player character visibility and death presentation.
/// Supports both first-person arms and full-body characters.
/// Plays the death animation, moves the camera behind the
/// soldier, and displays the Game Over menu.
/// </summary>
[RequireComponent(typeof(PlayerHealth))]
public class PlayerDeathCamera : MonoBehaviour
{
    #region Character Presentation Mode

    private enum CharacterPresentationMode
    {
        FPSArms,
        FullBody
    }

    #endregion

    #region Serialized Fields

    [Header("Character Presentation Settings")]

    [Tooltip("Determines which character is visible during gameplay.")]
    [SerializeField]
    private CharacterPresentationMode presentationMode =
        CharacterPresentationMode.FPSArms;

    [Space(10)]
    [Header("Camera References")]

    [Tooltip("The player's existing first-person camera.")]
    [SerializeField]
    private Camera playerCamera;

    [Tooltip("The Space Soldier character transform.")]
    [SerializeField]
    private Transform soldierTransform;

    [Space(10)]
    [Header("Death Camera Settings")]

    [Tooltip("Time required for the camera to pull behind the soldier.")]
    [SerializeField, Range(0.1f, 4f)]
    private float pullbackDuration = 1.2f;

    [Tooltip("Distance behind the soldier during the death sequence.")]
    [SerializeField, Range(1f, 6f)]
    private float cameraDistance = 3f;

    [Tooltip("Height of the camera above the soldier.")]
    [SerializeField, Range(0.5f, 4f)]
    private float cameraHeight = 1.8f;

    [Tooltip("Height of the point the camera looks toward.")]
    [SerializeField, Range(0.1f, 3f)]
    private float lookAtHeight = 1f;

    [Space(10)]
    [Header("Death Animation Settings")]

    [Tooltip("Animator controlling the full-body Space Soldier.")]
    [SerializeField]
    private Animator soldierAnimator;

    [Tooltip("Name of the existing death Bool parameter.")]
    [SerializeField]
    private string deathBoolName = "Dead";

    [Space(10)]
    [Header("Character Visibility")]

    [Tooltip("The Easy FPS arms and rifle.")]
    [SerializeField]
    private GameObject fpsCharacter;

    [Tooltip("The full-body PolygonR Space Soldier.")]
    [SerializeField]
    private GameObject fullBodySoldier;

    [Tooltip("The original rifle attached to the soldier's hand.")]
    [SerializeField]
    private GameObject originalRifleVisualRoot;

    [Tooltip("Layer containing the hidden head and helmet meshes.")]
    [SerializeField]
    private string hiddenHeadLayerName = "FirstPersonHidden";

    [Space(10)]
    [Header("Game Over Settings")]

    [Tooltip("Optional Game Over UI panel.")]
    [SerializeField]
    private GameObject gameOverPanel;

    [Tooltip("Total time before displaying the Game Over panel.")]
    [SerializeField, Range(0f, 8f)]
    private float gameOverDelay = 3f;

    [Tooltip("Pause gameplay after displaying Game Over.")]
    [SerializeField]
    private bool pauseOnGameOver = true;

    [Tooltip("Unlock the cursor so Game Over buttons can be selected.")]
    [SerializeField]
    private bool unlockCursorOnGameOver = true;

    #endregion

    #region Private Fields

    private PlayerHealth playerHealth;

    private bool deathSequenceStarted;

    // Stores the full-body character's renderers.
    private Renderer[] soldierRenderers;

    // Stores the original rifle's renderers.
    private Renderer[] originalRifleRenderers;

    // Preserves the rifle's original active state.
    private bool originalRifleWasActive;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Cache the existing PlayerHealth component.
        playerHealth = GetComponent<PlayerHealth>();

        deathSequenceStarted = false;

        // Find the camera assigned to PlayerInput
        // if no camera was assigned manually.
        if (playerCamera == null)
        {
            PlayerInput playerInput =
                GetComponent<PlayerInput>();

            if (playerInput != null)
            {
                playerCamera = playerInput.camera;
            }
        }

        // Find the existing player camera if needed.
        if (playerCamera == null)
        {
            playerCamera =
                GetComponentInChildren<Camera>(true);
        }

        // Find the soldier from its assigned Transform.
        if (fullBodySoldier == null &&
            soldierTransform != null)
        {
            fullBodySoldier = soldierTransform.gameObject;
        }

        // Assign the soldier Transform if necessary.
        if (soldierTransform == null &&
            fullBodySoldier != null)
        {
            soldierTransform = fullBodySoldier.transform;
        }

        // Preserve the original fallback.
        if (soldierTransform == null)
        {
            soldierTransform = transform;
        }

        // Find the soldier Animator if needed.
        if (soldierAnimator == null &&
            fullBodySoldier != null)
        {
            soldierAnimator =
                fullBodySoldier.GetComponentInChildren
                <Animator>(true);
        }

        // Cache visual components before changing visibility.
        CacheCharacterRenderers();

        // Initialize the selected character presentation.
        SetGameplayVisibility();

        // Reset the existing Dead Bool.
        if (HasDeadBoolParameter())
        {
            soldierAnimator.SetBool(deathBoolName, false);
        }

        // Hide the Game Over panel at startup.
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    private void Update()
    {
        // Detect player death and start the sequence once.
        if (!deathSequenceStarted &&
            playerHealth != null &&
            playerHealth.IsDead)
        {
            BeginDeathSequence();
        }
    }

    #endregion

    #region Character Visibility

    /// <summary>
    /// Finds the full-body soldier and rifle renderers.
    /// Keeps the original skeleton and Animator available.
    /// </summary>
    private void CacheCharacterRenderers()
    {
        if (fullBodySoldier != null)
        {
            // Keep the soldier active so its Animator
            // remains available during gameplay and death.
            if (!fullBodySoldier.activeSelf)
            {
                fullBodySoldier.SetActive(true);
            }

            soldierRenderers =
                fullBodySoldier.GetComponentsInChildren
                <Renderer>(true);
        }

        if (originalRifleVisualRoot != null)
        {
            originalRifleWasActive =
                originalRifleVisualRoot.activeSelf;

            originalRifleRenderers =
                originalRifleVisualRoot
                .GetComponentsInChildren<Renderer>(true);
        }
    }

    /// <summary>
    /// Configures character visibility according to
    /// the selected presentation mode.
    /// </summary>
    private void SetGameplayVisibility()
    {
        switch (presentationMode)
        {
            case CharacterPresentationMode.FPSArms:

                // Preserve the original FPS presentation.
                if (fpsCharacter != null)
                {
                    fpsCharacter.SetActive(true);
                }

                SetSoldierVisible(false);
                SetOriginalRifleVisible(false);

                break;

            case CharacterPresentationMode.FullBody:

                // Disable the separate Easy FPS character.
                if (fpsCharacter != null)
                {
                    fpsCharacter.SetActive(false);
                }

                // Keep the PolygonR character visible.
                SetSoldierVisible(true);

                // Display the original sci-fi rifle.
                SetOriginalRifleVisible(true);

                // Hide head meshes from the gameplay camera
                // to reduce first-person camera clipping.
                HideHeadMeshes();

                break;
        }
    }

    /// <summary>
    /// Controls full-body soldier renderers without
    /// disabling the Animator or skeleton.
    /// </summary>
    private void SetSoldierVisible(bool visible)
    {
        if (fullBodySoldier == null)
        {
            return;
        }

        if (!fullBodySoldier.activeSelf)
        {
            fullBodySoldier.SetActive(true);
        }

        if (soldierRenderers == null)
        {
            soldierRenderers =
                fullBodySoldier.GetComponentsInChildren
                <Renderer>(true);
        }

        foreach (Renderer bodyRenderer in soldierRenderers)
        {
            if (bodyRenderer == null)
            {
                continue;
            }

            // The original rifle is controlled separately.
            if (originalRifleVisualRoot != null &&
                bodyRenderer.transform.IsChildOf(
                    originalRifleVisualRoot.transform))
            {
                continue;
            }

            bodyRenderer.enabled = visible;
        }
    }

    /// <summary>
    /// Controls the original soldier rifle separately
    /// from the Easy FPS weapon.
    /// </summary>
    private void SetOriginalRifleVisible(bool visible)
    {
        if (originalRifleVisualRoot == null)
        {
            return;
        }

        // Activate the rifle when it needs to be visible.
        if (visible &&
            !originalRifleVisualRoot.activeSelf)
        {
            originalRifleVisualRoot.SetActive(true);
        }

        if (originalRifleRenderers == null)
        {
            originalRifleRenderers =
                originalRifleVisualRoot
                .GetComponentsInChildren<Renderer>(true);
        }

        foreach (Renderer rifleRenderer
                 in originalRifleRenderers)
        {
            if (rifleRenderer != null)
            {
                rifleRenderer.enabled = visible;
            }
        }

        // Preserve the rifle's original inactive state
        // when using the FPS arms presentation.
        if (!visible &&
            !originalRifleWasActive)
        {
            originalRifleVisualRoot.SetActive(false);
        }
    }

    /// <summary>
    /// Excludes the hidden head layer from the
    /// first-person gameplay camera.
    /// </summary>
    private void HideHeadMeshes()
    {
        int headLayer =
            LayerMask.NameToLayer(hiddenHeadLayerName);

        if (headLayer < 0)
        {
            return;
        }

        // Hide the head from the camera without
        // disabling the character's skeleton.
        if (playerCamera != null)
        {
            playerCamera.cullingMask &= ~(1 << headLayer);
        }
    }

    /// <summary>
    /// Ensures the complete soldier is visible
    /// during the death presentation.
    /// </summary>
    private void SetDeathVisibility()
    {
        // Disable the Easy FPS arms if assigned.
        if (fpsCharacter != null)
        {
            fpsCharacter.SetActive(false);
        }

        // Reveal or maintain the full-body soldier.
        SetSoldierVisible(true);

        // Keep the original rifle visible.
        SetOriginalRifleVisible(true);

        // Restore visibility of hidden head meshes.
        ShowHeadMeshes();
    }

    /// <summary>
    /// Includes the hidden head layer in the camera mask
    /// and restores head renderers at death.
    /// </summary>
    private void ShowHeadMeshes()
    {
        int headLayer =
            LayerMask.NameToLayer(hiddenHeadLayerName);

        if (headLayer < 0)
        {
            Debug.LogWarning(
                "PlayerDeathCamera: Hidden head layer " +
                "was not found: " + hiddenHeadLayerName,
                this
            );

            return;
        }

        // Restore camera visibility for the head layer.
        if (playerCamera != null)
        {
            playerCamera.cullingMask |= 1 << headLayer;
        }

        // Ensure head renderers are enabled.
        if (soldierRenderers != null)
        {
            foreach (Renderer bodyRenderer in soldierRenderers)
            {
                if (bodyRenderer != null &&
                    bodyRenderer.gameObject.layer == headLayer)
                {
                    bodyRenderer.enabled = true;
                }
            }
        }
    }

    #endregion

    #region Death Sequence

    /// <summary>
    /// Updates character visibility, plays the death
    /// animation, and starts the camera sequence.
    /// </summary>
    private void BeginDeathSequence()
    {
        if (deathSequenceStarted)
        {
            return;
        }

        deathSequenceStarted = true;

        // Prepare the complete soldier for the death camera.
        SetDeathVisibility();

        // Activate the existing death animation.
        PlayDeathAnimation();

        // Keep Game Over hidden during the death sequence.
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        StartCoroutine(DeathSequenceRoutine());
    }

    /// <summary>
    /// Moves the camera and waits until the configured
    /// delay has passed before displaying Game Over.
    /// </summary>
    private IEnumerator DeathSequenceRoutine()
    {
        float startTime = Time.unscaledTime;

        if (playerCamera != null)
        {
            // Detach the camera so its movement
            // is independent of the character.
            playerCamera.transform.SetParent(null, true);

            yield return StartCoroutine(PullCameraBack());
        }
        else
        {
            Debug.LogWarning(
                "PlayerDeathCamera requires a camera.",
                this
            );
        }

        // Prevent the menu from interrupting camera movement.
        float elapsedTime =
            Time.unscaledTime - startTime;

        float remainingTime = Mathf.Max(
            0f,
            gameOverDelay - elapsedTime
        );

        if (remainingTime > 0f)
        {
            yield return new WaitForSecondsRealtime(
                remainingTime
            );
        }

        ShowGameOverPanel();
    }

    #endregion

    #region Death Animation

    /// <summary>
    /// Activates the existing Dead Bool parameter
    /// in the soldier's Animator.
    /// </summary>
    private void PlayDeathAnimation()
    {
        if (soldierAnimator == null)
        {
            Debug.LogWarning(
                "PlayerDeathCamera has no Soldier Animator assigned.",
                this
            );

            return;
        }

        // Keep the Animator active during death.
        soldierAnimator.enabled = true;

        // Allow animation to continue when gameplay is paused.
        soldierAnimator.updateMode =
            AnimatorUpdateMode.UnscaledTime;

        if (!HasDeadBoolParameter())
        {
            Debug.LogWarning(
                "Death Bool parameter '" + deathBoolName +
                "' was not found in the Soldier Animator.",
                this
            );

            return;
        }

        // Trigger the existing death animation.
        soldierAnimator.SetBool(
            deathBoolName,
            true
        );
    }

    /// <summary>
    /// Verifies that the Animator contains the
    /// configured death Bool parameter.
    /// </summary>
    private bool HasDeadBoolParameter()
    {
        if (soldierAnimator == null ||
            soldierAnimator.runtimeAnimatorController == null)
        {
            return false;
        }

        foreach (AnimatorControllerParameter parameter
                 in soldierAnimator.parameters)
        {
            if (parameter.name == deathBoolName &&
                parameter.type ==
                AnimatorControllerParameterType.Bool)
            {
                return true;
            }
        }

        return false;
    }

    #endregion

    #region Camera Transition

    /// <summary>
    /// Smoothly moves the camera from first person
    /// to a third-person view behind the soldier.
    /// </summary>
    private IEnumerator PullCameraBack()
    {
        // Save the camera's starting world position.
        Vector3 startPosition =
            playerCamera.transform.position;

        Quaternion startRotation =
            playerCamera.transform.rotation;

        float elapsedTime = 0f;

        while (elapsedTime < pullbackDuration)
        {
            // Continue the transition independently
            // of the gameplay time scale.
            elapsedTime += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsedTime / pullbackDuration
            );

            float smoothProgress = Mathf.SmoothStep(
                0f,
                1f,
                progress
            );

            CalculateDeathCameraPose(
                out Vector3 targetPosition,
                out Quaternion targetRotation
            );

            playerCamera.transform.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                smoothProgress
            );

            playerCamera.transform.rotation = Quaternion.Slerp(
                startRotation,
                targetRotation,
                smoothProgress
            );

            yield return null;
        }

        // Ensure the final camera position is accurate.
        CalculateDeathCameraPose(
            out Vector3 finalPosition,
            out Quaternion finalRotation
        );

        playerCamera.transform.position = finalPosition;
        playerCamera.transform.rotation = finalRotation;

        // TODO: Add camera collision detection.
    }

    /// <summary>
    /// Calculates the camera position and rotation
    /// relative to the full-body soldier.
    /// </summary>
    private void CalculateDeathCameraPose(
        out Vector3 targetPosition,
        out Quaternion targetRotation)
    {
        // Find the soldier's horizontal forward direction.
        Vector3 forward = Vector3.ProjectOnPlane(
            soldierTransform.forward,
            Vector3.up
        );

        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = transform.forward;
        }

        forward.Normalize();

        // Position the camera behind and above the soldier.
        targetPosition =
            soldierTransform.position -
            forward * cameraDistance +
            Vector3.up * cameraHeight;

        // Aim the camera toward the soldier's upper body.
        Vector3 lookTarget =
            soldierTransform.position +
            Vector3.up * lookAtHeight;

        Vector3 lookDirection =
            lookTarget - targetPosition;

        if (lookDirection.sqrMagnitude < 0.0001f)
        {
            targetRotation =
                playerCamera.transform.rotation;

            return;
        }

        targetRotation = Quaternion.LookRotation(
            lookDirection,
            Vector3.up
        );
    }

    #endregion

    #region Game Over

    /// <summary>
    /// Displays the Game Over interface after the
    /// camera transition and death sequence delay.
    /// </summary>
    private void ShowGameOverPanel()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        // Pause gameplay after death presentation.
        if (pauseOnGameOver)
        {
            Time.timeScale = 0f;
        }

        // Unlock the cursor for menu interaction.
        if (unlockCursorOnGameOver)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    #endregion
}