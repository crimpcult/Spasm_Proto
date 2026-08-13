using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using DamianGonzalez.Portals;

// Continuous hitscan beam - fires every frame the button is held, draining battery
// charge instead of consuming discrete shots, and stops the instant the button is
// released or the battery runs out. Not owned until a Pickup grants it (see Grant),
// same pattern as GrenadeLauncher.
public class LaserGun : MonoBehaviour, IPickupableWeapon
{
    [Header("Fire Point")]
    public Transform firePoint;

    [Tooltip("Assigned automatically by PlayerAnimator - the visible viewmodel gun's barrel tip. The beam is drawn from here (so it visually starts at the gun you can see) while hit detection still raycasts from firePoint - a fixed offset between the two is normal for a first-person viewmodel.")]
    public Transform muzzlePoint;

    [Header("Beam")]
    public float range = 50f;
    public LayerMask hitLayers = ~0;
    public float damagePerSecond = 40f;
    public Color beamColor = Color.red;
    public float beamWidth = 0.02f;

    [Header("Battery")]
    [Tooltip("Battery units drained per second while firing.")]
    public float drainPerSecond = 25f;

    // Fired once when the beam starts/stops, so listeners (the viewmodel, crosshair,
    // etc.) can react without polling every frame - mirrors the OnFired pattern used
    // by SpikeGun/GrenadeLauncher, just split into start/stop since this isn't a
    // single discrete shot.
    public static event System.Action OnBeamStarted;
    public static event System.Action OnBeamStopped;

    public bool Owned { get; private set; }
    public int CurrentAmmo => Mathf.CeilToInt(batteryCharge);
    public bool Equipped { get; private set; }

    private float batteryCharge;
    private bool firing;
    private LineRenderer beamRenderer;

    private void Awake()
    {
        BuildBeamRenderer();
    }

    public void SetEquipped(bool equipped)
    {
        Equipped = equipped;

        if (!equipped && firing)
        {
            StopBeam();
        }
    }

    public void Grant(int startingBattery)
    {
        Owned = true;
        batteryCharge = startingBattery;
    }

    public bool AddAmmo(int amount)
    {
        if (!Owned)
        {
            return false;
        }

        batteryCharge += amount;
        return true;
    }

    private void Update()
    {
        if (!Owned || !Equipped)
        {
            if (firing)
            {
                StopBeam();
            }

            return;
        }

        bool holdingFire = Mouse.current != null && Mouse.current.leftButton.isPressed;

        if (holdingFire && batteryCharge > 0f)
        {
            if (!firing)
            {
                StartBeam();
            }

            Fire(Time.deltaTime);

            if (batteryCharge <= 0f)
            {
                StopBeam();
            }
        }
        else if (firing)
        {
            StopBeam();
        }
    }

    private void StartBeam()
    {
        firing = true;
        beamRenderer.enabled = true;
        OnBeamStarted?.Invoke();
    }

    private void StopBeam()
    {
        firing = false;
        beamRenderer.enabled = false;
        OnBeamStopped?.Invoke();
    }

    private void Fire(float deltaTime)
    {
        batteryCharge = Mathf.Max(0f, batteryCharge - drainPerSecond * deltaTime);

        if (firePoint == null)
        {
            return;
        }

        bool didHit = RaycastThroughPortalsAndTriggers(
            firePoint.position,
            firePoint.forward,
            out RaycastHit finalHit,
            out Vector3 finalDirection,
            out List<PortalRaycast.RayInfo> segments
        );

        bool hitIsWithinRange = DrawBeam(segments, didHit);

        if (!didHit || !hitIsWithinRange || finalHit.collider.GetComponentInParent<PlayerMovement>() != null)
        {
            return;
        }

        BodyPart bodyPart = finalHit.collider.GetComponent<BodyPart>();

        if (bodyPart != null && bodyPart.owner != null)
        {
            bodyPart.owner.ApplyHit(bodyPart, finalDirection, damagePerSecond * deltaTime);
        }
    }

