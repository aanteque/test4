using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using TMPro;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Microsoft.Unity.VisualStudio.Editor;
using Unity.VisualScripting;
using UnityEngine.UI;

// TopFeeds
// { "top", "International" },
// { "top-uk", "UK" },
// { "top-us", "US" },
// { "top-ca", "Canada" },
// { "top-eu", "Europe" },
// { "top-oc", "Oceania" }


public class API_CALLLimited : MonoBehaviour
{
    public GameObject storyUIPrefab;
    public Transform contentParent;

    private string feedType = "top-ca"; // Can be changed to any of the top feed codes
    public class IdsResponse
    {
        public List<string> eventIds { get; set; }
        public List<string> breakingStoryIds { get; set; }
        public string topStoryId { get; set; }
    }

    public class EventSummaryResponse
    {
        public EventSummary summary { get; set; }
    }

    public class EventSummary
    {
        public string id { get; set; }
        public string title { get; set; }
        public string description { get; set; }
        public List<SummaryStorySource> sources { get; set; }
        public int biasSourceCount { get; set; }
        public BlindspotData blindspotData { get; set; }
        public FactualitySummary factuality { get; set; }
        public OwnershipSummary ownership { get; set; }
        public int sourceCount { get; set; }
        public string start { get; set; }
        public LatestMedia latestMedia { get; set; }
        [JsonConverter(typeof(PlaceListConverter))]
        public List<Place> place { get; set; }
    }

    public class SummaryStorySource
    {
        public string articleId { get; set; }
        public string date { get; set; }
        public string url { get; set; }
        public SourceInfo sourceInfo { get; set; }
    }

    public class SourceInfo
    {
        public string id { get; set; }
        public string name { get; set; }
        public string bias { get; set; }
        public string factuality { get; set; }
        public string icon { get; set; }
    }

    public class BlindspotData
    {
        public float leftPercent { get; set; }
        public float rightPercent { get; set; }
        public float centerPercent { get; set; }
        public string blindspotFor { get; set; }
        public string coverageProfileType { get; set; }
        public string coverageProfileStatement { get; set; }
    }

    public class FactualitySummary
    {
        public int low;
        public int mixed;
        public int high;
        public int unknown;
        public int veryLow;
        public int veryHigh;
    }

    public class OwnershipSummary
    {
        public int telecom;
        public int privateEquity;
        public int mediaConglomerate;
        public int billionaire;
        public int government;
        public int independent;
        public int other;
        public int uncategorized;
        public int corporation;
    }

    public class LatestMedia
    {
        public string url { get; set; }
        public bool isVideo { get; set; }
        public bool nsfw { get; set; }
        public int width { get; set; }
        public int height { get; set; }
    }

    public class Place
    {
        public string id { get; set; }
        public string name { get; set; }
        public string type { get; set; }
        public string slug { get; set; }
    }

    void Start()
    {
        string uri = $"https://web-api-cdn.ground.news/api/v06/story/feed/top/{feedType}/ids";
        StartCoroutine(GetTopStoryIds(uri));
    }

