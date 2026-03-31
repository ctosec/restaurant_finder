using System;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;
using RestaurantFinder.Models;

namespace RestaurantFinder.Components
{
    public class RestaurantCard : View
    {
        private readonly View _cardView;
        private Animation _scaleAnim;

        public event Action<Restaurant> Selected;
        public Restaurant Data { get; }

        public RestaurantCard(Restaurant restaurant, bool isSelected, int index)
        {
            Data = restaurant;
            Focusable = true;
            Size = new Size(340, 560);

            _cardView = new View
            {
                Size = new Size(340, 560),
                CornerRadius = 16f,
                BackgroundColor = isSelected ? Utils.AppColors.White20 : Utils.AppColors.White05,
                BorderlineWidth = isSelected ? 2f : 1f,
                BorderlineColor = isSelected ? Utils.AppColors.Orange400 : Utils.AppColors.White10,
                ClippingMode = ClippingModeType.ClipToBoundingBox,
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Vertical,
                }
            };

            // Image area
            var imageView = new ImageView
            {
                Size = new Size(340, 240),
                DesiredWidth = 340,
                DesiredHeight = 240,
            };
            if (!string.IsNullOrEmpty(restaurant.ImageUrl))
            {
                imageView.ResourceUrl = restaurant.ImageUrl;
            }
            else
            {
                imageView.BackgroundColor = Utils.AppColors.Slate800;
            }
            _cardView.Add(imageView);

            // Content area
            var content = new View
            {
                Size = new Size(340, 320),
                Padding = new Extents(16, 16, 12, 12),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Vertical,
                    CellPadding = new Size2D(0, 6)
                }
            };

            // Name
            content.Add(new TextLabel
            {
                Text = CleanHtml(restaurant.Name),
                TextColor = Utils.AppColors.White,
                PixelSize = 20f,
                FontFamily = "SamsungOneUI",
                Ellipsis = true,
                Size = new Size(308, 28),
            });

            // Category
            content.Add(new TextLabel
            {
                Text = restaurant.Category,
                TextColor = Utils.AppColors.Orange300,
                PixelSize = 13f,
                FontFamily = "SamsungOneUI",
                Ellipsis = true,
                Size = new Size(308, 18),
            });

            // Rating stars
            if (restaurant.Rating > 0)
            {
                var ratingRow = new View
                {
                    Size = new Size(308, 22),
                    Layout = new LinearLayout
                    {
                        LinearOrientation = LinearLayout.Orientation.Horizontal,
                        VerticalAlignment = VerticalAlignment.Center,
                        CellPadding = new Size2D(4, 0)
                    }
                };

                string stars = GetStars(restaurant.Rating);
                ratingRow.Add(new TextLabel
                {
                    Text = stars,
                    TextColor = Utils.AppColors.Yellow400,
                    PixelSize = 14f,
                    Size = new Size(100, 22),
                });
                ratingRow.Add(new TextLabel
                {
                    Text = restaurant.Rating.ToString("F1"),
                    TextColor = Utils.AppColors.White50,
                    PixelSize = 13f,
                    Size = new Size(40, 22),
                });
                content.Add(ratingRow);
            }

            // Address
            content.Add(new TextLabel
            {
                Text = !string.IsNullOrEmpty(restaurant.RoadAddress) ? restaurant.RoadAddress : restaurant.Address,
                TextColor = Utils.AppColors.Gray400,
                PixelSize = 12f,
                FontFamily = "SamsungOneUI",
                Ellipsis = true,
                Size = new Size(308, 18),
            });

            // Representative menu (first item)
            if (restaurant.MenuItems.Count > 0)
            {
                var menu = restaurant.MenuItems[0];
                var menuRow = new View
                {
                    Size = new Size(308, 24),
                    Margin = new Extents(0, 0, 4, 0),
                    Layout = new LinearLayout
                    {
                        LinearOrientation = LinearLayout.Orientation.Horizontal,
                        VerticalAlignment = VerticalAlignment.Center,
                    }
                };
                menuRow.Add(new TextLabel
                {
                    Text = $"\u2022 {menu.Name}",
                    TextColor = Utils.AppColors.Orange200,
                    PixelSize = 13f,
                    Ellipsis = true,
                    Size = new Size(200, 24),
                });
                if (!string.IsNullOrEmpty(menu.Price))
                {
                    menuRow.Add(new TextLabel
                    {
                        Text = menu.Price,
                        TextColor = Utils.AppColors.White50,
                        PixelSize = 12f,
                        HorizontalAlignment = HorizontalAlignment.End,
                        Size = new Size(108, 24),
                    });
                }
                content.Add(menuRow);
            }

            // Description preview
            if (!string.IsNullOrEmpty(restaurant.Description))
            {
                content.Add(new TextLabel
                {
                    Text = restaurant.Description,
                    TextColor = Utils.AppColors.Gray400,
                    PixelSize = 12f,
                    FontFamily = "SamsungOneUI",
                    MultiLine = true,
                    Ellipsis = true,
                    Size = new Size(308, 80),
                });
            }

            _cardView.Add(content);
            Add(_cardView);

            FocusGained += OnFocusGained;
            FocusLost += OnFocusLost;
            KeyEvent += OnKeyEvent;
        }

        private static string GetStars(double rating)
        {
            int full = (int)rating;
            bool half = (rating - full) >= 0.5;
            string s = new string('\u2605', full);
            if (half) s += "\u2606";
            return s;
        }

        private static string CleanHtml(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return System.Text.RegularExpressions.Regex.Replace(text, "<.*?>", "");
        }

        private void AnimateScale(Vector3 target)
        {
            _scaleAnim?.Stop();
            _scaleAnim?.Dispose();
            _scaleAnim = new Animation(100);
            _scaleAnim.AnimateTo(this, "Scale", target);
            _scaleAnim.Play();
        }

        private void OnFocusGained(object sender, EventArgs e)
        {
            AnimateScale(new Vector3(1.05f, 1.05f, 1f));
            _cardView.BorderlineWidth = 2f;
            _cardView.BorderlineColor = Utils.AppColors.Orange400;
            Selected?.Invoke(Data);
        }

        private void OnFocusLost(object sender, EventArgs e)
        {
            AnimateScale(new Vector3(1f, 1f, 1f));
            _cardView.BorderlineWidth = 1f;
            _cardView.BorderlineColor = Utils.AppColors.White10;
        }

        private bool OnKeyEvent(object sender, KeyEventArgs e)
        {
            if (e.Key.State == Key.StateType.Down &&
                (e.Key.KeyPressedName == "Return" || e.Key.KeyPressedName == "Enter"))
            {
                Selected?.Invoke(Data);
                return true;
            }
            return false;
        }
    }
}
