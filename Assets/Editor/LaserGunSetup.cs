using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class LaserGunSetup
{
    [MenuItem("Spasm/Weapons/Add Laser Gun To Player")]
    public static void Setup()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("LaserGunSetup: no GameObject named 'Player' found in the open scene.");
            return;
        }

        // SpikeGun/GrenadeLauncher already share one "Weapon" GameObject under the camera
        // (see PROJECT_NOTES.txt) - the laser gun follows the same convention instead of
        // getting its own object.
        SpikeGun spikeGun = player.GetComponentInChildren<SpikeGun>(true);
        if (spikeGun == null)
        {
            Debug.LogError("LaserGunSetup: no SpikeGun found under 'Player' - can't find the shared Weapon GameObject or FirePoint.");
            return;
        }

        GameObject weaponObject = spikeGun.gameObject;

        LaserGun laserGun = weaponObject.GetComponent<LaserGun>();
        if (laserGun == null)
        {
            laserGun = Undo.AddComponent<LaserGun>(weaponObject);
        }

        Undo.RecordObject(laserGun, "Add Laser Gun To Player");
        laserGun.firePoint = spikeGun.firePoint;

        WeaponSwitcher weaponSwitcher = player.GetComponentInChildren<WeaponSwitcher>();
        if (weaponSwitcher == null)
        {
            Debug.LogWarning("LaserGunSetup: no WeaponSwitcher found under 'Player' - LaserGun was added but not wired into weapon switching.");
        }
        else
        {
            Undo.RecordObject(weaponSwitcher, "Add Laser Gun To Player");
            weaponSwitcher.laserGun = laserGun;
        }

        EditorSceneManager.MarkSceneDirty(player.scene);
        Debug.Log("LaserGunSetup: LaserGun added to '" + weaponObject.name + "' and wired into WeaponSwitcher.");
    }
}
