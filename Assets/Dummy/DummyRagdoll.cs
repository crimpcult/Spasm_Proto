using UnityEngine;
using System.Collections.Generic;

// Builds a physics ragdoll at runtime from the humanoid rig's known bone
// names, so it works directly with an imported Humanoid model without
// needing the Editor's Ragdoll Wizard run by hand for every dummy variant.
public class DummyRagdoll : MonoBehaviour
{
    [System.Serializable]
    public struct BoneDefinition
    {
        public string boneName;
        public string parentBoneName;
        public BodyRegion region;
        public float radius;
        public float height;
    }

    [Header("Ragdoll Bones")]
    public BoneDefinition[] bones = new BoneDefinition[]
    {
        new BoneDefinition { boneName = "B-hips",       parentBoneName = "",             region = BodyRegion.Torso, radius = 0.15f, height = 0.25f },
        new BoneDefinition { boneName = "B-chest",      parentBoneName = "B-hips",       region = BodyRegion.Torso, radius = 0.16f, height = 0.35f },
        new BoneDefinition { boneName = "B-head",       parentBoneName = "B-chest",      region = BodyRegion.Head,  radius = 0.12f, height = 0.22f },
        new BoneDefinition { boneName = "B-upperArm.L", parentBoneName = "B-chest",      region = BodyRegion.Arm,   radius = 0.06f, height = 0.22f },
        new BoneDefinition { boneName = "B-forearm.L",  parentBoneName = "B-upperArm.L", region = BodyRegion.Arm,   radius = 0.05f, height = 0.20f },
        new BoneDefinition { boneName = "B-upperArm.R", parentBoneName = "B-chest",      region = BodyRegion.Arm,   radius = 0.06f, height = 0.22f },
        new BoneDefinition { boneName = "B-forearm.R",  parentBoneName = "B-upperArm.R", region = BodyRegion.Arm,   radius = 0.05f, height = 0.20f },
        new BoneDefinition { boneName = "B-thigh.L",    parentBoneName = "B-hips",       region = BodyRegion.Leg,   radius = 0.09f, height = 0.42f },
        new BoneDefinition { boneName = "B-shin.L",     parentBoneName = "B-thigh.L",    region = BodyRegion.Leg,   radius = 0.07f, height = 0.40f },
        new BoneDefinition { boneName = "B-thigh.R",    parentBoneName = "B-hips",       region = BodyRegion.Leg,   radius = 0.09f, height = 0.42f },
        new BoneDefinition { boneName = "B-shin.R",     parentBoneName = "B-thigh.R",    region = BodyRegion.Leg,   radius = 0.07f, height = 0.40f },
    };

    [Header("Mass")]
    public float boneMass = 3f;

    [Header("Joint Limits")]
    [Tooltip("Symmetric limit applied to all 3 rotation axes on every joint. Generous and not anatomically exact (a real elbow only bends one way), but bounding all axes evenly avoids needing to know which single axis is correct for each bone - that's what a mismatched CharacterJoint axis broke earlier.")]
    public float angularLimit = 22f;

    [Header("Solver")]
    [Tooltip("Higher values help a stiff multi-joint chain converge instead of jittering or absorbing applied force.")]
    public int solverIterations = 12;
    public int solverVelocityIterations = 6;

    private readonly Dictionary<string, Rigidbody> boneRigidbodies =
        new Dictionary<string, Rigidbody>();

    private readonly List<Collider> boneColliders =
        new List<Collider>();

    // Bind pose captured once at build time, before physics ever moves a
    // bone, so a dead ragdoll can be folded back into its rest pose on
    // respawn instead of staying crumpled where it fell.
    private readonly Dictionary<string, Vector3> boneRestLocalPosition =
        new Dictionary<string, Vector3>();

    private readonly Dictionary<string, Quaternion> boneRestLocalRotation =
        new Dictionary<string, Quaternion>();

    private Rigidbody rootRigidbody;

    private bool ragdollActive = false;

    public Rigidbody RootRigidbody => rootRigidbody;

    private void Awake()
    {
        BuildRagdoll();
    }

    private void BuildRagdoll()
    {
        Dictionary<string, Transform> boneTransforms =
            new Dictionary<string, Transform>();

        foreach (Transform child in GetComponentsInChildren<Transform>())
        {
            if (!boneTransforms.ContainsKey(child.name))
            {
                boneTransforms.Add(child.name, child);
            }
        }

        foreach (BoneDefinition bone in bones)
        {
            if (!boneTransforms.TryGetValue(bone.boneName, out Transform boneTransform))
            {
                continue;
            }

            Rigidbody rb = boneTransform.gameObject.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = boneTransform.gameObject.AddComponent<Rigidbody>();
            }

            rb.mass = boneMass;
            rb.isKinematic = true;
            rb.useGravity = true;
            rb.linearDamping = 0.3f;
            rb.angularDamping = 1.5f;
            rb.solverIterations = solverIterations;
            rb.solverVelocityIterations = solverVelocityIterations;

            CapsuleCollider capsule = boneTransform.gameObject.GetComponent<CapsuleCollider>();
            if (capsule == null)
            {
                capsule = boneTransform.gameObject.AddComponent<CapsuleCollider>();
            }

            capsule.isTrigger = false;
            capsule.radius = bone.radius;
            capsule.height = bone.height;
            capsule.direction = 1;

            boneColliders.Add(capsule);

            BodyPart part = boneTransform.gameObject.GetComponent<BodyPart>();
            if (part == null)
            {
                part = boneTransform.gameObject.AddComponent<BodyPart>();
            }

            part.region = bone.region;
            part.ragdollBody = rb;

            boneRigidbodies[bone.boneName] = rb;
            boneRestLocalPosition[bone.boneName] = boneTransform.localPosition;
            boneRestLocalRotation[bone.boneName] = boneTransform.localRotation;

            if (string.IsNullOrEmpty(bone.parentBoneName))
            {
                rootRigidbody = rb;
            }
        }

