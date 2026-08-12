using UnityEngine;
using System.Collections.Generic;
using DamianGonzalez.Portals;

// Builds its own Rigidbody, collider and visual at runtime (same convention
// as JumpPad/Pickup) instead of being instantiated from a prefab - so
// GrenadeLauncher.Fire() needs no prefab reference at all.
//
// True ballistic arc (gravity just accumulates on velocity) rather than the
// spike's "flung stake" curve-then-reaccelerate trick - a grenade should
// fall like a thrown object, not thrust itself back onto a line.
//
// Portal crossing: the Spike's own collider is a trigger (m_IsTrigger: 1 on
// Spike.prefab) - it never physically collides with anything, all its hit
// detection is a manual raycast sweep, so it glides through whatever wall a
// portal happens to be mounted on without snagging. This grenade needs a
// SOLID collider so it can bounce off walls, which means it CAN physically
// clip that same wall/frame around a portal and bounce itself away before
// finishing the trigger-based crossing. The fix: while inside a portal's
// trigger volume, temporarily flip our own collider to a trigger too (see
// OnTriggerEnter/Exit below) so it can't snag mid-crossing, then restore
// solid collision immediately after - normal bounce behavior everywhere
// else is unaffected.
public class GrenadeProjectile : MonoBehaviour
{
    [Header("Geometry")]
    public float radius = 0.15f;

    [Header("Hit Detection")]
    public LayerMask hitLayers = ~0;

    [Header("Bounce")]
    [Range(0f, 1f)]
    public float bounciness = 0.6f;

    [Tooltip("Explodes on the geometry hit that reaches this many bounces. A direct hit on a dummy always explodes immediately regardless of bounce count.")]
    public int maxBounces = 2;

    [Header("Visuals")]
    public float explosionVisualDuration = 0.15f;

    [Header("Safety")]
    [Tooltip("Auto-detonates if the grenade never hits anything (e.g. flies out of the map).")]
    public float maxLifetime = 8f;

    private Rigidbody rb;

    private float gravity;
    private float blastRadius;
    private float blastDamage;

    private bool exploded;
    private float lifeTimer;
    private int bounceCount;

    private SphereCollider ownCollider;
    private int portalTriggerCount;


    // =====================================================
    // UNITY
    // =====================================================

    private void Awake()
    {
        // A freshly-fired grenade always starts with zero components (see
        // GrenadeLauncher.Fire() - it's `new GameObject("Grenade")`). If a
        // Rigidbody is already attached here, this must instead be a Fluid
        // Seamless Portals clone: crossing a portal trigger makes it
        // Instantiate a full duplicate (Rigidbody, Collider and all) for
        // its through-the-portal preview effect, then strips those
        // components a moment later - but that cleanup is deferred to the
        // end of the frame, while Awake() on the duplicate fires
        // immediately. Without this guard we'd try to AddComponent on top
        // of the already-duplicated Rigidbody/Collider and throw. Same
        // pattern PlayerMovement.cs uses for the same reason - just do
        // nothing and let Fluid's own cleanup handle the clone.
        if (GetComponent<Rigidbody>() != null)
        {
            enabled = false;
            return;
        }

        rb = gameObject.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.mass = 1f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        ownCollider = gameObject.AddComponent<SphereCollider>();
        ownCollider.radius = radius;

        PhysicsMaterial bounceMaterial = new PhysicsMaterial("GrenadeBounce");
        bounceMaterial.bounciness = bounciness;
        bounceMaterial.dynamicFriction = 0.3f;
        bounceMaterial.staticFriction = 0.3f;
        bounceMaterial.bounceCombine = PhysicsMaterialCombine.Maximum;
        bounceMaterial.frictionCombine = PhysicsMaterialCombine.Minimum;
        ownCollider.material = bounceMaterial;

        BuildVisual();
    }

