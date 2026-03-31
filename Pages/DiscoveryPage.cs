using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;
using RestaurantFinder.Components;
using RestaurantFinder.Models;
using RestaurantFinder.Services;
using RestaurantFinder.Utils;

namespace RestaurantFinder.Pages
{
    /// <summary>
    /// Page 1: Restaurant discovery - full-width card layout with 5 cards.
    /// Press Down on a focused card to navigate to the Reservation page.
    /// </summary>
    public class DiscoveryPage : View
    {
        private readonly App _app;
        private View _cardsContainer;
        private LoadingSpinner _spinner;
        private List<RestaurantCard> _cards = new();
        private List<Restaurant> _restaurants = new();

        public DiscoveryPage(App app)
        {
            _app = app;
            BackgroundColor = AppColors.Transparent;
            Layout = new AbsoluteLayout();

            // Gradient background
            var bg = GradientBackground.Create(GradientType.Discovery);
            Add(bg);

            // Main content
            var main = new View
            {
                Size = new Size(1920, 1080),
                Padding = new Extents(60, 60, 50, 40),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Vertical,
                }
            };

            // Header
            main.Add(new TextLabel
            {
                Text = $"\ud83c\udf74 {app.Location} {app.FoodKeyword}",
                TextColor = AppColors.White,
                PixelSize = 42f,
                FontFamily = "SamsungOneUI",
                Size = new Size(1800, 56),
                Margin = new Extents(0, 0, 0, 8),
            });
            main.Add(new TextLabel
            {
                Text = "\ud3c9\uac00 \uc0c1\uc704 5\uac1c \uc74c\uc2dd\uc810\uc744 \ud655\uc778\ud574\ubcf4\uc138\uc694",
                TextColor = AppColors.Orange200,
                PixelSize = 20f,
                FontFamily = "SamsungOneUI",
                Size = new Size(1800, 28),
                Margin = new Extents(0, 0, 0, 20),
            });

            // Cards container - full width, 5 cards x 340px + 4 gaps x 16px = 1764px
            _cardsContainer = new View
            {
                Size = new Size(1800, 880),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Top,
                    CellPadding = new Size2D(16, 0)
                }
            };
            main.Add(_cardsContainer);

            // Bottom hint text - right aligned
            var hintRow = new View
            {
                Size = new Size(1800, 40),
                Margin = new Extents(0, 0, 4, 0),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.End,
                    VerticalAlignment = VerticalAlignment.Center,
                }
            };
            hintRow.Add(new TextLabel
            {
                Text = "\u25c0 \u25b6 \uc120\ud0dd  |  \u25bc \uc608\uc57d\ud558\uae30",
                TextColor = AppColors.White50,
                PixelSize = 18f,
                FontFamily = "SamsungOneUI",
                HorizontalAlignment = HorizontalAlignment.End,
                VerticalAlignment = VerticalAlignment.Center,
                Size = new Size(400, 40),
            });
            main.Add(hintRow);

            Add(main);

            ShowLoading();
            _ = LoadDataAsync();
        }

        private void ShowLoading()
        {
            _spinner = new LoadingSpinner("\uc74c\uc2dd\uc810 \uc815\ubcf4\ub97c \ubd88\ub7ec\uc624\ub294 \uc911...");
            _spinner.Size = new Size(1800, 880);
            _cardsContainer.Add(_spinner);
        }

        private async Task LoadDataAsync()
        {
            try
            {
                _restaurants = await RestaurantService.GetRestaurants(_app.Location, _app.FoodKeyword);
                ShowRestaurants();
            }
            catch (Exception)
            {
                ShowRestaurants();
            }
        }

        private void ShowRestaurants()
        {
            if (_spinner != null)
            {
                _spinner.Stop();
                _cardsContainer.Remove(_spinner);
                _spinner.Dispose();
                _spinner = null;
            }

            if (_restaurants.Count == 0)
            {
                _cardsContainer.Add(new TextLabel
                {
                    Text = "\uc74c\uc2dd\uc810 \uc815\ubcf4\ub97c \ubd88\ub7ec\uc62c \uc218 \uc5c6\uc2b5\ub2c8\ub2e4",
                    TextColor = AppColors.Orange300,
                    PixelSize = 20f,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Size = new Size(1800, 880),
                });
                return;
            }

            for (int i = 0; i < Math.Min(_restaurants.Count, 5); i++)
            {
                var r = _restaurants[i];
                var card = new RestaurantCard(r, false, i);

                card.Selected += (restaurant) =>
                {
                    _app.SelectedRestaurant = restaurant;
                };

                card.KeyEvent += (sender, e) =>
                {
                    if (e.Key.State == Key.StateType.Down && e.Key.KeyPressedName == "Down")
                    {
                        _app.SelectedRestaurant = r;
                        _app.NavigateTo(App.PageType.Reservation);
                        return true;
                    }
                    return false;
                };

                _cards.Add(card);
                _cardsContainer.Add(card);
            }

            // Focus first card
            if (_cards.Count > 0)
            {
                var timer = new Timer(200);
                timer.Tick += (s, e) =>
                {
                    FocusManager.Instance.SetCurrentFocusView(_cards[0]);
                    timer.Stop();
                    timer.Dispose();
                    return false;
                };
                timer.Start();
            }
        }
    }
}