    IEnumerator GetTopStoryIds(string uri)
    {
        using (UnityWebRequest webRequest = UnityWebRequest.Get(uri))
        {
            webRequest.SetRequestHeader("Authorization", "df12baf1-3b4f-4546-87bd-1992a6fb4d84");
            yield return webRequest.SendWebRequest();

            //Debug the raw response
            //Debug.Log("Top IDs raw response: " + webRequest.downloadHandler.text);

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                IdsResponse idsResponse = JsonConvert.DeserializeObject<IdsResponse>(webRequest.downloadHandler.text);

                if (idsResponse != null && idsResponse.eventIds != null && idsResponse.eventIds.Count > 0)
                {
                    // Debug each ID that comes through
                    // foreach (var id in idsResponse.eventIds)
                    // {
                    //     Debug.Log("Story ID: " + id);
                    // }

                    StartCoroutine(FetchEventSummaries(idsResponse.eventIds));
                }
                else
                {
                    Debug.LogWarning("No IDs found in response: " + webRequest.downloadHandler.text);
                }
            }
            else
            {
                Debug.LogError(webRequest.error);
            }
        }
    }

    IEnumerator FetchEventSummaries(List<string> ids)
    {
        int maxRequests = 1; // Change to your desired max of articles
        List<string> limitedIds = ids.GetRange(0, Mathf.Min(maxRequests, ids.Count));

        List<string> displayTexts = new List<string>();
        List<UnityWebRequestAsyncOperation> operations = new List<UnityWebRequestAsyncOperation>();
        List<UnityWebRequest> requests = new List<UnityWebRequest>();

        // Start all requests at once 
        foreach (string id in limitedIds)
        {
            string summaryUrl = $"https://web-api-cdn.ground.news/api/public/event/{id}/summary";
            UnityWebRequest webRequest = UnityWebRequest.Get(summaryUrl);
            webRequest.SetRequestHeader("Authorization", "df12baf1-3b4f-4546-87bd-1992a6fb4d84");
            requests.Add(webRequest);
            operations.Add(webRequest.SendWebRequest());
        }

        // Wait for all requests to finish
        foreach (var op in operations)
        {
            yield return op;
        }

        // Process results
        for (int i = 0; i < requests.Count; i++)
        {
            var webRequest = requests[i];
            string id = limitedIds[i];

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                EventSummaryResponse summaryResponse = JsonConvert.DeserializeObject<EventSummaryResponse>(webRequest.downloadHandler.text);
                if (summaryResponse != null && summaryResponse.summary != null)
                {
                    EventSummary s = summaryResponse.summary;

                    //Retrieve data for output
                    int sourceCount = s.sourceCount;
                    string title = s.title;
                    string sourceDate = s.sources != null && s.sources.Count > 0 ? s.sources[0].date : "Unknown Date";
                    string imageUrl = !string.IsNullOrEmpty(s.latestMedia?.url) ? s.latestMedia.url : (s.sources != null && s.sources.Count > 0 ? s.sources[0].sourceInfo.icon : "");
                    string placeInfo = FormatPlace(s.place);

                    //Instantiate the UI
                    GameObject uiObj = Instantiate(storyUIPrefab, contentParent);
                    StoryUI ui = uiObj.GetComponent<StoryUI>();
                    ui.SetData(title, sourceCount, sourceDate, imageUrl, placeInfo);

                    //Blindspot bar info 
                    if (s.blindspotData != null)
                    {
                        ui.SetBlindspotBar(s.blindspotData.leftPercent, s.blindspotData.centerPercent, s.blindspotData.rightPercent);
                    }
                }
            }
        }

    }

    //Places
    private string FormatPlace(List<Place> places)
    {
        // No location info
        if (places == null || places.Count == 0)
            return "";

        //Location found
        if (places.Count == 1)
            return places[0].name;

        // More than one: first and last
        return $"{places[0].name}, {places[places.Count - 1].name}";
    }
}

//Places converter
public class PlaceListConverter : JsonConverter<List<API_CALLLimited.Place>>
{
    public override List<API_CALLLimited.Place> ReadJson(JsonReader reader, Type objectType, List<API_CALLLimited.Place> existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        var token = JToken.Load(reader);
        if (token.Type == JTokenType.Array)
        {
            return token.ToObject<List<API_CALLLimited.Place>>();
        }
        else if (token.Type == JTokenType.Object)
        {
            var singlePlace = token.ToObject<API_CALLLimited.Place>();
            return new List<API_CALLLimited.Place> { singlePlace };
        }
        return null;
    }

    public override void WriteJson(JsonWriter writer, List<API_CALLLimited.Place> value, JsonSerializer serializer)
    {
        serializer.Serialize(writer, value);
    }
}