        foreach (BoneDefinition bone in bones)
        {
            if (string.IsNullOrEmpty(bone.parentBoneName))
            {
                continue;
            }

            if (!boneRigidbodies.TryGetValue(bone.boneName, out Rigidbody childRb))
            {
                continue;
            }

            if (!boneRigidbodies.TryGetValue(bone.parentBoneName, out Rigidbody parentRb))
            {
                continue;
            }

            // ConfigurableJoint instead of CharacterJoint: a CharacterJoint's
            // twist/swing limits are defined relative to a local axis that
            // would need to be hand-computed per bone to match this rig
            // (Unity's Ragdoll Wizard does this visually; we can't here).
            // A mismatched axis makes the joint fight itself and barely
            // move. Applying the SAME generous limit to all 3 axes sidesteps
            // needing to know which single axis is correct per bone, while
            // still bounding rotation enough to stop limbs folding/spinning
            // through the torso (fully free rotation caused that).
            ConfigurableJoint joint = childRb.gameObject.GetComponent<ConfigurableJoint>();
            if (joint == null)
            {
                joint = childRb.gameObject.AddComponent<ConfigurableJoint>();
            }

            joint.connectedBody = parentRb;

            joint.xMotion = ConfigurableJointMotion.Locked;
            joint.yMotion = ConfigurableJointMotion.Locked;
            joint.zMotion = ConfigurableJointMotion.Locked;

            joint.angularXMotion = ConfigurableJointMotion.Limited;
            joint.angularYMotion = ConfigurableJointMotion.Limited;
            joint.angularZMotion = ConfigurableJointMotion.Limited;

            joint.lowAngularXLimit = new SoftJointLimit { limit = -angularLimit };
            joint.highAngularXLimit = new SoftJointLimit { limit = angularLimit };
            joint.angularYLimit = new SoftJointLimit { limit = angularLimit };
            joint.angularZLimit = new SoftJointLimit { limit = angularLimit };

            joint.projectionMode = JointProjectionMode.PositionAndRotation;
            joint.projectionDistance = 0.01f;
            joint.projectionAngle = 5f;
        }

        // Unity already ignores collision between two bodies directly
        // connected by a joint, but non-adjacent parts (e.g. the head
        // capsule overlapping the chest, or an arm overlapping the torso)
        // still fully collide with each other. Once ActivateRagdoll() makes
        // everything solid, those overlaps fight the joints trying to hold
        // the same parts together and the whole ragdoll never settles.
        // Disable collision across every pair of body-part colliders so
        // only the world (ground/walls) collides with the ragdoll.
        for (int i = 0; i < boneColliders.Count; i++)
        {
            for (int j = i + 1; j < boneColliders.Count; j++)
            {
                Physics.IgnoreCollision(
                    boneColliders[i],
                    boneColliders[j],
                    true
                );
            }
        }
    }

    public void ActivateRagdoll()
    {
        if (ragdollActive)
        {
            return;
        }

        ragdollActive = true;

        foreach (Rigidbody rb in boneRigidbodies.Values)
        {
            rb.isKinematic = false;
        }
    }

    public bool IsRagdollActive()
    {
        return ragdollActive;
    }

    // Folds the ragdoll back into its bind pose and re-kinematizes every
    // bone, undoing ActivateRagdoll() so DummyHealth.Respawn() can bring
    // this dummy back exactly as it started.
    public void ResetRagdoll()
    {
        ragdollActive = false;

        foreach (BoneDefinition bone in bones)
        {
            if (!boneRigidbodies.TryGetValue(bone.boneName, out Rigidbody rb))
            {
                continue;
            }

            // A pin from SpikeProjectile ties this bone to whatever it
            // embedded in - that anchor no longer applies once reset.
            foreach (FixedJoint pin in rb.GetComponents<FixedJoint>())
            {
                Destroy(pin);
            }

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;

            if (boneRestLocalPosition.TryGetValue(bone.boneName, out Vector3 restPosition))
            {
                rb.transform.localPosition = restPosition;
            }

            if (boneRestLocalRotation.TryGetValue(bone.boneName, out Quaternion restRotation))
            {
                rb.transform.localRotation = restRotation;
            }
        }
    }

    // Constrains a struck body part to a fixed anchor (the killing
    // spike, embedded in level geometry behind the corpse) while the
    // rest of the ragdoll keeps reacting to physics through its
    // existing joints.
    public void PinBodyPart(
        BodyPart part,
        Rigidbody anchor)
    {
        if (part == null ||
            part.ragdollBody == null ||
            anchor == null)
        {
            return;
        }

        FixedJoint pin =
            part.ragdollBody.gameObject.AddComponent<FixedJoint>();

        pin.connectedBody = anchor;

        // FixedJoint defaults to auto-configuring connectedAnchor from
        // whatever gap exists between the two bodies at the moment the
        // joint is created - and there usually is one, since the corpse
        // has been flying under knockback for several frames before the
        // (slower) spike catches up and embeds. That locks in the gap as
        // the permanently held distance instead of closing it. Forcing
        // both anchors to zero pulls the body part exactly onto the spike.
        pin.autoConfigureConnectedAnchor = false;
        pin.anchor = Vector3.zero;
        pin.connectedAnchor = Vector3.zero;
        pin.enableCollision = false;
    }
}
