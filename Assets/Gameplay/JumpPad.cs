using UnityEngine;

// Self-contained: builds its own trigger volume, visual pad mesh and audio
// source at runtime (same convention as Crosshair/ArenaMapBuilder), so it
// can be dropped into a scene as a bare empty GameObject with just this
// component attached - no prefab authoring required.
[RequireComponent(typeof(BoxCollider))]
public class JumpPad : MonoBehaviour
{
    [Header("Launch")]
    [Tooltip("Vertical speed applied to the player's velocity on activation.")]
    public float jumpForce = 25f;

    [Tooltip("Minimum time between activations.")]
    public float cooldownSeconds = 0.5f;

    [Header("Activation Volume")]
    public float activationRadius = 1.5f;
    public float activationHeight = 1f;

    [Header("Feedback")]
    public AudioClip launchSound;
    public Color padColor = new Color(0.2f, 0.9f, 1f);
    public Color flashColor = new Color(0.8f, 1f, 1f);
    public float flashDuration = 0.2f;

    private BoxCollider trigger;
    private AudioSource audioSource;
    private Material padMaterial;

    private float cooldownTimer;
    private float flashTimer;

    private void Awake()
    {
        SetupTrigger();
        SetupVisual();
        SetupAudio();
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;

            float t = Mathf.Clamp01(flashTimer / flashDuration);

            padMaterial.color = Color.Lerp(padColor, flashColor, t);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (cooldownTimer > 0f)
        {
            return;
        }

        Rigidbody rb = FindLaunchableRigidbody(other);

        // Kinematic bodies (e.g. a patrolling dummy's portal-crossing
        // collider) can't take a velocity - guard against that instead of
        // just spamming Unity's "not supported" warning.
        if (rb == null || rb.isKinematic)
        {
            return;
        }

        Vector3 velocity = rb.linearVelocity;
        velocity.y = jumpForce;
        rb.linearVelocity = velocity;

        cooldownTimer = cooldownSeconds;
        flashTimer = flashDuration;

        if (audioSource != null && launchSound != null)
        {
            audioSource.PlayOneShot(launchSound);
        }
    }

    // Only the player and live grenades are launchable - deliberately not
    // "any Rigidbody that touches this", so stray kinematic/ragdoll bodies
    // nearby don't get swept up too.
    private Rigidbody FindLaunchableRigidbody(Collider other)
    {
        if (other.GetComponentInParent<PlayerMovement>() != null)
        {
            return other.attachedRigidbody;
        }

        if (other.GetComponentInParent<GrenadeProjectile>() != null)
        {
            return other.attachedRigidbody;
        }

        return null;
    }

    private void SetupTrigger()
    {
        trigger = GetComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(activationRadius * 2f, activationHeight, activationRadius * 2f);
        trigger.center = new Vector3(0f, activationHeight / 2f, 0f);
    }

    private void SetupVisual()
    {
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        visual.name = "PadVisual";
        visual.transform.SetParent(transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        visual.transform.localScale = new Vector3(activationRadius * 2f, 0.05f, activationRadius * 2f);

        Destroy(visual.GetComponent<Collider>());

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        padMaterial = new Material(shader);
        padMaterial.color = padColor;

        visual.GetComponent<MeshRenderer>().sharedMaterial = padMaterial;
    }

    private void SetupAudio()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireCube(
            transform.position + new Vector3(0f, activationHeight / 2f, 0f),
            new Vector3(activationRadius * 2f, activationHeight, activationRadius * 2f)
        );
    }
}
