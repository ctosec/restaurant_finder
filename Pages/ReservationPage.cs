using System;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;
using RestaurantFinder.Components;
using RestaurantFinder.Models;
using RestaurantFinder.Utils;

namespace RestaurantFinder.Pages
{
    /// <summary>
    /// TV Remote-friendly reservation page with spinner selectors for date, time, and guest count.
    /// </summary>
    public class ReservationPage : View
    {
        private readonly App _app;
        private readonly Restaurant _restaurant;

        // Spinner state
        private DateTime _selectedDate;
        private int _selectedTimeMinutes; // minutes since midnight
        private int _selectedGuestCount;

        private readonly DateTime _minDate;
        private readonly DateTime _maxDate;
        private const int MinTimeMinutes = 11 * 60;  // 11:00
        private const int MaxTimeMinutes = 22 * 60;  // 22:00

        // Spinner UI references
        private TextLabel _dateValueLabel;
        private TextLabel _timeValueLabel;
        private TextLabel _guestValueLabel;

        // Action buttons
        private FocusableButton _backButton;
        private FocusableButton _confirmButton;
        private bool _isConfirmed = false;

        // Confirmation overlay
        private View _confirmationOverlay;

        public ReservationPage(App app)
        {
            _app = app;
            _restaurant = app.SelectedRestaurant;
            BackgroundColor = AppColors.Transparent;
            Layout = new AbsoluteLayout();

            // Initialize spinner state
            _minDate = DateTime.Today;
            _maxDate = DateTime.Today.AddDays(30);
            _selectedDate = DateTime.Today.AddDays(1);
            _selectedTimeMinutes = 18 * 60; // 18:00
            _selectedGuestCount = 2;

            // Gradient background
            var bg = GradientBackground.Create(GradientType.Reservation);
            Add(bg);

            // Main layout container
            var main = new View
            {
                Size = new Size(1920, 1080),
                Padding = new Extents(60, 60, 40, 30),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Vertical,
                }
            };

            // Header
            main.Add(CreateHeader());

            // Content area: Left (restaurant info) + Right (spinners)
            var contentArea = new View
            {
                Size = new Size(1800, 780),
                Margin = new Extents(0, 0, 16, 0),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Horizontal,
                    CellPadding = new Size2D(40, 0),
                }
            };

            contentArea.Add(CreateLeftPanel());
            contentArea.Add(CreateRightPanel());
            main.Add(contentArea);

            // Bottom bar
            main.Add(CreateBottomBar());

            Add(main);

