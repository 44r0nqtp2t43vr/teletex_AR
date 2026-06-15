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
        File.WriteAllText(logFilePath, "Time,IndexLeft,IndexRight,MiddleLeft,MiddleRight\n");
    }

    private IEnumerator MasterInteractionLoop()
    {
        while (true)
        {
            yield return new WaitUntil(() => TextilePreviewManager.Instance != null &&
                                             TextilePreviewManager.Instance.GetCurrentBinaryTexture() != null);

            pathTimer = 0f;
            currentUV = new Vector2(0.5f, 0.5f);

            yield return new WaitForSeconds(startDelay);
            if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(true);

            Texture2D activeTex = TextilePreviewManager.Instance.GetCurrentBinaryTexture();

            while (TextilePreviewManager.Instance.GetCurrentBinaryTexture() == activeTex)
            {
                bool fingerTracked = UpdateFingerPath();

                if (fingerTracked)
                {
                    UpdatePointerVisuals();
                    SampleAndSend(activeTex);
                }
                else
                {
                    if (HapticsManager.Instance != null)
                        HapticsManager.Instance.AllOff();
                }
                yield return new WaitForSeconds(updateInterval);
            }

            if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(false);
        }
    }

    private bool UpdateFingerPath()
    {
        if (touchDetector == null) return false;

        bool indexHit = touchDetector.IndexFingerHit;
        bool middleHit = touchDetector.MiddleFingerHit;

        if (indexHit && middleHit)
        {
            currentUV = touchDetector.IndexUV;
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
        Vector2 uvA = touchDetector != null && touchDetector.IndexFingerHit
            ? touchDetector.IndexUV
            : currentUV;

        Vector2 uvB = touchDetector != null && touchDetector.MiddleFingerHit
            ? touchDetector.MiddleUV
            : new Vector2(currentUV.x + fingerSpacing, currentUV.y);

        // Sample LEFT and RIGHT patches horizontally for each finger
        // leftOf=true  → samples left side of fingertip UV (lower X)
        // leftOf=false → samples right side of fingertip UV (higher X)
        int indexLeft = GetBrightness(tex, uvA, leftOf: true);   // index LEFT patch
        int indexRight = GetBrightness(tex, uvA, leftOf: false);  // index RIGHT patch
        int middleLeft = GetBrightness(tex, uvB, leftOf: true);  // middle LEFT patch
        int middleRight = GetBrightness(tex, uvB, leftOf: false); // middle RIGHT patch

        if (HapticsManager.Instance != null)
        {
            // Physical wiring confirmed by hardware test:
            // l0 → index RIGHT, l1 → index LEFT
            // r0 → middle LEFT, r1 → middle RIGHT
            // So: SendCells(indexRight, indexLeft, middleLeft, middleRight)
            HapticsManager.Instance.SendCells(indexRight, indexLeft, middleLeft, middleRight);
            Debug.Log($"[ARHand][Haptics] IndexLeft:{indexLeft} IndexRight:{indexRight} MiddleLeft:{middleLeft} MiddleRight:{middleRight}");
        }

        if (isLogging)
        {
            string logLine = $"{Time.time},{indexLeft},{indexRight},{middleLeft},{middleRight}\n";
            File.AppendAllText(logFilePath, logLine);
        }
    }

    /// <summary>
    /// Samples a 24x24 patch LEFT or RIGHT of the UV center point.
    /// leftOf=true  → samples to the left  (lower X) of finger UV
    /// leftOf=false → samples to the right (higher X) of finger UV
    /// </summary>
    private int GetBrightness(Texture2D tex, Vector2 uv, bool leftOf)
    {
        int px = Mathf.Clamp(Mathf.FloorToInt(uv.x * tex.width), 0, tex.width - 1);
        int py = Mathf.Clamp(Mathf.FloorToInt(uv.y * tex.height), 0, tex.height - 1);

        int halfPatch = patchSize / 2;

        // Offset horizontally — left or right of the fingertip UV
        int centerX = leftOf ? px - halfPatch : px + halfPatch;
        int startX = Mathf.Clamp(centerX - halfPatch, 0, tex.width - patchSize);

        // Y stays centered on the fingertip
        int startY = Mathf.Clamp(py - halfPatch, 0, tex.height - patchSize);

        Color[] pixels = tex.GetPixels(startX, startY, patchSize, patchSize);

        float sum = 0;
        for (int i = 0; i < pixels.Length; i++)
            sum += (pixels[i].r + pixels[i].g + pixels[i].b) / 3f;

        int brightness = Mathf.RoundToInt((sum / pixels.Length) * 255f);

        Debug.Log($"[CALIBRATION][GetBrightness] uv:{uv} px:{px} py:{py} leftOf:{leftOf} startX:{startX} startY:{startY} brightness:{brightness}");

        return brightness;
    }
}