using UnityEngine;
using UnityEngine.UI;

public class FingerDebugOverlay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FingerFabricTouchDetector touchDetector;
    [SerializeField] private Camera arCamera;

    [Header("Finger Sprites — assign your PNGs here")]
    [SerializeField] private Sprite indexSprite;
    [SerializeField] private Sprite middleSprite;

    [Header("Index Finger Size")]
    [SerializeField] private float indexWidth = 60f;
    [SerializeField] private float indexHeight = 200f;

    [Header("Middle Finger Size")]
    [SerializeField] private float middleWidth = 60f;
    [SerializeField] private float middleHeight = 200f;

    [Header("Tint (white = show PNG as-is)")]
    [SerializeField] private Color indexTint = Color.white;
    [SerializeField] private Color middleTint = Color.white;

    [Header("Rotation Tuning — adjust until PNG aligns with finger")]
    [SerializeField] private float angleOffset = 180f;

    private Canvas _canvas;
    private RectTransform _indexMarker;
    private RectTransform _middleMarker;

    private void Awake()
    {
        if (arCamera == null) arCamera = Camera.main;
        if (touchDetector == null) touchDetector = FindObjectOfType<FingerFabricTouchDetector>();

        _canvas = GetComponent<Canvas>();

        _indexMarker = CreateMarker("IndexMarker", indexSprite, indexTint, indexWidth, indexHeight);
        _middleMarker = CreateMarker("MiddleMarker", middleSprite, middleTint, middleWidth, middleHeight);

        Debug.Log("[ARHand][DebugOverlay] Awake — PNG markers ready.");
    }

    private RectTransform CreateMarker(string name, Sprite sprite, Color tint, float w, float h)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);

        var img = go.AddComponent<Image>();
        img.color = tint;
        img.preserveAspect = false;

        if (sprite != null)
            img.sprite = sprite;
        else
            Debug.LogWarning($"[ARHand][DebugOverlay] No sprite assigned for {name}.");

        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(w, h);
        rt.anchorMin = rt.anchorMax = Vector2.zero;

        // Pivot at top-center so rotation pivots around the fingertip
        rt.pivot = new Vector2(0.5f, 0f);

        go.SetActive(false);
        return rt;
    }

    private void Update()
    {
        if (touchDetector == null) return;

        var model = TextilePreviewManager.Instance?.GetCurrentModel();
        if (model == null)
        {
            _indexMarker?.gameObject.SetActive(false);
            _middleMarker?.gameObject.SetActive(false);
            return;
        }

        // --- Index finger ---
        if (touchDetector.IndexFingerHit)
        {
            _indexMarker.gameObject.SetActive(true);
            Vector2 tipPos = ScreenToCanvasPos(touchDetector.IndexHitScreen);
            Vector2 knucklePos = ScreenToCanvasPos(touchDetector.IndexKnuckle1Screen);
            Debug.Log($"[ARHand][OverlayAngle] tip:{tipPos} knuckle:{knucklePos} angle:{GetAngle(tipPos, knucklePos):F1}");
            _indexMarker.anchoredPosition = tipPos;
            _indexMarker.localEulerAngles = new Vector3(0, 0, GetAngle(tipPos, knucklePos));
        }
        else
        {
            _indexMarker.gameObject.SetActive(false);
        }

        // --- Middle finger ---
        if (touchDetector.MiddleFingerHit)
        {
            _middleMarker.gameObject.SetActive(true);
            Vector2 tipPos = ScreenToCanvasPos(touchDetector.MiddleHitScreen);
            Vector2 knucklePos = ScreenToCanvasPos(touchDetector.MiddleKnuckle1Screen);

            _middleMarker.anchoredPosition = tipPos;
            _middleMarker.localEulerAngles = new Vector3(0, 0, GetAngle(tipPos, knucklePos));
        }
        else
        {
            _middleMarker.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Returns angle from tip toward knuckle.
    /// Adjust angleOffset in Inspector until PNG aligns — no rebuild needed.
    /// </summary>
    private float GetAngle(Vector2 tip, Vector2 knuckle)
    {
        Vector2 dir = knuckle - tip;
        return (Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg * -1f) + angleOffset;
    }

    private Vector2 ScreenToCanvasPos(Vector2 screenPos)
    {
        Vector2 canvasSize = ((RectTransform)_canvas.transform).sizeDelta;
        float scaleX = canvasSize.x / UnityEngine.Screen.width;
        float scaleY = canvasSize.y / UnityEngine.Screen.height;
        return new Vector2(screenPos.x * scaleX, screenPos.y * scaleY);
    }
}