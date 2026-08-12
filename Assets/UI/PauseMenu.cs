using UnityEngine;
using UnityEngine.InputSystem;

// Builds its own overlay at runtime (see RuntimeUIKit) and owns cursor
// lock state entirely while paused - MouseLook backs off via
// PauseMenu.IsPaused so the two don't fight over Cursor.lockState.
// Spawned by GameManager into every non-menu scene.
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    private static readonly Vector2 ButtonSize = new Vector2(280f, 50f);

    private GameObject panel;

    private void Start()
    {
        RuntimeUIKit.EnsureEventSystem();
        BuildUI();
        panel.SetActive(false);
    }

    private void OnDestroy()
    {
        // A scene reload/unload while paused shouldn't leave the next
        // scene's MouseLook permanently locked out.
        IsPaused = false;
    }

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (IsPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    private void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        panel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        panel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ResetLevel()
    {
        Resume();

        LevelResetManager resetManager = FindFirstObjectByType<LevelResetManager>();

        if (resetManager != null)
        {
            resetManager.ResetLevel();
        }
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartCurrentLevel();
        }
    }

    private void QuitToMainMenu()
    {
        IsPaused = false;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadMainMenu();
        }
    }

    private void BuildUI()
    {
        Canvas canvas = RuntimeUIKit.CreateCanvas(transform, "PauseCanvas", 300);

        RuntimeUIKit.CreateBackground(canvas.transform, new Color(0f, 0f, 0f, 0.6f));

        panel = new GameObject("PausePanel");
        panel.transform.SetParent(canvas.transform, false);
        panel.AddComponent<RectTransform>();

        RuntimeUIKit.CreateText(panel.transform, "PAUSED", new Vector2(0f, 160f), 56, FontStyle.Bold);

        RuntimeUIKit.CreateButton(panel.transform, "Resume", new Vector2(0f, 40f), ButtonSize, Resume);
        RuntimeUIKit.CreateButton(panel.transform, "Reset Level", new Vector2(0f, -20f), ButtonSize, ResetLevel);
        RuntimeUIKit.CreateButton(panel.transform, "Main Menu", new Vector2(0f, -80f), ButtonSize, QuitToMainMenu);
    }
}
