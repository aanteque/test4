using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System.Collections;
using UnityEngine.UI;

public class StoryUI : MonoBehaviour
{
    //Main Display items
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI sourceCountText;
    public TextMeshProUGUI timeText;
    public Image storyImage;

    //Bar Percentage
    public RectTransform bar;
    public RectTransform leftBar;
    public RectTransform centerBar;
    public RectTransform rightBar;

    public TextMeshProUGUI leftText;
    public TextMeshProUGUI centerText;
    public TextMeshProUGUI rightText;

    public void SetData(string title, int sourceCount, string sourceDate, string imageUrl, string placeInfo)
    {
        // Title
        titleText.text = title;

        // Source count
        sourceCountText.text = $"{sourceCount} Sources | {placeInfo}";

        // Time
        timeText.text = FormatTimestamp(sourceDate);

        // Image
        if (!string.IsNullOrEmpty(imageUrl))
            StartCoroutine(LoadImage(imageUrl));
    }

    //ISO formatting for date
    private string FormatTimestamp(string sourceDate)
    {
        if (System.DateTime.TryParse(sourceDate, out var dt))
            return dt.ToString("yyyy-MM-dd HH:mm");
        return sourceDate;
    }

    //Load cover image
    IEnumerator LoadImage(string url)
    {
        using (UnityWebRequest uwr = UnityWebRequestTexture.GetTexture(url))
        {
            yield return uwr.SendWebRequest();
            if (uwr.result == UnityWebRequest.Result.Success)
            {
                Texture2D tex = DownloadHandlerTexture.GetContent(uwr);
                storyImage.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
        }
    }

    //Blindbar in progress
    public void SetBlindspotBar(float leftPercent, float centerPercent, float rightPercent)
    {
        float totalWidth = bar.rect.width;

        //Text percentage edit
        leftText.text = $"{Mathf.RoundToInt(leftPercent)}%";
        centerText.text = $"{Mathf.RoundToInt(centerPercent)}%";
        rightText.text = $"{Mathf.RoundToInt(rightPercent)}%";
    }
}