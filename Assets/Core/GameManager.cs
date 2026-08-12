using UnityEngine;
using UnityEngine.SceneManagement;

// Persistent, self-bootstrapping game state manager. Never placed by hand in
// any scene - it creates itself before the first scene loads, so pressing
// Play directly on a gameplay scene (instead of going through MainMenu)
// still works during rapid iteration.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [System.Serializable]
    public struct MapEntry
    {
        public string displayName;
        public string sceneName;
        public string[] spawnPointNames;
    }

    [Header("Config")]
    [Tooltip("Loaded from Resources/GameConfig.asset if left unassigned - edit that asset's Inspector to add/rename maps and spawn points without touching code.")]
    public GameConfigSO config;

    public MapEntry[] availableMaps => config != null ? config.availableMaps : new MapEntry[0];

    [Header("Scenes")]
    public string mainMenuSceneName = "MainMenu";

    public string SelectedSpawnPointName { get; private set; } = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null)
        {
            return;
        }

        GameObject managerObject = new GameObject("GameManager");
        managerObject.AddComponent<GameManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (config == null)
        {
            config = Resources.Load<GameConfigSO>("GameConfig");

            if (config == null)
            {
                Debug.LogWarning("GameManager: no GameConfigSO assigned and none found at Resources/GameConfig - map/spawn list will be empty.");
            }
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == mainMenuSceneName)
        {
            SpawnMainMenuUI();
            return;
        }

        RespawnPlayerAtSelectedSpawnPoint();
        SpawnGameplaySystems();
    }

    private void SpawnMainMenuUI()
    {
        GameObject menuObject = new GameObject("MainMenuUI");
        menuObject.AddComponent<MainMenuUI>();
    }

    private void SpawnGameplaySystems()
    {
        GameObject pauseMenuObject = new GameObject("PauseMenuUI");
        pauseMenuObject.AddComponent<PauseMenu>();

        GameObject resetManagerObject = new GameObject("LevelResetManager");
        resetManagerObject.AddComponent<LevelResetManager>();

        GameObject hudObject = new GameObject("HudUI");
        hudObject.AddComponent<HudUI>();
    }

    public void SetSelectedSpawnPoint(string pointName)
    {
        SelectedSpawnPointName = pointName;
    }

    public void LoadMap(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void RestartCurrentLevel()
    {
        Time.timeScale = 1f;
        Scene active = SceneManager.GetActiveScene();
        SceneManager.LoadScene(active.name);
    }

    public void RespawnPlayerAtSelectedSpawnPoint()
    {
        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();

        if (player == null)
        {
            return;
        }

        SpawnPoint target = FindSpawnPoint(SelectedSpawnPointName);

        if (target == null)
        {
            return;
        }

        MovePlayerTo(player, target.transform.position, target.transform.rotation);
    }

    public void MovePlayerTo(
        PlayerMovement player,
        Vector3 position,
        Quaternion rotation)
    {
        Rigidbody rb = player.GetComponent<Rigidbody>();

        player.transform.SetPositionAndRotation(position, rotation);

        if (rb != null)
        {
            rb.position = position;
            rb.rotation = rotation;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    public SpawnPoint[] GetSpawnPointsInActiveScene()
    {
        return FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None);
    }

    private SpawnPoint FindSpawnPoint(string pointName)
    {
        SpawnPoint[] points = GetSpawnPointsInActiveScene();

        if (points.Length == 0)
        {
            return null;
        }

        if (!string.IsNullOrEmpty(pointName))
        {
            foreach (SpawnPoint point in points)
            {
                if (point.pointName == pointName)
                {
                    return point;
                }
            }
        }

        return points[0];
    }
}
