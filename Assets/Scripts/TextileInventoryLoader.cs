using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class TextileInventoryLoader : MonoBehaviour
{
    [Header("API Configuration")]
    // We no longer need to serialize the full URL string here
    [SerializeField] private string apiEndpoint = "/api/textiles/list/";
    [SerializeField] private string apiPort = "8000";

    // This property dynamically builds the URL using the saved IP
    private string FullUrl => $"http://{NetworkConfig.BaseIP}:{apiPort}{apiEndpoint}";

    [Header("UI")]
    [SerializeField] private Transform contentParent;
    [SerializeField] private GameObject textileButtonPrefab;
    [SerializeField] private GameObject inventoryLoadingPanel;

    [Header("Retry Settings")]
    [SerializeField] private int maxRetries = 3;
    [SerializeField] private float retryDelaySeconds = 1.5f;
    [SerializeField] private int requestTimeoutSeconds = 60;

    private bool hasLoaded = false;
    private bool isLoading = false;

    private void Start()
    {
        // Subscribe to the IP Changed event
        EventManager.OnIPChanged += HandleIPChanged;
    }

    private void OnDestroy()
    {
        // Clean up the subscription when this object is destroyed
        EventManager.OnIPChanged -= HandleIPChanged;
    }

    private void HandleIPChanged()
    {
        Debug.Log("IP Changed detected. Clearing inventory and preparing for reload.");
        hasLoaded = false;

        // Clear existing UI items because they belong to the "old" server
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }
    }

    public void LoadIfNeeded()
    {
        if (!hasLoaded && !isLoading)
        {
            StartCoroutine(LoadTextilesWithRetry());
        }
    }

    private IEnumerator LoadTextilesWithRetry()
    {
        isLoading = true;

        if (inventoryLoadingPanel != null)
            inventoryLoadingPanel.SetActive(true);

        int attempt = 0;
        bool success = false;

        while (attempt < maxRetries && !success)
        {
            attempt++;
            Debug.Log($"Loading textiles attempt {attempt}/{maxRetries} from {FullUrl}");

            yield return StartCoroutine(LoadTextilesOnce(result =>
            {
                success = result;
            }));

            if (!success && attempt < maxRetries)
            {
                yield return new WaitForSeconds(retryDelaySeconds);
            }
        }

        if (inventoryLoadingPanel != null)
            inventoryLoadingPanel.SetActive(false);

        if (success) hasLoaded = true;

        isLoading = false;
    }

    private IEnumerator LoadTextilesOnce(Action<bool> onComplete)
    {
        // Use the dynamic FullUrl property
        using UnityWebRequest request = UnityWebRequest.Get(FullUrl);
        request.timeout = requestTimeoutSeconds;

        yield return request.SendWebRequest();

        try
        {
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Failed to load textiles from {FullUrl}: {request.error}");
                onComplete?.Invoke(false);
                yield break;
            }

            string json = request.downloadHandler.text;
            TextileListResponse response = JsonUtility.FromJson<TextileListResponse>(json);

            if (response == null || response.items == null)
            {
                onComplete?.Invoke(false);
                yield break;
            }

            // Clear old UI before instantiating new ones
            foreach (Transform child in contentParent)
            {
                Destroy(child.gameObject);
            }

            foreach (TextileItem item in response.items)
            {
                GameObject obj = Instantiate(textileButtonPrefab, contentParent);
                obj.SetActive(true);

                TextileInventoryItem ui = obj.GetComponent<TextileInventoryItem>();
                if (ui != null) ui.SetData(item);
            }

            onComplete?.Invoke(true);
        }
        catch (Exception e)
        {
            Debug.LogError("Error processing textile data: " + e.Message);
            onComplete?.Invoke(false);
        }
    }
}

// using System;
// using System.Collections;
// using UnityEngine;
// using UnityEngine.Networking;

// public class TextileInventoryLoader : MonoBehaviour
// {
//     [Header("API")]
//     [SerializeField] private string textilesApiUrl = "http://172.17.16.40:8000/api/textiles/list/"; //CHANGE
//     //[SerializeField] private string textilesApiUrl = "http://192.168.0.158:8000/api/textiles/list/"; //CHANGE

//     [Header("UI")]
//     [SerializeField] private Transform contentParent;
//     [SerializeField] private GameObject textileButtonPrefab;
//     [SerializeField] private GameObject inventoryLoadingPanel;

//     [Header("Retry Settings")]
//     [SerializeField] private int maxRetries = 3;
//     [SerializeField] private float retryDelaySeconds = 1.5f;
//     [SerializeField] private int requestTimeoutSeconds = 60;

//     private bool hasLoaded = false;
//     private bool isLoading = false;

