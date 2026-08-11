using UnityEngine;
using DamianGonzalez.Portals;

public class SpikeProjectile : MonoBehaviour
{
    [Header("Spike Geometry")]

    [Tooltip(
        "Distance from the Spike object's pivot " +
        "to the sharp tip along local blue Z."
    )]
    public float tipDistance = 0.5f;

    [Tooltip(
        "Radius used to detect impacts around the spike tip."
    )]
    public float tipHitRadius = 0.03f;

    [Header("Flight Curve")]

    [Tooltip(
        "Downward pull applied during flight, giving the spike " +
        "a flung, rubber-band-launched arc instead of a straight line."
    )]
    public float gravity = 6f;

    [Header("Hit Detection")]

    [Tooltip(
        "Layers the spike is allowed to detect and stick into."
    )]
    public LayerMask hitLayers = ~0;

    [Header("Damage")]
    public float damage = 40f;

    private Rigidbody rb;

    private float acceleration;
    private float maxSpeed;
    private float stickDepth;

    private bool stuck = false;

    private Vector3 travelDirection;
    private Vector3 previousTipPosition;

    // Set when this spike kills something and passes through it,
    // so that if it later embeds in real geometry, that body part
    // can be pinned to the final resting spot.
    private BodyPart pendingPin;

    // Colliders belonging to whoever fired this projectile.
    private Collider[] ownerColliders;

    // Keeps track of whether the spike is inside
    // one of Fluid Seamless Portals' triggers.
    private int portalTriggerCount = 0;


    // =====================================================
    // UNITY
    // =====================================================

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = false;
        rb.isKinematic = false;

        rb.collisionDetectionMode =
            CollisionDetectionMode.ContinuousDynamic;

