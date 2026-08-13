using UnityEngine;

// Generic pickup: builds its own trigger + placeholder visual at runtime
// (no prefab authoring required) and behaves as a weapon, ammo, or health
// pickup depending on which PickupDataSO is assigned. Weapon/Ammo pickups
// route through IPickupableWeapon so any weapon type works uniformly.
[RequireComponent(typeof(SphereCollider))]
public class Pickup : MonoBehaviour
{
    [Header("Data")]
    public PickupDataSO data;

    [Header("Trigger")]
    public float pickupRadius = 0.8f;

    [Header("Idle Animation")]
    public float bobHeight = 0.25f;
    public float bobSpeed = 2f;
    public float rotateSpeed = 90f;

    private SphereCollider trigger;
    private GameObject visual;
    private Material visualMaterial;

    private float bobTimer;
    private bool collected;
    private float respawnTimer;

    private void Awake()
    {
        trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = pickupRadius;

        BuildVisual();
    }

    private void Update()
    {
        if (collected)
        {
            if (respawnTimer > 0f)
            {
                respawnTimer -= Time.deltaTime;

                if (respawnTimer <= 0f)
                {
                    Respawn();
                }
            }

            return;
        }

        bobTimer += Time.deltaTime;

        float yOffset = Mathf.Sin(bobTimer * bobSpeed) * bobHeight;

        visual.transform.localPosition = new Vector3(0f, yOffset, 0f);
        visual.transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || data == null)
        {
            return;
        }

        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();

        if (player == null)
        {
            return;
        }

        if (!TryApply(player))
        {
            return;
        }

        Collect();
    }

    private bool TryApply(PlayerMovement player)
    {
        if (data.pickupType == PickupDataSO.PickupType.Health)
        {
            PlayerHealth health = player.GetComponentInChildren<PlayerHealth>();

            return health != null && health.Heal(data.healAmount);
        }

        IPickupableWeapon weapon = FindWeapon(player, data.weaponType);

        if (weapon == null)
        {
            return false;
        }

        switch (data.pickupType)
        {
            case PickupDataSO.PickupType.Weapon:
                if (!weapon.Owned)
                {
                    weapon.Grant(data.grantedStartingAmmo);
                    return true;
                }

                return weapon.AddAmmo(data.grantedStartingAmmo);

            case PickupDataSO.PickupType.Ammo:
                return weapon.AddAmmo(data.ammoAmount);

            default:
                return false;
        }
    }

    // Weapons may live on a weapon/viewmodel child object (e.g.
    // Player > Main Camera > Weapon) rather than on the same GameObject
    // as PlayerMovement, so search children too.
    private IPickupableWeapon FindWeapon(PlayerMovement player, PickupDataSO.WeaponType weaponType)
    {
        switch (weaponType)
        {
            case PickupDataSO.WeaponType.SpikeGun:
                return player.GetComponentInChildren<SpikeGun>();

            case PickupDataSO.WeaponType.GrenadeLauncher:
                return player.GetComponentInChildren<GrenadeLauncher>();

            case PickupDataSO.WeaponType.LaserGun:
                return player.GetComponentInChildren<LaserGun>();

            default:
                return null;
        }
    }

    // Used by LevelResetManager to put every pickup back on the ground
    // regardless of where it was in its respawn countdown.
    public void ForceReset()
    {
        if (!collected)
        {
            return;
        }

        Respawn();
    }

    private void Collect()
    {
        collected = true;
        respawnTimer = data.respawnSeconds;
        SetVisible(false);
    }

    private void Respawn()
    {
        collected = false;
        visual.transform.localPosition = Vector3.zero;
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        trigger.enabled = visible;
        visual.SetActive(visible);
    }

    private void BuildVisual()
    {
        visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "PickupVisual";
        visual.transform.SetParent(transform, false);
        visual.transform.localScale = Vector3.one * 0.4f;

        Destroy(visual.GetComponent<Collider>());

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        visualMaterial = new Material(shader);
        visualMaterial.color = data != null ? data.visualColor : Color.white;

        visual.GetComponent<MeshRenderer>().sharedMaterial = visualMaterial;
    }
}
