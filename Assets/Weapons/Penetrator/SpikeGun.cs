using UnityEngine;
using UnityEngine.InputSystem;

public class SpikeGun : MonoBehaviour, IPickupableWeapon
{
    [Header("Projectile")]
    public GameObject spikePrefab;
    public Transform firePoint;

    [Header("Projectile Speed")]
    [Tooltip("Speed the spike has immediately when fired.")]
    public float initialSpeed = 20f;

    [Tooltip("How much speed the spike gains every second.")]
    public float acceleration = 40f;

    [Tooltip("Maximum speed the spike can reach. Set to 0 for unlimited.")]
    public float maxSpeed = 100f;

    [Header("Projectile Impact")]
    [Tooltip("How far the spike tip penetrates into geometry.")]
    public float stickDepth = 0.15f;

    [Header("Weapon")]
    [Tooltip("Minimum time between shots. Doubles as the reload duration.")]
    public float fireInterval = 2f;

    [Header("Ammo")]
    [Tooltip("Ammo the player starts the match with - the Spike Gun is owned from the beginning, unlike the Grenade Launcher.")]
    public int startingAmmo = 30;

    // Passes the reload duration so listeners (e.g. the crosshair)
    // can time their reaction to match, without holding a reference to us.
    public static event System.Action<float> OnFired;

    public bool Owned { get; private set; }
    public int CurrentAmmo { get; private set; }
    public bool Equipped { get; private set; }

    private float fireCooldown = 0f;

    private void Awake()
    {
        Owned = true;
        CurrentAmmo = startingAmmo;
    }

    public void SetEquipped(bool equipped)
    {
        Equipped = equipped;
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

    void Update()
    {
        if (fireCooldown > 0f)
        {
            fireCooldown -= Time.deltaTime;
        }

        if (!Owned || !Equipped)
        {
            return;
        }

        // One shot per click.
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame &&
            fireCooldown <= 0f &&
            CurrentAmmo > 0)
        {
            Fire();
            fireCooldown = fireInterval;
        }
    }

    void Fire()
    {
        if (spikePrefab == null)
        {
            Debug.LogError("Spike Prefab is not assigned!");
            return;
        }

        if (firePoint == null)
        {
            Debug.LogError("Fire Point is not assigned!");
            return;
        }

        CurrentAmmo--;

        GameObject spike = Instantiate(
            spikePrefab,
            firePoint.position,
            firePoint.rotation
        );

        SpikeProjectile projectile =
            spike.GetComponent<SpikeProjectile>();

        if (projectile == null)
        {
            Debug.LogError(
                "Spike Prefab needs a SpikeProjectile component!"
            );

            Destroy(spike);
            return;
        }

        // -------------------------------------------------
        // FIND ALL COLLIDERS BELONGING TO THE SHOOTER
        // -------------------------------------------------

        Collider[] ownerColliders =
            GetComponentsInParent<Collider>();

        Collider[] spikeColliders =
            spike.GetComponentsInChildren<Collider>();

        // -------------------------------------------------
        // NORMAL PHYSICS:
        // projectile cannot physically hit its owner
        // -------------------------------------------------

        foreach (Collider ownerCollider in ownerColliders)
        {
            if (ownerCollider == null)
                continue;

            foreach (Collider spikeCollider in spikeColliders)
            {
                if (spikeCollider == null)
                    continue;

                Physics.IgnoreCollision(
                    ownerCollider,
                    spikeCollider,
                    true
                );
            }
        }

        // -------------------------------------------------
        // OUR CUSTOM SPHERECAST:
        // also needs to know which colliders are the owner
        // -------------------------------------------------

        projectile.SetOwnerColliders(
            ownerColliders
        );

        // -------------------------------------------------
        // LAUNCH
        // -------------------------------------------------

        projectile.Launch(
            firePoint.forward,
            initialSpeed,
            acceleration,
            maxSpeed,
            stickDepth
        );

        OnFired?.Invoke(fireInterval);
    }
}