using System;
using System.Collections.Generic;
using Tizen.Applications;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;
using RestaurantFinder.Pages;
using RestaurantFinder.Models;

namespace RestaurantFinder
{
    public class App : NUIApplication
    {
        private const string TAG = "RestaurantFinder";
        private View _rootView;
        private View _currentPage;
        private string _location = "강남";
        private string _foodKeyword = "맛집";

        protected override void OnCreate()
        {
            base.OnCreate();
            Tizen.Log.Info(TAG, "OnCreate called");

            var win = Window.Instance;
            win.BackgroundColor = Utils.AppColors.Slate900;
            win.KeyEvent += OnKeyEvent;

            FocusManager.Instance.EnableDefaultAlgorithm(true);
            FocusManager.Instance.FocusIndicator = new View { Opacity = 0 };

            _rootView = new View
            {
                Size = new Size(1920, 1080),
                Layout = new AbsoluteLayout()
            };
            win.Add(_rootView);

            NavigateTo(PageType.Discovery);
        }

        protected override void OnAppControlReceived(AppControlReceivedEventArgs e)
        {
            base.OnAppControlReceived(e);
            Tizen.Log.Info(TAG, "OnAppControlReceived called");
            ParseAppControl(e.ReceivedAppControl);
            NavigateTo(PageType.Discovery);
        }

        private void ParseAppControl(AppControl appControl)
        {
            try
            {
                var extraData = appControl.ExtraData;
                Tizen.Log.Info(TAG, "Parsing AppControl extra data");

                IEnumerable<string> keys = null;
                try { keys = extraData.GetKeys(); } catch (Exception) { }

                if (keys != null)
                {
                    foreach (var key in keys)
                    {
                        try
                        {
                            extraData.TryGet(key, out string val);
                            Tizen.Log.Info(TAG, $"  ExtraData key={key}, value={val}");
                        }
                        catch (Exception) { }
                    }
                }

                if (extraData.TryGet("location", out string location) && !string.IsNullOrEmpty(location))
                {
                    _location = location;
                    Tizen.Log.Info(TAG, $"Location set to: {_location}");
                }

                if (extraData.TryGet("food_keyword", out string foodKeyword) && !string.IsNullOrEmpty(foodKeyword))
                {
                    _foodKeyword = foodKeyword;
                    Tizen.Log.Info(TAG, $"Food keyword set to: {_foodKeyword}");
                }

                if (extraData.TryGet("gemini_api_key", out string apiKey) && !string.IsNullOrEmpty(apiKey))
                {
                    Services.ApiConfig.SetGeminiApiKey(apiKey);
                    Tizen.Log.Info(TAG, "Gemini API key received");
                }

                Tizen.Log.Info(TAG, $"Final search: {_location} {_foodKeyword}");
            }
            catch (Exception ex)
            {
                Tizen.Log.Error(TAG, $"ParseAppControl error: {ex.Message}");
            }
        }

        public enum PageType
        {
            Discovery,
            Reservation
        }

        public string Location => _location;
        public string FoodKeyword => _foodKeyword;

        // Shared state
        public Restaurant SelectedRestaurant { get; set; }
        public ReservationData ReservationInfo { get; set; } = new();

        public void NavigateTo(PageType page)
        {
            Tizen.Log.Info(TAG, $"NavigateTo: {page}, location={_location}, keyword={_foodKeyword}");

            if (_currentPage != null)
            {
                _rootView.Remove(_currentPage);
                _currentPage.Dispose();
                _currentPage = null;
            }

            View newPage = page switch
            {
                PageType.Discovery => new DiscoveryPage(this),
                PageType.Reservation => new ReservationPage(this),
                _ => new DiscoveryPage(this)
            };

            newPage.Size = new Size(1920, 1080);
            _currentPage = newPage;
            _rootView.Add(_currentPage);
        }

        public void GoBack()
        {
            if (_currentPage is ReservationPage)
                NavigateTo(PageType.Discovery);
        }

        private void OnKeyEvent(object sender, Window.KeyEventArgs e)
        {
            if (e.Key.State != Key.StateType.Down) return;

            if (e.Key.KeyPressedName == "Escape" || e.Key.KeyPressedName == "XF86Back")
            {
                if (_currentPage is DiscoveryPage)
                    Exit();
                else
                    GoBack();
            }
        }
    }
}
