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
    private List<GameObject> lastLockedPlanes = new List<GameObject>();

    private void Awake()
    {
        Instance = this;
        EventManager.OnIPChanged += HandleIPChanged;
        Debug.Log("[ARHand][TextilePreview] Awake — instance set.");
    }

    private void OnDestroy()
    {
        EventManager.OnIPChanged -= HandleIPChanged;
    }

    private void HandleIPChanged()
    {
        ClearPreview();
        Debug.Log("[ARHand][TextilePreview] IP changed — preview cleared.");
    }

    public GameObject GetCurrentModel() => currentModel;

    public void PreviewTextile(string textileId)
    {
        if (isLoading)
        {
            Debug.LogWarning($"[ARHand][TextilePreview] Already loading — ignoring '{textileId}'.");
            return;
        }
        if (string.IsNullOrEmpty(textileId))
        {
            Debug.LogWarning("[ARHand][TextilePreview] Empty textileId.");
            return;
        }

        Debug.Log($"[ARHand][TextilePreview] PreviewTextile starting for: {textileId}");
        ClearModelOnly();
        StartCoroutine(LoadTextileSequence(textileId));
    }

    private IEnumerator LoadTextileSequence(string textileId)
    {
        isLoading = true;
        Debug.Log($"[ARHand][TextilePreview] Fetching model URL for: {textileId}");

        string url = $"{BaseUrl}{textileId}/model/";
        Debug.Log($"[ARHand][TextilePreview] Request URL: {url}");

        using UnityWebRequest request = UnityWebRequest.Get(url);
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            Debug.Log("[ARHand][TextilePreview] API response received. Parsing JSON...");
            TextileModelResponse res = JsonUtility.FromJson<TextileModelResponse>(request.downloadHandler.text);

            if (res != null)
            {
                bool hasGlb = !string.IsNullOrEmpty(res.glbSignedUrl);
                bool hasBinary = !string.IsNullOrEmpty(res.binarySignedUrl);
                Debug.Log($"[ARHand][TextilePreview] Response parsed — hasGLB:{hasGlb} hasBinary:{hasBinary}");

                IEnumerator modelLoad = hasGlb ? LoadGlb(res.glbSignedUrl) : null;
                IEnumerator binaryLoad = hasBinary ? DownloadBinary(res.binarySignedUrl) : null;

                if (modelLoad != null) yield return StartCoroutine(modelLoad);
                else Debug.LogWarning("[ARHand][TextilePreview] No GLB URL — skipping model load.");

                if (binaryLoad != null) yield return StartCoroutine(binaryLoad);
                else Debug.LogWarning("[ARHand][TextilePreview] No binary URL — skipping binary load.");
            }
            else
            {
                Debug.LogError("[ARHand][TextilePreview] Failed to parse JSON response.");
            }
        }
        else
        {
            Debug.LogError($"[ARHand][TextilePreview] API request failed: {request.error}");
        }

        isLoading = false;
        Debug.Log("[ARHand][TextilePreview] LoadTextileSequence complete.");
    }

    public Texture2D GetCurrentBinaryTexture() => currentBinaryTexture;

    private void ClearModelOnly()
    {
        if (currentModel != null)
        {
            Debug.Log("[ARHand][TextilePreview] Destroying previous model.");
            Destroy(currentModel);
        }
        currentModel = null;
        currentBinaryTexture = null;
    }

    public void ClearPreview()
    {
        ClearModelOnly();
        lastLockedPlanes.Clear();
        Debug.Log("[ARHand][TextilePreview] Full preview cleared.");
    }

    public void OnPlaneLocked(List<GameObject> lockedPlanes)
    {
        lastLockedPlanes = new List<GameObject>(lockedPlanes);
        Debug.Log($"[ARHand][TextilePreview] Planes locked. Count: {lastLockedPlanes.Count}");

        if (currentModel != null)
        {
            Debug.Log("[ARHand][TextilePreview] Model already loaded — placing on plane now.");
            PlaceModelOnPlane(GetHighestPlane(lastLockedPlanes));
        }
        else
        {
            Debug.Log("[ARHand][TextilePreview] Planes locked but no model yet — will place after load.");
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
        Debug.Log("[ARHand][TextilePreview] Starting GLB download...");

        gltfImporter = new GltfImport();
        var success = gltfImporter.Load(glbUrl);

        Debug.Log("[ARHand][TextilePreview] Waiting for GLB load to complete...");
        yield return new WaitUntil(() => success.IsCompleted);

        Debug.Log($"[ARHand][TextilePreview] GLB load finished. Result: {success.Result}");

        if (success.Result)
        {
            // Wait several frames to let memory settle before instantiating the heavy model
            Debug.Log("[ARHand][TextilePreview] Waiting frames before instantiate...");
            yield return null;
            yield return null;
            yield return null;
            yield return null;
            yield return null;

            Debug.Log("[ARHand][TextilePreview] Instantiating GLB scene (async)...");
            currentModel = new GameObject("CurrentTextileModel");

            // Use async instantiation to avoid blocking the main thread
            var instantiateTask = gltfImporter.InstantiateMainSceneAsync(currentModel.transform);
            yield return new WaitUntil(() => instantiateTask.IsCompleted);

            if (!instantiateTask.Result)
                Debug.LogWarning("[ARHand][TextilePreview] InstantiateMainSceneAsync returned false — model may be incomplete.");

            // Wait longer for async instantiation to fully settle — 
            // bounds are unreliable for several frames after InstantiateMainSceneAsync
            for (int i = 0; i < 10; i++) yield return null;

            Renderer[] glbRenderers = currentModel.GetComponentsInChildren<Renderer>(true);

            foreach (var mf in currentModel.GetComponentsInChildren<MeshFilter>(true))
            {
                var col = mf.gameObject.GetComponent<MeshCollider>();
                if (col == null) col = mf.gameObject.AddComponent<MeshCollider>();

                col.sharedMesh = mf.sharedMesh;
                col.convex = false;
            }

            int rendererCount = glbRenderers.Length;
            Debug.Log($"[ARHand][TextilePreview] GLB instantiated. Renderers found: {rendererCount}");

            // ZWrite ON keeps GLB above AR plane.
            // renderQueue 2001 puts it just after default geometry so
            // the annotation canvas (rendered by camera at plane distance 100, 
            // which Unity treats as a late overlay) draws on top.
            foreach (var r in glbRenderers)
            {
                foreach (var mat in r.materials)
                {
                    mat.SetInt("_ZWrite", 1);
                    mat.renderQueue = 2001;
                }
            }
            int colliderCount = currentModel.GetComponentsInChildren<MeshCollider>(true).Length;
            Debug.Log($"[ARHand][TextilePreview] MeshColliders added: {colliderCount}");
            Debug.Log("[ARHand][TextilePreview] GLB render queue set to 2001.");

            if (lastLockedPlanes != null && lastLockedPlanes.Count > 0)
            {
                Debug.Log("[ARHand][TextilePreview] Placing model on locked plane.");
                PlaceModelOnPlane(GetHighestPlane(lastLockedPlanes));
            }
            else
            {
                Debug.Log("[ARHand][TextilePreview] No locked planes yet — will place when plane locks.");
            }
        }
        else
        {
            Debug.LogError("[ARHand][TextilePreview] GLB load FAILED.");
        }
    }

    private void PlaceModelOnPlane(GameObject plane)
    {
        if (currentModel == null || plane == null) return;

        Debug.Log($"[ARHand][TextilePreview] Placing model — plane pos:{plane.transform.position}");

        currentModel.transform.SetParent(null, false);
        currentModel.transform.position = plane.transform.position;
        currentModel.transform.rotation = Quaternion.Euler(270f, 0f, 0f);
        currentModel.transform.localScale = Vector3.one * 0.001f;

        StartCoroutine(CenterModelOnPlane(plane));
    }

    private IEnumerator CenterModelOnPlane(GameObject plane)
    {
        yield return null;

        Renderer[] renderers = currentModel.GetComponentsInChildren<Renderer>(true);
        Debug.Log($"[ARHand][TextilePreview] CenterModelOnPlane — renderers: {renderers.Length}");

        if (renderers.Length == 0)
        {
            Debug.LogWarning("[ARHand][TextilePreview] No renderers — cannot center model.");
            yield break;
        }

        Bounds bounds = renderers[0].bounds;
        foreach (var r in renderers)
            bounds.Encapsulate(r.bounds);

        Vector3 centerOffset = currentModel.transform.position - bounds.center;
        currentModel.transform.position += centerOffset;
        currentModel.transform.position += plane.transform.forward * 0.05f;

        Debug.Log($"[ARHand][TextilePreview] Model centered. finalPos:{currentModel.transform.position}");
    }

    private IEnumerator DownloadBinary(string url)
    {
        Debug.Log("[ARHand][TextilePreview] Starting binary texture download...");

        using UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            currentBinaryTexture = DownloadHandlerTexture.GetContent(request);
            Debug.Log($"[ARHand][TextilePreview] Binary texture ready. Size: {currentBinaryTexture.width}x{currentBinaryTexture.height}");
        }
        else
        {
            Debug.LogError($"[ARHand][TextilePreview] Binary download FAILED: {request.error}");
        }
    }

    [Serializable]
    public class TextileModelResponse
    {
        public string glbSignedUrl;
        public string binarySignedUrl;
    }
}