    // Wraps Fluid Seamless Portals' own PortalRaycast utility (which already handles
    // remapping the ray through a portal pair, including recursive portal-facing-portal
    // setups) with one extra behavior it doesn't have: PortalRaycast always queries with
    // QueryTriggerInteraction.Collide internally (needed to detect the portal's own
    // trigger plane at all), which means it would also stop dead at any *other* trigger
    // in the scene - Pickup's SphereCollider, JumpPad, a dummy's portal-detection
    // capsule. Those aren't meant to block a beam, so a non-portal trigger hit here just
    // restarts the query from just past it instead of treating it as the final target.
    private bool RaycastThroughPortalsAndTriggers(
        Vector3 origin,
        Vector3 direction,
        out RaycastHit finalHit,
        out Vector3 finalDirection,
        out List<PortalRaycast.RayInfo> allSegments)
    {
        const int maxAttempts = 6;

        allSegments = new List<PortalRaycast.RayInfo>();
        Vector3 currentOrigin = origin;
        Vector3 currentDirection = direction;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            bool didHit = PortalRaycast.Raycast(
                currentOrigin,
                currentDirection,
                out finalHit,
                out List<PortalRaycast.RayInfo> segments,
                hitLayers
            );

            allSegments.AddRange(segments);
            finalDirection = segments.Count > 0 ? segments[segments.Count - 1].direction : currentDirection;

            if (!didHit || !finalHit.collider.isTrigger)
            {
                return didHit;
            }

            currentOrigin = finalHit.point + finalDirection * 0.05f;
            currentDirection = finalDirection;
        }

        finalHit = default;
        finalDirection = currentDirection;
        return false;
    }

    // Draws every portal-crossing segment of the beam so it visually bends/reappears at
    // each portal instead of jumping straight to the final point, clipped to this
    // weapon's configured range (PortalRaycast's own internal cap is a fixed 500 units,
    // shared across every portal jump, which is far more than this weapon should reach).
    // Returns whether the real final hit point was actually reached before the range
    // budget ran out - damage should never apply to a hit the beam didn't visually reach.
    private bool DrawBeam(List<PortalRaycast.RayInfo> segments, bool didHit)
    {
        List<Vector3> points = new List<Vector3>
        {
            muzzlePoint != null ? muzzlePoint.position : firePoint.position
        };

        float remainingRange = range;
        bool finalHitReachedInRange = false;

        for (int i = 0; i < segments.Count; i++)
        {
            PortalRaycast.RayInfo segment = segments[i];
            bool isLastSegment = i == segments.Count - 1;

            float segmentLength = segment.didHit
                ? Vector3.Distance(segment.from, segment.hit.point)
                : remainingRange;

            bool segmentFitsInRange = segmentLength <= remainingRange;

            // Prefer the real hit point over reconstructing it from from + direction *
            // length - a portal-remapped direction isn't guaranteed to stay exactly
            // unit-length (depends on the portal's parent transform scale), which could
            // otherwise overshoot, undershoot, or even flip the drawn segment.
            Vector3 endPoint = segment.didHit && segmentFitsInRange
                ? segment.hit.point
                : segment.from + segment.direction.normalized * Mathf.Min(segmentLength, remainingRange);

            points.Add(endPoint);
            remainingRange -= Mathf.Min(segmentLength, remainingRange);

            if (isLastSegment && didHit && segmentFitsInRange)
            {
                finalHitReachedInRange = true;
            }

            if (remainingRange <= 0f)
            {
                break;
            }
        }

        beamRenderer.positionCount = points.Count;
        beamRenderer.SetPositions(points.ToArray());

        return finalHitReachedInRange;
    }

    private void BuildBeamRenderer()
    {
        beamRenderer = gameObject.AddComponent<LineRenderer>();
        beamRenderer.useWorldSpace = true;
        beamRenderer.positionCount = 2;
        beamRenderer.startWidth = beamWidth;
        beamRenderer.endWidth = beamWidth;
        beamRenderer.enabled = false;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        Material beamMaterial = new Material(shader);
        beamMaterial.color = beamColor;

        beamRenderer.material = beamMaterial;
        beamRenderer.startColor = beamColor;
        beamRenderer.endColor = beamColor;
    }
}
