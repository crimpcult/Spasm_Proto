using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Builds the entire main menu at runtime, the same way Crosshair.cs builds
// its own Canvas - no scene-authored UI prefab needed. Spawned by
// GameManager whenever the main menu scene becomes active.
public class MainMenuUI : MonoBehaviour
{
    private const string SensitivityPrefKey = "MouseSensitivity";

    private static readonly Vector2 ButtonSize = new Vector2(260f, 50f);
    private static readonly Vector2 SmallButtonSize = new Vector2(44f, 44f);

    private int selectedMapIndex = 0;
    private int selectedSpawnIndex = 0;

    private GameObject mainPanel;
    private GameObject settingsPanel;

    private Text mapValueText;
    private Text spawnValueText;
    private Text sensitivityValueText;

    private void Start()
    {
        RuntimeUIKit.EnsureEventSystem();
        BuildUI();
        RefreshMapLabel();
        RefreshSpawnLabel();
    }

    // =====================================================
    // BUILD
    // =====================================================

    private void BuildUI()
    {
        Canvas canvas = RuntimeUIKit.CreateCanvas(transform, "MenuCanvas", 200);

        RuntimeUIKit.CreateBackground(canvas.transform, new Color(0.05f, 0.05f, 0.07f, 0.95f));
        RuntimeUIKit.CreateText(canvas.transform, "SPASM", new Vector2(0f, 360f), 96, FontStyle.Bold);

        mainPanel = new GameObject("MainPanel");
        mainPanel.transform.SetParent(canvas.transform, false);
        mainPanel.AddComponent<RectTransform>();

        mapValueText = CreateCycler(mainPanel.transform, new Vector2(0f, 120f), CyclePrevMap, CycleNextMap);
        spawnValueText = CreateCycler(mainPanel.transform, new Vector2(0f, 40f), CyclePrevSpawn, CycleNextSpawn);

        RuntimeUIKit.CreateButton(mainPanel.transform, "Start", new Vector2(0f, -60f), ButtonSize, StartGame);
        RuntimeUIKit.CreateButton(mainPanel.transform, "Settings", new Vector2(0f, -120f), ButtonSize, OpenSettings);
        RuntimeUIKit.CreateButton(mainPanel.transform, "Quit", new Vector2(0f, -180f), ButtonSize, QuitGame);

        BuildSettingsPanel(canvas.transform);
        settingsPanel.SetActive(false);
    }

    private void BuildSettingsPanel(Transform parent)
    {
        settingsPanel = new GameObject("SettingsPanel");
        settingsPanel.transform.SetParent(parent, false);
        settingsPanel.AddComponent<RectTransform>();

        RuntimeUIKit.CreateText(settingsPanel.transform, "Settings", new Vector2(0f, 120f), 40, FontStyle.Bold);

        float savedSensitivity = PlayerPrefs.GetFloat(SensitivityPrefKey, 0.1f);

        sensitivityValueText = RuntimeUIKit.CreateText(settingsPanel.transform, FormatSensitivity(savedSensitivity), new Vector2(0f, 60f), 24, FontStyle.Normal);

        CreateSlider(settingsPanel.transform, new Vector2(0f, 20f), 0.02f, 0.5f, savedSensitivity, OnSensitivityChanged);

        RuntimeUIKit.CreateButton(settingsPanel.transform, "Back", new Vector2(0f, -60f), ButtonSize, CloseSettings);
    }

    // =====================================================
    // MAP / SPAWN SELECTION
    // =====================================================

    private void CyclePrevMap()
    {
        int count = GameManager.Instance.availableMaps.Length;

        if (count == 0)
        {
            return;
        }

        selectedMapIndex = (selectedMapIndex - 1 + count) % count;
        selectedSpawnIndex = 0;

        RefreshMapLabel();
        RefreshSpawnLabel();
    }

    private void CycleNextMap()
    {
        int count = GameManager.Instance.availableMaps.Length;

        if (count == 0)
        {
            return;
        }

        selectedMapIndex = (selectedMapIndex + 1) % count;
        selectedSpawnIndex = 0;

        RefreshMapLabel();
        RefreshSpawnLabel();
    }

    private void CyclePrevSpawn()
    {
        string[] names = CurrentSpawnNames();

        if (names.Length == 0)
        {
            return;
        }

        selectedSpawnIndex = (selectedSpawnIndex - 1 + names.Length) % names.Length;

        RefreshSpawnLabel();
    }

