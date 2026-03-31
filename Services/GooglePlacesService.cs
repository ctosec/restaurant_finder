using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace RestaurantFinder.Services
{
    // ── Model classes ──────────────────────────────────────────────

    public class GooglePlace
    {
        public string Id { get; set; } = "";
        public GoogleDisplayName DisplayName { get; set; }
        public string FormattedAddress { get; set; } = "";
        public GoogleLocation Location { get; set; }
        public double Rating { get; set; }
        public int UserRatingCount { get; set; }
        public List<GooglePhoto> Photos { get; set; } = new();
        public List<GoogleReview> Reviews { get; set; } = new();
        public GoogleOpeningHours RegularOpeningHours { get; set; }
        public string InternationalPhoneNumber { get; set; } = "";
        public GoogleDisplayName PrimaryTypeDisplayName { get; set; }
        public GoogleDisplayName EditorialSummary { get; set; }
        public string PriceLevel { get; set; } = "";
    }

    public class GoogleDisplayName
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = "";
    }

    public class GoogleLocation
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }

    public class GooglePhoto
    {
        public string Name { get; set; } = "";
        public int WidthPx { get; set; }
        public int HeightPx { get; set; }
    }

    public class GoogleReview
    {
        public int Rating { get; set; }
        public GoogleDisplayName Text { get; set; }
        public string RelativePublishTimeDescription { get; set; } = "";
        public GoogleAuthor AuthorAttribution { get; set; }
    }

    public class GoogleAuthor
    {
        public string DisplayName { get; set; } = "";
    }

    public class GoogleOpeningHours
    {
        public bool OpenNow { get; set; }
        public List<string> WeekdayDescriptions { get; set; } = new();
    }

    public class GoogleTextSearchResponse
    {
        public List<GooglePlace> Places { get; set; } = new();
    }

    // ── Service ────────────────────────────────────────────────────

    public static class GooglePlacesService
    {
        private const string TAG = "RestaurantFinder";
        private const string TextSearchUrl = "https://places.googleapis.com/v1/places:searchText";

        private static readonly HttpClient _client = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };

        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private const string FieldMask =
            "places.id," +
            "places.displayName," +
            "places.formattedAddress," +
            "places.location," +
            "places.rating," +
            "places.userRatingCount," +
            "places.photos," +
            "places.reviews," +
            "places.regularOpeningHours," +
            "places.internationalPhoneNumber," +
            "places.primaryTypeDisplayName," +
            "places.editorialSummary," +
            "places.priceLevel";

        /// <summary>
        /// Search for restaurants near <paramref name="location"/> matching <paramref name="foodKeyword"/>
        /// using the Google Places API (New) Text Search endpoint.
        /// </summary>
        public static async Task<List<GooglePlace>> SearchRestaurants(
            string location, string foodKeyword, int maxResults = 5)
        {
            try
            {
                var apiKey = ApiConfig.GooglePlacesApiKey;
                if (string.IsNullOrEmpty(apiKey))
                {
                    Tizen.Log.Error(TAG, "[GooglePlaces] API key is not configured");
                    return new List<GooglePlace>();
                }

                var requestBody = new
                {
                    textQuery = $"{location} {foodKeyword}",
                    includedType = "restaurant",
                    languageCode = "ko",
                    maxResultCount = maxResults
                };

                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, TextSearchUrl);
                request.Content = content;
                request.Headers.Add("X-Goog-Api-Key", apiKey);
                request.Headers.Add("X-Goog-FieldMask", FieldMask);

                Tizen.Log.Info(TAG, $"[GooglePlaces] Searching: \"{location} {foodKeyword}\" (max {maxResults})");

                var response = await _client.SendAsync(request);
                var responseJson = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    Tizen.Log.Error(TAG,
                        $"[GooglePlaces] API error {(int)response.StatusCode}: {responseJson}");
                    return new List<GooglePlace>();
                }

                var result = JsonSerializer.Deserialize<GoogleTextSearchResponse>(responseJson, _jsonOptions);
                var places = result?.Places ?? new List<GooglePlace>();

                Tizen.Log.Info(TAG, $"[GooglePlaces] Found {places.Count} restaurant(s)");
                return places;
            }
            catch (Exception ex)
            {
                Tizen.Log.Error(TAG, $"[GooglePlaces] SearchRestaurants failed: {ex.Message}");
                return new List<GooglePlace>();
            }
        }

        /// <summary>
        /// Build a photo media URL from the photo resource name returned by the Places API.
        /// </summary>
        public static string GetPhotoUrl(string photoName, int maxWidth = 400, int maxHeight = 300)
        {
            if (string.IsNullOrEmpty(photoName)) return "";
            return $"https://places.googleapis.com/v1/{photoName}/media?maxWidthPx={maxWidth}&maxHeightPx={maxHeight}&key={ApiConfig.GooglePlacesApiKey}";
        }
    }
}
