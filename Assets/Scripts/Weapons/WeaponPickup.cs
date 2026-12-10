using UnityEngine;

/// <summary>
/// Collects weapons and adds them to the player's inventory.
/// Supports child colliders with a parent Rigidbody.
/// </summary>
public class WeaponPickup : MonoBehaviour
{
    #region Serialized Fields

    [Header("Weapon Settings")]
    [SerializeField]
    private WeaponController.WeaponType weaponType =
        WeaponController.WeaponType.Shotgun;

    [SerializeField]
    private bool autoEquipOnPickup = false;

    [Header("Pickup Audio")]
    [SerializeField]
    private AudioClip pickupSound;

    [SerializeField, Range(0f, 1f)]
    private float pickupVolume = 0.8f;

    #endregion

    #region Private Fields

    private bool isCollected;

    #endregion

    #region Weapon Collection

    private void OnTriggerEnter(Collider other)
    {
        if (isCollected)
        {
            return;
        }

        // Locate the player's weapon controller.
        WeaponController weaponController =
            other.GetComponentInParent<WeaponController>();

        if (weaponController == null)
        {
            return;
        }

        // Add the weapon to the player's inventory.
        if (!weaponController.TryAcquireWeapon(
            weaponType,
            autoEquipOnPickup))
        {
            return;
        }

        isCollected = true;

        // Play the optional collection sound.
        if (pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(
                pickupSound,
                transform.position,
                pickupVolume
            );
        }

        // Remove the collected weapon from the arena.
        Destroy(gameObject);
    }

    #endregion
}