    private void CycleNextSpawn()
    {
        string[] names = CurrentSpawnNames();

        if (names.Length == 0)
        {
            return;
        }

        selectedSpawnIndex = (selectedSpawnIndex + 1) % names.Length;

        RefreshSpawnLabel();
    }

    private string[] CurrentSpawnNames()
    {
        GameManager.MapEntry[] maps = GameManager.Instance.availableMaps;

        if (maps.Length == 0)
        {
            return new string[0];
        }

        return maps[selectedMapIndex].spawnPointNames ?? new string[0];
    }

    private void RefreshMapLabel()
    {
        GameManager.MapEntry[] maps = GameManager.Instance.availableMaps;

        mapValueText.text = maps.Length == 0
            ? "Map: (none configured)"
            : "Map: " + maps[selectedMapIndex].displayName;
    }

    private void RefreshSpawnLabel()
    {
        string[] names = CurrentSpawnNames();

        spawnValueText.text = names.Length == 0
            ? "Spawn: (default)"
            : "Spawn: " + names[selectedSpawnIndex];
    }

    // =====================================================
    // BUTTON ACTIONS
    // =====================================================

    private void StartGame()
    {
        GameManager.MapEntry[] maps = GameManager.Instance.availableMaps;

        if (maps.Length == 0)
        {
            return;
        }

        GameManager.MapEntry map = maps[selectedMapIndex];
        string[] names = map.spawnPointNames;

        string spawnName = names != null && names.Length > 0
            ? names[selectedSpawnIndex]
            : "";

        GameManager.Instance.SetSelectedSpawnPoint(spawnName);
        GameManager.Instance.LoadMap(map.sceneName);
    }

    private void OpenSettings()
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    private void CloseSettings()
    {
        settingsPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    private void OnSensitivityChanged(float value)
    {
        PlayerPrefs.SetFloat(SensitivityPrefKey, value);
        sensitivityValueText.text = FormatSensitivity(value);
    }

    private string FormatSensitivity(float value)
    {
        return "Mouse Sensitivity: " + value.ToString("F3");
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // =====================================================
    // MENU-SPECIFIC UI HELPERS
    // =====================================================

    private Text CreateCycler(
        Transform parent,
        Vector2 anchoredPos,
        UnityAction onPrev,
        UnityAction onNext)
    {
        GameObject row = new GameObject("CyclerRow");
        row.transform.SetParent(parent, false);

        RectTransform rowRect = row.AddComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0.5f, 0.5f);
        rowRect.anchorMax = new Vector2(0.5f, 0.5f);
        rowRect.anchoredPosition = anchoredPos;
        rowRect.sizeDelta = new Vector2(500f, 44f);

        RuntimeUIKit.CreateButton(row.transform, "<", new Vector2(-220f, 0f), SmallButtonSize, onPrev);
        RuntimeUIKit.CreateButton(row.transform, ">", new Vector2(220f, 0f), SmallButtonSize, onNext);

        return RuntimeUIKit.CreateText(row.transform, "", Vector2.zero, 26, FontStyle.Normal);
    }

    private Slider CreateSlider(
        Transform parent,
        Vector2 anchoredPos,
        float minValue,
        float maxValue,
        float startValue,
        UnityAction<float> onChanged)
    {
        GameObject sliderObject = new GameObject("Slider", typeof(Slider));
        sliderObject.transform.SetParent(parent, false);

        RectTransform rect = sliderObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(320f, 20f);

        GameObject background = new GameObject("Background", typeof(Image));
        background.transform.SetParent(sliderObject.transform, false);

        Image backgroundImage = background.GetComponent<Image>();
        backgroundImage.color = new Color(1f, 1f, 1f, 0.15f);

        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObject.transform, false);

        RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0f);
        fillAreaRect.anchorMax = new Vector2(1f, 1f);
        fillAreaRect.offsetMin = Vector2.zero;
        fillAreaRect.offsetMax = Vector2.zero;

        GameObject fill = new GameObject("Fill", typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);

        Image fillImage = fill.GetComponent<Image>();
        fillImage.color = new Color(0.4f, 0.7f, 1f, 0.9f);

        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.fillRect = fillRect;
        slider.targetGraphic = fillImage;
        slider.minValue = minValue;
        slider.maxValue = maxValue;
        slider.value = startValue;
        slider.onValueChanged.AddListener(onChanged);

        return slider;
    }
}
