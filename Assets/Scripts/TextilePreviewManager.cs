// using System;
// using System.Collections;
// using System.Collections.Generic;
// using UnityEngine;
// using UnityEngine.Networking;
// using UnityEngine.UI;
// using GLTFast;

// public class TextilePreviewManager : MonoBehaviour
// {
//     public static TextilePreviewManager Instance;

//     [Header("API Configuration")]
//     [SerializeField] private string apiEndpoint = "/api/textiles/";
//     [SerializeField] private string apiPort = "8000";

//     private string BaseUrl => $"http://{NetworkConfig.BaseIP}:{apiPort}{apiEndpoint}";

//     [Header("References")]
//     [SerializeField] private Transform modelParent;
//     [SerializeField] private Camera modelCam;
//     [SerializeField] private RawImage rawImage;
//     [SerializeField] private RenderTexture renderTexture;

//     [Header("Spawn Settings")]
//     [SerializeField] private Vector3 localPosition = Vector3.zero;
//     [SerializeField] private Vector3 localRotation = new Vector3(0f, 180f, 0f);
//     [SerializeField] private Vector3 localScale = Vector3.one;

//     private GameObject currentModel;
//     private Texture2D currentBinaryTexture;
//     private bool isLoading = false;
//     private GltfImport gltfImporter;

//     private void Awake()
//     {
//         Instance = this;
//         if (modelCam != null && renderTexture != null) modelCam.targetTexture = renderTexture;
//         if (rawImage != null && renderTexture != null) rawImage.texture = renderTexture;

//         EventManager.OnIPChanged += HandleIPChanged;
//         HidePreview();
//     }

//     private void OnDestroy()
//     {
//         EventManager.OnIPChanged -= HandleIPChanged;
//     }

//     private void HandleIPChanged()
//     {
//         HidePreviewAndClear();
//         Debug.Log("[TeleTex] IP Changed. Preview cleared.");
//     }

//     public void PreviewTextile(string textileId)
//     {
//         if (isLoading || string.IsNullOrEmpty(textileId)) return;
//         HidePreviewAndClear();
//         StartCoroutine(LoadTextileSequence(textileId));
//     }

//     private IEnumerator LoadTextileSequence(string textileId)
//     {
//         isLoading = true;

//         string url = $"{BaseUrl}{textileId}/model/";
//         using UnityWebRequest request = UnityWebRequest.Get(url);
//         yield return request.SendWebRequest();

//         if (request.result == UnityWebRequest.Result.Success)
//         {
//             TextileModelResponse res = JsonUtility.FromJson<TextileModelResponse>(request.downloadHandler.text);

//             if (res != null)
//             {
//                 IEnumerator modelLoad = !string.IsNullOrEmpty(res.glbSignedUrl) ? LoadGlb(res.glbSignedUrl) : null;
//                 IEnumerator binaryLoad = !string.IsNullOrEmpty(res.binarySignedUrl) ? DownloadBinary(res.binarySignedUrl) : null;

//                 if (modelLoad != null) yield return StartCoroutine(modelLoad);
//                 if (binaryLoad != null) yield return StartCoroutine(binaryLoad);
//             }
//         }
//         else
//         {
//             Debug.LogError($"[TeleTex] Failed to fetch textile data: {request.error}");
//         }

//         isLoading = false;
//     }

//     public Texture2D GetCurrentBinaryTexture() => currentBinaryTexture;

//     public void HidePreviewAndClear()
//     {
//         if (rawImage != null) rawImage.gameObject.SetActive(false);
//         if (currentModel != null) Destroy(currentModel);

//         currentModel = null;
//         currentBinaryTexture = null;
//     }

//     private IEnumerator LoadGlb(string glbUrl)
//     {
//         gltfImporter = new GltfImport();
//         var success = gltfImporter.Load(glbUrl);

//         yield return new WaitUntil(() => success.IsCompleted);

//         if (success.Result)
//         {

