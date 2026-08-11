using UnityEngine;

public enum BodyRegion
{
    Head,
    Torso,
    Arm,
    Leg
}

[RequireComponent(typeof(Collider))]
public class BodyPart : MonoBehaviour
{
    public BodyRegion region;
    public float damageMultiplier = 1f;

    [HideInInspector] public DummyHealth owner;
    [HideInInspector] public Rigidbody ragdollBody;
}
