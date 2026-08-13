using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class PlayerBodySetup
{
    private const string BodyModelPrefabPath = "Assets/Kevin Iglesias/Human Character Dummy/Prefabs/HumanDummy_M Blue.prefab";
    private const string ControllerPath = "Assets/Player/PlayerAnimatorController.controller";

    // The body is kept alive and animated (useful for portal preview clones, or a future
    // third-person/spectator view) but excluded from the player's own camera - a classic
    // Quake/UT-style FPS shows a dedicated viewmodel instead of the player's own full body.
    private const string PlayerBodyLayerName = "PlayerBody";

    [MenuItem("Spasm/Player/Setup Player Body")]
    public static void Setup()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("PlayerBodySetup: no GameObject named 'Player' found in the open scene.");
            return;
        }

        CapsuleCollider capsule = player.GetComponent<CapsuleCollider>();
        if (capsule == null)
        {
            Debug.LogError("PlayerBodySetup: 'Player' has no CapsuleCollider - is this the right GameObject?");
            return;
        }

        GameObject bodyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BodyModelPrefabPath);
        if (bodyPrefab == null)
        {
            Debug.LogError("PlayerBodySetup: body prefab not found at " + BodyModelPrefabPath);
            return;
        }

        RuntimeAnimatorController controller =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);

        if (controller == null)
        {
            Debug.LogError(
                "PlayerBodySetup: Animator Controller not found at " + ControllerPath +
                " - run 'Spasm/Player/Build Player Animator Controller' first."
            );
            return;
        }

        DisableCapsuleVisual(player);

        // Re-running this tool should replace the body, not stack a second copy under
        // Player - remove any previous instance(s) by name rather than relying on where
        // the Animator happens to sit in the prefab's hierarchy.
        for (int i = player.transform.childCount - 1; i >= 0; i--)
        {
            Transform existingChild = player.transform.GetChild(i);
            if (existingChild.name.StartsWith("HumanDummy"))
            {
                Undo.DestroyObjectImmediate(existingChild.gameObject);
            }
        }

        GameObject bodyInstance = (GameObject)PrefabUtility.InstantiatePrefab(bodyPrefab, player.transform);
        Undo.RegisterCreatedObjectUndo(bodyInstance, "Setup Player Body");

        // Model root pivot is assumed at ground/feet level (the standard convention for
        // this kind of humanoid rig) - offsets to the capsule's bottom. Verify visually
        // and nudge the instance's Y position if the model's own pivot differs.
        float feetOffset = capsule.center.y - capsule.height * 0.5f;
        bodyInstance.transform.localPosition = new Vector3(0f, feetOffset, 0f);
        bodyInstance.transform.localRotation = Quaternion.identity;

        Animator animator = bodyInstance.GetComponentInChildren<Animator>();
        if (animator == null)
        {
            Debug.LogError("PlayerBodySetup: instantiated body prefab has no Animator component.");
            return;
        }

        animator.runtimeAnimatorController = controller;

        WireHeadBoneTracking(player, animator);
        HideBodyFromOwnCamera(player, bodyInstance);

        if (player.GetComponent<PlayerAnimator>() == null)
        {
            Undo.AddComponent<PlayerAnimator>(player);
        }

        EditorSceneManager.MarkSceneDirty(player.scene);
        Debug.Log("PlayerBodySetup: player body set up on '" + player.name + "'.");
    }

    private static void WireHeadBoneTracking(GameObject player, Animator animator)
    {
        Transform headBone = animator.transform.Find("Rig/B-root/B-hips/B-spine/B-chest/B-neck/B-head");
        if (headBone == null)
        {
            Debug.LogWarning(
                "PlayerBodySetup: head bone 'Rig/B-root/B-hips/B-spine/B-chest/B-neck/B-head' " +
                "not found under the body model - camera will keep its fixed local position " +
                "instead of following the head."
            );
            return;
        }

        MouseLook mouseLook = player.GetComponentInChildren<MouseLook>();
        if (mouseLook == null)
        {
            Debug.LogWarning("PlayerBodySetup: no MouseLook component found under 'Player' - could not wire head bone tracking.");
            return;
        }

        Undo.RecordObject(mouseLook, "Setup Player Body");
        mouseLook.headBone = headBone;
    }

    private static void HideBodyFromOwnCamera(GameObject player, GameObject bodyInstance)
    {
        int bodyLayer = EnsureLayer(PlayerBodyLayerName);
        if (bodyLayer < 0)
        {
            return;
        }

        SetLayerRecursively(bodyInstance, bodyLayer);

        Camera playerCamera = player.GetComponentInChildren<Camera>();
        if (playerCamera == null)
        {
            Debug.LogWarning("PlayerBodySetup: no Camera found under 'Player' - could not exclude the body layer from view.");
            return;
        }

        Undo.RecordObject(playerCamera, "Setup Player Body");
        playerCamera.cullingMask &= ~(1 << bodyLayer);
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        root.layer = layer;
        foreach (Transform child in root.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }

    // Custom layer names live in ProjectSettings/TagManager.asset - this reuses an
    // existing slot with the same name if present, otherwise claims the first free
    // user layer (indices 8+) and names it.
    private static int EnsureLayer(string layerName)
    {
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]
        );
        SerializedProperty layersProp = tagManager.FindProperty("layers");

        for (int i = 8; i < layersProp.arraySize; i++)
        {
            if (layersProp.GetArrayElementAtIndex(i).stringValue == layerName)
            {
                return i;
            }
        }

        for (int i = 8; i < layersProp.arraySize; i++)
        {
            SerializedProperty layerProp = layersProp.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(layerProp.stringValue))
            {
                layerProp.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }

        Debug.LogError("PlayerBodySetup: no free layer slot available to create '" + layerName + "'.");
        return -1;
    }

    private static void DisableCapsuleVisual(GameObject player)
    {
        MeshRenderer meshRenderer = player.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            Undo.DestroyObjectImmediate(meshRenderer);
        }

        MeshFilter meshFilter = player.GetComponent<MeshFilter>();
        if (meshFilter != null)
        {
            Undo.DestroyObjectImmediate(meshFilter);
        }
    }
}
