using UnityEngine;
using UnityEngine.InputSystem;

// Only one weapon is equipped (and therefore able to fire) at a time.
// Switches via number keys or scroll wheel, skipping any weapon that
// isn't owned yet - e.g. scrolling past the Grenade Launcher before it's
// been picked up just leaves the Spike Gun equipped.
public class WeaponSwitcher : MonoBehaviour
{
    public SpikeGun spikeGun;
    public GrenadeLauncher grenadeLauncher;
    public LaserGun laserGun;

    private IPickupableWeapon[] weapons;
    private int currentIndex;

    private void Awake()
    {
        weapons = new IPickupableWeapon[] { spikeGun, grenadeLauncher, laserGun };
    }

    private void Start()
    {
        EquipIndex(FindFirstOwnedIndex());
    }

    private void Update()
    {
        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame)
            {
                TryEquip(0);
            }

            if (Keyboard.current.digit2Key.wasPressedThisFrame)
            {
                TryEquip(1);
            }

            if (Keyboard.current.digit3Key.wasPressedThisFrame)
            {
                TryEquip(2);
            }
        }

        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;

            if (scroll > 0f)
            {
                CycleNext();
            }
            else if (scroll < 0f)
            {
                CyclePrevious();
            }
        }
    }

    private void CycleNext()
    {
        for (int step = 1; step <= weapons.Length; step++)
        {
            int index = (currentIndex + step) % weapons.Length;

            if (TryEquip(index))
            {
                return;
            }
        }
    }

    private void CyclePrevious()
    {
        for (int step = 1; step <= weapons.Length; step++)
        {
            int index = (currentIndex - step + weapons.Length) % weapons.Length;

            if (TryEquip(index))
            {
                return;
            }
        }
    }

    private bool TryEquip(int index)
    {
        if (weapons[index] == null || !weapons[index].Owned)
        {
            return false;
        }

        EquipIndex(index);
        return true;
    }

    private void EquipIndex(int index)
    {
        currentIndex = index;

        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null)
            {
                weapons[i].SetEquipped(i == currentIndex);
            }
        }
    }

    private int FindFirstOwnedIndex()
    {
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null && weapons[i].Owned)
            {
                return i;
            }
        }

        return 0;
    }

    public IPickupableWeapon GetEquippedWeapon()
    {
        return weapons[currentIndex];
    }
}
