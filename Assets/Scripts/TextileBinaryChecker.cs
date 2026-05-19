using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class TextilePreviewResponse
{
    public string textileId;
    public string title;
    public string status;
    public string stage;
    public int progress;
    public bool ready;
    public string originalImageUrl;
    public string stitchedImageUrl;
    public string binaryImageUrl;
    public string glbUrl;
}

public class TextileBinaryChecker : MonoBehaviour
{
    [SerializeField] private string previewApiBaseUrl = "http://172.17.16.40:8000/api/textiles/";
    //[SerializeField] private string previewApiBaseUrl = "http://192.168.0.158:8000/api/textiles/";

    public void CheckBinaryForTextile(string textileId)
    {
        StartCoroutine(CheckBinaryCoroutine(textileId));
    }

    private IEnumerator CheckBinaryCoroutine(string textileId)
    {
        string url = previewApiBaseUrl + textileId + "/preview/";
        Debug.Log("[BinaryCheck] Calling: " + url);

        using UnityWebRequest request = UnityWebRequest.Get(url);
        request.timeout = 30;

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("[BinaryCheck] Request failed: " + request.error);
            yield break;
        }

        string json = request.downloadHandler.text;
        Debug.Log("[BinaryCheck] Response: " + json);

        TextilePreviewResponse response = JsonUtility.FromJson<TextilePreviewResponse>(json);

        if (response == null)
        {
            Debug.LogError("[BinaryCheck] Failed to parse response.");
            yield break;
        }

        if (!string.IsNullOrEmpty(response.binaryImageUrl))
            Debug.Log("[BinaryCheck] Binary exists for textile: " + textileId);
        else
            Debug.LogWarning("[BinaryCheck] No binary found for textile: " + textileId);
    }
}