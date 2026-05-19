using System.Collections;
using UnityEngine;
using System.IO;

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

    private Vector2 currentUV;
    private float pathTimer = 0f;

    private string logFilePath;
    private bool isLogging = true;

    private void Start()
    {
        if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(false);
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

            // 2. Initialization Reset
            pathTimer = 0f;
            UpdateAutoPath();
            UpdatePointerVisuals();

            yield return new WaitForSeconds(startDelay);
            if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(true);

            Texture2D activeTex = TextilePreviewManager.Instance.GetCurrentBinaryTexture();

            // 3. Main Loop
            while (TextilePreviewManager.Instance.GetCurrentBinaryTexture() == activeTex)
            {
                UpdateAutoPath();
                UpdatePointerVisuals();
                SampleAndSend(activeTex);
                yield return new WaitForSeconds(updateInterval);
            }

            if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(false);
        }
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
        float planeSize = 1.0f;

        fingerAPointer.localPosition = new Vector3((currentUV.x - 0.5f) * planeSize, 0.01f, (currentUV.y - 0.5f) * planeSize);
        fingerBPointer.localPosition = new Vector3(((currentUV.x + fingerSpacing) - 0.5f) * planeSize, 0.01f, (currentUV.y - 0.5f) * planeSize);
    }

    private void SampleAndSend(Texture2D tex)
    {
        Vector2 uvB = new Vector2(currentUV.x + fingerSpacing, currentUV.y);

        // Get intensity values for the 4 haptic cells
        int a0 = GetBrightness(tex, currentUV, true);
        int a1 = GetBrightness(tex, currentUV, false);
        int b0 = GetBrightness(tex, uvB, true);
        int b1 = GetBrightness(tex, uvB, false);

        if (HapticsManager.Instance != null)
            HapticsManager.Instance.SendCells(a0, a1, b0, b1);

        if (isLogging)
        {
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

        // Faster than GetPixel loop:
        Color[] pixels = tex.GetPixels(startX, startY, patchSize, patchSize);
        float sum = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            sum += (pixels[i].r + pixels[i].g + pixels[i].b) / 3f;
        }

        return Mathf.RoundToInt((sum / pixels.Length) * 255f);
    }
}

//using System.Collections;
//using UnityEngine;
//using UnityEngine.UI;

//public class HapticInteractionController : MonoBehaviour
//{
//    [Header("DuoBunny Rig 3D")]
//    [SerializeField] private GameObject duoBunnyVisualRoot;
//    [SerializeField] private Transform fingerAPointer; // Changed from RectTransform
//    [SerializeField] private Transform fingerBPointer; // Changed from RectTransform

//    //[Header("DuoBunny Rig UI")]
//    //[SerializeField] private GameObject duoBunnyVisualRoot;
//    //[SerializeField] private RectTransform fingerAPointer;
//    //[SerializeField] private RectTransform fingerBPointer;
//    //[SerializeField] private RawImage previewRawImage;

//    [Header("Scanning Settings")]
//    [SerializeField] private float scanSpeed = 1.5f;
//    [SerializeField] private float fingerSpacing = 0.15f; // Horizontal distance between bunnies
//    [SerializeField] private int patchSize = 24;
//    [SerializeField] private float updateInterval = 0.1f;
//    [SerializeField] private float startDelay = 1.0f;

//    private Vector2 currentUV;
//    private float pathTimer = 0f;

//    private void Start()
//    {
//        if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(false);
//        StartCoroutine(MasterInteractionLoop());
//    }

//    private IEnumerator MasterInteractionLoop()
//    {
//        while (true)
//        {
//            // 1. Wait until a texture is actually downloaded
//            yield return new WaitUntil(() => TextilePreviewManager.Instance != null &&
//                                             TextilePreviewManager.Instance.GetCurrentBinaryTexture() != null);

//            // 2. Initialization Reset
//            pathTimer = 0f;
//            UpdateAutoPath();
//            UpdatePointerVisuals();

//            yield return new WaitForSeconds(startDelay);
//            if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(true);

