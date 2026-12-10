using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Switches between collected weapons using
/// mouse wheel rotation or middle mouse clicks.
/// </summary>
[RequireComponent(typeof(WeaponController))]
public class WeaponScrollSwitcher : MonoBehaviour
{
    #region Serialized Fields

    [Header("Switch Settings")]
    [SerializeField, Min(0.05f)]
    private float switchCooldown = 0.2f;

    #endregion

    #region Private Fields

    private WeaponController weaponController;

    private InputAction scrollAction;
    private InputAction middleClickAction;

    private float nextSwitchTime;
    private int pendingDirection;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        weaponController =
            GetComponent<WeaponController>();

        scrollAction = new InputAction(
            "WeaponScroll",
            InputActionType.PassThrough,
            "<Mouse>/scroll"
        );

        middleClickAction = new InputAction(
            "WeaponMiddleClick",
            InputActionType.Button,
            "<Mouse>/middleButton"
        );
    }

    private void OnEnable()
    {
        scrollAction.performed += OnScroll;
        middleClickAction.performed += OnMiddleClick;

        scrollAction.Enable();
        middleClickAction.Enable();
    }

    private void OnDisable()
    {
        scrollAction.performed -= OnScroll;
        middleClickAction.performed -= OnMiddleClick;

        scrollAction.Disable();
        middleClickAction.Disable();

        pendingDirection = 0;
    }

    private void OnDestroy()
    {
        scrollAction?.Dispose();
        middleClickAction?.Dispose();
    }

    private void Update()
    {
        if (pendingDirection == 0)
        {
            return;
        }

        int direction = pendingDirection;
        pendingDirection = 0;

        if (Time.timeScale <= 0f ||
            !weaponController.isActiveAndEnabled ||
            Time.time < nextSwitchTime)
        {
            return;
        }

        CycleWeapon(direction);
    }

    #endregion

    #region Mouse Input

    private void OnScroll(
        InputAction.CallbackContext context)
    {
        Vector2 scroll =
            context.ReadValue<Vector2>();

        if (scroll.y > 0f)
        {
            pendingDirection = 1;
        }
        else if (scroll.y < 0f)
        {
            pendingDirection = -1;
        }
    }

    private void OnMiddleClick(
        InputAction.CallbackContext context)
    {
        // Pressing the mouse wheel selects
        // the next available weapon.
        pendingDirection = 1;
    }

    #endregion

    #region Weapon Switching

    private void CycleWeapon(int direction)
    {
        int weaponCount = 3;

        int currentIndex =
            (int)weaponController.CurrentWeapon;

        for (int i = 1; i < weaponCount; i++)
        {
            int nextIndex =
                (currentIndex + direction * i +
                 weaponCount) % weaponCount;

            WeaponController.WeaponType nextWeapon =
                (WeaponController.WeaponType)nextIndex;

            // Skip weapons that have not been collected.
            if (!weaponController.HasWeapon(nextWeapon))
            {
                continue;
            }

            // Skip the laser until it is unlocked.
            if (nextWeapon ==
                WeaponController.WeaponType.LaserGun &&
                !weaponController.IsLaserUnlocked)
            {
                continue;
            }

            weaponController.EquipWeapon(nextWeapon);

            if (weaponController.CurrentWeapon == nextWeapon)
            {
                nextSwitchTime =
                    Time.time + switchCooldown;

                return;
            }
        }
    }

    #endregion
}