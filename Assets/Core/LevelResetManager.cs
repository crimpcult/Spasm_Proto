using UnityEngine;

// Central "put the test arena back exactly how it started" action, wired
// to PauseMenu's Reset Level button. Spawned by GameManager into every
// gameplay scene, so nothing needs to be hand-placed for it to work.
public class LevelResetManager : MonoBehaviour
{
    public void ResetLevel()
    {
        ResetPlayer();
        ResetDummies();
        ResetPickups();
        ClearProjectiles();
    }

    private void ResetPlayer()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RespawnPlayerAtSelectedSpawnPoint();
        }
    }

    private void ResetDummies()
    {
        foreach (DummyPatrol patrol in FindObjectsByType<DummyPatrol>(FindObjectsSortMode.None))
        {
            patrol.Respawn();
        }

        // Dummies without a patrol route (static test targets) still need
        // their health/ragdoll folded back, just in place.
        foreach (DummyHealth health in FindObjectsByType<DummyHealth>(FindObjectsSortMode.None))
        {
            if (health.GetComponent<DummyPatrol>() != null)
            {
                continue;
            }

            health.Respawn();
        }
    }

    private void ResetPickups()
    {
        foreach (Pickup pickup in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
        {
            pickup.ForceReset();
        }
    }

    private void ClearProjectiles()
    {
        foreach (SpikeProjectile spike in FindObjectsByType<SpikeProjectile>(FindObjectsSortMode.None))
        {
            Destroy(spike.gameObject);
        }

        foreach (GrenadeProjectile grenade in FindObjectsByType<GrenadeProjectile>(FindObjectsSortMode.None))
        {
            Destroy(grenade.gameObject);
        }
    }
}
