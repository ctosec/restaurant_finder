using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using RestaurantFinder.Models;

namespace RestaurantFinder.Services
{
    public static class NaverSearchService
    {
        private const string TAG = "RestaurantFinder";
        private static readonly HttpClient _client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        /// <summary>
        /// Search for local restaurants via Naver Local Search API.
        /// Returns up to 'display' results sorted by comment count (review popularity).
        /// </summary>
        public static async Task<List<NaverLocalItem>> SearchLocal(string query, int display = 5)
        {
            try
            {
                var encodedQuery = Uri.EscapeDataString(query);
                var url = $"https://openapi.naver.com/v1/search/local.json?query={encodedQuery}&display={display}&sort=comment";

                var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("X-Naver-Client-Id", ApiConfig.NaverClientId);
                request.Headers.Add("X-Naver-Client-Secret", ApiConfig.NaverClientSecret);

                Tizen.Log.Info(TAG, $"[NaverSearch] Searching: {query}");

                var response = await _client.SendAsync(request);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                Tizen.Log.Info(TAG, $"[NaverSearch] Response: {json.Substring(0, Math.Min(json.Length, 200))}");

                var result = JsonSerializer.Deserialize<NaverLocalResponse>(json, _jsonOptions);
                return result?.Items ?? new List<NaverLocalItem>();
            }
            catch (Exception ex)
            {
                Tizen.Log.Error(TAG, $"[NaverSearch] SearchLocal error: {ex.Message}");
                return new List<NaverLocalItem>();
            }
        }

        /// <summary>
        /// Search for blog reviews via Naver Blog Search API.
        /// Returns up to 'display' results sorted by similarity.
        /// </summary>
        public static async Task<List<NaverBlogItem>> SearchBlog(string query, int display = 3)
        {
            try
            {
                var encodedQuery = Uri.EscapeDataString(query);
                var url = $"https://openapi.naver.com/v1/search/blog.json?query={encodedQuery}&display={display}&sort=sim";

                var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("X-Naver-Client-Id", ApiConfig.NaverClientId);
                request.Headers.Add("X-Naver-Client-Secret", ApiConfig.NaverClientSecret);

                Tizen.Log.Info(TAG, $"[NaverSearch] Blog searching: {query}");

                var response = await _client.SendAsync(request);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                Tizen.Log.Info(TAG, $"[NaverSearch] Blog response: {json.Substring(0, Math.Min(json.Length, 200))}");

                var result = JsonSerializer.Deserialize<NaverBlogResponse>(json, _jsonOptions);
                return result?.Items ?? new List<NaverBlogItem>();
            }
            catch (Exception ex)
            {
                Tizen.Log.Error(TAG, $"[NaverSearch] SearchBlog error: {ex.Message}");
                return new List<NaverBlogItem>();
            }
        }

        /// <summary>
        /// Search for images of a restaurant via Naver Image Search API.
        /// </summary>
        public static async Task<string> SearchImage(string query)
        {
            try
            {
                var encodedQuery = Uri.EscapeDataString(query);
                var url = $"https://openapi.naver.com/v1/search/image?query={encodedQuery}&display=1&sort=sim";

                var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("X-Naver-Client-Id", ApiConfig.NaverClientId);
                request.Headers.Add("X-Naver-Client-Secret", ApiConfig.NaverClientSecret);

                var response = await _client.SendAsync(request);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<NaverImageResponse>(json, _jsonOptions);

                if (result?.Items != null && result.Items.Count > 0)
                {
                    return result.Items[0].Link;
                }
            }
            catch (Exception ex)
            {
                Tizen.Log.Error(TAG, $"[NaverSearch] SearchImage error: {ex.Message}");
            }
            return "";
        }
    }
}
