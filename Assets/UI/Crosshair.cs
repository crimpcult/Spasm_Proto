using UnityEngine;
using UnityEngine.UI;

public class Crosshair : MonoBehaviour
{
    [Header("Appearance")]
    public float lineLength = 10f;
    public float thickness = 2f;
    public float restGap = 4f;
    public Color color = Color.white;

    [Header("Fire Reaction")]
    [Tooltip("Extra gap added instantly when the weapon fires.")]
    public float punchGap = 18f;

    [Tooltip("Fallback retract time if the firing weapon doesn't specify one.")]
    public float retractDuration = 2f;

    private RectTransform topLine;
    private RectTransform bottomLine;
    private RectTransform rightLine;
    private RectTransform leftLine;

    private float currentGap;
    private float retractTimer;
    private float activeRetractDuration;

    private void OnEnable()
    {
        SpikeGun.OnFired += HandleWeaponFired;
        GrenadeLauncher.OnFired += HandleWeaponFired;
    }

    private void OnDisable()
    {
        SpikeGun.OnFired -= HandleWeaponFired;
        GrenadeLauncher.OnFired -= HandleWeaponFired;
    }

    private void Start()
    {
        BuildCrosshair();

        currentGap = restGap;
        activeRetractDuration = retractDuration;

        ApplyGap();
    }

    private void Update()
    {
        if (currentGap <= restGap)
        {
            return;
        }

        retractTimer += Time.deltaTime;

        float t = Mathf.Clamp01(
            retractTimer / activeRetractDuration
        );

        currentGap = Mathf.Lerp(
            restGap + punchGap,
            restGap,
            t
        );

        ApplyGap();
    }

    private void HandleWeaponFired(
        float reloadDuration)
    {
        activeRetractDuration =
            reloadDuration > 0f
            ? reloadDuration
            : retractDuration;

        retractTimer = 0f;
        currentGap = restGap + punchGap;

        ApplyGap();
    }

    private void ApplyGap()
    {
        float offset =
            currentGap +
            lineLength / 2f;

        topLine.anchoredPosition = new Vector2(0f, offset);
        bottomLine.anchoredPosition = new Vector2(0f, -offset);
        rightLine.anchoredPosition = new Vector2(offset, 0f);
        leftLine.anchoredPosition = new Vector2(-offset, 0f);
    }

    private void BuildCrosshair()
    {
        GameObject canvasObj = new GameObject("CrosshairCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObj.AddComponent<GraphicRaycaster>();

        topLine = CreateLine(canvasObj.transform, new Vector2(thickness, lineLength));
        bottomLine = CreateLine(canvasObj.transform, new Vector2(thickness, lineLength));
        rightLine = CreateLine(canvasObj.transform, new Vector2(lineLength, thickness));
        leftLine = CreateLine(canvasObj.transform, new Vector2(lineLength, thickness));
    }

    private RectTransform CreateLine(
        Transform parent,
        Vector2 sizeDelta)
    {
        GameObject lineObj = new GameObject("CrosshairLine", typeof(Image));
        lineObj.transform.SetParent(parent, false);

        Image image = lineObj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        RectTransform rect = lineObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = sizeDelta;

        return rect;
    }
}
