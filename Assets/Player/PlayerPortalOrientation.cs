using UnityEngine;
using DamianGonzalez.Portals;

public class PlayerPortalOrientation : MonoBehaviour
{
    [Header("Upright Correction")]

    [Tooltip("How quickly the player becomes upright again after teleporting.")]
    public float uprightSpeed = 8f;

    [Tooltip("How close to upright before correction stops.")]
    public float stopAngle = 0.1f;

    [Tooltip("For now we always return to normal world-up.")]
    public Vector3 targetUp = Vector3.up;

    private bool correcting = false;

    private void OnEnable()
    {
        PortalEvents.teleport += OnPortalTeleport;
    }

    private void OnDisable()
    {
        PortalEvents.teleport -= OnPortalTeleport;
    }

    private void OnPortalTeleport(
        string groupId,
        Transform portalFrom,
        Transform portalTo,
        Transform objectTeleported,
        Vector3 positionFrom,
        Vector3 positionTo)
    {
        // Ignore everything except THIS player.
        if (objectTeleported != transform)
            return;

        // The portal has already rotated us.
        // Now begin returning our UP direction to world UP.
        targetUp = Vector3.up;
        correcting = true;
    }

    private void LateUpdate()
    {
        if (!correcting)
            return;

        CorrectUpright();
    }

    private void CorrectUpright()
    {
        Vector3 currentUp = transform.up;

        float angle = Vector3.Angle(
            currentUp,
            targetUp
        );

        if (angle <= stopAngle)
        {
            // Finish precisely upright.
            Quaternion finalCorrection =
                Quaternion.FromToRotation(
                    transform.up,
                    targetUp
                );

            transform.rotation =
                finalCorrection * transform.rotation;

            correcting = false;
            return;
        }

        // Rotation needed to move CURRENT UP toward WORLD UP.
        Quaternion uprightCorrection =
            Quaternion.FromToRotation(
                currentUp,
                targetUp
            );

        Quaternion desiredRotation =
            uprightCorrection * transform.rotation;

        // Smooth correction.
        float t =
            1f - Mathf.Exp(
                -uprightSpeed * Time.deltaTime
            );

        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                desiredRotation,
                t
            );
    }
}