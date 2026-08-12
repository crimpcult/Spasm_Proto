// Shared contract so Pickup.cs can grant/refill/equip either weapon
// uniformly instead of duplicating pickup logic per weapon type.
// Implemented by SpikeGun and GrenadeLauncher.
public interface IPickupableWeapon
{
    bool Owned { get; }
    int CurrentAmmo { get; }

    void Grant(int startingAmmo);
    bool AddAmmo(int amount);
    void SetEquipped(bool equipped);
}
