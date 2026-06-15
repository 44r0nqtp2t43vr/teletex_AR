using UnityEngine;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Mediapipe.Tasks.Components.Containers;

public class FingerFabricTouchDetector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera arCamera;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    // Fingertip hit data
    public bool IndexFingerHit { get; private set; }
    public bool MiddleFingerHit { get; private set; }
    public Vector2 IndexUV { get; private set; }
    public Vector2 MiddleUV { get; private set; }
    public Vector2 IndexScreen { get; private set; }
    public Vector2 MiddleScreen { get; private set; }
    public Vector2 IndexHitScreen { get; private set; }
    public Vector2 MiddleHitScreen { get; private set; }
    public int CurrentIndexActuator { get; private set; } = -1;
    public int CurrentMiddleActuator { get; private set; } = -1;
    // Knuckle screen positions for overlay rotation
    public Vector2 IndexKnuckle1Screen { get; private set; }  // landmark 7 — first knuckle
    public Vector2 IndexKnuckle2Screen { get; private set; }  // landmark 6 — second knuckle
    public Vector2 MiddleKnuckle1Screen { get; private set; } // landmark 11
    public Vector2 MiddleKnuckle2Screen { get; private set; } // landmark 10

    private const int INDEX_TIP = 8;
    private const int INDEX_DIP = 7;  // first knuckle from tip
    private const int INDEX_PIP = 6;  // second knuckle
    private const int MIDDLE_TIP = 12;
    private const int MIDDLE_DIP = 11;
    private const int MIDDLE_PIP = 10;

    private HandLandmarkerResult _latestResult;
    private readonly object _resultLock = new object();

    private Renderer[] _fabricRenderers;
    private GameObject _lastTrackedModel;

    private float _logTimer = 0f;
    private const float LOG_INTERVAL = 1.0f;
    private bool _hasLoggedNoHand = false;
    private bool _hasLoggedNoModel = false;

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

        CurrentIndexActuator = -1;
        CurrentMiddleActuator = -1;

        _logTimer += Time.deltaTime;
        bool canLog = debugLogs && _logTimer >= LOG_INTERVAL;
        if (canLog) _logTimer = 0f;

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

        if (model != _lastTrackedModel || _fabricRenderers == null || _fabricRenderers.Length == 0)
        {
            _fabricRenderers = model.GetComponentsInChildren<Renderer>(true);
            _lastTrackedModel = model;
            Debug.Log($"[ARHand][TouchDetector] Cached {_fabricRenderers.Length} renderers for model.");
        }

        if (_fabricRenderers == null || _fabricRenderers.Length == 0) return;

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

        // --- Store knuckle screen positions for overlay rotation ---
        IndexKnuckle1Screen = LandmarkToScreen(landmarks[INDEX_DIP]);
        IndexKnuckle2Screen = LandmarkToScreen(landmarks[INDEX_PIP]);
        MiddleKnuckle1Screen = LandmarkToScreen(landmarks[MIDDLE_DIP]);
        MiddleKnuckle2Screen = LandmarkToScreen(landmarks[MIDDLE_PIP]);

        // --- Index fingertip raycast ---
        Vector2 indexScreen = LandmarkToScreen(landmarks[INDEX_TIP]);
        IndexScreen = indexScreen;

        Ray indexRay = arCamera.ScreenPointToRay(indexScreen);
        if (Physics.Raycast(indexRay, out RaycastHit indexHit, 10f))
        {
            IndexFingerHit = true;
            IndexUV = indexHit.textureCoord;
            IndexHitScreen = arCamera.WorldToScreenPoint(indexHit.point);
            CurrentIndexActuator = UVToActuator(IndexUV);

            int indexActuator = UVToActuator(IndexUV);
            if (canLog)
            {
                float errorPx = Vector2.Distance(IndexScreen, IndexHitScreen);
                Debug.Log($"[ARHand][TouchDetector] INDEX HIT — actuator:I{indexActuator}, screen:{indexScreen}, hitScreen:{IndexHitScreen}, errorPx:{errorPx:F1}, uv:{IndexUV}, object:{indexHit.collider.name}");
            }
        }
        else if (canLog)
        {
            Debug.Log($"[ARHand][TouchDetector] Index finger at screen:{indexScreen} — no mesh hit.");
        }

        // --- Middle fingertip raycast ---
        Vector2 middleScreen = LandmarkToScreen(landmarks[MIDDLE_TIP]);
        MiddleScreen = middleScreen;

        Ray middleRay = arCamera.ScreenPointToRay(middleScreen);
        if (Physics.Raycast(middleRay, out RaycastHit middleHit, 10f))
        {
            MiddleFingerHit = true;
            MiddleUV = middleHit.textureCoord;
            MiddleHitScreen = arCamera.WorldToScreenPoint(middleHit.point);
            CurrentMiddleActuator = UVToActuator(MiddleUV);
            int middleActuator = UVToActuator(MiddleUV);
            if (canLog)
            {
                float errorPx = Vector2.Distance(MiddleScreen, MiddleHitScreen);
                Debug.Log($"[ARHand][TouchDetector] MIDDLE HIT — actuator:M{middleActuator}, screen:{middleScreen}, hitScreen:{MiddleHitScreen}, errorPx:{errorPx:F1}, uv:{MiddleUV}, object:{middleHit.collider.name}");
            }
        }
        else if (canLog)
        {
            Debug.Log($"[ARHand][TouchDetector] Middle finger at screen:{middleScreen} — no mesh hit.");
        }
    }
    private int UVToActuator(Vector2 uv)
    {
        int col = uv.x < 0.5f ? 1 : 0;

        int row = Mathf.Clamp(
            Mathf.FloorToInt(uv.y * 4),
            0,
            3
        );

        return row * 2 + col;
    }

    private Vector2 LandmarkToScreen(NormalizedLandmark lm)
    {
        return new Vector2(
            (1f - lm.y) * UnityEngine.Screen.width,
            (1f - lm.x) * UnityEngine.Screen.height
        );
    }
}