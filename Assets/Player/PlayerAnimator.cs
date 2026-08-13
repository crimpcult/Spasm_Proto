using UnityEngine;
using DamianGonzalez.Portals;

// Drives the (camera-hidden) body model's Animator from PlayerMovement/weapon state, and
// builds/animates a classic Quake/UT-style first-person viewmodel (primitive hands + gun,
// procedural bob and fire recoil) anchored to the camera instead of the real body.
public class PlayerAnimator : MonoBehaviour
{
    [Header("Placeholder Weapon Colors")]
    public Color spikeGunColor = Color.gray;
    public Color grenadeLauncherColor = Color.green;
    public Color laserGunColor = Color.red;

    [Header("Viewmodel")]
    public Vector3 viewmodelRestPosition = new Vector3(0.22f, -0.18f, 0.35f);
    public float bobFrequency = 10f;
    public float bobAmplitude = 0.015f;
    public float kickBackDistance = 0.06f;
    public float kickDownDistance = 0.03f;
    public float kickRecoverySpeed = 10f;
    public float laserJitterAmount = 0.01f;

    // Layer 1 is always "Upper Body Combat" - PlayerAnimatorControllerBuilder only ever
    // produces these two layers, in this order.
    private const int UpperBodyLayerIndex = 1;

    private static readonly int MoveXParam = Animator.StringToHash("MoveX");
    private static readonly int MoveZParam = Animator.StringToHash("MoveZ");
    private static readonly int GroundedParam = Animator.StringToHash("Grounded");
    private static readonly int JumpParam = Animator.StringToHash("Jump");
    private static readonly int WeaponTypeParam = Animator.StringToHash("WeaponType");
    private static readonly int FireParam = Animator.StringToHash("Fire");

    private PlayerMovement playerMovement;
    private Animator animator;
    private SpikeGun spikeGun;
    private GrenadeLauncher grenadeLauncher;
    private LaserGun laserGun;

    private Camera playerCamera;
    private Transform viewmodel;
    private GameObject spikeGunViewmodel;
    private GameObject grenadeLauncherViewmodel;
    private GameObject laserGunViewmodel;
    private float bobPhase;
    private Vector3 kickOffset;
    private bool laserFiring;

    private bool wasGrounded;

    private void Awake()
    {
        // Portal clones of the Player are instantiated with Rigidbody/CapsuleCollider
        // already stripped (see PlayerMovement.cs's identical check) - checking for them
        // directly here is reliable regardless of script execution order, unlike reading
        // another script's already-executed enabled state.
        if (GetComponent<Rigidbody>() == null || GetComponent<CapsuleCollider>() == null)
        {
            enabled = false;
            return;
        }

        playerMovement = GetComponent<PlayerMovement>();
        animator = GetComponentInChildren<Animator>();
        spikeGun = GetComponentInChildren<SpikeGun>(true);
        grenadeLauncher = GetComponentInChildren<GrenadeLauncher>(true);
        laserGun = GetComponentInChildren<LaserGun>(true);
        playerCamera = GetComponentInChildren<Camera>();

        if (playerMovement == null || animator == null)
        {
            enabled = false;
            return;
        }

        if (playerCamera != null)
        {
            BuildViewmodel();
        }

        SpikeGun.OnFired += HandleSpikeGunFired;
        GrenadeLauncher.OnFired += HandleGrenadeLauncherFired;
        LaserGun.OnBeamStarted += HandleLaserBeamStarted;
        LaserGun.OnBeamStopped += HandleLaserBeamStopped;
    }

    private void OnDestroy()
    {
        SpikeGun.OnFired -= HandleSpikeGunFired;
        GrenadeLauncher.OnFired -= HandleGrenadeLauncherFired;
        LaserGun.OnBeamStarted -= HandleLaserBeamStarted;
        LaserGun.OnBeamStopped -= HandleLaserBeamStopped;
    }

