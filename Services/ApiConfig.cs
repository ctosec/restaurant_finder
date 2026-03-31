using System;
using System.IO;
using System.Text.Json;

namespace RestaurantFinder.Services
{
    public static class ApiConfig
    {
        private const string TAG = "RestaurantFinder";
        private const string GeminiKeyJsonPath = "/tmp/gemini_api_key.json";
        private const string NaverKeyJsonPath = "/tmp/naver_api_key.json";
        // Fallback: look in app shared resource directory (shared/res/)
        private static readonly string NaverKeyResPath = Path.Combine(
            Tizen.Applications.Application.Current?.DirectoryInfo?.SharedResource ?? "", "naver_api_key.json");
        // Also try bin/shared/res/ (CopyToOutputDirectory target) - use Resource parent to get app root
        private static readonly string NaverKeyBinPath = Path.Combine(
            Path.GetDirectoryName(Tizen.Applications.Application.Current?.DirectoryInfo?.Resource ?? "/opt") ?? "",
            "bin", "shared", "res", "naver_api_key.json");

        // Fallback Gemini API key - set via env GEMINI_API_KEY or /tmp/gemini_api_key.json
        private const string FallbackGeminiApiKey = "";

        private static string _geminiApiKey = LoadGeminiApiKey();
        private static string _naverClientId = "";
        private static string _naverClientSecret = "";

        static ApiConfig()
        {
            LoadNaverApiKeys();
        }

        // Gemini
        public static string GeminiApiKey => _geminiApiKey;
        public static void SetGeminiApiKey(string key) => _geminiApiKey = key;

        public static readonly string GeminiBaseUrl =
            Environment.GetEnvironmentVariable("GEMINI_BASE_URL")
            ?? "https://generativelanguage.googleapis.com";

        // Google Places - set via env GOOGLE_PLACES_API_KEY
        public static readonly string GooglePlacesApiKey =
            Environment.GetEnvironmentVariable("GOOGLE_PLACES_API_KEY") ?? "";

        // Naver
        public static string NaverClientId => _naverClientId;
        public static string NaverClientSecret => _naverClientSecret;

        private static string LoadGeminiApiKey()
        {
            var envKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            if (!string.IsNullOrEmpty(envKey))
                return envKey;

            try
            {
                var json = File.ReadAllText(GeminiKeyJsonPath);
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("api_key", out var keyElement))
                {
                    var key = keyElement.GetString() ?? "";
                    Tizen.Log.Info(TAG, $"[ApiConfig] Loaded Gemini API key from {GeminiKeyJsonPath}");
                    return key;
                }
            }
            catch (Exception ex)
            {
                Tizen.Log.Error(TAG, $"[ApiConfig] Failed to load Gemini key: {ex.Message}");
            }

            // Fallback to hardcoded key
            Tizen.Log.Info(TAG, "[ApiConfig] Using fallback Gemini API key");
            return FallbackGeminiApiKey;
        }

        private static void LoadNaverApiKeys()
        {
            // Priority 1: Environment variables
            var envId = Environment.GetEnvironmentVariable("NAVER_CLIENT_ID");
            var envSecret = Environment.GetEnvironmentVariable("NAVER_CLIENT_SECRET");
            if (!string.IsNullOrEmpty(envId) && !string.IsNullOrEmpty(envSecret))
            {
                _naverClientId = envId;
                _naverClientSecret = envSecret;
                Tizen.Log.Info(TAG, "[ApiConfig] Loaded Naver keys from env");
                return;
            }

            // Priority 2: /tmp shared JSON
            if (TryLoadNaverFromJson(NaverKeyJsonPath))
                return;

            // Priority 3: App shared resource directory (shared/res/)
            if (TryLoadNaverFromJson(NaverKeyResPath))
                return;

            // Priority 4: App bin/shared/res/ directory
            if (TryLoadNaverFromJson(NaverKeyBinPath))
                return;

            Tizen.Log.Error(TAG, $"[ApiConfig] Naver API keys not found. Tried: {NaverKeyJsonPath}, {NaverKeyResPath}, {NaverKeyBinPath}");
        }

        private static bool TryLoadNaverFromJson(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;

                var json = File.ReadAllText(path);
                using var doc = JsonDocument.Parse(json);

                if (doc.RootElement.TryGetProperty("client_id", out var idElem) &&
                    doc.RootElement.TryGetProperty("client_secret", out var secretElem))
                {
                    _naverClientId = idElem.GetString() ?? "";
                    _naverClientSecret = secretElem.GetString() ?? "";
                    Tizen.Log.Info(TAG, $"[ApiConfig] Loaded Naver keys from {path}");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Tizen.Log.Error(TAG, $"[ApiConfig] Failed to load Naver keys from {path}: {ex.Message}");
            }
            return false;
        }
    }
}
