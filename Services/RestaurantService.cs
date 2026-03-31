using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using RestaurantFinder.Models;

namespace RestaurantFinder.Services
{
    public static class RestaurantService
    {
        private const string TAG = "RestaurantFinder";
        private static readonly Dictionary<string, (DateTime ExpiresAt, List<Restaurant> Data)> _cache = new();
        private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Gets top 5 restaurants using Google Places API (primary) with Naver Blog fallback for reviews.
        /// </summary>
        public static async Task<List<Restaurant>> GetRestaurants(string location, string foodKeyword)
        {
            var cacheKey = $"{location}:{foodKeyword}";

            if (_cache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > DateTime.UtcNow)
            {
                Tizen.Log.Info(TAG, "[RestaurantService] Returning cached data");
                return cached.Data;
            }

            try
            {
                // Primary: Google Places API Text Search
                var places = await GooglePlacesService.SearchRestaurants(location, foodKeyword, 5);

                if (places.Count > 0)
                {
                    Tizen.Log.Info(TAG, $"[RestaurantService] Google Places returned {places.Count} results");
                    var restaurants = places.Select(p => ConvertFromGooglePlace(p)).ToList();
                    _cache[cacheKey] = (DateTime.UtcNow.Add(CacheTtl), restaurants);
                    return restaurants;
                }

                Tizen.Log.Info(TAG, "[RestaurantService] Google Places returned 0, trying Naver + Gemini");

                // Fallback: Naver Local Search + Gemini AI + Naver Image/Blog
                var query = $"{location} {foodKeyword}";
                var naverItems = await NaverSearchService.SearchLocal(query, 5);

                if (naverItems.Count == 0)
                    return GetFallbackRestaurants(location, foodKeyword);

                // Build name list for Gemini
                var nameList = string.Join(", ", naverItems.Select(n => CleanHtml(n.Title)));

                // Run Gemini, blog, image searches in parallel
                var geminiPrompt =
                    $"다음은 '{location}' 지역의 '{foodKeyword}' 관련 음식점 목록입니다:\n{nameList}\n\n" +
                    "각 음식점에 대해 JSON 배열로:\n" +
                    "- name: 음식점 이름\n- description: 한국어 2~3문장 설명\n" +
                    "- reviewSummary: 리뷰 요약 1~2문장\n- businessHours: 영업시간\n" +
                    "- rating: 평점 (1.0~5.0)\n" +
                    "- menuItems: 대표 메뉴 3개 [{\"name\":\"메뉴명\",\"price\":\"가격\",\"description\":\"설명\"}]\n" +
                    "JSON 배열만 반환.";

                var geminiTask = GeminiService.GenerateJson<List<GeminiRestaurantInfo>>(geminiPrompt);
                var blogTasks = naverItems.Select(n =>
                    NaverSearchService.SearchBlog($"{CleanHtml(n.Title)} {location} 리뷰", 2)).ToList();
                var imageTasks = naverItems.Select(n =>
                    NaverSearchService.SearchImage($"{CleanHtml(n.Title)} 음식 메뉴")).ToList();

                // Wait with overall timeout (20s max)
                var allTasks = Task.WhenAll(
                    geminiTask,
                    Task.WhenAll(blogTasks),
                    Task.WhenAll(imageTasks));
                await Task.WhenAny(allTasks, Task.Delay(20000));

                var geminiInfos = geminiTask.IsCompletedSuccessfully ? geminiTask.Result : null;
                var blogResults = blogTasks.Select(t => t.IsCompletedSuccessfully ? t.Result : new List<NaverBlogItem>()).ToArray();
                var imageUrls = imageTasks.Select(t => t.IsCompletedSuccessfully ? t.Result : "").ToArray();

                Tizen.Log.Info(TAG, $"[RestaurantService] Gemini={geminiInfos?.Count ?? 0}, Blogs={blogResults.Length}, Images={imageUrls.Length}");

                var naverRestaurants = new List<Restaurant>();
                for (int i = 0; i < naverItems.Count; i++)
                {
                    var naver = naverItems[i];
                    var name = CleanHtml(naver.Title);
                    var category = naver.Category ?? "";
                    var categoryShort = category.Contains(">") ? category.Split('>').Last() : category;

                    // Match Gemini data
                    var gemini = geminiInfos?.FirstOrDefault(g =>
                        !string.IsNullOrEmpty(g.Name) &&
                        (name.Contains(g.Name) || g.Name.Contains(name)))
                        ?? new GeminiRestaurantInfo();

                    // Description: Gemini > blog > fallback
                    var description = gemini.Description;
                    if (string.IsNullOrEmpty(description))
                        description = $"{name}은(는) {categoryShort} 전문점입니다.";

                    // Review: Gemini > blog > fallback
                    var reviewSummary = gemini.ReviewSummary;
                    if (string.IsNullOrEmpty(reviewSummary) && i < blogResults.Length && blogResults[i].Count > 0)
                    {
                        var blogText = CleanHtml(blogResults[i][0].Description);
                        reviewSummary = blogText.Length > 120 ? blogText.Substring(0, 120) + "..." : blogText;
                    }
                    if (string.IsNullOrEmpty(reviewSummary))
                        reviewSummary = "네이버 인기 검색 음식점입니다.";

                    // Menu: Gemini > category fallback
                    var menuItems = gemini.MenuItems;
                    if (menuItems == null || menuItems.Count == 0)
                        menuItems = new List<MenuItem> { new MenuItem { Name = categoryShort, Price = "시가" } };

                    naverRestaurants.Add(new Restaurant
                    {
                        Name = name,
                        Category = category,
                        Address = naver.Address,
                        RoadAddress = naver.RoadAddress,
                        Telephone = naver.Telephone ?? "",
                        Link = naver.Link,
                        Description = description,
                        ReviewSummary = reviewSummary,
                        BusinessHours = !string.IsNullOrEmpty(gemini.BusinessHours) ? gemini.BusinessHours : "11:00 - 22:00",
                        Rating = gemini.Rating > 0 ? gemini.Rating : 4.0 + (i * 0.1),
                        ImageUrl = (i < imageUrls.Length && !string.IsNullOrEmpty(imageUrls[i])) ? imageUrls[i] : "",
                        MenuItems = menuItems
                    });
                }

                naverRestaurants = naverRestaurants.OrderByDescending(r => r.Rating).Take(5).ToList();
                _cache[cacheKey] = (DateTime.UtcNow.Add(CacheTtl), naverRestaurants);
                return naverRestaurants;
            }
            catch (Exception ex)
            {
                Tizen.Log.Error(TAG, $"[RestaurantService] Error: {ex.Message}");
                return GetFallbackRestaurants(location, foodKeyword);
            }
        }