//            Texture2D activeTex = TextilePreviewManager.Instance.GetCurrentBinaryTexture();

//            // 3. Main Loop (Runs as long as this specific texture is active)
//            while (TextilePreviewManager.Instance.GetCurrentBinaryTexture() == activeTex)
//            {
//                UpdateAutoPath();
//                UpdatePointerVisuals();
//                SampleAndSend(activeTex);
//                yield return new WaitForSeconds(updateInterval);
//            }

//            if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(false);
//        }
//    }

//    private void UpdateAutoPath()
//    {
//        pathTimer += Time.deltaTime * scanSpeed;

//        // Circular path logic
//        float xRaw = 0.5f + Mathf.Cos(pathTimer) * 0.35f;
//        float yRaw = 0.5f + Mathf.Sin(pathTimer) * 0.35f;

//        // Clamp so Finger B doesn't fall off the right edge
//        currentUV.x = Mathf.Clamp(xRaw, 0f, 1f - fingerSpacing);
//        currentUV.y = Mathf.Clamp(yRaw, 0f, 1f);
//    }

//    private void UpdatePointerVisuals()
//    {
//        float planeSize = 1.0f; 

//        Vector3 localPosA = new Vector3(
//            (currentUV.x - 0.5f) * planeSize,
//            0.01f,
//            (currentUV.y - 0.5f) * planeSize
//        );

//        Vector3 localPosB = new Vector3(
//            ((currentUV.x + fingerSpacing) - 0.5f) * planeSize,
//            0.01f,
//            (currentUV.y - 0.5f) * planeSize
//        );

//        fingerAPointer.localPosition = localPosA;
//        fingerBPointer.localPosition = localPosB;
//    }

//    //private void UpdatePointerVisuals()
//    //{
//    //    if (previewRawImage == null) return;
//    //    Rect r = previewRawImage.rectTransform.rect;

//    //    // Position Finger A
//    //    fingerAPointer.anchoredPosition = new Vector2(currentUV.x * r.width, currentUV.y * r.height);
//    //    // Position Finger B (Offset by spacing)
//    //    fingerBPointer.anchoredPosition = new Vector2((currentUV.x + fingerSpacing) * r.width, currentUV.y * r.height);
//    //}

//    private void SampleAndSend(Texture2D tex)
//    {
//        Vector2 uvA = currentUV;
//        Vector2 uvB = new Vector2(currentUV.x + fingerSpacing, currentUV.y);

//        // Get 2 values for Finger A, 2 values for Finger B
//        int a0 = GetBrightness(tex, uvA, true);
//        int a1 = GetBrightness(tex, uvA, false);
//        int b0 = GetBrightness(tex, uvB, true);
//        int b1 = GetBrightness(tex, uvB, false);

//        if (HapticsManager.Instance != null)
//            HapticsManager.Instance.SendCells(a0, a1, b0, b1);
//    }

//    private int GetBrightness(Texture2D tex, Vector2 uv, bool topHalf)
//    {
//        int px = Mathf.FloorToInt(uv.x * tex.width);
//        int py = Mathf.FloorToInt(uv.y * tex.height);

//        // Simple patch average
//        float sum = 0;
//        int count = 0;
//        int halfPatch = patchSize / 2;

//        for (int y = -halfPatch; y < halfPatch; y++)
//        {
//            for (int x = -halfPatch; x < halfPatch; x++)
//            {
//                int currX = Mathf.Clamp(px + x, 0, tex.width - 1);
//                int currY = Mathf.Clamp(py + y, 0, tex.height - 1);
//                Color c = tex.GetPixel(currX, currY);
//                sum += (c.r + c.g + c.b) / 3f;
//                count++;
//            }
//        }
//        return Mathf.RoundToInt((sum / count) * 255f);
//    }
//}


////using System.Collections;
////using UnityEngine;
////using UnityEngine.InputSystem;

////public class HapticInteractionController : MonoBehaviour
////{
////    [Header("Sampling Settings")]
////    [SerializeField] private float updateInterval = 0.1f;
////    [SerializeField] private int fingerPatchSize = 32;

