using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class TextileInventoryItem : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Image textileImage;
    [SerializeField] private Button button;

    private TextileItem textileData;

    public void SetData(TextileItem item)
    {
        textileData = item;

        if (titleText != null)
            titleText.text = item.title;

        if (!string.IsNullOrEmpty(item.textileImgSignedUrl))
            StartCoroutine(LoadImage(item.textileImgSignedUrl));

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnClickItem);
        }
    }

    private IEnumerator LoadImage(string imageUrl)
    {
        Debug.Log("Loading image from: " + imageUrl);

        using UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl);
        yield return request.SendWebRequest();

        Debug.Log("Image request result: " + request.result);
        Debug.Log("Image request error: " + request.error);

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Failed to load image: " + request.error + " | URL: " + imageUrl);
            yield break;
        }

        Texture2D tex = DownloadHandlerTexture.GetContent(request);
        Debug.Log("Texture loaded: " + tex.width + "x" + tex.height);

        Sprite sprite = Sprite.Create(
            tex,
            new Rect(0, 0, tex.width, tex.height),
            new Vector2(0.5f, 0.5f)
        );

        if (textileImage != null)
        {
            textileImage.sprite = sprite;
            textileImage.preserveAspect = true;
            textileImage.color = Color.white;
            Debug.Log("Sprite assigned to UI image.pls");
        }
        else
        {
            Debug.LogError("textileImage reference is null.");
        }
    }

    private void OnClickItem()
    {
        Debug.Log("Selected textile: " + textileData.textileId + " | " + textileData.title);

        if (TextilePreviewManager.Instance != null)
        {
            TextilePreviewManager.Instance.PreviewTextile(textileData.textileId);
        }
        else
        {
            Debug.LogError("TextilePreviewManager not found in scene.");
        }
    }
}