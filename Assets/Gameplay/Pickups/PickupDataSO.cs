using UnityEngine;

// Data-driven pickup definition. The same Pickup component behaves as a
// weapon pickup, an ammo pickup, or a health pickup purely based on which
// asset is assigned, so new pickup variants are authored as assets
// instead of new scripts.
[CreateAssetMenu(fileName = "New Pickup", menuName = "Spasm/Pickup Data")]
public class PickupDataSO : ScriptableObject
{
    public enum PickupType
    {
        Weapon,
        Ammo,
        Health
    }

    public enum WeaponType
    {
        SpikeGun,
        GrenadeLauncher,
        LaserGun
    }

    [Header("Identity")]
    public string displayName = "Pickup";
    public PickupType pickupType = PickupType.Ammo;
    public Color visualColor = Color.white;

    [Header("Weapon Target (PickupType.Weapon / Ammo)")]
    public WeaponType weaponType = WeaponType.SpikeGun;

    [Header("Weapon Grant (PickupType.Weapon)")]
    [Tooltip("Ammo given the first time this weapon is picked up. If the player already owns it, this amount is added as ammo instead.")]
    public int grantedStartingAmmo = 5;

    [Header("Ammo Grant (PickupType.Ammo)")]
    public int ammoAmount = 5;

    [Header("Health Grant (PickupType.Health)")]
    public float healAmount = 25f;

    [Header("Respawn")]
    public float respawnSeconds = 15f;
}