////    [Header("Movement Control")]
////    [SerializeField] private bool isAutoMoving = true;
////    [SerializeField] private float scanSpeed = 0.5f;
////    [SerializeField] private float startDelay = 1.0f;
////    [SerializeField] private float manualMoveSpeed = 0.25f;

////    [Header("Dual Pointer Setup")]
////    [SerializeField] private RectTransform fingerAPointer; // Left Finger
////    [SerializeField] private RectTransform fingerBPointer; // Right Finger
////    [SerializeField] private float fingerSpacing = 0.1f;   // Horizontal UV gap

////    [Header("UI Control")]
////    [SerializeField]
////    private GameObject duoBunnyVisualRoot;

////    private Vector2 currentUV = new Vector2(0.5f, 0.5f);
////    private float pathTimer = 0f;
////    private Coroutine activeRoutine;

////    private void OnEnable()
////    {
////        activeRoutine = StartCoroutine(MasterInteractionLoop());
////    }

////    private void OnDisable()
////    {
////        if (activeRoutine != null) StopCoroutine(activeRoutine);
////    }

////    private void Update()
////    {
////        if (!isAutoMoving)
////        {
////            HandleManualInput();
////        }
////    }

////    private IEnumerator MasterInteractionLoop()
////    {
////        while (true)
////        {
////            if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(false);

////            // 1. Wait for Fabric Spawn
////            yield return new WaitUntil(() => TextilePreviewManager.Instance != null &&
////                                             TextilePreviewManager.Instance.GetCurrentBinaryTexture() != null);

////            // 2. INITIALIZATION: Reset position to the "Starting Gate"
////            pathTimer = 0f;
////            UpdateAutoPath();      // Set starting UV
////            UpdatePointerVisuals(); // Snap visual boxes to start position

////            Debug.Log("[Haptic] DuoBunny Rig Initialized at Start Position.");

////            yield return new WaitForSeconds(startDelay);

////            if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(true);
////            Texture2D currentTex = TextilePreviewManager.Instance.GetCurrentBinaryTexture();

////            // 3. Automated Sampling Loop
////            while (TextilePreviewManager.Instance.GetCurrentBinaryTexture() == currentTex)
////            {
////                if (isAutoMoving)
////                {
////                    UpdatePointerVisuals();
////                    SampleAndSend(currentTex);
////                    yield return new WaitForSeconds(updateInterval);
////                }

////                //UpdatePointerVisuals();
////                //SampleAndSend(currentTex);
////                if (duoBunnyVisualRoot != null) duoBunnyVisualRoot.SetActive(false);
////                //yield return new WaitForSeconds(updateInterval);
////            }
////        }
////    }

////    private void UpdateAutoPath()
////    {
////        pathTimer += Time.deltaTime * scanSpeed;

////        // Path calculation
////        float xA = 0.5f + Mathf.Cos(pathTimer) * 0.35f;
////        float yA = 0.5f + Mathf.Sin(pathTimer) * 0.35f;

////        // CONFINEMENT: Clamp Finger A so Finger B (A + spacing) stays on the RawImage
////        // We clamp X between 0 and (1.0 - fingerSpacing)
////        currentUV.x = Mathf.Clamp(xA, 0f, 1f - fingerSpacing);
////        currentUV.y = Mathf.Clamp(yA, 0f, 1f);
////    }

////    //private IEnumerator MasterInteractionLoop()
////    //{
////    //    while (true)
////    //    {
////    //        // 1. Wait for Fabric Spawn
////    //        yield return new WaitUntil(() => TextilePreviewManager.Instance != null &&
////    //                                         TextilePreviewManager.Instance.GetCurrentBinaryTexture() != null);

////    //        Debug.Log("[Haptic] Fabric detected. Resetting path...");
////    //        pathTimer = 0f;
////    //        yield return new WaitForSeconds(startDelay);

////    //        Texture2D currentTex = TextilePreviewManager.Instance.GetCurrentBinaryTexture();

