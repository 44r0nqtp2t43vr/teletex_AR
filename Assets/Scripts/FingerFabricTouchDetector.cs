using UnityEngine;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Mediapipe.Tasks.Components.Containers;

public class FingerFabricTouchDetector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera arCamera;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    public bool IndexFingerHit { get; private set; }
    public bool MiddleFingerHit { get; private set; }
    public Vector2 IndexUV { get; private set; }
    public Vector2 MiddleUV { get; private set; }

    private const int INDEX_TIP = 8;
    private const int MIDDLE_TIP = 12;

    private HandLandmarkerResult _latestResult;
    private readonly object _resultLock = new object();

    private Renderer[] _fabricRenderers;
    private GameObject _lastTrackedModel;

    // Throttle logs to avoid spam
    private float _logTimer = 0f;
    private const float LOG_INTERVAL = 1.0f;
    private bool _hasLoggedNoHand = false;
    private bool _hasLoggedNoModel = false;
    private bool _hasLoggedNoRenderers = false;
    private bool _hasLoggedRectTooSmall = false;


    public Vector2 IndexScreen { get; private set; }
    public Vector2 MiddleScreen { get; private set; }

    public Vector2 IndexHitScreen { get; private set; }
    public Vector2 MiddleHitScreen { get; private set; }
    private void Awake()
    {
        if (arCamera == null)
            arCamera = Camera.main;

        Debug.Log($"[ARHand][TouchDetector] Awake — camera: {(arCamera != null ? arCamera.name : "NULL")}");
    }

    public void OnNewResult(HandLandmarkerResult result)
    {
        lock (_resultLock)
        {
            result.CloneTo(ref _latestResult);
        }
    }

    private void Update()
    {
        IndexFingerHit = false;
        MiddleFingerHit = false;

        _logTimer += Time.deltaTime;
        bool canLog = debugLogs && _logTimer >= LOG_INTERVAL;
        if (canLog) _logTimer = 0f;

        // --- 1. Check model ---
        var model = TextilePreviewManager.Instance?.GetCurrentModel();
        if (model == null)
        {
            if (canLog && !_hasLoggedNoModel)
            {
                Debug.Log("[ARHand][TouchDetector] No GLB model loaded yet — waiting for textile selection.");
                _hasLoggedNoModel = true;
            }
            return;
        }
        _hasLoggedNoModel = false;

        // --- 2. Refresh renderers if model changed ---
        if (model != _lastTrackedModel || _fabricRenderers == null || _fabricRenderers.Length == 0)
        {
            _fabricRenderers = model.GetComponentsInChildren<Renderer>(true);
            _lastTrackedModel = model;

            if (canLog)
            {
                Debug.Log($"[ARHand][TouchDetector] Searching renderers on model: {model.name}");
                Debug.Log($"[ARHand][TouchDetector] Renderer count: {_fabricRenderers.Length}");

                foreach (var r in _fabricRenderers)
                {
                    Debug.Log($"[ARHand][TouchDetector] Renderer found: {r.name}, active:{r.gameObject.activeInHierarchy}, enabled:{r.enabled}");
                }
            }
        }

        if (_fabricRenderers == null || _fabricRenderers.Length == 0)
        {
            if (canLog)
            {
                Debug.LogWarning($"[ARHand][TouchDetector] Model still has 0 renderers — waiting. Model:{model.name}");
            }
            return;
        }
        _hasLoggedNoRenderers = false;

        // --- 3. Compute screen rect ---
        UnityEngine.Rect screenRect = GetScreenRect(_fabricRenderers, arCamera);
        if (canLog)
            Debug.Log($"[ARHand][TouchDetector] GLB screen rect — x:{screenRect.x:F0} y:{screenRect.y:F0} w:{screenRect.width:F0} h:{screenRect.height:F0}");

        if (screenRect.width < 1f || screenRect.height < 1f)
        {
            if (canLog && !_hasLoggedRectTooSmall)
            {
                Debug.LogWarning("[ARHand][TouchDetector] Screen rect too small — model may be off-screen or not facing camera.");
                _hasLoggedRectTooSmall = true;
            }
            return;
        }
        _hasLoggedRectTooSmall = false;

        // --- 4. Get landmarks ---
        HandLandmarkerResult result;
        lock (_resultLock)
        {
            result = _latestResult;
        }

        if (result.handLandmarks == null || result.handLandmarks.Count == 0)
        {
            if (canLog && !_hasLoggedNoHand)
            {
                Debug.Log("[ARHand][TouchDetector] No hand detected by MediaPipe.");
                _hasLoggedNoHand = true;
            }
            return;
        }
        _hasLoggedNoHand = false;

        if (canLog)
            Debug.Log($"[ARHand][TouchDetector] Hand detected — {result.handLandmarks.Count} hand(s).");

        var landmarks = result.handLandmarks[0].landmarks;
        if (landmarks == null || landmarks.Count < 13)
        {
            if (canLog)
                Debug.LogWarning($"[ARHand][TouchDetector] Not enough landmarks: {landmarks?.Count ?? 0}");
            return;
        }

        // --- 5. Index fingertip ---
        //Vector2 indexScreen = LandmarkToScreen(landmarks[INDEX_TIP]);
        //IndexScreen = indexScreen;
        ////bool indexInRect = screenRect.Contains(indexScreen);

        //Ray ray = arCamera.ScreenPointToRay(indexScreen);

        //if (Physics.Raycast(ray, out RaycastHit hit, 10f))
        //{
        //    IndexFingerHit = true;
        //    IndexUV = hit.textureCoord;

        //    Debug.Log($"[ARHand][TouchDetector] INDEX MESH HIT — point:{hit.point}, uv:{hit.textureCoord}, object:{hit.collider.name}");
        //}

        //if (indexInRect)
        //{
        //    IndexFingerHit = true;
        //    IndexUV = ScreenPosToRectUV(indexScreen, screenRect);
        //    if (canLog)
        //        Debug.Log($"[ARHand][TouchDetector] INDEX HIT — screen:{indexScreen} uv:{IndexUV}");
        //}
        //else if (canLog)
        //{
        //    Debug.Log($"[ARHand][TouchDetector] Index finger at screen:{indexScreen} — outside GLB rect.");
        //}

        Vector2 indexScreen = LandmarkToScreen(landmarks[INDEX_TIP]);
        IndexScreen = indexScreen;

        Ray indexRay = arCamera.ScreenPointToRay(indexScreen);

        if (Physics.Raycast(indexRay, out RaycastHit indexHit, 10f))
        {
            IndexFingerHit = true;
            IndexUV = indexHit.textureCoord;

            IndexHitScreen = arCamera.WorldToScreenPoint(indexHit.point);
            float indexError = Vector2.Distance(IndexScreen, IndexHitScreen);

            if (canLog)
                Debug.Log($"[ARHand][TouchDetector] INDEX compare — finger:{IndexScreen}, hitScreen:{IndexHitScreen}, errorPx:{indexError:F1}, point:{indexHit.point}, uv:{indexHit.textureCoord}, object:{indexHit.collider.name}");
        }
        else if (canLog)
        {
            Debug.Log($"[ARHand][TouchDetector] Index finger at screen:{indexScreen} — no mesh hit.");
        }

        // --- 6. Middle fingertip ---
        //Vector2 middleScreen = LandmarkToScreen(landmarks[MIDDLE_TIP]);
        //MiddleScreen = middleScreen;
        ////bool middleInRect = screenRect.Contains(middleScreen);

        //Ray ray = arCamera.ScreenPointToRay(middleScreen);

        //if (Physics.Raycast(ray, out RaycastHit hit, 10f))
        //{
        //    MiddleFingerHit = true;
        //    MiddleUV = hit.textureCoord;

        //    Debug.Log($"[ARHand][TouchDetector] MIDDLE MESH HIT — point:{hit.point}, uv:{hit.textureCoord}, object:{hit.collider.name}");
        //}

        //if (middleInRect)
        //{
        //    MiddleFingerHit = true;
        //    MiddleUV = ScreenPosToRectUV(middleScreen, screenRect);
        //    if (canLog)
        //        Debug.Log($"[ARHand][TouchDetector] MIDDLE HIT — screen:{middleScreen} uv:{MiddleUV}");
        //}
        //else if (canLog)
        //{
        //    Debug.Log($"[ARHand][TouchDetector] Middle finger at screen:{middleScreen} — outside GLB rect.");
        //}

        Vector2 middleScreen = LandmarkToScreen(landmarks[MIDDLE_TIP]);
        MiddleScreen = middleScreen;

        Ray middleRay = arCamera.ScreenPointToRay(middleScreen);

        if (Physics.Raycast(middleRay, out RaycastHit middleHit, 10f))
        {
            MiddleFingerHit = true;
            MiddleUV = middleHit.textureCoord;

            MiddleHitScreen = arCamera.WorldToScreenPoint(middleHit.point);
            float middleError = Vector2.Distance(MiddleScreen, MiddleHitScreen);

            if (canLog)
                Debug.Log($"[ARHand][TouchDetector] MIDDLE compare — finger:{MiddleScreen}, hitScreen:{MiddleHitScreen}, errorPx:{middleError:F1}, point:{middleHit.point}, uv:{middleHit.textureCoord}, object:{middleHit.collider.name}");
        }
        else if (canLog)
        {
            Debug.Log($"[ARHand][TouchDetector] Middle finger at screen:{middleScreen} — no mesh hit.");
        }
    }

    private Vector2 LandmarkToScreen(NormalizedLandmark lm)
    {
        return new Vector2(
            (1f - lm.y) * UnityEngine.Screen.width,
            (1f - lm.x) * UnityEngine.Screen.height
        );
    }

    private UnityEngine.Rect GetScreenRect(Renderer[] renderers, Camera cam)
    {
        float minX = float.MaxValue, minY = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue;

        foreach (var r in renderers)
        {
            foreach (var corner in GetBoundsCorners(r.bounds))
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

    private Vector3[] GetBoundsCorners(Bounds b)
    {
        Vector3 c = b.center;
        Vector3 e = b.extents;
        return new Vector3[]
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
    }

    private Vector2 ScreenPosToRectUV(Vector2 screenPos, UnityEngine.Rect rect)
    {
        float u = Mathf.InverseLerp(rect.xMin, rect.xMax, screenPos.x);
        float v = Mathf.InverseLerp(rect.yMin, rect.yMax, screenPos.y);
        // Flip V — screen Y increases upward, but texture UV Y increases downward
        v = 1f - v;
        return new Vector2(u, v);
    }
}