//             currentModel = new GameObject("CurrentTextileModel");
//             currentModel.transform.SetParent(modelParent, false);
//             currentModel.transform.localPosition = localPosition;
//             currentModel.transform.localRotation = Quaternion.Euler(localRotation);
//             currentModel.transform.localScale = localScale;

//             gltfImporter.InstantiateMainScene(currentModel.transform);

//             // Wait a frame for instantiation to fully complete
//             yield return null;

//             if (rawImage != null) rawImage.gameObject.SetActive(true);
//             Debug.Log("[TeleTex] 3D Model loaded.");
//         }
//     }

//     private IEnumerator DownloadBinary(string url)
//     {
//         using UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);
//         yield return request.SendWebRequest();

//         if (request.result == UnityWebRequest.Result.Success)
//         {
//             currentBinaryTexture = DownloadHandlerTexture.GetContent(request);
//             Debug.Log("[TeleTex] Binary Texture ready.");
//         }
//     }

//     public void HidePreview() => rawImage?.gameObject.SetActive(false);

//     // Consolidated Response Class
//     [Serializable]
//     public class TextileModelResponse
//     {
//         public string glbSignedUrl;
//         public string binarySignedUrl; // Now part of the model response
//     }
// }
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using GLTFast;

public class TextilePreviewManager : MonoBehaviour
{
    public static TextilePreviewManager Instance;

    [Header("API Configuration")]
    [SerializeField] private string apiEndpoint = "/api/textiles/";
    [SerializeField] private string apiPort = "8000";

    private string BaseUrl => $"http://{NetworkConfig.BaseIP}:{apiPort}{apiEndpoint}";

    [Header("Spawn Settings")]
    [SerializeField] private Vector3 localRotation = new Vector3(0f, 180f, 0f);
    [SerializeField] private Vector3 localScale = Vector3.one;

    private GameObject currentModel;
    private Texture2D currentBinaryTexture;
    private bool isLoading = false;
    private GltfImport gltfImporter;

    private void Awake()
    {
        Instance = this;
        EventManager.OnIPChanged += HandleIPChanged;
    }

    private void OnDestroy()
    {
        EventManager.OnIPChanged -= HandleIPChanged;
    }

    private void HandleIPChanged()
    {
        ClearPreview();
        Debug.Log("[TeleTex] IP Changed. Preview cleared.");
    }

    public void PreviewTextile(string textileId)
    {
        if (isLoading || string.IsNullOrEmpty(textileId)) return;
        ClearModelOnly(); // don't wipe lastLockedPlanes
        StartCoroutine(LoadTextileSequence(textileId));
    }

    private IEnumerator LoadTextileSequence(string textileId)
    {
        isLoading = true;

        string url = $"{BaseUrl}{textileId}/model/";
        using UnityWebRequest request = UnityWebRequest.Get(url);
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            TextileModelResponse res = JsonUtility.FromJson<TextileModelResponse>(request.downloadHandler.text);

            if (res != null)
            {
                IEnumerator modelLoad = !string.IsNullOrEmpty(res.glbSignedUrl) ? LoadGlb(res.glbSignedUrl) : null;
                IEnumerator binaryLoad = !string.IsNullOrEmpty(res.binarySignedUrl) ? DownloadBinary(res.binarySignedUrl) : null;

                if (modelLoad != null) yield return StartCoroutine(modelLoad);
                if (binaryLoad != null) yield return StartCoroutine(binaryLoad);
            }
        }
        else
        {
            Debug.LogError($"[TeleTex] Failed to fetch textile data: {request.error}");
        }