////    //        // 2. Continuous Sampling Loop
////    //        while (TextilePreviewManager.Instance.GetCurrentBinaryTexture() == currentTex)
////    //        {
////    //            if (isAutoMoving)
////    //            {
////    //                UpdateAutoPath();
////    //            }

////    //            UpdatePointerVisuals();
////    //            SampleAndSend(currentTex);

////    //            yield return new WaitForSeconds(updateInterval);
////    //        }

////    //        Debug.Log("[Haptic] Fabric cleared/changed.");
////    //    }
////    //}

////    //private void UpdateAutoPath()
////    //{
////    //    pathTimer += Time.deltaTime * scanSpeed;

////    //    // Circular/Perimeter movement logic
////    //    currentUV.x = 0.5f + Mathf.Cos(pathTimer) * 0.35f;
////    //    currentUV.y = 0.5f + Mathf.Sin(pathTimer) * 0.35f;

////    //    currentUV.x = Mathf.Clamp01(currentUV.x);
////    //    currentUV.y = Mathf.Clamp01(currentUV.y);
////    //}

////    private void HandleManualInput()
////    {
////        if (Keyboard.current == null) return;

////        Vector2 move = Vector2.zero;
////        if (Keyboard.current.leftArrowKey.isPressed) move.x -= 1f;
////        if (Keyboard.current.rightArrowKey.isPressed) move.x += 1f;
////        if (Keyboard.current.upArrowKey.isPressed) move.y += 1f;
////        if (Keyboard.current.downArrowKey.isPressed) move.y -= 1f;

////        currentUV += move * manualMoveSpeed * Time.deltaTime;
////        currentUV.x = Mathf.Clamp01(currentUV.x);
////        currentUV.y = Mathf.Clamp01(currentUV.y);
////    }

////    private void UpdatePointerVisuals()
////    {
////        if (fingerAPointer == null || fingerBPointer == null) return;

////        // Lead Finger A
////        fingerAPointer.anchorMin = fingerAPointer.anchorMax = currentUV;

////        // Follower Finger B (clamped to prevent going off-texture)
////        float xB = Mathf.Clamp01(currentUV.x + fingerSpacing);
////        fingerBPointer.anchorMin = fingerBPointer.anchorMax = new Vector2(xB, currentUV.y);

////        fingerAPointer.anchoredPosition = fingerBPointer.anchoredPosition = Vector2.zero;
////    }

////    private void SampleAndSend(Texture2D tex)
////    {
////        // Finger A (Left side of Haptic Rig)
////        int l0 = GetRegionBrightness(tex, currentUV, true);  // Top
////        int l1 = GetRegionBrightness(tex, currentUV, false); // Bottom

////        // Finger B (Right side of Haptic Rig)
////        Vector2 uvB = new Vector2(Mathf.Clamp01(currentUV.x + fingerSpacing), currentUV.y);
////        int r0 = GetRegionBrightness(tex, uvB, true);  // Top
////        int r1 = GetRegionBrightness(tex, uvB, false); // Bottom

////        if (HapticsManager.Instance != null)
////        {
////            HapticsManager.Instance.SendCells(l0, l1, r0, r1);
////        }
////    }

////    private int GetRegionBrightness(Texture2D tex, Vector2 uv, bool isTopHalf)
////    {
////        int centerX = Mathf.RoundToInt(uv.x * (tex.width - 1));
////        int centerY = Mathf.RoundToInt(uv.y * (tex.height - 1));

////        int startX = Mathf.Clamp(centerX - (fingerPatchSize / 2), 0, tex.width - fingerPatchSize);
////        int startY = isTopHalf ? centerY : centerY - fingerPatchSize;
////        startY = Mathf.Clamp(startY, 0, tex.height - fingerPatchSize);

////        Color[] pixels = tex.GetPixels(startX, startY, fingerPatchSize, fingerPatchSize);

////        float total = 0f;
////        foreach (Color c in pixels)
////        {
////            total += (c.r + c.g + c.b) / 3f;
////        }

////        return Mathf.RoundToInt((total / pixels.Length) * 255f);
////    }
////}