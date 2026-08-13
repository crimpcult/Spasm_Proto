using UnityEngine;
using UnityEngine.InputSystem;

public class MouseLook : MonoBehaviour
{
    public float mouseSensitivity = 0.1f;
    public Transform playerBody;

    [Header("Head Tracking")]
    [Tooltip("Assigned automatically by PlayerBodySetup - the body model's head bone. Camera POSITION follows it every frame; rotation stays purely mouse-driven (never inherits the bone's animated rotation) so idle/walk sway can't shake the player's aim.")]
    public Transform headBone;
    public Vector3 headBoneOffset = new Vector3(0f, 0.1f, 0.05f);

    private float xRotation = 0f;

    void Start()
    {
        if (PlayerPrefs.HasKey("MouseSensitivity"))
        {
            mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity");
        }

        LockMouse();
    }

    void Update()
    {
        // PauseMenu owns cursor lock state entirely while paused - without
        // this, its own Escape handling and this script's would fight over
        // Cursor.lockState every frame.
        if (PauseMenu.IsPaused)
            return;

        // Escape releases the mouse
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            UnlockMouse();
            return;
        }

        // Left click captures it again
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame &&
            Cursor.lockState != CursorLockMode.Locked)
        {
            LockMouse();
            return;
        }

        // Only look around while cursor is captured
        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (Mouse.current == null)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        float mouseX = mouseDelta.x * mouseSensitivity;
        float mouseY = mouseDelta.y * mouseSensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        transform.localRotation =
            Quaternion.Euler(xRotation, 0f, 0f);

        playerBody.Rotate(Vector3.up * mouseX);
    }

    // Runs after Animator has applied this frame's pose (Unity's default per-frame order
    // is Update -> Animator -> LateUpdate), so this reads the current frame's head bone
    // position with no lag.
    void LateUpdate()
    {
        if (headBone != null)
        {
            transform.position = headBone.TransformPoint(headBoneOffset);
        }
    }

    void LockMouse()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void UnlockMouse()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}