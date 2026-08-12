using UnityEngine;

[RequireComponent(typeof(DummyRagdoll))]
public class DummyHealth : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;

    [Header("Region Damage Multipliers")]
    public float headMultiplier = 4f;
    public float torsoMultiplier = 1f;
    public float armMultiplier = 0.75f;
    public float legMultiplier = 0.75f;

    [Header("Knockback")]
    [Tooltip("How strongly a killing hit shoves the ragdoll's root (hips) along the projectile's travel direction. The root is unconstrained, so this is what actually reads as the whole body getting hit.")]
    public float knockbackForce = 140f;

    [Tooltip("Fraction of the knockback also applied directly to the struck body part. Kept small - that bone's joint mostly resists a direct linear push (it can only swing around its pivot), so most of the force needs to come from moving the root instead.")]
    public float struckPartKnockbackFraction = 0.55f;

    private float currentHealth;
    private DummyRagdoll ragdoll;
    private bool dead = false;

    public bool IsDead => dead;

    private void Awake()
    {
        currentHealth = maxHealth;
        ragdoll = GetComponent<DummyRagdoll>();
    }

    // BodyPart components are created inside DummyRagdoll.Awake(), and
    // Unity doesn't guarantee Awake() order between sibling components.
    // Start() is guaranteed to run after every Awake() has completed.
    private void Start()
    {
        foreach (BodyPart part in GetComponentsInChildren<BodyPart>())
        {
            part.owner = this;
        }
    }

    public void ApplyHit(
        BodyPart part,
        Vector3 hitDirection,
        float baseDamage)
    {
        if (dead)
        {
            return;
        }

        float multiplier =
            GetMultiplier(part.region) *
            part.damageMultiplier;

        currentHealth -= baseDamage * multiplier;

        if (currentHealth <= 0f)
        {
            Die(part, hitDirection);
        }
    }

    private float GetMultiplier(BodyRegion region)
    {
        switch (region)
        {
            case BodyRegion.Head:
                return headMultiplier;

            case BodyRegion.Arm:
                return armMultiplier;

            case BodyRegion.Leg:
                return legMultiplier;

            default:
                return torsoMultiplier;
        }
    }

    private void Die(
        BodyPart part,
        Vector3 hitDirection)
    {
        dead = true;

        ragdoll.ActivateRagdoll();

        Vector3 impulse =
            hitDirection.normalized *
            knockbackForce;

        Rigidbody root = ragdoll.RootRigidbody;

        if (root != null)
        {
            root.AddForce(
                impulse,
                ForceMode.VelocityChange
            );
        }

        if (part.ragdollBody != null &&
            part.ragdollBody != root)
        {
            part.ragdollBody.AddForce(
                impulse * struckPartKnockbackFraction,
                ForceMode.VelocityChange
            );
        }
    }

    // Called once the killing spike, having passed through this
    // corpse, embeds in real geometry - constrains the struck body
    // part to that fixed point while the rest of the ragdoll keeps
    // reacting to physics normally.
    public void PinBodyPart(
        BodyPart part,
        Rigidbody anchor)
    {
        ragdoll.PinBodyPart(part, anchor);
    }

    // Brings this dummy back to full health and an intact, kinematic
    // ragdoll. Does not move the transform - callers that also reposition
    // the dummy (e.g. a patrol route's start point) should do so themselves.
    public void Respawn()
    {
        ragdoll.ResetRagdoll();
        currentHealth = maxHealth;
        dead = false;
    }
}
