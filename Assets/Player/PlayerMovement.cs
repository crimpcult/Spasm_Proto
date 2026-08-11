using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Ground Movement")]
    public float maxGroundSpeed = 20f;
    public float groundAcceleration = 60f;
    public float groundFriction = 8f;

    [Header("Air Movement")]
    public float airAcceleration = 28f;
    public float maxAirWishSpeed = 12f;
    public float airControl = 8f;
    public float airFriction = 0.4f;
    public float airBrake = 8f;

    [Header("Jump")]
    public float jumpSpeed = 10f;
    public bool autoBunnyHop = false;

    [Header("Gravity")]
    public float gravity = 25f;

    [Header("Ground Detection")]
    public LayerMask groundMask = ~0;

    private Rigidbody rb;
    private CapsuleCollider capsule;

    private Vector2 moveInput;
    private bool jumpHeld;
    private bool jumpPressed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();

        // Portal clones intentionally have their Rigidbody/Collider removed.
        // Therefore the cloned visual object should simply do nothing.
        if (rb == null || capsule == null)
        {
            enabled = false;
            return;
        }

        rb.useGravity = false;

        rb.constraints = RigidbodyConstraints.FreezeRotation;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
    }

    private void Update()
    {
        ReadInput();
    }

    private void FixedUpdate()
    {
        if (rb == null)
            return;

        Vector3 velocity = rb.linearVelocity;

        bool grounded = IsGrounded();

        Vector3 wishDirection =
            transform.forward * moveInput.y +
            transform.right * moveInput.x;

        if (wishDirection.sqrMagnitude > 1f)
        {
            wishDirection.Normalize();
        }

        if (grounded)
        {
            bool wantsToJump =
                autoBunnyHop
                ? jumpHeld
                : jumpPressed;

            if (wantsToJump)
            {
                velocity.y = jumpSpeed;

                AirMove(
                    ref velocity,
                    wishDirection
                );
            }
            else
            {
                GroundMove(
                    ref velocity,
                    wishDirection
                );

                if (velocity.y < 0f)
                {
                    velocity.y = -2f;
                }
            }
        }
        else
        {
            AirMove(
                ref velocity,
                wishDirection
            );

            velocity.y -=
                gravity * Time.fixedDeltaTime;
        }

        rb.linearVelocity = velocity;

        jumpPressed = false;
    }

    private void ReadInput()
    {
        moveInput = Vector2.zero;

        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.wKey.isPressed)
        {
            moveInput.y += 1f;
        }

        if (Keyboard.current.sKey.isPressed)
        {
            moveInput.y -= 1f;
        }

        if (Keyboard.current.dKey.isPressed)
        {
            moveInput.x += 1f;
        }

        if (Keyboard.current.aKey.isPressed)
        {
            moveInput.x -= 1f;
        }

        moveInput =
            Vector2.ClampMagnitude(
                moveInput,
                1f
            );

        jumpHeld =
            Keyboard.current.spaceKey.isPressed;

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpPressed = true;
        }
    }

    private void GroundMove(
        ref Vector3 velocity,
        Vector3 wishDirection)
    {
        ApplyGroundFriction(
            ref velocity
        );

        if (wishDirection.sqrMagnitude <= 0f)
        {
            return;
        }

        Accelerate(
            ref velocity,
            wishDirection.normalized,
            maxGroundSpeed,
            groundAcceleration
        );
    }

    private void AirMove(
        ref Vector3 velocity,
        Vector3 wishDirection)
    {
        Vector3 horizontalVelocity =
            new Vector3(
                velocity.x,
                0f,
                velocity.z
            );

        float horizontalSpeed =
            horizontalVelocity.magnitude;

        if (wishDirection.sqrMagnitude <= 0f)
        {
            ApplyAirFriction(
                ref velocity
            );

            return;
        }

        Vector3 wishDir =
            wishDirection.normalized;

        // AIR BRAKING
        if (horizontalSpeed > 0.1f)
        {
            Vector3 currentDirection =
                horizontalVelocity.normalized;

            float alignment =
                Vector3.Dot(
                    currentDirection,
                    wishDir
                );

            if (alignment < 0f)
            {
                float brakeAmount =
                    airBrake *
                    -alignment *
                    Time.fixedDeltaTime;

                float newSpeed =
                    Mathf.Max(
                        horizontalSpeed -
                        brakeAmount,
                        0f
                    );

                if (newSpeed > 0f)
                {
                    horizontalVelocity =
                        currentDirection *
                        newSpeed;

                    velocity.x =
                        horizontalVelocity.x;

                    velocity.z =
                        horizontalVelocity.z;
                }
                else
                {
                    velocity.x = 0f;
                    velocity.z = 0f;
                }
            }
        }

        // AIR ACCELERATION
        Accelerate(
            ref velocity,
            wishDir,
            maxAirWishSpeed,
            airAcceleration
        );

        horizontalVelocity =
            new Vector3(
                velocity.x,
                0f,
                velocity.z
            );

        horizontalSpeed =
            horizontalVelocity.magnitude;

        if (horizontalSpeed < 0.01f)
        {
            return;
        }

        // AIR STEERING
        Vector3 newCurrentDirection =
            horizontalVelocity.normalized;

        Vector3 controlledDirection =
            Vector3.Slerp(
                newCurrentDirection,
                wishDir,
                airControl *
                Time.fixedDeltaTime
            ).normalized;

        velocity.x =
            controlledDirection.x *
            horizontalSpeed;

        velocity.z =
            controlledDirection.z *
            horizontalSpeed;
    }

    private void Accelerate(
        ref Vector3 velocity,
        Vector3 wishDirection,
        float wishSpeed,
        float acceleration)
    {
        float currentSpeed =
            Vector3.Dot(
                velocity,
                wishDirection
            );

        float addSpeed =
            wishSpeed -
            currentSpeed;

        if (addSpeed <= 0f)
        {
            return;
        }

        float accelerationSpeed =
            acceleration *
            wishSpeed *
            Time.fixedDeltaTime;

        if (accelerationSpeed > addSpeed)
        {
            accelerationSpeed =
                addSpeed;
        }

        velocity +=
            wishDirection *
            accelerationSpeed;
    }

    private void ApplyGroundFriction(
        ref Vector3 velocity)
    {
        Vector3 horizontalVelocity =
            new Vector3(
                velocity.x,
                0f,
                velocity.z
            );

        float speed =
            horizontalVelocity.magnitude;

        if (speed < 0.01f)
        {
            velocity.x = 0f;
            velocity.z = 0f;

            return;
        }

        float drop =
            speed *
            groundFriction *
            Time.fixedDeltaTime;

        float newSpeed =
            Mathf.Max(
                speed - drop,
                0f
            );

        float scale =
            newSpeed / speed;

        velocity.x *= scale;
        velocity.z *= scale;
    }

    private void ApplyAirFriction(
        ref Vector3 velocity)
    {
        Vector3 horizontalVelocity =
            new Vector3(
                velocity.x,
                0f,
                velocity.z
            );

        float speed =
            horizontalVelocity.magnitude;

        if (speed < 0.01f)
        {
            return;
        }

        float drop =
            speed *
            airFriction *
            Time.fixedDeltaTime;

        float newSpeed =
            Mathf.Max(
                speed - drop,
                0f
            );

        float scale =
            newSpeed / speed;

        velocity.x *= scale;
        velocity.z *= scale;
    }

    private bool IsGrounded()
    {
        if (capsule == null)
            return false;

        float rayLength =
            capsule.bounds.extents.y +
            0.1f;

        return Physics.Raycast(
            capsule.bounds.center,
            Vector3.down,
            rayLength,
            groundMask,
            QueryTriggerInteraction.Ignore
        );
    }
}