        private static Restaurant ConvertFromGooglePlace(GooglePlace p)
        {
            var name = p.DisplayName?.Text ?? "";
            var category = p.PrimaryTypeDisplayName?.Text ?? "";

            // Photo URL from first photo
            var imageUrl = "";
            if (p.Photos.Count > 0)
                imageUrl = GooglePlacesService.GetPhotoUrl(p.Photos[0].Name, 400, 300);

            // Review summary from first review
            var reviewSummary = "";
            if (p.Reviews.Count > 0)
            {
                var firstReview = p.Reviews[0];
                var reviewText = firstReview.Text?.Text ?? "";
                if (reviewText.Length > 120)
                    reviewText = reviewText.Substring(0, 120) + "...";
                reviewSummary = reviewText;
            }

            // Editorial summary as description
            var description = p.EditorialSummary?.Text ?? "";
            if (string.IsNullOrEmpty(description) && p.Reviews.Count > 1)
            {
                var secondReview = p.Reviews[1].Text?.Text ?? "";
                description = secondReview.Length > 100 ? secondReview.Substring(0, 100) + "..." : secondReview;
            }
            if (string.IsNullOrEmpty(description))
                description = $"{name} - {category}";

            // Business hours
            var hours = "영업시간 미확인";
            if (p.RegularOpeningHours?.WeekdayDescriptions?.Count > 0)
            {
                // Find today's hours
                var todayIdx = (int)DateTime.Now.DayOfWeek;
                // WeekdayDescriptions starts from Monday (index 0)
                var adjustedIdx = todayIdx == 0 ? 6 : todayIdx - 1;
                if (adjustedIdx < p.RegularOpeningHours.WeekdayDescriptions.Count)
                    hours = p.RegularOpeningHours.WeekdayDescriptions[adjustedIdx];
            }

            return new Restaurant
            {
                Name = name,
                Category = category,
                Address = p.FormattedAddress,
                RoadAddress = p.FormattedAddress,
                Telephone = p.InternationalPhoneNumber ?? "",
                Link = "",
                Description = description,
                ReviewSummary = reviewSummary,
                BusinessHours = hours,
                Rating = p.Rating,
                ImageUrl = imageUrl,
                MenuItems = new List<MenuItem>()
            };
        }

        private static string CleanHtml(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return Regex.Replace(text, "<.*?>", "");
        }

        private static List<Restaurant> GetFallbackRestaurants(string location, string keyword)
        {
            Tizen.Log.Info(TAG, "[RestaurantService] Using fallback data");
            return new List<Restaurant>
            {
                new Restaurant
                {
                    Name = $"{location} 인기 맛집 1",
                    Category = "한식",
                    Address = location,
                    RoadAddress = location,
                    Rating = 4.5,
                    BusinessHours = "11:00 - 22:00",
                    Description = $"{location} 지역의 인기 {keyword} 전문점입니다.",
                    ReviewSummary = "맛과 서비스 모두 훌륭합니다.",
                    MenuItems = new List<MenuItem>
                    {
                        new MenuItem { Name = keyword, Price = "시가", Description = "대표 메뉴" },
                    }
                },
            };
        }
    }
}