    private void Update()
    {
        Vector3 localVelocity = transform.InverseTransformDirection(playerMovement.Velocity);
        animator.SetFloat(MoveXParam, localVelocity.x);
        animator.SetFloat(MoveZParam, localVelocity.z);

        bool grounded = playerMovement.debugIsGrounded;

        if (wasGrounded && !grounded && playerMovement.Velocity.y > 0f)
        {
            animator.SetTrigger(JumpParam);
        }

        animator.SetBool(GroundedParam, grounded);
        wasGrounded = grounded;

        int weaponType = 0;

        if (spikeGun != null && spikeGun.Equipped)
        {
            weaponType = 1;
        }
        else if (grenadeLauncher != null && grenadeLauncher.Equipped)
        {
            weaponType = 2;
        }
        else if (laserGun != null && laserGun.Equipped)
        {
            weaponType = 3;
        }

        animator.SetInteger(WeaponTypeParam, weaponType);
        animator.SetLayerWeight(UpperBodyLayerIndex, weaponType != 0 ? 1f : 0f);

        UpdateViewmodel(weaponType, grounded);
        RestorePortalCameraBodyVisibility();
    }

    // Fluid Seamless Portals builds its own render cameras via Camera.CopyFrom(mainCamera),
    // which also copies the PlayerBody exclusion meant only for the player's own view -
    // re-adding the bit here every frame keeps the body visible through portals without
    // touching third-party asset code.
    private void RestorePortalCameraBodyVisibility()
    {
        int bodyLayer = LayerMask.NameToLayer("PlayerBody");
        if (bodyLayer < 0)
        {
            return;
        }

        int layerBit = 1 << bodyLayer;
        PortalSetup[] portalSetups = FindObjectsByType<PortalSetup>(FindObjectsSortMode.None);

        foreach (PortalSetup portalSetup in portalSetups)
        {
            if (portalSetup.refs == null)
            {
                continue;
            }

            if (portalSetup.refs.cameraA != null)
            {
                portalSetup.refs.cameraA.cullingMask |= layerBit;
            }

            if (portalSetup.refs.cameraB != null)
            {
                portalSetup.refs.cameraB.cullingMask |= layerBit;
            }
        }
    }

    private void HandleSpikeGunFired(float cooldown)
    {
        if (spikeGun != null && spikeGun.Equipped)
        {
            animator.SetTrigger(FireParam);
            kickOffset = new Vector3(0f, -kickDownDistance, -kickBackDistance);
        }
    }

    private void HandleGrenadeLauncherFired(float cooldown)
    {
        if (grenadeLauncher != null && grenadeLauncher.Equipped)
        {
            animator.SetTrigger(FireParam);
            kickOffset = new Vector3(0f, -kickDownDistance, -kickBackDistance);
        }
    }

    private void HandleLaserBeamStarted()
    {
        laserFiring = true;
    }

    private void HandleLaserBeamStopped()
    {
        laserFiring = false;
    }

    // ===== VIEWMODEL (camera-anchored, classic FPS hands + gun) =====

    private void BuildViewmodel()
    {
        GameObject viewmodelObject = new GameObject("Viewmodel");
        viewmodelObject.transform.SetParent(playerCamera.transform, false);
        viewmodelObject.transform.localPosition = viewmodelRestPosition;
        viewmodelObject.transform.localRotation = Quaternion.identity;
        viewmodel = viewmodelObject.transform;

        spikeGunViewmodel = BuildWeaponViewmodel("SpikeGunViewmodel", spikeGunColor, out _);
        grenadeLauncherViewmodel = BuildWeaponViewmodel("GrenadeLauncherViewmodel", grenadeLauncherColor, out _);
        laserGunViewmodel = BuildWeaponViewmodel("LaserGunViewmodel", laserGunColor, out Transform laserMuzzle);

        spikeGunViewmodel.SetActive(false);
        grenadeLauncherViewmodel.SetActive(false);
        laserGunViewmodel.SetActive(false);

        if (laserGun != null)
        {
            laserGun.muzzlePoint = laserMuzzle;
        }
    }