    private void FixedUpdate()
    {
        if (exploded)
            return;

        rb.linearVelocity += Vector3.down * gravity * Time.fixedDeltaTime;

        if (rb.linearVelocity.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(rb.linearVelocity.normalized);
        }

        lifeTimer += Time.fixedDeltaTime;

        if (lifeTimer >= maxLifetime)
        {
            Explode(transform.position);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (exploded)
            return;

        // While mid-crossing a portal, our collider is a trigger (see
        // OnTriggerEnter/Exit) so this shouldn't fire at all - guarded
        // anyway in case of same-frame ordering weirdness.
        if (portalTriggerCount > 0)
            return;

        // A direct hit on a dummy always detonates immediately, regardless
        // of bounce count - only plain geometry (walls/floor) counts
        // toward the bounce fuse.
        if (collision.collider.GetComponent<BodyPart>() != null)
        {
            Explode(collision.GetContact(0).point);
            return;
        }

        bounceCount++;

        if (bounceCount >= maxBounces)
        {
            Explode(collision.GetContact(0).point);
        }
    }


    // =====================================================
    // PORTAL TRIGGER DETECTION
    // =====================================================

    private void OnTriggerEnter(Collider other)
    {
        if (FindPortal(other) == null)
            return;

        portalTriggerCount++;
        ownCollider.isTrigger = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (FindPortal(other) == null)
            return;

        portalTriggerCount--;

        if (portalTriggerCount < 0)
        {
            portalTriggerCount = 0;
        }

        if (portalTriggerCount == 0)
        {
            ownCollider.isTrigger = false;
        }
    }

    private Teleport FindPortal(Collider collider)
    {
        if (collider == null)
            return null;

        Teleport portal = collider.GetComponent<Teleport>();

        if (portal == null)
        {
            portal = collider.GetComponentInParent<Teleport>();
        }

        return portal;
    }


    // =====================================================
    // LAUNCH
    // =====================================================

    public void Launch(
        Vector3 direction,
        float speed,
        float newGravity,
        float newBlastRadius,
        float newBlastDamage)
    {
        gravity = newGravity;
        blastRadius = newBlastRadius;
        blastDamage = newBlastDamage;

        rb.linearVelocity = direction.normalized * speed;
    }


    // =====================================================
    // EXPLOSION
    // =====================================================

    private void Explode(Vector3 point)
    {
        if (exploded)
            return;

        exploded = true;

        Collider[] hits = Physics.OverlapSphere(
            point,
            blastRadius,
            hitLayers,
            QueryTriggerInteraction.Ignore
        );

        // A ragdoll has many BodyPart colliders - only damage each
        // dummy once per explosion, using whichever part is nearest.
        HashSet<DummyHealth> alreadyHit = new HashSet<DummyHealth>();

        // The player only has one collider, but guard against counting
        // it twice anyway in case that ever changes.
        bool playerHit = false;

        foreach (Collider hit in hits)
        {
            BodyPart bodyPart = hit.GetComponent<BodyPart>();

            if (bodyPart != null && bodyPart.owner != null)
            {
                if (alreadyHit.Contains(bodyPart.owner))
                    continue;

                alreadyHit.Add(bodyPart.owner);

                float distance = Vector3.Distance(point, bodyPart.transform.position);
                float falloff = Mathf.Clamp01(1f - distance / blastRadius);
                float appliedDamage = blastDamage * falloff;

                Vector3 direction = bodyPart.transform.position - point;

                if (direction.sqrMagnitude < 0.0001f)
                {
                    direction = Vector3.up;
                }

                bodyPart.owner.ApplyHit(bodyPart, direction.normalized, appliedDamage);

                continue;
            }

            if (!playerHit)
            {
                PlayerHealth playerHealth = hit.GetComponentInParent<PlayerHealth>();

                if (playerHealth != null)
                {
                    playerHit = true;

                    float distance = Vector3.Distance(point, playerHealth.transform.position);
                    float falloff = Mathf.Clamp01(1f - distance / blastRadius);
                    float appliedDamage = blastDamage * falloff;

                    playerHealth.TakeDamage(appliedDamage);
                }
            }
        }

        SpawnExplosionFlash(point);

        rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;

        foreach (Renderer visualRenderer in GetComponentsInChildren<Renderer>())
        {
            visualRenderer.enabled = false;
        }

        foreach (Collider childCollider in GetComponentsInChildren<Collider>())
        {
            childCollider.enabled = false;
        }

        Destroy(gameObject, explosionVisualDuration);
    }

    private void SpawnExplosionFlash(Vector3 point)
    {
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "ExplosionFlash";
        flash.transform.position = point;
        flash.transform.localScale = Vector3.one * blastRadius * 2f;

        Destroy(flash.GetComponent<Collider>());

        Material material = CreateMaterial(new Color(1f, 0.55f, 0.1f, 0.6f));
        flash.GetComponent<MeshRenderer>().sharedMaterial = material;

        Destroy(flash, explosionVisualDuration);
    }


    // =====================================================
    // VISUAL
    // =====================================================

    private void BuildVisual()
    {
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visual.name = "GrenadeVisual";
        visual.transform.SetParent(transform, false);
        visual.transform.localScale = Vector3.one * radius * 2f;

        Destroy(visual.GetComponent<Collider>());

        Material material = CreateMaterial(new Color(0.15f, 0.15f, 0.15f));
        visual.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.color = color;

        return material;
    }


    // =====================================================
    // DEBUG
    // =====================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, blastRadius);
    }
}
