using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Visual debug overlay — draws colored dots on screen at the exact positions
/// the system thinks index and middle fingers are touching the fabric.
/// Compare these dots against your actual finger positions to verify accuracy.
/// 
/// Setup: Create a Canvas (Screen Space - Overlay), add this script to it.
/// Assign the FingerFabricTouchDetector reference in Inspector.
/// </summary>
public class FingerDebugOverlay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FingerFabricTouchDetector touchDetector;
    [SerializeField] private Camera arCamera;

    [Header("Debug Dot Settings")]
    [SerializeField] private Color indexColor = Color.red;
    [SerializeField] private Color middleColor = Color.blue;
    [SerializeField] private float dotSize = 40f;
    private bool _loggedModelNull = false;
    private RectTransform _indexDot;
    private RectTransform _middleDot;
    private Canvas _canvas;

    private void Awake()
    {
        if (arCamera == null) arCamera = Camera.main;
        if (touchDetector == null) touchDetector = FindObjectOfType<FingerFabricTouchDetector>();

        Debug.Log($"[ARHand][DebugOverlay] Awake. Camera:{(arCamera != null ? arCamera.name : "NULL")}, TouchDetector:{(touchDetector != null ? touchDetector.name : "NULL")}");

        _canvas = GetComponent<Canvas>();

        _indexDot = CreateDot("IndexDot", indexColor);
        _middleDot = CreateDot("MiddleDot", middleColor);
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
        if (touchDetector == null)
        {
            Debug.Log("[ARHand][DebugOverlay] touchDetector is NULL");
            return;
        }

        var model = TextilePreviewManager.Instance?.GetCurrentModel();
        if (model == null)
        {
            if (!_loggedModelNull)
            {
                Debug.Log("[ARHand][DebugOverlay] Current model is NULL");
                _loggedModelNull = true;
            }

            _indexDot.gameObject.SetActive(false);
            _middleDot.gameObject.SetActive(false);
            return;
        }

        _loggedModelNull = false;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
        {
            Debug.Log($"[ARHand][DebugOverlay] Model found: {model.name}, but renderer count is 0");
            return;
        }

        Debug.Log($"[ARHand][DebugOverlay] Model: {model.name}, renderers: {renderers.Length}, IndexHit:{touchDetector.IndexFingerHit}, MiddleHit:{touchDetector.MiddleFingerHit}, IndexScreen:{touchDetector.IndexScreen}, MiddleScreen:{touchDetector.MiddleScreen}");

        // Index finger dot
        if (touchDetector.IndexFingerHit)
        {
            _indexDot.gameObject.SetActive(true);
            _indexDot.anchoredPosition = ScreenToCanvasPos(touchDetector.IndexScreen);
        }
        else
        {
            _indexDot.gameObject.SetActive(false);
        }

        // Middle finger dot
        if (touchDetector.MiddleFingerHit)
        {
            _middleDot.gameObject.SetActive(true);
            _middleDot.anchoredPosition = ScreenToCanvasPos(touchDetector.MiddleScreen);
        }
        else
        {
            _middleDot.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Converts a UV coordinate on the fabric to canvas anchoredPosition.
    /// Screen space origin is bottom-left; canvas anchoredPosition with
    /// anchor at (0,0) also uses bottom-left — so they match directly.
    /// </summary>
    private Vector2 UVToCanvasPos(Vector2 uv, UnityEngine.Rect screenRect)
    {
        float sx = Mathf.Lerp(screenRect.xMin, screenRect.xMax, uv.x);
        float sy = Mathf.Lerp(screenRect.yMin, screenRect.yMax, uv.y);

        // Convert from screen pixels to canvas pixels
        // Canvas scaler may change the scale — use RectTransform of canvas
        Vector2 canvasSize = ((RectTransform)_canvas.transform).sizeDelta;
        float scaleX = canvasSize.x / UnityEngine.Screen.width;
        float scaleY = canvasSize.y / UnityEngine.Screen.height;

        return new Vector2(sx * scaleX, sy * scaleY);
    }

    private UnityEngine.Rect GetScreenRect(Renderer[] renderers, Camera cam)
    {
        float minX = float.MaxValue, minY = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue;

        foreach (var r in renderers)
        {
            Vector3 c = r.bounds.center;
            Vector3 e = r.bounds.extents;
            Vector3[] corners = new Vector3[]
            {
                c + new Vector3(-e.x, -e.y, -e.z),
                c + new Vector3( e.x, -e.y, -e.z),
                c + new Vector3(-e.x,  e.y, -e.z),
                c + new Vector3( e.x,  e.y, -e.z),
                c + new Vector3(-e.x, -e.y,  e.z),
                c + new Vector3( e.x, -e.y,  e.z),
                c + new Vector3(-e.x,  e.y,  e.z),
                c + new Vector3( e.x,  e.y,  e.z),
            };
            foreach (var corner in corners)
            {
                Vector3 sp = cam.WorldToScreenPoint(corner);
                if (sp.z < 0) continue;
                minX = Mathf.Min(minX, sp.x);
                minY = Mathf.Min(minY, sp.y);
                maxX = Mathf.Max(maxX, sp.x);
                maxY = Mathf.Max(maxY, sp.y);
            }
        }

        if (minX == float.MaxValue) return new UnityEngine.Rect(0, 0, 0, 0);
        return new UnityEngine.Rect(minX, minY, maxX - minX, maxY - minY);
    }

    private Vector2 ScreenToCanvasPos(Vector2 screenPos)
    {
        Vector2 canvasSize = ((RectTransform)_canvas.transform).sizeDelta;

        float scaleX = canvasSize.x / UnityEngine.Screen.width;
        float scaleY = canvasSize.y / UnityEngine.Screen.height;

        return new Vector2(screenPos.x * scaleX, screenPos.y * scaleY);
    }
}