        // Don't let physics knock the spike sideways.
        rb.freezeRotation = true;
    }


    void OnEnable()
    {
        PortalEvents.teleport +=
            OnPortalTeleport;
    }


    void OnDisable()
    {
        PortalEvents.teleport -=
            OnPortalTeleport;
    }


    // =====================================================
    // OWNER
    // =====================================================

    public void SetOwnerColliders(
        Collider[] colliders)
    {
        ownerColliders = colliders;
    }


    bool IsOwnerCollider(
        Collider collider)
    {
        if (collider == null)
            return false;

        if (ownerColliders == null)
            return false;

        foreach (Collider ownerCollider in ownerColliders)
        {
            if (ownerCollider == null)
                continue;

            if (ownerCollider == collider)
                return true;
        }

        return false;
    }


    // =====================================================
    // LAUNCH
    // =====================================================

    public void Launch(
        Vector3 direction,
        float initialSpeed,
        float newAcceleration,
        float newMaxSpeed,
        float newStickDepth)
    {
        acceleration =
            newAcceleration;

        maxSpeed =
            newMaxSpeed;

        stickDepth =
            newStickDepth;

        travelDirection =
            direction.normalized;

        // Blue Z points toward the spike tip.
        transform.rotation =
            Quaternion.LookRotation(
                travelDirection
            );

        rb.rotation =
            transform.rotation;

        rb.linearVelocity =
            travelDirection *
            initialSpeed;

        previousTipPosition =
            GetTipPosition();
    }


    // =====================================================
    // MOVEMENT
    // =====================================================

    void FixedUpdate()
    {
        if (stuck)
            return;

        // While inside a portal trigger, Fluid gets
        // control over the crossing.
        //
        // We do NOT want our SphereCast detecting the
        // floor/wall behind the portal and sticking there.
        if (portalTriggerCount <= 0)
        {
            CheckForGeometryHit();

            if (stuck)
                return;
        }
        else
        {
            // Keep resetting so we don't create one giant
            // SphereCast after leaving the portal.
            previousTipPosition =
                GetTipPosition();
        }

        AccelerateProjectile();
    }


    void AccelerateProjectile()
    {
        if (rb.linearVelocity.sqrMagnitude
            <= 0.001f)
        {
            return;
        }

        // Bends the flight path downward over time, like a
        // rubber-band-flung stake, before thrust straightens it out.
        rb.linearVelocity +=
            Vector3.down *
            gravity *
            Time.fixedDeltaTime;

        travelDirection =
            rb.linearVelocity.normalized;

        rb.linearVelocity +=
            travelDirection *
            acceleration *
            Time.fixedDeltaTime;

        if (maxSpeed > 0f &&
            rb.linearVelocity.magnitude >
            maxSpeed)
        {
            rb.linearVelocity =
                travelDirection *
                maxSpeed;
        }

        // Keep the spike's nose pointed along its curving path.
        transform.rotation =
            Quaternion.LookRotation(
                travelDirection
            );

        rb.rotation =
            transform.rotation;
    }


    // =====================================================
    // HIT DETECTION
    // =====================================================

    void CheckForGeometryHit()
    {
        Vector3 currentTipPosition =
            GetTipPosition();

        Vector3 tipMovement =
            currentTipPosition -
            previousTipPosition;

        float distance =
            tipMovement.magnitude;

        if (distance <= 0.0001f)
        {
            previousTipPosition =
                currentTipPosition;

            return;
        }

        Vector3 castDirection =
            tipMovement.normalized;

        RaycastHit[] hits =
            Physics.SphereCastAll(
                previousTipPosition,
                tipHitRadius,
                castDirection,
                distance + tipHitRadius,
                hitLayers,
                QueryTriggerInteraction.Collide
            );

        // Process nearest hit first.
        System.Array.Sort(
            hits,
            (a, b) =>
                a.distance.CompareTo(
                    b.distance
                )
        );

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;


            // -----------------------------------------
            // IGNORE THIS SPIKE
            // -----------------------------------------

            if (hit.collider.transform
                == transform ||
                hit.collider.transform
                    .IsChildOf(transform))
            {
                continue;
            }


            // -----------------------------------------
            // IGNORE THE PLAYER / SHOOTER
            // -----------------------------------------

            if (IsOwnerCollider(
                hit.collider))
            {
                continue;
            }


            // -----------------------------------------
            // IGNORE OTHER SPIKES
            // -----------------------------------------

            if (hit.collider
                .GetComponentInParent<
                    SpikeProjectile>() != null)
            {
                continue;
            }


            // -----------------------------------------
            // IGNORE TRIGGERS
            //
            // Fluid's portal trigger should handle
            // itself normally.
            // -----------------------------------------

            if (hit.collider.isTrigger)
            {
                continue;
            }


            // -----------------------------------------
            // BODY PART:
            // route through the damage/ragdoll system
            // instead of treating it as plain geometry.
            // -----------------------------------------

            BodyPart bodyPart =
                hit.collider.GetComponent<BodyPart>();

            if (bodyPart != null &&
                bodyPart.owner != null)
            {
                bodyPart.owner.ApplyHit(
                    bodyPart,
                    travelDirection,
                    damage
                );

                if (bodyPart.owner.IsDead)
                {
                    // Target is dead (from this hit or already was) -
                    // keep flying through toward whatever is behind it,
                    // so a lethal spike can pin the corpse to it.
                    pendingPin = bodyPart;

                    continue;
                }

                // Target survived - stick in the body as before.
                Stick(
                    hit.point,
                    bodyPart.transform
                );

                return;
            }


            // -----------------------------------------
            // REAL SOLID GEOMETRY
            // -----------------------------------------

            Stick(
                hit.point,
                null
            );

            if (pendingPin != null)
            {
                pendingPin.owner.PinBodyPart(
                    pendingPin,
                    rb
                );

                pendingPin = null;
            }

            return;
        }

        previousTipPosition =
            currentTipPosition;
    }


    Vector3 GetTipPosition()
    {
        return
            transform.position +
            transform.forward *
            tipDistance;
    }


    // =====================================================
    // PORTAL TRIGGER DETECTION
    // =====================================================

    void OnTriggerEnter(
        Collider other)
    {
        Teleport portal =
            FindPortal(other);

        if (portal == null)
            return;

        portalTriggerCount++;

        previousTipPosition =
            GetTipPosition();
    }


    void OnTriggerStay(
        Collider other)
    {
        Teleport portal =
            FindPortal(other);

        if (portal == null)
            return;

        previousTipPosition =
            GetTipPosition();
    }


    void OnTriggerExit(
        Collider other)
    {
        Teleport portal =
            FindPortal(other);

        if (portal == null)
            return;

        portalTriggerCount--;

        if (portalTriggerCount < 0)
        {
            portalTriggerCount = 0;
        }

        previousTipPosition =
            GetTipPosition();
    }


    Teleport FindPortal(
        Collider collider)
    {
        if (collider == null)
            return null;

        Teleport portal =
            collider.GetComponent<Teleport>();

        if (portal == null)
        {
            portal =
                collider
                .GetComponentInParent<
                    Teleport>();
        }

        return portal;
    }


    // =====================================================
    // FLUID PORTAL EVENT
    // =====================================================

    void OnPortalTeleport(
        string groupId,
        Transform portalFrom,
        Transform portalTo,
        Transform objectTeleported,
        Vector3 positionFrom,
        Vector3 positionTo)
    {
        // Another object teleported.
        if (objectTeleported != transform)
            return;

        // A spike stuck to a ragdoll body part has had its
        // Rigidbody removed (see Stick()) and can't be teleported.
        if (rb == null)
            return;

        // Fluid has already rotated our Rigidbody velocity.
        if (rb.linearVelocity.sqrMagnitude
            > 0.001f)
        {
            travelDirection =
                rb.linearVelocity.normalized;

            transform.rotation =
                Quaternion.LookRotation(
                    travelDirection
                );

            rb.rotation =
                transform.rotation;
        }

        // CRITICAL:
        //
        // Forget the tip position from before
        // the teleport.
        previousTipPosition =
            GetTipPosition();

        portalTriggerCount = 0;
    }


    // =====================================================
    // STICKING
    // =====================================================

    void Stick(
        Vector3 hitPoint,
        Transform attachTo = null)
    {
        if (stuck)
            return;

        stuck = true;

        travelDirection =
            transform.forward.normalized;

        rb.linearVelocity =
            Vector3.zero;

        rb.angularVelocity =
            Vector3.zero;

        rb.isKinematic = true;

        // Put the sharp tip slightly inside
        // the surface.
        Vector3 desiredTipPosition =
            hitPoint +
            travelDirection *
            stickDepth;

        transform.position =
            desiredTipPosition -
            travelDirection *
            tipDistance;

        transform.rotation =
            Quaternion.LookRotation(
                travelDirection
            );

        rb.position =
            transform.position;

        rb.rotation =
            transform.rotation;

        // Static level geometry: do NOT parent, to avoid
        // scaling/warping issues.
        //
        // A ragdoll body part: DO parent. Unity does not reliably
        // support a Rigidbody nested under another Rigidbody's
        // transform - the child's simulated pose does not track the
        // parent's physics-driven motion, which is why parenting
        // alone still left the spike frozen in world space. Once
        // stuck, the spike needs no physics of its own, so removing
        // its Rigidbody lets it follow the bone as a plain child
        // transform instead.
        if (attachTo != null)
        {
            transform.SetParent(
                attachTo,
                true
            );

            Destroy(rb);
        }
    }


    // =====================================================
    // DEBUG
    // =====================================================

    void OnDrawGizmosSelected()
    {
        Vector3 tip =
            transform.position +
            transform.forward *
            tipDistance;

        Gizmos.DrawWireSphere(
            tip,
            tipHitRadius
        );
    }
}