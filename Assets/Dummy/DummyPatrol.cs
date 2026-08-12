using UnityEngine;
using DamianGonzalez.Portals;

// Simple no-player-awareness waypoint follower. Moves the dummy's root
// transform directly (not physics) - the ragdoll bones underneath stay
// kinematic and just follow along via the normal transform hierarchy until
// death hands them over to DummyRagdoll's physics.
[RequireComponent(typeof(DummyHealth))]
public class DummyPatrol : MonoBehaviour
{
    [Header("Patrol Route")]
    public Transform[] waypoints;
    public float patrolSpeed = 3f;
    public float turnSpeed = 6f;
    public float waypointTolerance = 0.3f;

    [Header("Respawn")]
    public bool respawnOnDeath = true;
    public float respawnDelay = 5f;

    private DummyHealth health;
    private int currentWaypointIndex;
    private bool waitingToRespawn;
    private float deathTimer;

    private Vector3 startPosition;
    private Quaternion startRotation;

    // Snapshot of each waypoint's world position, taken once at startup.
    // Waypoints are allowed to be children of this dummy (handy for
    // keeping a patrol route organized in the Hierarchy) - but a child's
    // world position updates live as its parent rotates, so reading
    // waypoints[i].position every frame while nested under a turning
    // dummy makes it chase a target that swings around with its own
    // rotation and never arrives. Freezing the positions once up front
    // avoids that feedback loop entirely.
    private Vector3[] waypointPositions;

    private void Awake()
    {
        health = GetComponent<DummyHealth>();

        startPosition = transform.position;
        startRotation = transform.rotation;

        CacheWaypointPositions();
        EnsurePortalCrossingComponents();
    }

    private void OnEnable()
    {
        PortalEvents.teleport += HandlePortalTeleport;
    }

    private void OnDisable()
    {
        PortalEvents.teleport -= HandlePortalTeleport;
    }

    // Crossing a portal mid-transit means the "arrived within tolerance"
    // check in Patrol() never got a chance to fire - the teleport whisks
    // the dummy away first. Without this, it would keep targeting the
    // waypoint it was walking toward when it crossed, which is now behind
    // it, and try to backtrack through the portal to reach it. Treat the
    // crossing itself as having reached that waypoint instead, and move
    // on to the next one.
    private void HandlePortalTeleport(
        string groupId,
        Transform portalFrom,
        Transform portalTo,
        Transform objectTeleported,
        Vector3 positionFrom,
        Vector3 positionTo)
    {
        if (objectTeleported != transform)
        {
            return;
        }

        if (waypointPositions == null || waypointPositions.Length == 0)
        {
            return;
        }

        currentWaypointIndex = (currentWaypointIndex + 1) % waypointPositions.Length;
    }

    private void CacheWaypointPositions()
    {
        if (waypoints == null)
        {
            waypointPositions = new Vector3[0];
            return;
        }

        waypointPositions = new Vector3[waypoints.Length];

        for (int i = 0; i < waypoints.Length; i++)
        {
            waypointPositions[i] = waypoints[i] != null
                ? waypoints[i].position
                : transform.position;
        }
    }

    private void Update()
    {
        if (health.IsDead)
        {
            HandleDeath();
            return;
        }

        Patrol();
    }

    private void Patrol()
    {
        if (waypointPositions == null || waypointPositions.Length == 0)
        {
            return;
        }

        Vector3 targetPosition = waypointPositions[currentWaypointIndex];

        Vector3 toTarget = targetPosition - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude <= waypointTolerance)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % waypointPositions.Length;
            return;
        }

        Vector3 direction = toTarget.normalized;

        transform.position += direction * patrolSpeed * Time.deltaTime;

        Quaternion desiredRotation = Quaternion.LookRotation(direction, Vector3.up);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRotation,
            turnSpeed * Time.deltaTime
        );
    }

    private void HandleDeath()
    {
        if (!respawnOnDeath)
        {
            return;
        }

        if (!waitingToRespawn)
        {
            waitingToRespawn = true;
            deathTimer = 0f;
        }

        deathTimer += Time.deltaTime;

        if (deathTimer >= respawnDelay)
        {
            Respawn();
        }
    }

    public void Respawn()
    {
        waitingToRespawn = false;
        deathTimer = 0f;
        currentWaypointIndex = 0;

        transform.SetPositionAndRotation(startPosition, startRotation);

        health.Respawn();
    }

    // Fluid Seamless Portals teleports whichever GameObject's Collider
    // entered its trigger (see Teleport.OnTriggerEnter -> other.transform),
    // and Unity only raises trigger events if at least one side also has a
    // Rigidbody. The individual ragdoll bone colliders (deep children added
    // by DummyRagdoll) would each register separately and desync the
    // skeleton, so the root gets its own dedicated trigger volume instead -
    // kept as a trigger and BodyPart-less so it's invisible to spike/
    // grenade hit detection, which only cares about BodyPart colliders.
    private void EnsurePortalCrossingComponents()
    {
        if (GetComponent<Rigidbody>() == null)
        {
            Rigidbody portalRb = gameObject.AddComponent<Rigidbody>();
            portalRb.isKinematic = true;
            portalRb.useGravity = false;
        }

        if (GetComponent<CapsuleCollider>() == null)
        {
            CapsuleCollider portalCollider = gameObject.AddComponent<CapsuleCollider>();
            portalCollider.isTrigger = true;
            portalCollider.height = 1.8f;
            portalCollider.radius = 0.35f;
            portalCollider.center = new Vector3(0f, 0.9f, 0f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (waypoints == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null)
            {
                continue;
            }

            Gizmos.DrawWireSphere(waypoints[i].position, 0.3f);

            Transform next = waypoints[(i + 1) % waypoints.Length];

            if (next != null)
            {
                Gizmos.DrawLine(waypoints[i].position, next.position);
            }
        }
    }
}
