using UnityEngine;
using UnityEngine.InputSystem;

// Not owned until a Pickup grants it (see GrenadeLauncher.Grant), and not
// the active weapon until WeaponSwitcher equips it - firing is gated on
// both Owned and Equipped instead of Unity's enabled flag.
public class GrenadeLauncher : MonoBehaviour, IPickupableWeapon
{
    [Header("Fire Point")]
    public Transform firePoint;

    [Header("Launch")]
    public float launchSpeed = 25f;
    public float arcGravity = 18f;

    [Header("Splash Damage")]
    public float blastRadius = 4f;
    public float blastDamage = 60f;

    [Header("Weapon")]
    [Tooltip("Minimum time between shots.")]
    public float fireRate = 0.8f;

    // Passes the fire rate so listeners (e.g. the crosshair) can time
    // their reaction to match, without holding a reference to us.
    public static event System.Action<float> OnFired;

    public bool Owned { get; private set; }
    public int CurrentAmmo { get; private set; }
    public bool Equipped { get; private set; }

    private float fireCooldown = 0f;

    public void SetEquipped(bool equipped)
    {
        Equipped = equipped;
    }

    private void Update()
    {
        if (fireCooldown > 0f)
        {
            fireCooldown -= Time.deltaTime;
        }

        if (!Owned || !Equipped)
        {
            return;
        }

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame &&
            fireCooldown <= 0f &&
            CurrentAmmo > 0)
        {
            Fire();
            fireCooldown = fireRate;
        }
    }

    public void Grant(int ammo)
    {
        Owned = true;
        CurrentAmmo = ammo;
    }

    public bool AddAmmo(int amount)
    {
        if (!Owned)
        {
            return false;
        }

        CurrentAmmo += amount;
        return true;
    }

    private void Fire()
    {
        if (firePoint == null)
        {
            Debug.LogError("Fire Point is not assigned!");
            return;
        }

        CurrentAmmo--;

        GameObject grenade = new GameObject("Grenade");
        grenade.transform.SetPositionAndRotation(firePoint.position, firePoint.rotation);

        GrenadeProjectile projectile = grenade.AddComponent<GrenadeProjectile>();

        // -------------------------------------------------
        // NORMAL PHYSICS:
        // projectile cannot physically hit its owner
        // -------------------------------------------------

        Collider[] ownerColliders = GetComponentsInParent<Collider>();
        Collider[] grenadeColliders = grenade.GetComponentsInChildren<Collider>();

        foreach (Collider ownerCollider in ownerColliders)
        {
            if (ownerCollider == null)
                continue;

            foreach (Collider grenadeCollider in grenadeColliders)
            {
                if (grenadeCollider == null)
                    continue;

                Physics.IgnoreCollision(ownerCollider, grenadeCollider, true);
            }
        }

        projectile.Launch(
            firePoint.forward,
            launchSpeed,
            arcGravity,
            blastRadius,
            blastDamage
        );

        OnFired?.Invoke(fireRate);
    }
}
