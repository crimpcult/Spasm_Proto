using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public float maxHealth = 100f;

    public float CurrentHealth { get; private set; }

    // Passes (current, max) so a HUD can redraw without holding a
    // reference to us.
    public static event System.Action<float, float> OnHealthChanged;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0f)
        {
            Die();
        }
    }

    public bool Heal(float amount)
    {
        if (CurrentHealth >= maxHealth)
        {
            return false;
        }

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        return true;
    }

    // Nothing in the game damages the player yet (dummies don't attack) -
    // this is groundwork so health pickups have something meaningful to
    // do once that changes. For now, "dying" just respawns at full health.
    private void Die()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        GameManager.Instance.RespawnPlayerAtSelectedSpawnPoint();

        CurrentHealth = maxHealth;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }
}
