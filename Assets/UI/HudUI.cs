using UnityEngine;
using UnityEngine.UI;

// Runtime-built HUD (same convention as Crosshair/MainMenuUI) showing
// player health and the currently equipped weapon's ammo. Spawned by
// GameManager alongside PauseMenu/LevelResetManager into every gameplay
// scene.
public class HudUI : MonoBehaviour
{
    private Text healthText;
    private Text weaponText;

    private PlayerHealth playerHealth;
    private WeaponSwitcher weaponSwitcher;

    private void Start()
    {
        BuildUI();
        FindPlayerReferences();
    }

    private void Update()
    {
        if (playerHealth == null || weaponSwitcher == null)
        {
            FindPlayerReferences();
        }

        healthText.text = playerHealth != null
            ? $"HP {Mathf.CeilToInt(playerHealth.CurrentHealth)}"
            : "HP --";

        IPickupableWeapon weapon = weaponSwitcher != null
            ? weaponSwitcher.GetEquippedWeapon()
            : null;

        weaponText.text = weapon == null
            ? "No Weapon"
            : $"{WeaponName(weapon)}  {weapon.CurrentAmmo}";
    }

    private void FindPlayerReferences()
    {
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (weaponSwitcher == null)
        {
            weaponSwitcher = FindFirstObjectByType<WeaponSwitcher>();
        }
    }

    private string WeaponName(IPickupableWeapon weapon)
    {
        if (weapon is SpikeGun)
        {
            return "Spike Gun";
        }

        if (weapon is GrenadeLauncher)
        {
            return "Grenade Launcher";
        }

        if (weapon is LaserGun)
        {
            return "Laser Gun";
        }

        return "Weapon";
    }

    private void BuildUI()
    {
        Canvas canvas = RuntimeUIKit.CreateCanvas(transform, "HudCanvas", 50);

        healthText = RuntimeUIKit.CreateText(canvas.transform, "HP 100", Vector2.zero, 32, FontStyle.Bold);
        AnchorBottomLeft(healthText.GetComponent<RectTransform>(), new Vector2(130f, 60f));

        weaponText = RuntimeUIKit.CreateText(canvas.transform, "Spike Gun 30", Vector2.zero, 28, FontStyle.Bold);
        AnchorBottomRight(weaponText.GetComponent<RectTransform>(), new Vector2(-170f, 60f));
    }

    private void AnchorBottomLeft(RectTransform rect, Vector2 anchoredPos)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.anchoredPosition = anchoredPos;
    }

    private void AnchorBottomRight(RectTransform rect, Vector2 anchoredPos)
    {
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.anchoredPosition = anchoredPos;
    }
}