        isLoading = false;
    }

    public Texture2D GetCurrentBinaryTexture() => currentBinaryTexture;

    private void ClearModelOnly()
    {
        if (currentModel != null) Destroy(currentModel);
        currentModel = null;
        currentBinaryTexture = null;
        // intentionally NOT clearing lastLockedPlanes
    }

    public void ClearPreview()
    {
        ClearModelOnly();
        lastLockedPlanes.Clear();
    }
    private List<GameObject> lastLockedPlanes = new List<GameObject>();

    public void OnPlaneLocked(List<GameObject> lockedPlanes)
    {
        lastLockedPlanes = new List<GameObject>(lockedPlanes); // copy, don't reference
        Debug.Log("[TeleTex] Planes locked and stored. Count: " + lastLockedPlanes.Count);

        if (currentModel != null)
        {
            Debug.Log("[TeleTex] Model already loaded, placing now.");
            PlaceModelOnPlane(GetHighestPlane(lastLockedPlanes));
        }
    }

    private GameObject GetHighestPlane(List<GameObject> planes)
    {
        GameObject highest = planes[0];
        foreach (var plane in planes)
            if (plane.transform.position.y > highest.transform.position.y)
                highest = plane;
        return highest;
    }

    private IEnumerator LoadGlb(string glbUrl)
    {
        Debug.Log("[TeleTex] Starting GLB load from: " + glbUrl);

        gltfImporter = new GltfImport();
        var success = gltfImporter.Load(glbUrl);

        yield return new WaitUntil(() => success.IsCompleted);

        Debug.Log("[TeleTex] GLB load completed. Result: " + success.Result);

        if (success.Result)
        {
            currentModel = new GameObject("CurrentTextileModel");
            gltfImporter.InstantiateMainScene(currentModel.transform);

            yield return null;

            if (lastLockedPlanes != null && lastLockedPlanes.Count > 0)
            {
                Debug.Log("[TeleTex] Planes already locked, placing now.");
                PlaceModelOnPlane(GetHighestPlane(lastLockedPlanes));
            }
            else
            {
                Debug.Log("[TeleTex] No locked planes yet, waiting for lock.");
            }
        }
        else
        {
            Debug.LogError("[TeleTex] GLB load failed.");
        }
    }
    private void PlaceModelOnPlane(GameObject plane)
    {
        if (currentModel == null || plane == null) return;

        Debug.Log("[TeleTex] Plane position: " + plane.transform.position);
        Debug.Log("[TeleTex] Plane rotation: " + plane.transform.rotation.eulerAngles);

        // Place and scale first
        currentModel.transform.SetParent(null, false);
        currentModel.transform.position = plane.transform.position;
        currentModel.transform.rotation = Quaternion.Euler(270f, 0f, 0f);
        currentModel.transform.localScale = Vector3.one * 0.001f;

        // Wait until next frame so renderers have updated bounds at the correct scale
        StartCoroutine(CenterModelOnPlane(plane));
    }

    private IEnumerator CenterModelOnPlane(GameObject plane)
    {
        yield return null; // wait for bounds to update at final scale

        Renderer[] renderers = currentModel.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) yield break;

        // Calculate world-space bounds of the whole model
        Bounds bounds = renderers[0].bounds;
        foreach (var r in renderers)
            bounds.Encapsulate(r.bounds);

        // Offset so model center aligns with plane center
        Vector3 centerOffset = currentModel.transform.position - bounds.center;
        currentModel.transform.position += centerOffset;

        // Push model slightly in front of the plane surface so it doesn't clip
        currentModel.transform.position += plane.transform.forward * 0.05f;

        Debug.Log("[TeleTex] Bounds center: " + bounds.center);
        Debug.Log("[TeleTex] Offset applied: " + centerOffset);
        Debug.Log("[TeleTex] Final model position: " + currentModel.transform.position);
    }

    private IEnumerator DownloadBinary(string url)
    {
        using UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            currentBinaryTexture = DownloadHandlerTexture.GetContent(request);
            Debug.Log("[TeleTex] Binary Texture ready.");
        }
    }

    [Serializable]
    public class TextileModelResponse
    {
        public string glbSignedUrl;
        public string binarySignedUrl;
    }
}