using Mediapipe.Unity.Sample.HandLandmarkDetection;
using System.Collections;
using System.IO;
using UnityEngine;

public class HapticInteractionController : MonoBehaviour
{
    [Header("DuoBunny Rig 3D")]
    [SerializeField] private GameObject duoBunnyVisualRoot;
    [SerializeField] private Transform fingerAPointer;
    [SerializeField] private Transform fingerBPointer;

    [Header("Scanning Settings")]
    [SerializeField] private float scanSpeed = 1.5f;
    [SerializeField] private float fingerSpacing = 0.15f;
    [SerializeField] private int patchSize = 24;
    [SerializeField] private float updateInterval = 0.1f;
    [SerializeField] private float startDelay = 1.0f;

    [Header("Finger Tracking")]
    [SerializeField] private FingerFabricTouchDetector touchDetector;

    private Vector2 currentUV;
    private float pathTimer = 0f;

    private string logFilePath;
    private bool isLogging = true;

    private void Start()
    {
        if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(false);

        if (touchDetector == null)
            touchDetector = FindObjectOfType<FingerFabricTouchDetector>();

        StartCoroutine(MasterInteractionLoop());

        logFilePath = Application.persistentDataPath + "/HapticLog_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";
        File.WriteAllText(logFilePath, "Time,FingerA_Top,FingerA_Bottom,FingerB_Top,FingerB_Bottom\n");
    }

    private IEnumerator MasterInteractionLoop()
    {
        while (true)
        {
            // 1. Wait until a texture is downloaded
            yield return new WaitUntil(() => TextilePreviewManager.Instance != null &&
                                             TextilePreviewManager.Instance.GetCurrentBinaryTexture() != null);

            // 2. Initialization Reset — start at center of fabric, not corner
            pathTimer = 0f;
            currentUV = new Vector2(0.5f, 0.5f);

            yield return new WaitForSeconds(startDelay);
            if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(true);

            Texture2D activeTex = TextilePreviewManager.Instance.GetCurrentBinaryTexture();

            // 3. Main Loop
            while (TextilePreviewManager.Instance.GetCurrentBinaryTexture() == activeTex)
            {
                // Try real finger tracking first, fall back to auto-path
                // so haptics don't go silent when hand leaves fabric
                bool fingerTracked = UpdateFingerPath();
                if (!fingerTracked)
                    UpdateAutoPath();

                UpdatePointerVisuals();
                SampleAndSend(activeTex);
                yield return new WaitForSeconds(updateInterval);
            }

            if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(false);
        }
    }

    /// <summary>
    /// Updates currentUV from real finger positions via mesh raycast.
    /// Returns true if at least one finger is hitting the fabric.
    /// </summary>
    private bool UpdateFingerPath()
    {
        if (touchDetector == null) return false;

        bool indexHit = touchDetector.IndexFingerHit;
        bool middleHit = touchDetector.MiddleFingerHit;

        if (indexHit && middleHit)
        {
            currentUV = touchDetector.IndexUV;

            // Use both X and Y axes for more accurate finger spacing
            float spacingX = Mathf.Abs(touchDetector.MiddleUV.x - touchDetector.IndexUV.x);
            float spacingY = Mathf.Abs(touchDetector.MiddleUV.y - touchDetector.IndexUV.y);
            fingerSpacing = Mathf.Clamp(Mathf.Max(spacingX, spacingY), 0.05f, 0.3f);
            return true;
        }
        else if (indexHit)
        {
            currentUV = touchDetector.IndexUV;
            return true;
        }
        else if (middleHit)
        {
            currentUV = touchDetector.MiddleUV;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Fallback circular auto-scan path used when no finger is detected on fabric.
    /// Keeps haptics active so device doesn't go silent.
    /// </summary>
    private void UpdateAutoPath()
    {
        pathTimer += Time.deltaTime * scanSpeed;

        float xRaw = 0.5f + Mathf.Cos(pathTimer) * 0.35f;
        float yRaw = 0.5f + Mathf.Sin(pathTimer) * 0.35f;

        currentUV.x = Mathf.Clamp(xRaw, 0f, 1f - fingerSpacing);
        currentUV.y = Mathf.Clamp(yRaw, 0f, 1f);
    }

    private void UpdatePointerVisuals()
    {
        if (fingerAPointer == null || fingerBPointer == null) return;

        float planeSize = 1.0f;

        fingerAPointer.localPosition = new Vector3(
            (currentUV.x - 0.5f) * planeSize,
            0.01f,
            (currentUV.y - 0.5f) * planeSize);

        fingerBPointer.localPosition = new Vector3(
            ((currentUV.x + fingerSpacing) - 0.5f) * planeSize,
            0.01f,
            (currentUV.y - 0.5f) * planeSize);
    }

    private void SampleAndSend(Texture2D tex)
    {
        // Use real hit UV if finger is on fabric, otherwise fall back to
        // currentUV from auto-path so haptics never send silent zeros
        Vector2 uvA = touchDetector != null && touchDetector.IndexFingerHit
            ? touchDetector.IndexUV
            : currentUV;

        Vector2 uvB = touchDetector != null && touchDetector.MiddleFingerHit
            ? touchDetector.MiddleUV
            : new Vector2(currentUV.x + fingerSpacing, currentUV.y);

        int a0 = GetBrightness(tex, uvA, true);
        int a1 = GetBrightness(tex, uvA, false);
        int b0 = GetBrightness(tex, uvB, true);
        int b1 = GetBrightness(tex, uvB, false);

        if (HapticsManager.Instance != null)
            HapticsManager.Instance.SendCells(a0, a1, b0, b1);

        if (isLogging)
        {
            Debug.Log($"[ARHand][Haptics] IndexUV:{uvA} MiddleUV:{uvB} A0:{a0} A1:{a1} B0:{b0} B1:{b1}");
            string logLine = $"{Time.time},{a0},{a1},{b0},{b1}\n";
            File.AppendAllText(logFilePath, logLine);
        }
    }

    private int GetBrightness(Texture2D tex, Vector2 uv, bool topHalf)
    {
        int px = Mathf.FloorToInt(uv.x * tex.width);
        int py = Mathf.FloorToInt(uv.y * tex.height);

        int halfPatch = patchSize / 2;
        int startX = Mathf.Clamp(px - halfPatch, 0, tex.width - patchSize);
        int startY = topHalf ? py : py - patchSize;
        startY = Mathf.Clamp(startY, 0, tex.height - patchSize);

        Color[] pixels = tex.GetPixels(startX, startY, patchSize, patchSize);
        float sum = 0;
        for (int i = 0; i < pixels.Length; i++)
            sum += (pixels[i].r + pixels[i].g + pixels[i].b) / 3f;

        return Mathf.RoundToInt((sum / pixels.Length) * 255f);
    }
}