//     public void LoadIfNeeded()
//     {
//         if (!hasLoaded && !isLoading)
//         {
//             StartCoroutine(LoadTextilesWithRetry());
//         }
//     }

//     private IEnumerator LoadTextilesWithRetry()
//     {
//         isLoading = true;

//         if (inventoryLoadingPanel != null)
//             inventoryLoadingPanel.SetActive(true);

//         int attempt = 0;
//         bool success = false;

//         while (attempt < maxRetries && !success)
//         {
//             attempt++;
//             Debug.Log($"Loading textiles attempt {attempt}/{maxRetries}");

//             yield return StartCoroutine(LoadTextilesOnce(result =>
//             {
//                 success = result;
//             }));

//             if (!success && attempt < maxRetries)
//             {
//                 Debug.LogWarning($"Retrying textile load in {retryDelaySeconds} seconds...");
//                 yield return new WaitForSeconds(retryDelaySeconds);
//             }
//         }

//         if (inventoryLoadingPanel != null)
//             inventoryLoadingPanel.SetActive(false);

//         if (success)
//         {
//             hasLoaded = true;
//         }
//         else
//         {
//             Debug.LogError("Failed to load textiles after all retries.");
//         }

//         isLoading = false;
//     }

//     private IEnumerator LoadTextilesOnce(Action<bool> onComplete)
//     {
//         Debug.Log("Requesting textiles from: " + textilesApiUrl);

//         using UnityWebRequest request = UnityWebRequest.Get(textilesApiUrl);
//         request.timeout = requestTimeoutSeconds;

//         yield return request.SendWebRequest();

//         try
//         {
//             if (request.result != UnityWebRequest.Result.Success)
//             {
//                 Debug.LogError("Failed to load textiles: " + request.error);
//                 onComplete?.Invoke(false);
//                 yield break;
//             }

//             string json = request.downloadHandler.text;
//             Debug.Log("Textiles API response: " + json);

//             TextileListResponse response = JsonUtility.FromJson<TextileListResponse>(json);

//             if (response == null || response.items == null)
//             {
//                 Debug.LogError("Could not parse textiles response.");
//                 onComplete?.Invoke(false);
//                 yield break;
//             }

//             foreach (Transform child in contentParent)
//             {
//                 Destroy(child.gameObject);
//             }

//             foreach (TextileItem item in response.items)
//             {
//                 GameObject obj = Instantiate(textileButtonPrefab, contentParent);
//                 obj.SetActive(true);

//                 TextileInventoryItem ui = obj.GetComponent<TextileInventoryItem>();
//                 if (ui != null)
//                 {
//                     ui.SetData(item);
//                 }
//             }

//             onComplete?.Invoke(true);
//         }
//         catch (System.Exception e)
//         {
//             Debug.LogError("Error processing textile data: " + e.Message);
//             onComplete?.Invoke(false);
//         }
//     }

//     //    private IEnumerator LoadTextilesOnce(Action<bool> onComplete)
//     //    {
//     //        Debug.Log("Requesting textiles from: " + textilesApiUrl);

//     //        using UnityWebRequest request = UnityWebRequest.Get(textilesApiUrl);
//     //        request.timeout = requestTimeoutSeconds;

//     //        yield return request.SendWebRequest();

//     //        if (request.result != UnityWebRequest.Result.Success)
//     //        {
//     //            Debug.LogError("Failed to load textiles: " + request.error);
//     //            onComplete?.Invoke(false);
//     //            yield break;
//     //        }

//     //        string json = request.downloadHandler.text;
//     //        Debug.Log("Textiles API response: " + json);

//     //        TextileListResponse response = JsonUtility.FromJson<TextileListResponse>(json);

//     //        if (response == null || response.items == null)
//     //        {
//     //            Debug.LogError("Could not parse textiles response.");
//     //            onComplete?.Invoke(false);
//     //            yield break;
//     //        }

//     //        foreach (Transform child in contentParent)
//     //        {
//     //            Destroy(child.gameObject);
//     //        }

//     //        foreach (TextileItem item in response.items)
//     //        {
//     //            GameObject obj = Instantiate(textileButtonPrefab, contentParent);
//     //            obj.SetActive(true);

//     //            TextileInventoryItem ui = obj.GetComponent<TextileInventoryItem>();
//     //            if (ui != null)
//     //            {
//     //                ui.SetData(item);
//     //            }
//     //            else
//     //            {
//     //                Debug.LogError("Prefab is missing TextileInventoryItem component.");
//     //            }
//     //        }

//     //        onComplete?.Invoke(true);
//     //    }
// }

[Serializable]
public class TextileListResponse
{
    public TextileItem[] items;
}

[Serializable]
public class TextileItem
{
    public string textileId;
    public string title;
    public string textilePath;
    public string textileImgSignedUrl;
}