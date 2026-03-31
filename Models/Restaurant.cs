using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RestaurantFinder.Models
{
    public class Restaurant
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";
        [JsonPropertyName("category")]
        public string Category { get; set; } = "";
        [JsonPropertyName("address")]
        public string Address { get; set; } = "";
        [JsonPropertyName("roadAddress")]
        public string RoadAddress { get; set; } = "";
        [JsonPropertyName("telephone")]
        public string Telephone { get; set; } = "";
        [JsonPropertyName("link")]
        public string Link { get; set; } = "";
        [JsonPropertyName("mapx")]
        public string MapX { get; set; } = "";
        [JsonPropertyName("mapy")]
        public string MapY { get; set; } = "";

        // Enriched by Gemini
        public string Description { get; set; } = "";
        public string ReviewSummary { get; set; } = "";
        public string BusinessHours { get; set; } = "";
        public string ImageUrl { get; set; } = "";
        public List<MenuItem> MenuItems { get; set; } = new();
        public double Rating { get; set; }
    }

    public class MenuItem
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";
        [JsonPropertyName("price")]
        public string Price { get; set; } = "";
        [JsonPropertyName("description")]
        public string Description { get; set; } = "";
    }

    public class ReservationData
    {
        public string Name { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Date { get; set; } = "";
        public string Time { get; set; } = "";
        public int GuestCount { get; set; } = 2;
        public string SpecialRequest { get; set; } = "";

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(Name) &&
            !string.IsNullOrWhiteSpace(Phone) &&
            !string.IsNullOrWhiteSpace(Date) &&
            !string.IsNullOrWhiteSpace(Time);
    }

    // Naver Local Search API response
    public class NaverLocalResponse
    {
        [JsonPropertyName("lastBuildDate")]
        public string LastBuildDate { get; set; } = "";
        [JsonPropertyName("total")]
        public int Total { get; set; }
        [JsonPropertyName("start")]
        public int Start { get; set; }
        [JsonPropertyName("display")]
        public int Display { get; set; }
        [JsonPropertyName("items")]
        public List<NaverLocalItem> Items { get; set; } = new();
    }

    public class NaverLocalItem
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = "";
        [JsonPropertyName("link")]
        public string Link { get; set; } = "";
        [JsonPropertyName("category")]
        public string Category { get; set; } = "";
        [JsonPropertyName("description")]
        public string Description { get; set; } = "";
        [JsonPropertyName("telephone")]
        public string Telephone { get; set; } = "";
        [JsonPropertyName("address")]
        public string Address { get; set; } = "";
        [JsonPropertyName("roadAddress")]
        public string RoadAddress { get; set; } = "";
        [JsonPropertyName("mapx")]
        public string MapX { get; set; } = "";
        [JsonPropertyName("mapy")]
        public string MapY { get; set; } = "";
    }

    // Naver Image Search API response
    public class NaverImageResponse
    {
        [JsonPropertyName("items")]
        public List<NaverImageItem> Items { get; set; } = new();
    }

    public class NaverImageItem
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = "";
        [JsonPropertyName("link")]
        public string Link { get; set; } = "";
        [JsonPropertyName("thumbnail")]
        public string Thumbnail { get; set; } = "";
        [JsonPropertyName("sizeheight")]
        public string SizeHeight { get; set; } = "";
        [JsonPropertyName("sizewidth")]
        public string SizeWidth { get; set; } = "";
    }

    // Naver Blog Search API response
    public class NaverBlogResponse
    {
        [JsonPropertyName("items")]
        public List<NaverBlogItem> Items { get; set; } = new();
    }

    public class NaverBlogItem
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = "";
        [JsonPropertyName("description")]
        public string Description { get; set; } = "";
        [JsonPropertyName("link")]
        public string Link { get; set; } = "";
        [JsonPropertyName("bloggername")]
        public string BloggerName { get; set; } = "";
        [JsonPropertyName("postdate")]
        public string PostDate { get; set; } = "";
    }

    // Gemini enrichment response
    public class GeminiRestaurantInfo
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";
        [JsonPropertyName("description")]
        public string Description { get; set; } = "";
        [JsonPropertyName("reviewSummary")]
        public string ReviewSummary { get; set; } = "";
        [JsonPropertyName("businessHours")]
        public string BusinessHours { get; set; } = "";
        [JsonPropertyName("rating")]
        public double Rating { get; set; }
        [JsonPropertyName("menuItems")]
        public List<MenuItem> MenuItems { get; set; } = new();
    }
}