            // Set initial focus to the date spinner
            var focusTimer = new Timer(200);
            focusTimer.Tick += (s, e) =>
            {
                if (_dateSpinnerView != null)
                    FocusManager.Instance.SetCurrentFocusView(_dateSpinnerView);
                focusTimer.Stop();
                focusTimer.Dispose();
                return false;
            };
            focusTimer.Start();
        }

        // ─── HEADER ─────────────────────────────────────────────────────

        private View CreateHeader()
        {
            var header = new View
            {
                Size = new Size(1800, 80),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Vertical,
                }
            };

            header.Add(new TextLabel
            {
                Text = "예약하기",
                TextColor = AppColors.White,
                PixelSize = 36f,
                FontFamily = "SamsungOneUI",
                Size = new Size(1800, 48),
            });

            header.Add(new TextLabel
            {
                Text = _restaurant?.Name ?? "",
                TextColor = AppColors.Purple400,
                PixelSize = 18f,
                FontFamily = "SamsungOneUI",
                Size = new Size(1800, 26),
                Margin = new Extents(0, 0, 2, 0),
            });

            return header;
        }

        // ─── LEFT PANEL: Restaurant Image + Info ────────────────────────

        private View CreateLeftPanel()
        {
            var panel = new View
            {
                Size = new Size(500, 780),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Vertical,
                    CellPadding = new Size2D(0, 8),
                }
            };

            // Restaurant image
            var img = new ImageView
            {
                Size = new Size(500, 280),
                CornerRadius = 12f,
                DesiredWidth = 500,
                DesiredHeight = 280,
                ClippingMode = ClippingModeType.ClipToBoundingBox,
            };
            if (_restaurant != null && !string.IsNullOrEmpty(_restaurant.ImageUrl))
                img.ResourceUrl = _restaurant.ImageUrl;
            else
                img.BackgroundColor = AppColors.Slate800;
            panel.Add(img);

            // Restaurant name
            panel.Add(new TextLabel
            {
                Text = _restaurant?.Name ?? "",
                TextColor = AppColors.White,
                PixelSize = 24f,
                FontFamily = "SamsungOneUI",
                Size = new Size(500, 34),
                Margin = new Extents(0, 0, 4, 0),
            });

            // Category + Rating row
            var catRatingRow = new View
            {
                Size = new Size(500, 24),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Horizontal,
                    CellPadding = new Size2D(16, 0),
                }
            };
            catRatingRow.Add(new TextLabel
            {
                Text = _restaurant?.Category ?? "",
                TextColor = AppColors.Orange300,
                PixelSize = 15f,
                Size = new Size(300, 24),
            });
            if (_restaurant != null && _restaurant.Rating > 0)
            {
                catRatingRow.Add(new TextLabel
                {
                    Text = $"\u2605 {_restaurant.Rating:F1}",
                    TextColor = AppColors.Yellow400,
                    PixelSize = 15f,
                    Size = new Size(100, 24),
                });
            }
            panel.Add(catRatingRow);

            // Address
            panel.Add(new TextLabel
            {
                Text = $"\ud83d\udccd {_restaurant?.RoadAddress ?? _restaurant?.Address ?? ""}",
                TextColor = AppColors.Gray400,
                PixelSize = 14f,
                Size = new Size(500, 22),
                Ellipsis = true,
            });

            // Phone + Hours
            var contactRow = new View
            {
                Size = new Size(500, 22),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Horizontal,
                    CellPadding = new Size2D(20, 0),
                }
            };
            if (_restaurant != null && !string.IsNullOrEmpty(_restaurant.Telephone))
            {
                contactRow.Add(new TextLabel
                {
                    Text = $"\ud83d\udcde {_restaurant.Telephone}",
                    TextColor = AppColors.Gray400,
                    PixelSize = 13f,
                    Size = new Size(200, 22),
                });
            }
            if (_restaurant != null && !string.IsNullOrEmpty(_restaurant.BusinessHours))
            {
                contactRow.Add(new TextLabel
                {
                    Text = $"\ud83d\udd50 {_restaurant.BusinessHours}",
                    TextColor = AppColors.Gray400,
                    PixelSize = 13f,
                    Size = new Size(260, 22),
                    Ellipsis = true,
                });
            }
            panel.Add(contactRow);

            // Menu keyword
            panel.Add(new TextLabel
            {
                Text = $"주문 메뉴: {_app.FoodKeyword}",
                TextColor = AppColors.Orange400,
                PixelSize = 16f,
                FontFamily = "SamsungOneUI",
                Size = new Size(500, 26),
                Margin = new Extents(0, 0, 8, 0),
            });

            return panel;
        }

        // ─── RIGHT PANEL: Spinner Selectors ─────────────────────────────

        private View _dateSpinnerView;
        private View _timeSpinnerView;
        private View _guestSpinnerView;

        private View CreateRightPanel()
        {
            var panel = new View
            {
                Size = new Size(1200, 780),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    CellPadding = new Size2D(40, 0),
                }
            };

            _dateSpinnerView = CreateSpinnerSelector(
                "날짜",
                () => _selectedDate.ToString("yyyy-MM-dd"),
                OnDateUp,
                OnDateDown,
                out _dateValueLabel
            );

            _timeSpinnerView = CreateSpinnerSelector(
                "시간",
                () => FormatTime(_selectedTimeMinutes),
                OnTimeUp,
                OnTimeDown,
                out _timeValueLabel
            );

            _guestSpinnerView = CreateSpinnerSelector(
                "인원",
                () => $"{_selectedGuestCount}명",
                OnGuestUp,
                OnGuestDown,
                out _guestValueLabel
            );

            panel.Add(_dateSpinnerView);
            panel.Add(_timeSpinnerView);
            panel.Add(_guestSpinnerView);

            return panel;
        }

        private View CreateSpinnerSelector(string label, Func<string> getValueText,
            Action onUp, Action onDown, out TextLabel valueLabel)
        {
            var container = new View
            {
                Focusable = true,
                FocusableInTouch = true,
                Size = new Size(350, 300),
                CornerRadius = 16f,
                BackgroundColor = AppColors.White05,
                BorderlineWidth = 2f,
                BorderlineColor = AppColors.White10,
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Vertical,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    CellPadding = new Size2D(0, 12),
                }
            };

            // Label at top
            container.Add(new TextLabel
            {
                Text = label,
                TextColor = AppColors.Purple400,
                PixelSize = 18f,
                FontFamily = "SamsungOneUI",
                HorizontalAlignment = HorizontalAlignment.Center,
                Size = new Size(300, 28),
            });

            // Up arrow
            container.Add(new TextLabel
            {
                Text = "\u25b2",
                TextColor = AppColors.White50,
                PixelSize = 28f,
                HorizontalAlignment = HorizontalAlignment.Center,
                Size = new Size(300, 36),
            });

            // Value text
            valueLabel = new TextLabel
            {
                Text = getValueText(),
                TextColor = AppColors.White,
                PixelSize = 32f,
                FontFamily = "SamsungOneUI",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Size = new Size(300, 48),
            };
            container.Add(valueLabel);

            // Down arrow
            container.Add(new TextLabel
            {
                Text = "\u25bc",
                TextColor = AppColors.White50,
                PixelSize = 28f,
                HorizontalAlignment = HorizontalAlignment.Center,
                Size = new Size(300, 36),
            });

            // Capture callbacks for key handling
            Action upAction = onUp;
            Action downAction = onDown;
            Func<string> getValue = getValueText;
            TextLabel valRef = valueLabel;

            // Focus visual feedback
            container.FocusGained += (s, e) =>
            {
                container.BorderlineWidth = 3f;
                container.BorderlineColor = AppColors.Orange400;
                container.BorderlineOffset = 1f;
            };
            container.FocusLost += (s, e) =>
            {
                container.BorderlineWidth = 2f;
                container.BorderlineColor = AppColors.White10;
                container.BorderlineOffset = 0f;
            };

            // Key event handler for up/down arrows
            container.KeyEvent += (sender, e) =>
            {
                if (e.Key.State != Key.StateType.Down) return false;

                if (e.Key.KeyPressedName == "Up")
                {
                    upAction();
                    valRef.Text = getValue();
                    return true;
                }
                else if (e.Key.KeyPressedName == "Down")
                {
                    downAction();
                    valRef.Text = getValue();
                    return true;
                }
                else if (e.Key.KeyPressedName == "Return" || e.Key.KeyPressedName == "Enter")
                {
                    OnConfirmClicked();
                    return true;
                }

                return false;
            };

            return container;
        }

        // ─── SPINNER VALUE CHANGE CALLBACKS ─────────────────────────────

        private void OnDateUp()
        {
            if (_selectedDate < _maxDate)
                _selectedDate = _selectedDate.AddDays(1);
        }

        private void OnDateDown()
        {
            if (_selectedDate > _minDate)
                _selectedDate = _selectedDate.AddDays(-1);
        }

        private void OnTimeUp()
        {
            if (_selectedTimeMinutes + 30 <= MaxTimeMinutes)
                _selectedTimeMinutes += 30;
        }

        private void OnTimeDown()
        {
            if (_selectedTimeMinutes - 30 >= MinTimeMinutes)
                _selectedTimeMinutes -= 30;
        }

        private void OnGuestUp()
        {
            if (_selectedGuestCount < 10)
                _selectedGuestCount++;
        }

        private void OnGuestDown()
        {
            if (_selectedGuestCount > 1)
                _selectedGuestCount--;
        }

        private string FormatTime(int totalMinutes)
        {
            int hours = totalMinutes / 60;
            int mins = totalMinutes % 60;
            return $"{hours:D2}:{mins:D2}";
        }

        // ─── BOTTOM BAR ─────────────────────────────────────────────────

        private View CreateBottomBar()
        {
            var bar = new View
            {
                Size = new Size(1800, 64),
                Margin = new Extents(0, 0, 8, 0),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center,
                }
            };

            // Back button
            _backButton = new FocusableButton("\u25c0 이전", 160, 48,
                AppColors.White10, AppColors.White, AppColors.White50, 16f, 9999f);
            _backButton.Clicked += () => _app.NavigateTo(App.PageType.Discovery);
            bar.Add(_backButton);

            // Center hint text
            var hintSpacer = new View
            {
                Size = new Size(1800 - 160 - 260, 64),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                }
            };
            hintSpacer.Add(new TextLabel
            {
                Text = "\u25b2\u25bc 값 변경  |  Enter 예약 확정",
                TextColor = AppColors.White50,
                PixelSize = 15f,
                FontFamily = "SamsungOneUI",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Size = new Size(500, 48),
            });
            bar.Add(hintSpacer);

            // Confirm button
            _confirmButton = new FocusableButton(
                "예약 확정  \u2713",
                260, 48,
                fontSize: 18f,
                focusBorderColor: AppColors.Emerald400,
                cornerRadius: 9999f
            );
            _confirmButton.SetGradientBackground(AppColors.Emerald500, AppColors.Emerald400);
            _confirmButton.Clicked += OnConfirmClicked;
            bar.Add(_confirmButton);

            return bar;
        }

        // ─── CONFIRM LOGIC ──────────────────────────────────────────────

        private void OnConfirmClicked()
        {
            if (_isConfirmed) return;

            // Build reservation data from spinners
            _app.ReservationInfo = new ReservationData
            {
                Name = "TV 시청자",
                Phone = "",
                Date = _selectedDate.ToString("yyyy-MM-dd"),
                Time = FormatTime(_selectedTimeMinutes),
                GuestCount = _selectedGuestCount,
                SpecialRequest = "",
            };

            _isConfirmed = true;
            _confirmButton.Disabled = true;

            ShowConfirmationOverlay();
        }

        private void ShowConfirmationOverlay()
        {
            var reservationNo = $"RF-{DateTime.Now:yyyyMMddHHmm}-{new Random().Next(100, 999)}";

            // Full-screen semi-transparent overlay
            _confirmationOverlay = new View
            {
                Size = new Size(1920, 1080),
                Position = new Position(0, 0),
                BackgroundColor = new Color(0f, 0f, 0f, 0.7f),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Vertical,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    CellPadding = new Size2D(0, 16),
                }
            };

            // Card container
            var card = new View
            {
                Size = new Size(600, 400),
                CornerRadius = 20f,
                BackgroundColor = AppColors.Slate800,
                BorderlineWidth = 2f,
                BorderlineColor = AppColors.Emerald400,
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Vertical,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    CellPadding = new Size2D(0, 12),
                },
                Padding = new Extents(32, 32, 32, 32),
            };

            // Success message
            card.Add(new TextLabel
            {
                Text = "\u2705 예약이 확정되었습니다!",
                TextColor = AppColors.Emerald400,
                PixelSize = 28f,
                FontFamily = "SamsungOneUI",
                HorizontalAlignment = HorizontalAlignment.Center,
                Size = new Size(536, 40),
            });

            // Divider
            card.Add(new View
            {
                Size = new Size(480, 1),
                BackgroundColor = AppColors.White10,
                Margin = new Extents(0, 0, 4, 4),
            });

            // Reservation details
            var r = _app.ReservationInfo;
            AddOverlayRow(card, "레스토랑", _restaurant?.Name ?? "");
            AddOverlayRow(card, "날짜", r.Date);
            AddOverlayRow(card, "시간", r.Time);
            AddOverlayRow(card, "인원", $"{r.GuestCount}명");
            AddOverlayRow(card, "메뉴", _app.FoodKeyword);

            // Reservation number
            card.Add(new TextLabel
            {
                Text = $"예약번호: {reservationNo}",
                TextColor = AppColors.Orange400,
                PixelSize = 16f,
                FontFamily = "SamsungOneUI",
                HorizontalAlignment = HorizontalAlignment.Center,
                Size = new Size(536, 28),
                Margin = new Extents(0, 0, 8, 0),
            });

            _confirmationOverlay.Add(card);
            Add(_confirmationOverlay);
        }

        private void AddOverlayRow(View parent, string label, string value)
        {
            var row = new View
            {
                Size = new Size(480, 28),
                Layout = new LinearLayout
                {
                    LinearOrientation = LinearLayout.Orientation.Horizontal,
                }
            };
            row.Add(new TextLabel
            {
                Text = label,
                TextColor = AppColors.Indigo300,
                PixelSize = 15f,
                Size = new Size(120, 28),
            });
            row.Add(new TextLabel
            {
                Text = value,
                TextColor = AppColors.White,
                PixelSize = 15f,
                Ellipsis = true,
                Size = new Size(360, 28),
            });
            parent.Add(row);
        }
    }
}
