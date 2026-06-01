using UnityEngine;
using UnityEngine.UI;

public class FingerDebugOverlay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FingerFabricTouchDetector touchDetector;
    [SerializeField] private Camera arCamera;

    [Header("Debug Dot Settings")]
    [SerializeField] private Color indexColor = Color.red;
    [SerializeField] private Color middleColor = Color.blue;
    [SerializeField] private float dotSize = 40f;

    private RectTransform _indexDot;
    private RectTransform _middleDot;
    private Canvas _canvas;

    // Performance: cache renderers instead of calling GetComponentsInChildren every frame
    private Renderer[] _cachedRenderers;
    private GameObject _lastModel;

    private void Awake()
    {
        if (arCamera == null) arCamera = Camera.main;
        if (touchDetector == null) touchDetector = FindObjectOfType<FingerFabricTouchDetector>();

        _canvas = GetComponent<Canvas>();
        _indexDot = CreateDot("IndexDot", indexColor);
        _middleDot = CreateDot("MiddleDot", middleColor);

        Debug.Log($"[ARHand][DebugOverlay] Awake. Camera:{(arCamera != null ? arCamera.name : "NULL")}, TouchDetector:{(touchDetector != null ? "Found" : "NULL")}");
    }

    private RectTransform CreateDot(string name, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);

        var img = go.AddComponent<Image>();
        img.color = color;

        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(dotSize, dotSize);
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);

        go.SetActive(false);
        return rt;
    }

    private void Update()
    {
        if (touchDetector == null) return;

        // Performance: only refresh renderer cache when model changes
        var model = TextilePreviewManager.Instance?.GetCurrentModel();
        if (model == null)
        {
            _indexDot.gameObject.SetActive(false);
            _middleDot.gameObject.SetActive(false);
            Debug.Log("[ARHand][DebugOverlay] Current model is NULL");
            return;
        }

        if (model != _lastModel)
        {
            _cachedRenderers = model.GetComponentsInChildren<Renderer>();
            _lastModel = model;
            Debug.Log($"[ARHand][DebugOverlay] Model: {model.name}, renderers: {_cachedRenderers.Length}, IndexHit:{touchDetector.IndexFingerHit}, MiddleHit:{touchDetector.MiddleFingerHit}, IndexScreen:{touchDetector.IndexScreen}, MiddleScreen:{touchDetector.MiddleScreen}");
        }

        Debug.Log($"[ARHand][DebugOverlay] Model: {model.name}, renderers: {_cachedRenderers?.Length ?? 0}, IndexHit:{touchDetector.IndexFingerHit}, MiddleHit:{touchDetector.MiddleFingerHit}, IndexScreen:{touchDetector.IndexScreen}, MiddleScreen:{touchDetector.MiddleScreen}");

        // FIX 1: Use raycast hit screen position instead of UV-to-rect conversion
        // IndexHitScreen and MiddleHitScreen are the exact screen positions where
        // the ray hit the mesh — perfectly aligned with actual finger position

        if (touchDetector.IndexFingerHit)
        {
            _indexDot.gameObject.SetActive(true);
            _indexDot.anchoredPosition = ScreenToCanvasPos(touchDetector.IndexHitScreen);
        }
        else
        {
            _indexDot.gameObject.SetActive(false);
        }

        if (touchDetector.MiddleFingerHit)
        {
            _middleDot.gameObject.SetActive(true);
            _middleDot.anchoredPosition = ScreenToCanvasPos(touchDetector.MiddleHitScreen);
        }
        else
        {
            _middleDot.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Converts Unity screen position (pixels, bottom-left origin)
    /// to canvas anchoredPosition accounting for canvas scaler.
    /// </summary>
    private Vector2 ScreenToCanvasPos(Vector2 screenPos)
    {
        Vector2 canvasSize = ((RectTransform)_canvas.transform).sizeDelta;
        float scaleX = canvasSize.x / UnityEngine.Screen.width;
        float scaleY = canvasSize.y / UnityEngine.Screen.height;
        return new Vector2(screenPos.x * scaleX, screenPos.y * scaleY);
    }
}