    // Rough stand-in only, meant to be replaced once real weapon/hand viewmodels exist -
    // just enough shape/color to read as "hands gripping a weapon" in the corner of the screen.
    // "Muzzle" sits at the barrel's front tip - the visual anchor for effects like the
    // laser beam, which should start at the gun you can see, not the (invisible) firePoint
    // used for hit detection.
    private GameObject BuildWeaponViewmodel(string objectName, Color weaponColor, out Transform muzzle)
    {
        GameObject root = new GameObject(objectName);
        root.transform.SetParent(viewmodel, false);

        Color skinColor = new Color(0.8f, 0.65f, 0.55f);

        BuildPrimitivePart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.12f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.035f, 0.14f, 0.035f), weaponColor);
        BuildPrimitivePart(root.transform, PrimitiveType.Capsule, new Vector3(-0.03f, -0.05f, 0.02f), Quaternion.Euler(0f, 0f, 70f), new Vector3(0.03f, 0.08f, 0.03f), skinColor);
        BuildPrimitivePart(root.transform, PrimitiveType.Capsule, new Vector3(0.02f, -0.03f, 0.16f), Quaternion.Euler(0f, 0f, 80f), new Vector3(0.028f, 0.07f, 0.028f), skinColor);

        GameObject muzzleObject = new GameObject("Muzzle");
        muzzleObject.transform.SetParent(root.transform, false);
        muzzleObject.transform.localPosition = new Vector3(0f, 0f, 0.26f);
        muzzle = muzzleObject.transform;

        return root;
    }

    private void BuildPrimitivePart(
        Transform parent,
        PrimitiveType primitive,
        Vector3 localPosition,
        Quaternion localRotation,
        Vector3 localScale,
        Color color)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);

        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider != null)
        {
            Destroy(partCollider);
        }

        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localRotation = localRotation;
        part.transform.localScale = localScale;

        Renderer partRenderer = part.GetComponent<Renderer>();
        if (partRenderer != null)
        {
            partRenderer.material.color = color;
        }
    }

    private void UpdateViewmodel(int weaponType, bool grounded)
    {
        if (viewmodel == null)
        {
            return;
        }

        if (spikeGunViewmodel != null)
        {
            spikeGunViewmodel.SetActive(weaponType == 1);
        }

        if (grenadeLauncherViewmodel != null)
        {
            grenadeLauncherViewmodel.SetActive(weaponType == 2);
        }

        if (laserGunViewmodel != null)
        {
            laserGunViewmodel.SetActive(weaponType == 3);
        }

        Vector3 horizontalVelocity = new Vector3(playerMovement.Velocity.x, 0f, playerMovement.Velocity.z);
        float speed = horizontalVelocity.magnitude;

        if (grounded && speed > 0.5f)
        {
            bobPhase += Time.deltaTime * bobFrequency * (speed / 20f);
        }

        float bobX = Mathf.Sin(bobPhase) * bobAmplitude;
        float bobY = Mathf.Abs(Mathf.Cos(bobPhase)) * bobAmplitude;

        if (laserFiring)
        {
            // Continuous jitter reads as "sustained beam recoil" - distinct from the
            // single decaying kick used by the click-fire weapons below.
            float jitterX = (Mathf.PerlinNoise(Time.time * 25f, 0f) - 0.5f) * laserJitterAmount;
            float jitterY = (Mathf.PerlinNoise(0f, Time.time * 25f) - 0.5f) * laserJitterAmount;
            kickOffset = new Vector3(jitterX, jitterY, 0f);
        }
        else
        {
            kickOffset = Vector3.Lerp(kickOffset, Vector3.zero, Time.deltaTime * kickRecoverySpeed);
        }

        viewmodel.localPosition = viewmodelRestPosition + new Vector3(bobX, bobY, 0f) + kickOffset;
    }
}
