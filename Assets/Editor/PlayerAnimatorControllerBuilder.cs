using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public class PlayerAnimatorControllerBuilder
{
    private const string ControllerPath = "Assets/Player/PlayerAnimatorController.controller";

    private const string AnimRoot = "Assets/Kevin Iglesias/Human Animations/Animations/Male/";
    private const string UpperBodyMaskPath = "Assets/Kevin Iglesias/Human Animations/Models/Avatar Masks/Human Body Upper Mask.mask";

    [MenuItem("Spasm/Player/Build Player Animator Controller")]
    public static void Build()
    {
        // Delete any existing controller first so re-running this tool doesn't leave
        // stale sub-assets (old blend trees, old state machines) behind in the file.
        AssetDatabase.DeleteAsset(ControllerPath);

        AnimatorController controller =
            AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
        controller.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
        controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("WeaponType", AnimatorControllerParameterType.Int);
        controller.AddParameter("Fire", AnimatorControllerParameterType.Trigger);

        BuildBaseLayer(controller);
        BuildUpperBodyLayer(controller);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        Debug.Log("PlayerAnimatorController built at " + ControllerPath);
    }

    // ===== BASE LAYER (LOCOMOTION) =====

    private static void BuildBaseLayer(AnimatorController controller)
    {
        BlendTree blendTree;
        AnimatorState locomotionState =
            controller.CreateBlendTreeInController("Locomotion", out blendTree, 0);

        // 2D Freeform Directional lets MoveX/MoveZ be fed real local-space velocity units
        // (not normalized) - motion radii below are tuned to match PlayerMovement's actual
        // speed bands, so the blend is a direct visual readout of real movement, not a
        // separate animation-only speed model.
        blendTree.blendType = BlendTreeType.FreeformDirectional2D;
        blendTree.blendParameter = "MoveX";
        blendTree.blendParameterY = "MoveZ";

        AnimationClip idleClip = LoadClip("Idles/HumanM@Idle01.fbx");
        if (idleClip != null)
        {
            blendTree.AddChild(idleClip, Vector2.zero);
        }

        AddDirectionalSet(blendTree, "Movement/Walk/HumanM@Walk01_", 5f, null);
        AddDirectionalSet(blendTree, "Movement/Run/HumanM@Run01_", 12f, null);
        // The pack ships no backward sprint clips at all (sprinting backward isn't a
        // real gait in most of these packs) - fall back to the Run clips for those three
        // directions so the blend tree has no dead zone at high backward speed.
        AddDirectionalSet(blendTree, "Movement/Sprint/HumanM@Sprint01_", 20f, "Movement/Run/HumanM@Run01_");

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        stateMachine.defaultState = locomotionState;

        AnimatorState jumpState = stateMachine.AddState("Jump");
        jumpState.motion = LoadClip("Movement/Jump/HumanM@Jump01.fbx");

        AnimatorState fallState = stateMachine.AddState("Fall");
        fallState.motion = LoadClip("Movement/Jump/HumanM@Fall01.fbx");

        AnimatorStateTransition toJump = locomotionState.AddTransition(jumpState);
        toJump.hasExitTime = false;
        toJump.duration = 0.1f;
        toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

        AnimatorStateTransition jumpToFall = jumpState.AddTransition(fallState);
        jumpToFall.hasExitTime = true;
        jumpToFall.exitTime = 0.5f;
        jumpToFall.duration = 0.15f;
        jumpToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

        AnimatorStateTransition jumpToLocomotion = jumpState.AddTransition(locomotionState);
        jumpToLocomotion.hasExitTime = true;
        jumpToLocomotion.exitTime = 0.2f;
        jumpToLocomotion.duration = 0.1f;
        jumpToLocomotion.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

        AnimatorStateTransition fallToLocomotion = fallState.AddTransition(locomotionState);
        fallToLocomotion.hasExitTime = false;
        fallToLocomotion.duration = 0.1f;
        fallToLocomotion.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
    }

    // Walk/Run/Sprint each ship (mostly) 8 directional clips sharing the same naming
    // suffixes. fallbackPrefix (e.g. Run's clips for Sprint) covers directions a gait
    // doesn't ship at all, rather than leaving a gap in the blend tree.
    private static void AddDirectionalSet(BlendTree tree, string clipPrefix, float radius, string fallbackPrefix)
    {
        AddDirectionalClip(tree, clipPrefix, fallbackPrefix, "Forward", new Vector2(0f, radius));
        AddDirectionalClip(tree, clipPrefix, fallbackPrefix, "Backward", new Vector2(0f, -radius));
        AddDirectionalClip(tree, clipPrefix, fallbackPrefix, "Left", new Vector2(-radius, 0f));
        AddDirectionalClip(tree, clipPrefix, fallbackPrefix, "Right", new Vector2(radius, 0f));

        float diagonal = radius * 0.7071f;
        AddDirectionalClip(tree, clipPrefix, fallbackPrefix, "ForwardLeft", new Vector2(-diagonal, diagonal));
        AddDirectionalClip(tree, clipPrefix, fallbackPrefix, "ForwardRight", new Vector2(diagonal, diagonal));
        AddDirectionalClip(tree, clipPrefix, fallbackPrefix, "BackwardLeft", new Vector2(-diagonal, -diagonal));
        AddDirectionalClip(tree, clipPrefix, fallbackPrefix, "BackwardRight", new Vector2(diagonal, -diagonal));
    }

    private static void AddDirectionalClip(BlendTree tree, string clipPrefix, string fallbackPrefix, string suffix, Vector2 position)
    {
        AnimationClip clip = LoadClip(clipPrefix + suffix + ".fbx", silent: fallbackPrefix != null);

        if (clip == null && fallbackPrefix != null)
        {
            clip = LoadClip(fallbackPrefix + suffix + ".fbx");
        }

        if (clip != null)
        {
            tree.AddChild(clip, position);
        }
    }

    // ===== UPPER BODY LAYER (COMBAT) =====

    private static void BuildUpperBodyLayer(AnimatorController controller)
    {
        AvatarMask upperBodyMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperBodyMaskPath);

        AnimatorControllerLayer upperLayer = new AnimatorControllerLayer
        {
            name = "Upper Body Combat",
            defaultWeight = 0f, // PlayerAnimator drives this at runtime based on equipped weapon
            avatarMask = upperBodyMask,
            stateMachine = new AnimatorStateMachine
            {
                name = "Upper Body Combat",
                hideFlags = HideFlags.HideInHierarchy
            }
        };

        AssetDatabase.AddObjectToAsset(upperLayer.stateMachine, controller);

        AnimatorStateMachine sm = upperLayer.stateMachine;

        AnimatorState emptyState = sm.AddState("Empty");
        sm.defaultState = emptyState;

        AnimatorState aimState = sm.AddState("Aim");
        aimState.motion = LoadClip("Combat/Rifle/HumanM@Rifle_Aim01.fbx");

        AnimatorState shootState = sm.AddState("Shoot");
        shootState.motion = LoadClip("Combat/Rifle/HumanM@Rifle_Aim01_Shoot01.fbx");

        // No dedicated "ready" pose exists for the grenade launcher in this pack, so it
        // stays on Empty (arms follow the base locomotion layer) until it actually throws.
        AnimatorState throwState = sm.AddState("Throw");
        throwState.motion = LoadClip("Combat/Grenade/HumanM@ThrowGrenade01_L.fbx");

        // WeaponType 1 = SpikeGun, 3 = LaserGun - both are gun-shaped enough to share the
        // same held Aim pose (two separate transitions to the same state act as an OR).
        AnimatorStateTransition anyToAim = sm.AddAnyStateTransition(aimState);
        anyToAim.hasExitTime = false;
        anyToAim.duration = 0.15f;
        anyToAim.canTransitionToSelf = false;
        anyToAim.AddCondition(AnimatorConditionMode.Equals, 1f, "WeaponType");

        AnimatorStateTransition anyToAimLaser = sm.AddAnyStateTransition(aimState);
        anyToAimLaser.hasExitTime = false;
        anyToAimLaser.duration = 0.15f;
        anyToAimLaser.canTransitionToSelf = false;
        anyToAimLaser.AddCondition(AnimatorConditionMode.Equals, 3f, "WeaponType");

        // Covers "no weapon" (0) and "grenade equipped" (2) - anything that isn't 1 or 3.
        AnimatorStateTransition anyToEmpty = sm.AddAnyStateTransition(emptyState);
        anyToEmpty.hasExitTime = false;
        anyToEmpty.duration = 0.15f;
        anyToEmpty.canTransitionToSelf = false;
        anyToEmpty.AddCondition(AnimatorConditionMode.NotEqual, 1f, "WeaponType");
        anyToEmpty.AddCondition(AnimatorConditionMode.NotEqual, 3f, "WeaponType");

        AnimatorStateTransition aimToShoot = aimState.AddTransition(shootState);
        aimToShoot.hasExitTime = false;
        aimToShoot.duration = 0.05f;
        aimToShoot.AddCondition(AnimatorConditionMode.If, 0f, "Fire");

        AnimatorStateTransition shootToAim = shootState.AddTransition(aimState);
        shootToAim.hasExitTime = true;
        shootToAim.exitTime = 0.9f;
        shootToAim.duration = 0.1f;

        // Only reachable while Empty is the active state, which is only true for
        // WeaponType None or Grenade - Fire never gets invoked with WeaponType None.
        AnimatorStateTransition anyToThrow = sm.AddAnyStateTransition(throwState);
        anyToThrow.hasExitTime = false;
        anyToThrow.duration = 0.05f;
        anyToThrow.canTransitionToSelf = false;
        anyToThrow.AddCondition(AnimatorConditionMode.If, 0f, "Fire");
        anyToThrow.AddCondition(AnimatorConditionMode.Equals, 2f, "WeaponType");

        AnimatorStateTransition throwToEmpty = throwState.AddTransition(emptyState);
        throwToEmpty.hasExitTime = true;
        throwToEmpty.exitTime = 0.9f;
        throwToEmpty.duration = 0.1f;

        AnimatorControllerLayer[] layers = controller.layers;
        System.Array.Resize(ref layers, layers.Length + 1);
        layers[layers.Length - 1] = upperLayer;
        controller.layers = layers;
    }

    // ===== CLIP LOADING =====

    // Each imported FBX in this pack holds exactly one AnimationClip sub-asset - its
    // internal name doesn't reliably match the filename, so this takes the first real
    // clip found rather than looking up by name.
    private static AnimationClip LoadClip(string pathRelativeToAnimRoot, bool silent = false)
    {
        string fullPath = AnimRoot + pathRelativeToAnimRoot;
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fullPath);

        foreach (Object asset in assets)
        {
            if (asset is AnimationClip clip && !clip.name.Contains("__preview__"))
            {
                return clip;
            }
        }

        if (!silent)
        {
            Debug.LogWarning("PlayerAnimatorControllerBuilder: no AnimationClip found at " + fullPath);
        }

        return null;
    }
}
