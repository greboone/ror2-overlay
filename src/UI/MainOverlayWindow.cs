using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RoR2Companion.Data;
using RoR2Companion.Engine;
using RoR2Companion.LiveSync;

namespace RoR2Companion.UI
{
    public class MainOverlayWindow : Window
    {
        private readonly Border _rootBorder;
        private readonly ComboBox _survivorCombo;
        private readonly Border _liveMatchStrip;
        private readonly TextBlock _liveMatchLevelText;
        private readonly TextBlock _liveMatchStageText;
        private readonly TextBlock _liveMatchDronesText;
        private readonly TextBlock _liveMatchTimerText;

        private readonly Button _modeBtnMiniHud;
        private readonly Button _modeBtnOnDemand;
        private readonly Button _modeBtnSecondMon;
        private readonly Button _hideOrMinBtn;
        private readonly Border _syncBadgeBorder;
        private readonly TextBlock _syncBadgeText;
        private readonly Button _scanNowBtn;

        // Quick-add & inventory
        private readonly TextBox _quickSearchBox;
        private readonly TextBlock _quickSearchPlaceholder;
        private readonly WrapPanel _quickMatchesPanel;
        private readonly WrapPanel _inventoryPanel;
        private readonly TextBlock _inventoryCountLabel;

        // Top-level Blitz navigation + lazy dirty tracking (prevents UI stutter!)
        private readonly List<Button> _navButtons = new List<Button>();
        private readonly List<ScrollViewer> _navViews = new List<ScrollViewer>();
        private readonly bool[] _navDirty = new bool[] { true, true, true, true };
        private int _activeNavIndex;

        private readonly StackPanel _blitzOverviewContent;
        private readonly StackPanel _liveDecisionsContent;
        private readonly StackPanel _catalogContent;
        private readonly StackPanel _settingsContent;

        // Sub-selection state inside Blitz Overview
        private int _selectedPlaystyleIndex; // 0 = Meta Core, 1 = Eclipse/Sobrevivencia, 2 = Endgame Void/Hallowed
        private int _sidebarSegmentIndex;    // 0 = Best (Build), 1 = Ao Vivo (Stats/Chao), 2 = Scrap/Bazaar

        // Catalog & comparator state
        private ItemRarity? _catalogRarityFilter;
        private string _catalogSearchText;
        private bool _catalogSortByTier;
        private List<ItemInfo> _currentQuickMatches = new List<ItemInfo>();
        private List<string> _manualCompareIds = new List<string>();

        // Live data state
        private RunState _run;
        private AppSettings _settings;
        private SurvivorInfo _survivor;
        private CalculatedStats _stats;
        private DecisionReport _report;
        private LiveSyncStatus _syncStatus;
        private ActiveSelectionState _liveSelection;
        private List<WorldLootItem> _liveGroundItems = new List<WorldLootItem>();
        private bool _isSuppressingEvents;
        private bool _timerRunning;

        public event Action RunStateChanged;
        public event Action<DisplayMode> DisplayModeChanged;
        public event Action<SyncMode> SyncModeChanged;
        public event Action RequestScanNow;
        public event Action SettingsChanged;
        public event Action RequestHide;
        public event Action RequestExit;
        public event Action RequestToggleMiniHudLock;
        public event Action NewRunRequested;

        public MainOverlayWindow(RunState run, AppSettings settings)
        {
            _run = run;
            _settings = settings;
            _activeNavIndex = 0;
            _selectedPlaystyleIndex = 0;
            _sidebarSegmentIndex = 0;
            _catalogRarityFilter = null;
            _catalogSearchText = "";
            _catalogSortByTier = true;

            Title = "RoR2 Companion — Blitz Layout";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Width = 1080;
            Height = 760;
            MinWidth = 840;
            MinHeight = 580;
            ResizeMode = ResizeMode.CanResizeWithGrip;

            _rootBorder = new Border
            {
                Background = Theme.BgDeep,
                BorderBrush = Theme.BorderBright,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12)
            };

            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Top bar
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Quick search + live bag
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 2: Blitz canvas

            // ================= ROW 0: BLITZ TOP BAR =================
            Border topBar = new Border
            {
                Background = Theme.BgPanel,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 8)
            };
            topBar.MouseLeftButtonDown += OnHeaderDrag;

            Grid topGrid = new Grid();
            topGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            topGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Line 1: Brand + Live Pill + Main Nav + Display Modes + Close
            DockPanel line1 = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 7) };

            StackPanel brandLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            ImageSource appIconImg = TryLoadEmbeddedAppIcon();
            if (appIconImg != null)
            {
                Icon = appIconImg;
                Image brandImg = new Image
                {
                    Source = appIconImg,
                    Width = 24,
                    Height = 24,
                    Margin = new Thickness(0, 0, 7, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                RenderOptions.SetBitmapScalingMode(brandImg, BitmapScalingMode.HighQuality);
                brandLeft.Children.Add(brandImg);
            }
            else
            {
                Border logoDot = new Border
                {
                    Width = 22,
                    Height = 22,
                    CornerRadius = new CornerRadius(5),
                    Background = Theme.AccentTeal,
                    Margin = new Thickness(0, 0, 7, 0),
                    Child = new TextBlock
                    {
                        Text = "⚡",
                        FontSize = 13,
                        FontWeight = FontWeights.ExtraBold,
                        Foreground = Theme.TextDark,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                brandLeft.Children.Add(logoDot);
            }
            brandLeft.Children.Add(Theme.CreateLabel("ROR2", 14, Theme.TextPrimary, FontWeights.ExtraBold));
            TextBlock subBrand = Theme.CreateLabel("COMPANION", 14, Theme.AccentTeal, FontWeights.Light);
            subBrand.Margin = new Thickness(4, 0, 0, 0);
            brandLeft.Children.Add(subBrand);

            _syncBadgeText = new TextBlock
            {
                Text = "● AUTO",
                FontFamily = Theme.MainFont,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.AccentTeal
            };
            _syncBadgeBorder = new Border
            {
                Background = Theme.AccentTealSoft,
                BorderBrush = Theme.AccentTeal,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(10, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = _syncBadgeText
            };
            brandLeft.Children.Add(_syncBadgeBorder);

            // Blitz-style top segmented navigation
            Border navTrack = new Border
            {
                Background = Theme.BgInput,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(2)
            };
            StackPanel navStack = new StackPanel { Orientation = Orientation.Horizontal };
            string[] navTitles = new string[] { "Build & Meta", "Ao Vivo & Decisoes", string.Format("Catalogo ({0})", ItemsCatalog.All.Count), "Config" };
            for (int i = 0; i < navTitles.Length; i++)
            {
                int idx = i;
                Button nb = Theme.CreateButton(navTitles[i], Brushes.Transparent as SolidColorBrush ?? Theme.BgInput, Theme.TextSecondary, 11, new Thickness(10, 4, 10, 4));
                nb.BorderThickness = new Thickness(0);
                nb.Margin = new Thickness(1, 0, 1, 0);
                nb.Click += delegate { SwitchNav(idx); };
                _navButtons.Add(nb);
                navStack.Children.Add(nb);
            }
            navTrack.Child = navStack;
            brandLeft.Children.Add(navTrack);

            DockPanel.SetDock(brandLeft, Dock.Left);
            line1.Children.Add(brandLeft);

            // Right controls: Mode pills + Hide + Close
            StackPanel rightControls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _modeBtnMiniHud = Theme.CreateButton("Mini-HUD", Theme.BgCard, Theme.TextSecondary, 10, new Thickness(7, 3, 7, 3));
            _modeBtnMiniHud.Margin = new Thickness(0, 0, 3, 0);
            _modeBtnMiniHud.Click += delegate { NotifyDisplayMode(DisplayMode.MiniHudAlwaysOn); };

            _modeBtnOnDemand = Theme.CreateButton("Sob Demanda", Theme.BgCard, Theme.TextSecondary, 10, new Thickness(7, 3, 7, 3));
            _modeBtnOnDemand.Margin = new Thickness(0, 0, 3, 0);
            _modeBtnOnDemand.Click += delegate { NotifyDisplayMode(DisplayMode.OnDemandOverlay); };

            _modeBtnSecondMon = Theme.CreateButton("2º Monitor", Theme.BgCard, Theme.TextSecondary, 10, new Thickness(7, 3, 7, 3));
            _modeBtnSecondMon.Margin = new Thickness(0, 0, 8, 0);
            _modeBtnSecondMon.Click += delegate { NotifyDisplayMode(DisplayMode.SecondMonitorWindow); };

            _hideOrMinBtn = Theme.CreateButton("Ocultar", Theme.BgCard, Theme.TextSecondary, 10, new Thickness(8, 3, 8, 3));
            _hideOrMinBtn.Margin = new Thickness(0, 0, 4, 0);
            _hideOrMinBtn.Click += delegate
            {
                if (_settings.Mode == DisplayMode.SecondMonitorWindow) WindowState = WindowState.Minimized;
                else if (RequestHide != null) RequestHide();
            };

            Button exitBtn = Theme.CreateButton("✕", Theme.BrushFromHex("#33F87171"), Theme.AccentRed, 10.5, new Thickness(8, 3, 8, 3));
            exitBtn.Click += delegate { if (RequestExit != null) RequestExit(); };

            rightControls.Children.Add(_modeBtnMiniHud);
            rightControls.Children.Add(_modeBtnOnDemand);
            rightControls.Children.Add(_modeBtnSecondMon);
            rightControls.Children.Add(_hideOrMinBtn);
            rightControls.Children.Add(exitBtn);
            DockPanel.SetDock(rightControls, Dock.Right);
            line1.Children.Add(rightControls);

            Grid.SetRow(line1, 0);
            topGrid.Children.Add(line1);

            // Line 2: Survivor Selector (always available to inspect builds!) + Auto-Hidden Live Match Data Strip
            DockPanel line2 = new DockPanel { LastChildFill = false };

            StackPanel leftSelector = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            leftSelector.Children.Add(WrapField("Sobrevivente:", BuildSurvivorCombo(out _survivorCombo)));

            // Read-only Live Match Telemetry Strip (comes ONLY from game data; auto-hidden when not in a match!)
            StackPanel matchPills = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            matchPills.Children.Add(Theme.CreateLabel("● EM PARTIDA", 9.8, Theme.AccentTeal, FontWeights.ExtraBold));
            matchPills.Children.Add(CreateLiveReadoutChip("NV", out _liveMatchLevelText, Theme.TextPrimary));
            matchPills.Children.Add(CreateLiveReadoutChip("STAGE", out _liveMatchStageText, Theme.AccentGold));
            matchPills.Children.Add(CreateLiveReadoutChip("DRONES", out _liveMatchDronesText, Theme.AccentCyan));
            matchPills.Children.Add(CreateLiveReadoutChip("TEMPO", out _liveMatchTimerText, Theme.AccentTeal));

            _liveMatchStrip = new Border
            {
                Background = Theme.BgCard,
                BorderBrush = Theme.AccentTeal,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 6, 3),
                Margin = new Thickness(6, 0, 0, 0),
                Visibility = Visibility.Collapsed,
                Child = matchPills
            };
            leftSelector.Children.Add(_liveMatchStrip);

            DockPanel.SetDock(leftSelector, Dock.Left);
            line2.Children.Add(leftSelector);

            StackPanel rightActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _scanNowBtn = Theme.CreateButton("Scan OCR (Alt+S)", Theme.BgCard, Theme.AccentCyan, 10.5, new Thickness(8, 3, 8, 3));
            _scanNowBtn.Margin = new Thickness(0, 0, 5, 0);
            _scanNowBtn.Click += delegate { if (RequestScanNow != null) RequestScanNow(); };

            Button newRunBtn = Theme.CreateButton("Limpar Itens", Theme.BrushFromHex("#24F59E0B"), Theme.AccentGold, 10.5, new Thickness(9, 3, 9, 3));
            newRunBtn.ToolTip = "Limpar itens simulados/registrados";
            newRunBtn.Click += delegate { if (NewRunRequested != null) NewRunRequested(); };

            rightActions.Children.Add(_scanNowBtn);
            rightActions.Children.Add(newRunBtn);
            DockPanel.SetDock(rightActions, Dock.Right);
            line2.Children.Add(rightActions);

            Grid.SetRow(line2, 1);
            topGrid.Children.Add(line2);

            topBar.Child = topGrid;
            Grid.SetRow(topBar, 0);
            mainGrid.Children.Add(topBar);

            // ================= ROW 1: COMPACT QUICK-ADD + LIVE BAG STRIP =================
            Border quickStrip = new Border
            {
                Background = Theme.BgPanel,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 8)
            };

            StackPanel qStack = new StackPanel();
            Grid searchGrid = new Grid();
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(360) });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid inputBox = new Grid();
            _quickSearchBox = new TextBox
            {
                Background = Theme.BgInput,
                Foreground = Theme.TextPrimary,
                CaretBrush = Theme.AccentTeal,
                BorderBrush = Theme.BorderBright,
                BorderThickness = new Thickness(1),
                FontFamily = Theme.MainFont,
                FontSize = 11.8,
                Padding = new Thickness(8, 4, 8, 4)
            };
            _quickSearchBox.TextChanged += OnQuickSearchChanged;
            _quickSearchBox.PreviewKeyDown += OnQuickSearchKeyDown;

            _quickSearchPlaceholder = new TextBlock
            {
                Text = "Buscar / adicionar item (ex: gla, atg, band)  [Enter +1]",
                FontFamily = Theme.MainFont,
                FontSize = 11,
                Foreground = Theme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(9, 0, 0, 0),
                IsHitTestVisible = false
            };
            inputBox.Children.Add(_quickSearchBox);
            inputBox.Children.Add(_quickSearchPlaceholder);
            Grid.SetColumn(inputBox, 0);
            searchGrid.Children.Add(inputBox);

            // Active Bag Icons inline (Blitz style compact row)
            ScrollViewer bagScroll = new ScrollViewer
            {
                MaxHeight = 46,
                Margin = new Thickness(10, 0, 8, 0),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            _inventoryPanel = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            bagScroll.Content = _inventoryPanel;
            Grid.SetColumn(bagScroll, 1);
            searchGrid.Children.Add(bagScroll);

            _inventoryCountLabel = Theme.CreateLabel("0 itens", 10.5, Theme.AccentTeal, FontWeights.Bold);
            _inventoryCountLabel.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_inventoryCountLabel, 2);
            searchGrid.Children.Add(_inventoryCountLabel);

            qStack.Children.Add(searchGrid);

            _quickMatchesPanel = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 0), Visibility = Visibility.Collapsed };
            qStack.Children.Add(_quickMatchesPanel);

            quickStrip.Child = qStack;
            Grid.SetRow(quickStrip, 1);
            mainGrid.Children.Add(quickStrip);

            // ================= ROW 2: MAIN BLITZ CONTENT VIEWS =================
            Grid viewHost = new Grid();
            _blitzOverviewContent = CreateNavScrollPanel(viewHost);
            _liveDecisionsContent = CreateNavScrollPanel(viewHost);
            _catalogContent = CreateNavScrollPanel(viewHost);
            _settingsContent = CreateNavScrollPanel(viewHost);

            Grid.SetRow(viewHost, 2);
            mainGrid.Children.Add(viewHost);

            _rootBorder.Child = mainGrid;
            Content = _rootBorder;

            PreviewKeyDown += OnWindowKeyDown;
            SwitchNav(0);
        }

        private StackPanel CreateNavScrollPanel(Grid host)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 4, 8) };
            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = sp,
                Visibility = Visibility.Collapsed
            };
            _navViews.Add(sv);
            host.Children.Add(sv);
            return sp;
        }

        private void SwitchNav(int idx)
        {
            _activeNavIndex = idx;
            for (int i = 0; i < _navButtons.Count; i++)
            {
                bool active = (i == idx);
                // Blitz white active pill style!
                _navButtons[i].Background = active ? Theme.TextPrimary : Theme.BgInput;
                _navButtons[i].Foreground = active ? Theme.TextDark : Theme.TextSecondary;
                _navViews[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            }
            if (_survivor != null && _run != null && idx >= 0 && idx < _navDirty.Length && _navDirty[idx])
            {
                RenderNavByIndex(idx);
            }
        }

        private void RenderNavByIndex(int idx)
        {
            if (idx < 0 || idx >= _navDirty.Length) return;
            _navDirty[idx] = false;
            if (idx == 0) RenderBlitzOverview();
            else if (idx == 1) RenderLiveDecisionsView();
            else if (idx == 2) RenderCatalogView();
            else if (idx == 3) RenderSettingsView();
        }

        private UIElement BuildSurvivorCombo(out ComboBox combo)
        {
            combo = new ComboBox
            {
                Width = 190,
                FontFamily = Theme.MainFont,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(6, 2, 6, 2)
            };
            IList<SurvivorInfo> all = SurvivorsCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                SurvivorInfo s = all[i];
                combo.Items.Add(new ComboBoxItem
                {
                    Content = string.Format("{0}  [{1}]", s.Name, s.GetDlcLabel()),
                    Tag = s.Id,
                    FontFamily = Theme.MainFont,
                    FontSize = 11.5
                });
            }
            combo.SelectionChanged += delegate
            {
                if (_isSuppressingEvents) return;
                ComboBoxItem sel = _survivorCombo.SelectedItem as ComboBoxItem;
                if (sel != null && sel.Tag is string)
                {
                    _run.SelectedSurvivorId = (string)sel.Tag;
                    OnRunModified();
                }
            };
            return combo;
        }

        private StackPanel WrapField(string label, UIElement control)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            TextBlock tb = Theme.CreateLabel(label, 10.5, Theme.TextSecondary, FontWeights.SemiBold);
            tb.VerticalAlignment = VerticalAlignment.Center;
            tb.Margin = new Thickness(0, 0, 5, 0);
            sp.Children.Add(tb);
            sp.Children.Add(control);
            return sp;
        }

        private StackPanel CreateLiveReadoutChip(string label, out TextBlock valueText, SolidColorBrush valBrush)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 2, 0) };
            TextBlock lbl = Theme.CreateLabel(label + " ", 9.5, Theme.TextMuted, FontWeights.Bold);
            lbl.VerticalAlignment = VerticalAlignment.Center;
            valueText = new TextBlock
            {
                Text = "1",
                FontFamily = Theme.MonoFont,
                FontSize = 11.5,
                FontWeight = FontWeights.ExtraBold,
                Foreground = valBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(lbl);
            sp.Children.Add(valueText);
            return sp;
        }

        private static ImageSource TryLoadEmbeddedAppIcon()
        {
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exePath) && System.IO.File.Exists(exePath))
                {
                    using (System.Drawing.Icon ico = System.Drawing.Icon.ExtractAssociatedIcon(exePath))
                    {
                        if (ico != null)
                        {
                            ImageSource src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                                ico.Handle,
                                Int32Rect.Empty,
                                System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                            src.Freeze();
                            return src;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private void OnHeaderDrag(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed && (e.OriginalSource is Border || e.OriginalSource is TextBlock))
            {
                try { DragMove(); } catch { }
            }
        }

        private void OnWindowKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _settings.Mode != DisplayMode.SecondMonitorWindow)
            {
                if (RequestHide != null) RequestHide();
                e.Handled = true;
            }
        }

        private void OnQuickSearchChanged(object sender, TextChangedEventArgs e)
        {
            _quickSearchPlaceholder.Visibility = string.IsNullOrEmpty(_quickSearchBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
            RefreshQuickSuggestions();
        }

        private void OnQuickSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && _currentQuickMatches.Count > 0)
            {
                int delta = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift ? -1 : 1;
                AddItemToRun(_currentQuickMatches[0].Id, delta);
                _quickSearchBox.Clear();
                e.Handled = true;
            }
        }

        public void FocusQuickSearch()
        {
            try
            {
                _quickSearchBox.Focus();
                Keyboard.Focus(_quickSearchBox);
            }
            catch { }
        }

        private void RefreshQuickSuggestions()
        {
            _quickMatchesPanel.Children.Clear();
            string q = (_quickSearchBox.Text ?? "").Trim();
            if (q.Length == 0)
            {
                _currentQuickMatches.Clear();
                _quickMatchesPanel.Visibility = Visibility.Collapsed;
                return;
            }

            List<ItemInfo> found = ItemsCatalog.Search(q, null);
            _currentQuickMatches = found.GetRange(0, Math.Min(7, found.Count));
            _quickMatchesPanel.Visibility = _currentQuickMatches.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            for (int i = 0; i < _currentQuickMatches.Count; i++)
            {
                ItemInfo item = _currentQuickMatches[i];
                TierEvaluation ev = TierEngine.EvaluateItem(item, _survivor, _run, _stats);
                Border tile = CreateBlitzCompactHorizontalTile(item, ev, i == 0);
                tile.Margin = new Thickness(0, 0, 6, 3);
                _quickMatchesPanel.Children.Add(tile);
            }
        }

        private void AddItemToRun(string itemId, int delta)
        {
            _run.AddItem(itemId, delta);
            OnRunModified();
        }

        private void OnRunModified()
        {
            if (RunStateChanged != null) RunStateChanged();
        }

        private void NotifyDisplayMode(DisplayMode mode)
        {
            if (DisplayModeChanged != null) DisplayModeChanged(mode);
        }

        public void ApplyWindowModeLayout(AppSettings settings)
        {
            _settings = settings;
            Opacity = Math.Max(0.55, Math.Min(1.0, settings.PanelOpacity));

            bool isSecondMon = (settings.Mode == DisplayMode.SecondMonitorWindow);
            Topmost = isSecondMon ? settings.TopmostInSecondMonitor : true;
            ShowInTaskbar = isSecondMon;
            _hideOrMinBtn.Content = isSecondMon ? "Minimizar" : "Ocultar";

            UpdateModeButtonStyles(settings.Mode);

            Rect area = Win32OverlayHelper.GetMonitorRectInDips(this, settings.MonitorIndex, isSecondMon);
            double targetW = Math.Min(Width, area.Width - 36);
            double targetH = Math.Min(Height, area.Height - 36);
            if (targetW >= MinWidth) Width = targetW;
            if (targetH >= MinHeight) Height = targetH;
            Left = area.Left + (area.Width - Width) / 2.0;
            Top = area.Top + (area.Height - Height) / 2.0;
        }

        private void UpdateModeButtonStyles(DisplayMode mode)
        {
            StyleModeBtn(_modeBtnMiniHud, mode == DisplayMode.MiniHudAlwaysOn);
            StyleModeBtn(_modeBtnOnDemand, mode == DisplayMode.OnDemandOverlay);
            StyleModeBtn(_modeBtnSecondMon, mode == DisplayMode.SecondMonitorWindow);
        }

        private void StyleModeBtn(Button btn, bool active)
        {
            btn.Background = active ? Theme.AccentTealSoft : Theme.BgCard;
            btn.Foreground = active ? Theme.AccentTeal : Theme.TextSecondary;
            btn.BorderBrush = active ? Theme.AccentTeal : Theme.BorderSubtle;
        }

        public void UpdateTimerOnly(int elapsedSeconds, bool isRunning)
        {
            _timerRunning = isRunning;
            int mins = elapsedSeconds / 60;
            int secs = elapsedSeconds % 60;
            _liveMatchTimerText.Text = string.Format("{0:00}:{1:00}", mins, secs);
        }

        public void UpdateSyncBadge(LiveSyncStatus status)
        {
            if (status == null) return;
            _syncStatus = status;

            if (status.BepInExConnected)
            {
                _syncBadgeText.Text = "● BEPINEX LIVE";
                _syncBadgeText.Foreground = Theme.AccentTeal;
                _syncBadgeBorder.BorderBrush = Theme.AccentTeal;
                _syncBadgeBorder.Background = Theme.AccentTealSoft;
            }
            else if (status.ScannerActive)
            {
                if (status.BlackFrameDetected)
                {
                    _syncBadgeText.Text = "⚠ TELA PRETA";
                    _syncBadgeText.Foreground = Theme.AccentRed;
                    _syncBadgeBorder.BorderBrush = Theme.AccentRed;
                    _syncBadgeBorder.Background = Theme.BrushFromHex("#33F87171");
                }
                else
                {
                    _syncBadgeText.Text = status.GameWindowDetected ? "● OCR LIVE" : "○ AGUARD. ROR2";
                    _syncBadgeText.Foreground = status.GameWindowDetected ? Theme.AccentCyan : Theme.TextMuted;
                    _syncBadgeBorder.BorderBrush = status.GameWindowDetected ? Theme.AccentCyan : Theme.BorderSubtle;
                    _syncBadgeBorder.Background = status.GameWindowDetected ? Theme.BrushFromHex("#2238BDF8") : Theme.BgCard;
                }
            }
            else
            {
                _syncBadgeText.Text = "○ MANUAL";
                _syncBadgeText.Foreground = Theme.TextMuted;
                _syncBadgeBorder.BorderBrush = Theme.BorderSubtle;
                _syncBadgeBorder.Background = Theme.BgCard;
            }
            _syncBadgeBorder.ToolTip = status.LastEventText;
        }

        public void UpdateAll(
            SurvivorInfo survivor,
            RunState run,
            CalculatedStats stats,
            DecisionReport report,
            AppSettings settings,
            LiveSyncStatus syncStatus,
            ActiveSelectionState liveSelection,
            List<WorldLootItem> liveGroundItems)
        {
            _survivor = survivor;
            _run = run;
            _stats = stats;
            _report = report;
            _settings = settings;
            _syncStatus = syncStatus ?? new LiveSyncStatus();
            _liveSelection = liveSelection;
            _liveGroundItems = liveGroundItems ?? new List<WorldLootItem>();

            _isSuppressingEvents = true;
            for (int i = 0; i < _survivorCombo.Items.Count; i++)
            {
                ComboBoxItem item = _survivorCombo.Items[i] as ComboBoxItem;
                if (item != null && string.Equals(item.Tag as string, survivor.Id, StringComparison.OrdinalIgnoreCase))
                {
                    _survivorCombo.SelectedIndex = i;
                    break;
                }
            }
            _isSuppressingEvents = false;

            _liveMatchLevelText.Text = run.Level.ToString();
            _liveMatchStageText.Text = run.Stage.ToString();
            _liveMatchDronesText.Text = run.Drones.ToString();
            _liveMatchStrip.Visibility = _syncStatus.IsInActiveMatch ? Visibility.Visible : Visibility.Collapsed;
            UpdateTimerOnly(run.ElapsedSeconds, _timerRunning);
            UpdateModeButtonStyles(settings.Mode);
            UpdateSyncBadge(_syncStatus);

            RefreshQuickSuggestions();
            RenderInventoryStrip();

            // Mark all tabs dirty, but ONLY render the currently visible tab (eliminates 90% of UI work & zero lag!)
            for (int i = 0; i < _navDirty.Length; i++) _navDirty[i] = true;
            RenderNavByIndex(_activeNavIndex);
        }

        private void RenderInventoryStrip()
        {
            _inventoryPanel.Children.Clear();
            int total = _run.GetTotalItemCount();
            _inventoryCountLabel.Text = string.Format("{0} {1}", total, total == 1 ? "item" : "itens");

            if (total == 0)
            {
                _inventoryPanel.Children.Add(Theme.CreateLabel("Inventario vazio — clique em qualquer tile abaixo (+1 / dir -1) ou conecte via BepInEx.", 10.5, Theme.TextMuted));
                return;
            }

            List<KeyValuePair<ItemInfo, int>> list = new List<KeyValuePair<ItemInfo, int>>();
            foreach (var kv in _run.Inventory)
            {
                if (kv.Value <= 0) continue;
                ItemInfo it = ItemsCatalog.GetById(kv.Key);
                if (it != null) list.Add(new KeyValuePair<ItemInfo, int>(it, kv.Value));
            }
            list.Sort(delegate(KeyValuePair<ItemInfo, int> a, KeyValuePair<ItemInfo, int> b)
            {
                int r = ((int)a.Key.Rarity).CompareTo((int)b.Key.Rarity);
                if (r != 0) return r;
                return string.Compare(a.Key.Name, b.Key.Name, StringComparison.OrdinalIgnoreCase);
            });

            for (int i = 0; i < list.Count; i++)
            {
                ItemInfo it = list[i].Key;
                int cnt = list[i].Value;
                Grid icon = Theme.CreateBlitzItemIcon(it, 32, null, cnt);
                icon.Margin = new Thickness(0, 2, 5, 2);
                icon.Cursor = Cursors.Hand;
                TierEvaluation ev = TierEngine.EvaluateItem(it, _survivor, _run, _stats);
                icon.ToolTip = BuildItemTooltip(it, ev);
                icon.MouseLeftButtonUp += delegate { AddItemToRun(it.Id, 1); };
                icon.MouseRightButtonUp += delegate { AddItemToRun(it.Id, -1); };
                _inventoryPanel.Children.Add(icon);
            }
        }

        // =========================================================================
        // VIEW 0: BLITZ.GG SIGNATURE OVERVIEW (AUGMENT-STYLE TIER ROWS + SPLIT BUILD + SURVIVOR GRID)
        // =========================================================================
        private void RenderBlitzOverview()
        {
            _blitzOverviewContent.Children.Clear();

            // 1. Live Selection / Ground Banner (appears automatically when BepInEx sees open selection or nearby loot!)
            if ((_liveSelection != null && _liveSelection.IsOpen && _liveSelection.OptionItemIds.Count > 0)
                || (_liveGroundItems != null && _liveGroundItems.Count > 0))
            {
                _blitzOverviewContent.Children.Add(BuildLiveWorldBlitzCard());
            }

            // 1B. Dedicated "Seus Itens na Run (Ao Vivo)" card so the player clearly sees every collected item + Tier!
            if (_run.GetTotalItemCount() > 0 || (_syncStatus != null && _syncStatus.IsInActiveMatch))
            {
                _blitzOverviewContent.Children.Add(BuildOwnedItemsLiveCard());
            }

            // 2. TOP SECTION: "Melhores Itens por Raridade" (mirrors Blitz's Prismatic / Gold / Silver Augments 6-col grid!)
            _blitzOverviewContent.Children.Add(BuildTopRarityAugmentStyleCard());

            // 3. MIDDLE SECTION: Two-Column Blitz Split Card (Left Sidebar: Playstyle Builds + Live Run | Right Panel: Items + Skills)
            _blitzOverviewContent.Children.Add(BuildMiddleBlitzSplitCard());

            // 4. BOTTOM SECTION: "Sobreviventes — Todas as DLCs (21)" (mirrors Blitz's Similar Champions portrait grid!)
            _blitzOverviewContent.Children.Add(BuildBottomSurvivorsGridCard());
        }

        private Border BuildOwnedItemsLiveCard()
        {
            StackPanel sp = new StackPanel();
            DockPanel hdr = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 6) };
            int total = _run.GetTotalItemCount();
            hdr.Children.Add(Theme.CreateLabel(
                string.Format("SEUS ITENS NA RUN ({0} {1})", total, total == 1 ? "item" : "itens"),
                11.8, Theme.AccentTeal, FontWeights.ExtraBold));

            string sourceHint = (_syncStatus != null && _syncStatus.BepInExConnected)
                ? "Sincronizado em tempo real (BepInEx)"
                : "Clique Esq +1  |  Clique Dir -1";
            TextBlock sub = Theme.CreateLabel(sourceHint, 10, Theme.TextMuted, FontWeights.SemiBold);
            DockPanel.SetDock(sub, Dock.Right);
            hdr.Children.Insert(0, sub);
            sp.Children.Add(hdr);

            if (total == 0)
            {
                sp.Children.Add(Theme.CreateLabel("Nenhum item coletado ainda nesta run.", 10.8, Theme.TextMuted));
            }
            else
            {
                List<KeyValuePair<ItemInfo, int>> list = new List<KeyValuePair<ItemInfo, int>>();
                foreach (var kv in _run.Inventory)
                {
                    if (kv.Value <= 0) continue;
                    ItemInfo it = ItemsCatalog.GetById(kv.Key);
                    if (it != null) list.Add(new KeyValuePair<ItemInfo, int>(it, kv.Value));
                }
                list.Sort(delegate(KeyValuePair<ItemInfo, int> a, KeyValuePair<ItemInfo, int> b)
                {
                    int r = ((int)a.Key.Rarity).CompareTo((int)b.Key.Rarity);
                    if (r != 0) return r;
                    return string.Compare(a.Key.Name, b.Key.Name, StringComparison.OrdinalIgnoreCase);
                });

                WrapPanel wp = new WrapPanel { Orientation = Orientation.Horizontal };
                for (int i = 0; i < list.Count; i++)
                {
                    ItemInfo it = list[i].Key;
                    TierEvaluation ev = TierEngine.EvaluateItem(it, _survivor, _run, _stats);
                    Border tile = CreateBlitzCompactHorizontalTile(it, ev, false);
                    tile.MinWidth = 152;
                    tile.MaxWidth = 195;
                    tile.Margin = new Thickness(0, 0, 6, 5);
                    wp.Children.Add(tile);
                }
                sp.Children.Add(wp);
            }

            Border card = Theme.CreateCard(sp, new Thickness(12, 9, 12, 7), Theme.BorderBright);
            card.Margin = new Thickness(0, 0, 0, 10);
            return card;
        }

        private Border BuildTopRarityAugmentStyleCard()
        {
            StackPanel sp = new StackPanel();

            // Row 1: Lendarios / Void / Hallowed (Prismatic purple header like Blitz!)
            AddBlitzRarityRow(sp, "Lendarios, Void & Hallowed", Theme.AccentPurple,
                delegate(ItemInfo it) { return it.Rarity == ItemRarity.Legendary || it.Rarity == ItemRarity.Void || it.Rarity == ItemRarity.Hallowed; });

            // Row 2: Incomuns (Verdes) & Boss (Gold header like Blitz!)
            AddBlitzRarityRow(sp, "Incomuns (Verdes) & Boss", Theme.AccentGold,
                delegate(ItemInfo it) { return it.Rarity == ItemRarity.Uncommon || it.Rarity == ItemRarity.Boss; });

            // Row 3: Comuns (Brancos) (Silver header like Blitz!)
            AddBlitzRarityRow(sp, "Comuns (Brancos)", Theme.TextSecondary,
                delegate(ItemInfo it) { return it.Rarity == ItemRarity.Common && !it.HasTag("Scrap"); });

            // Full-width "Show All Augments"-style dark pill button
            Button showAllBtn = Theme.CreateButton(string.Format("Ver Todos os Itens & Equipamentos ({0})", ItemsCatalog.All.Count), Theme.BgCard, Theme.TextPrimary, 11.5, new Thickness(12, 7, 12, 7));
            showAllBtn.Margin = new Thickness(0, 6, 0, 0);
            showAllBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
            showAllBtn.Click += delegate { SwitchNav(2); };
            sp.Children.Add(showAllBtn);

            Border card = Theme.CreateCard(sp, new Thickness(12, 10, 12, 10));
            card.Margin = new Thickness(0, 0, 0, 10);
            return card;
        }

        private void AddBlitzRarityRow(StackPanel parent, string headerTitle, SolidColorBrush headerBrush, Func<ItemInfo, bool> filter)
        {
            TextBlock hdr = Theme.CreateLabel(headerTitle, 11.5, headerBrush, FontWeights.Bold);
            hdr.Margin = new Thickness(2, 2, 0, 5);
            parent.Children.Add(hdr);

            // Pick top 6 items of this rarity group ranked by TierEngine for the active survivor!
            List<ItemInfo> candidates = new List<ItemInfo>();
            IList<ItemInfo> all = ItemsCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (filter(all[i])) candidates.Add(all[i]);
            }
            List<TierEvaluation> ranked = TierEngine.RankOptions(candidates, _survivor, _run, _stats);

            Grid rowGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            for (int c = 0; c < 6; c++)
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            int count = Math.Min(6, ranked.Count);
            for (int i = 0; i < count; i++)
            {
                Border tile = CreateBlitzCompactHorizontalTile(ranked[i].Item, ranked[i], false);
                tile.Margin = new Thickness(i == 0 ? 0 : 4, 0, i == 5 ? 0 : 4, 0);
                Grid.SetColumn(tile, i);
                rowGrid.Children.Add(tile);
            }
            parent.Children.Add(rowGrid);
        }

        private Border CreateBlitzCompactHorizontalTile(ItemInfo item, TierEvaluation eval, bool highlight)
        {
            int owned = _run != null ? _run.GetCount(item.Id) : 0;

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Grid icon = Theme.CreateBlitzItemIcon(item, 36, eval.Rank, owned);
            icon.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(icon, 0);
            g.Children.Add(icon);

            TextBlock name = Theme.CreateLabel(item.Name, 11, Theme.TextPrimary, FontWeights.SemiBold, true);
            name.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(name, 1);
            g.Children.Add(name);

            Border tile = new Border
            {
                Background = highlight ? Theme.AccentTealSoft : Theme.BgCard,
                BorderBrush = highlight ? Theme.AccentTeal : (owned > 0 ? Theme.BorderBright : Theme.BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(7, 5, 7, 5),
                Cursor = Cursors.Hand,
                ToolTip = BuildItemTooltip(item, eval),
                Child = g
            };
            tile.MouseLeftButtonUp += delegate { AddItemToRun(item.Id, 1); };
            tile.MouseRightButtonUp += delegate { AddItemToRun(item.Id, -1); };
            return tile;
        }

        private Border BuildMiddleBlitzSplitCard()
        {
            Grid split = new Grid();
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(258) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ---------- LEFT SIDEBAR (Playstyle Builds + Live Run Feed) ----------
            Border leftPane = new Border
            {
                Background = Theme.BgInput,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 1, 0),
                CornerRadius = new CornerRadius(8, 0, 0, 8),
                Padding = new Thickness(10)
            };

            StackPanel leftStack = new StackPanel();

            // Blitz White-Pill Segmented Control: [Build] [Ao Vivo] [Scrap]
            Grid segGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            for (int i = 0; i < 3; i++) segGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            string[] segNames = new string[] { "Build", "Ao Vivo", "Scrap" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                bool active = (_sidebarSegmentIndex == idx);
                Button sb = Theme.CreateButton(segNames[i],
                    active ? Theme.TextPrimary : Theme.BgCard,
                    active ? Theme.TextDark : Theme.TextSecondary,
                    11, new Thickness(6, 6, 6, 6));
                sb.BorderThickness = new Thickness(0);
                sb.Margin = new Thickness(i == 0 ? 0 : 2, 0, i == 2 ? 0 : 2, 0);
                sb.Click += delegate { _sidebarSegmentIndex = idx; RenderBlitzOverview(); };
                Grid.SetColumn(sb, i);
                segGrid.Children.Add(sb);
            }
            leftStack.Children.Add(segGrid);

            // Playstyle Builds Header
            TextBlock psHdr = Theme.CreateLabel("Playstyle Builds", 11, Theme.TextMuted, FontWeights.SemiBold);
            psHdr.Margin = new Thickness(2, 0, 0, 6);
            leftStack.Children.Add(psHdr);

            AddPlaystyleOption(leftStack, 0, GetPrimaryBuildName(_survivor), "Meta Principal", GetPlaystylePreviewIds(0), CalcBuildCompletionPct(0));
            AddPlaystyleOption(leftStack, 1, "Eclipse / Defesa", "Alta Sobrevivencia", GetPlaystylePreviewIds(1), CalcBuildCompletionPct(1));
            AddPlaystyleOption(leftStack, 2, "Void & Hallowed", "Escala Late-Game", GetPlaystylePreviewIds(2), CalcBuildCompletionPct(2));

            // Live Run & Alerts Feed (mirrors Blitz's "Pro Builds" list at bottom-left!)
            TextBlock feedHdr = Theme.CreateLabel("Run ao Vivo & Alertas", 11, Theme.TextMuted, FontWeights.SemiBold);
            feedHdr.Margin = new Thickness(2, 12, 0, 6);
            leftStack.Children.Add(feedHdr);

            AddSidebarMiniRow(leftStack, "CRIT", _stats.CritConvertedToDamage ? string.Format("{0:0.0}x", _stats.CritDamageMultiplier) : string.Format("{0:0}%", _stats.CritChance),
                _stats.GlassesNeededForMaxCrit > 0 ? string.Format("Faltam {0} Glasses", _stats.GlassesNeededForMaxCrit) : "Cap / Sem Cap", Theme.AccentGold);
            AddSidebarMiniRow(leftStack, _stats.NeedletickActive ? "CLPS" : "BLEED",
                string.Format("{0:0}%", _stats.NeedletickActive ? _stats.CollapseChanceEffectivePrimary : _stats.BleedChanceEffectivePrimary),
                string.Format("Proc M1: {0:0.##} • Luck {1}", _survivor.PrimaryProcCoefficient, _stats.Luck), Theme.AccentRed);
            AddSidebarMiniRow(leftStack, "DMARK", string.Format("{0}/4", _stats.ActiveDebuffSources),
                _stats.ActiveDebuffSources >= 4 ? "Death Mark PRONTO!" : "Debuffs ativos", Theme.AccentTeal);
            AddSidebarMiniRow(leftStack, "SCRAP", string.Format("{0}B {1}V", _stats.WhiteScrapCount, _stats.GreenScrapCount + _stats.RegenScrapCount),
                (_stats.GreenScrapCount + _stats.RegenScrapCount >= 5) ? "Bazaar: Vermelho pronto!" : "5 Verdes = 1 Vermelho", Theme.AccentPurple);

            if (_report.MiniHudAlerts.Count > 0)
            {
                Border topAlert = new Border
                {
                    Background = Theme.BrushFromHex("#1FF59E0B"),
                    BorderBrush = Theme.AccentGold,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(7, 5, 7, 5),
                    Margin = new Thickness(0, 6, 0, 0),
                    Child = Theme.CreateLabel("★ " + _report.MiniHudAlerts[0], 10.2, Theme.AccentGold, FontWeights.SemiBold, true)
                };
                leftStack.Children.Add(topAlert);
            }

            leftPane.Child = leftStack;
            Grid.SetColumn(leftPane, 0);
            split.Children.Add(leftPane);

            // ---------- RIGHT MAIN BUILD CANVAS ----------
            Border rightPane = new Border
            {
                Padding = new Thickness(16, 12, 16, 14),
                ClipToBounds = true
            };

            // Subtle ambient Blitz hero gradient
            SolidColorBrush heroAccent = Theme.GetSurvivorAccent(_survivor);
            LinearGradientBrush rightBg = new LinearGradientBrush
            {
                StartPoint = new Point(1, 0),
                EndPoint = new Point(0, 1)
            };
            rightBg.GradientStops.Add(new GradientStop(Color.FromArgb(26, heroAccent.Color.R, heroAccent.Color.G, heroAccent.Color.B), 0.0));
            rightBg.GradientStops.Add(new GradientStop(Color.FromRgb(17, 23, 32), 0.55));
            rightPane.Background = rightBg;

            Grid rightLayer = new Grid();

            // Blitz-style subtle hero portrait watermark in top-right background!
            System.Windows.Media.Imaging.BitmapImage heroPortrait = AssetIconLoader.GetSurvivorPortrait(_survivor);
            if (heroPortrait != null)
            {
                Image watermark = new Image
                {
                    Source = heroPortrait,
                    Width = 230,
                    Height = 230,
                    Opacity = 0.10,
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, -10, -10, 0),
                    IsHitTestVisible = false
                };
                RenderOptions.SetBitmapScalingMode(watermark, BitmapScalingMode.HighQuality);
                rightLayer.Children.Add(watermark);
            }

            StackPanel rightStack = new StackPanel();

            // Top Row: Survivor Hero Portrait + Header (left) + Blitz-style "Summoner Spells" Live Stats Pill (right)
            DockPanel rightTop = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 12) };

            StackPanel svHeroWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Border heroAvatar = new Border
            {
                Width = 48,
                Height = 48,
                CornerRadius = new CornerRadius(8),
                Background = Theme.BgCard,
                BorderBrush = Theme.AccentTeal,
                BorderThickness = new Thickness(1.6),
                Margin = new Thickness(0, 0, 10, 0),
                ClipToBounds = true
            };
            if (heroPortrait != null)
            {
                Image hImg = new Image { Source = heroPortrait, Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(hImg, BitmapScalingMode.HighQuality);
                heroAvatar.Child = hImg;
            }
            else
            {
                heroAvatar.Child = new TextBlock
                {
                    Text = _survivor.Name.Substring(0, Math.Min(2, _survivor.Name.Length)).ToUpperInvariant(),
                    FontFamily = Theme.MainFont,
                    FontSize = 16,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = Theme.AccentTeal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            svHeroWrap.Children.Add(heroAvatar);

            StackPanel svHeader = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            StackPanel svTitleLine = new StackPanel { Orientation = Orientation.Horizontal };
            svTitleLine.Children.Add(Theme.CreateLabel(_survivor.Name, 19, Theme.TextPrimary, FontWeights.ExtraBold));
            Border dlcB = Theme.CreateBadge(_survivor.GetDlcLabel().ToUpperInvariant(), Theme.AccentTeal, Theme.AccentTealSoft);
            dlcB.Margin = new Thickness(8, 3, 0, 3);
            dlcB.VerticalAlignment = VerticalAlignment.Center;
            svTitleLine.Children.Add(dlcB);
            svHeader.Children.Add(svTitleLine);
            svHeader.Children.Add(Theme.CreateLabel(_survivor.Archetype, 11.5, Theme.TextSecondary, FontWeights.SemiBold));
            svHeroWrap.Children.Add(svHeader);

            DockPanel.SetDock(svHeroWrap, Dock.Left);
            rightTop.Children.Add(svHeroWrap);

            // Blitz-style top-right Live Stats Pill (mirrors Summoner Spells pill!)
            StackPanel statsPillWrap = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            string patchLine = (_syncStatus != null && _syncStatus.IsInActiveMatch)
                ? string.Format("Em Partida  •  Nv {0}  •  Stage {1}  •  {2} Drones", _run.Level, _run.Stage, _run.Drones)
                : "Patch: All DLCs  •  Consulta de Builds";
            TextBlock patchLbl = Theme.CreateLabel(patchLine, 10, Theme.TextMuted, FontWeights.SemiBold);
            patchLbl.HorizontalAlignment = HorizontalAlignment.Right;
            patchLbl.Margin = new Thickness(0, 0, 0, 4);
            statsPillWrap.Children.Add(patchLbl);

            Border liveStatsPill = new Border
            {
                Background = Theme.BgCard,
                BorderBrush = Theme.BorderBright,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(10, 6, 10, 6)
            };
            StackPanel statRow = new StackPanel { Orientation = Orientation.Horizontal };
            AddInlineKpi(statRow, "ATK", string.Format("{0:0}%", _stats.AttackSpeedMultiplier), Theme.AccentCyan);
            AddInlineKpi(statRow, "CRIT", _stats.CritConvertedToDamage ? string.Format("{0:0.0}x", _stats.CritDamageMultiplier) : string.Format("{0:0}%", _stats.CritChance), Theme.AccentGold);
            AddInlineKpi(statRow, "MOV", string.Format("{0:0}%", _stats.MoveSpeedMultiplier), Theme.AccentTeal);
            AddInlineKpi(statRow, "DR", string.Format("{0:0}%", _stats.DamageReductionPercent), Theme.AccentPurple);
            AddInlineKpi(statRow, "EHP", string.Format("{0:0}", _stats.EffectiveHp), Theme.TextPrimary);
            liveStatsPill.Child = statRow;
            statsPillWrap.Children.Add(liveStatsPill);

            DockPanel.SetDock(statsPillWrap, Dock.Right);
            rightTop.Children.Add(statsPillWrap);
            rightStack.Children.Add(rightTop);

            // Switch right canvas body based on Blitz sidebar segment (0 = Build, 1 = Ao Vivo, 2 = Scrap/Bazaar)
            if (_sidebarSegmentIndex == 0)
            {
                RenderBlitzBuildProgression(rightStack);
                RenderBlitzAbilitiesSection(rightStack);
            }
            else if (_sidebarSegmentIndex == 1)
            {
                RenderCompactLiveStatsAndBreakpoints(rightStack);
            }
            else
            {
                AddDecisionCompactBlock(rightStack, "SCRAPPER — O QUE DAR SCRAP AGORA", Theme.AccentOrange, _report.ScrapRecommendations);
                AddDecisionCompactBlock(rightStack, "PRINTERS & MULTISHOPS", Theme.AccentTeal, _report.PrinterAndMultishopPriorities);
                AddDecisionCompactBlock(rightStack, "BAZAAR, CAULDRONS & HEXES", Theme.AccentPurple, _report.BazaarAndRunAdvice);
            }

            rightLayer.Children.Add(rightStack);
            rightPane.Child = rightLayer;
            Grid.SetColumn(rightPane, 1);
            split.Children.Add(rightPane);

            Border outer = Theme.CreateCard(split, new Thickness(0));
            outer.Margin = new Thickness(0, 0, 0, 10);
            return outer;
        }

        private void AddPlaystyleOption(StackPanel parent, int idx, string title, string subtitle, List<string> previewIds, int completionPct)
        {
            bool active = (_selectedPlaystyleIndex == idx && _sidebarSegmentIndex == 0);

            LinearGradientBrush activeBg = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            activeBg.GradientStops.Add(new GradientStop(Color.FromArgb(46, 45, 212, 191), 0.0));
            activeBg.GradientStops.Add(new GradientStop(Color.FromArgb(10, 45, 212, 191), 1.0));

            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(Theme.CreateLabel(title, 12, active ? Theme.AccentTeal : Theme.TextPrimary, FontWeights.Bold));
            left.Children.Add(Theme.CreateLabel(subtitle, 9.8, Theme.TextMuted));
            Grid.SetColumn(left, 0);
            row.Children.Add(left);

            StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            for (int i = 0; i < previewIds.Count && i < 2; i++)
            {
                ItemInfo it = ItemsCatalog.GetById(previewIds[i]);
                if (it != null)
                {
                    Grid mini = Theme.CreateBlitzItemIcon(it, 24, null, 0);
                    mini.Margin = new Thickness(0, 0, 3, 0);
                    right.Children.Add(mini);
                }
            }
            TextBlock pct = new TextBlock
            {
                Text = completionPct > 0 ? string.Format("{0}%", completionPct) : (idx == 0 ? "META" : "ALT"),
                FontFamily = Theme.MonoFont,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = active ? Theme.AccentTeal : Theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0)
            };
            right.Children.Add(pct);
            Grid.SetColumn(right, 1);
            row.Children.Add(right);

            Border card = new Border
            {
                Background = active ? (Brush)activeBg : Brushes.Transparent,
                BorderBrush = active ? Theme.AccentTeal : Brushes.Transparent,
                BorderThickness = new Thickness(active ? 3 : 0, 0, 0, 0),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(8, 7, 8, 7),
                Margin = new Thickness(0, 0, 0, 4),
                Cursor = Cursors.Hand,
                Child = row
            };
            card.MouseLeftButtonUp += delegate
            {
                _selectedPlaystyleIndex = idx;
                _sidebarSegmentIndex = 0;
                RenderBlitzOverview();
            };
            parent.Children.Add(card);
        }

        private void AddSidebarMiniRow(StackPanel parent, string tag, string val, string sub, SolidColorBrush accent)
        {
            DockPanel dp = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 5) };
            Border b = Theme.CreateBadge(tag, accent, Theme.BgCard);
            b.Width = 48;
            b.Margin = new Thickness(0, 0, 7, 0);
            DockPanel.SetDock(b, Dock.Left);
            dp.Children.Add(b);

            StackPanel mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            mid.Children.Add(Theme.CreateLabel(val, 11.2, Theme.TextPrimary, FontWeights.Bold));
            mid.Children.Add(Theme.CreateLabel(sub, 9.5, Theme.TextMuted));
            DockPanel.SetDock(mid, Dock.Left);
            dp.Children.Add(mid);

            Border box = new Border
            {
                Background = Theme.BgCard,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(6, 4, 6, 4),
                Margin = new Thickness(0, 0, 0, 4),
                Child = dp
            };
            parent.Children.Add(box);
        }

        private void AddInlineKpi(StackPanel parent, string lbl, string val, SolidColorBrush color)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(6, 0, 6, 0) };
            sp.Children.Add(new TextBlock
            {
                Text = lbl,
                FontFamily = Theme.MainFont,
                FontSize = 8.8,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.TextMuted,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            sp.Children.Add(new TextBlock
            {
                Text = val,
                FontFamily = Theme.MonoFont,
                FontSize = 12,
                FontWeight = FontWeights.ExtraBold,
                Foreground = color,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            parent.Children.Add(sp);
        }

        private void RenderBlitzBuildProgression(StackPanel parent)
        {
            List<string> earlyIds;
            List<string> coreIds;
            List<string> lateIds;

            if (_selectedPlaystyleIndex == 1)
            {
                // Eclipse / Sobrevivencia
                earlyIds = new List<string> { "hoof", "energydrink", "opal", "rap", "slug", "gasoline" };
                coreIds = new List<string> { "feather", "waxquail", "rosebuckler", "saferspaces", "wungus", "glasses", "scythe" };
                lateIds = new List<string> { "dios", "bensraincoat", "headset", "dreamcrucible", "aegis", "alienhead" };
            }
            else if (_selectedPlaystyleIndex == 2)
            {
                // Endgame Void & Hallowed
                earlyIds = new List<string> { "glasses", "hoof", "psg", "gasoline", "tritip", "delicatewatch" };
                coreIds = new List<string> { "polylute", "plasmashrimp", "saferspaces", "lysatecell", "wungus", "sanguinechalice", "stainedscimitar" };
                lateIds = new List<string> { "clover", "icbm", "behemoth", "shatterspleen", "dreamcrucible", "corpselily" };
            }
            else
            {
                // Meta Principal do Sobrevivente
                earlyIds = FilterByRarity(_survivor.CoreItemIds, _survivor.GreatItemIds, ItemRarity.Common, 6);
                coreIds = new List<string>(_survivor.CoreItemIds);
                lateIds = FilterByHighTier(_survivor.CoreItemIds, _survivor.GreatItemIds, 8);
            }

            parent.Children.Add(Theme.CreateLabel("Items — " + GetSelectedBuildLabel(), 12.5, Theme.TextPrimary, FontWeights.Bold));

            AddBlitzIconRow(parent, "Early Game (Stages 1-2 • Prioridade Brancos)", earlyIds, false);
            AddBlitzIconRow(parent, "Core Build Order (Printers & Multishops)", coreIds, true);
            AddBlitzIconRow(parent, "Late Game & Situacionais (Lendarios / Void / Boss)", lateIds, false);
            AddBlitzIconRow(parent, "Evitar / Candidatos a Scrap neste Boneco", _survivor.AvoidItemIds, false);
        }

        private void AddBlitzIconRow(StackPanel parent, string label, List<string> itemIds, bool showArrows)
        {
            TextBlock lbl = Theme.CreateLabel(label, 10.5, Theme.TextMuted, FontWeights.SemiBold);
            lbl.Margin = new Thickness(0, 8, 0, 4);
            parent.Children.Add(lbl);

            WrapPanel row = new WrapPanel { Orientation = Orientation.Horizontal };
            int count = 0;
            for (int i = 0; i < itemIds.Count && count < 10; i++)
            {
                ItemInfo it = ItemsCatalog.GetById(itemIds[i]);
                if (it == null) continue;
                TierEvaluation ev = TierEngine.EvaluateItem(it, _survivor, _run, _stats);
                int owned = _run.GetCount(it.Id);

                Grid icon = Theme.CreateBlitzItemIcon(it, 38, ev.Rank, owned);
                icon.Margin = new Thickness(0, 0, showArrows ? 3 : 6, 4);
                icon.Cursor = Cursors.Hand;
                icon.ToolTip = BuildItemTooltip(it, ev);
                icon.MouseLeftButtonUp += delegate { AddItemToRun(it.Id, 1); };
                icon.MouseRightButtonUp += delegate { AddItemToRun(it.Id, -1); };
                row.Children.Add(icon);

                if (showArrows && i < itemIds.Count - 1 && count < 9)
                {
                    TextBlock arr = Theme.CreateLabel("›", 15, Theme.TextMuted, FontWeights.Bold);
                    arr.VerticalAlignment = VerticalAlignment.Center;
                    arr.Margin = new Thickness(0, 0, 4, 8);
                    row.Children.Add(arr);
                }
                count++;
            }
            parent.Children.Add(row);
        }

        private void RenderBlitzAbilitiesSection(StackPanel parent)
        {
            Border divider = new Border { Height = 1, Background = Theme.BorderSubtle, Margin = new Thickness(0, 10, 0, 10) };
            parent.Children.Add(divider);

            Grid abGrid = new Grid();
            abGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(225) });
            abGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: Blitz-style Q -> W -> E -> R -> M1 / M2 / Shift / R tiles!
            StackPanel left = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
            left.Children.Add(Theme.CreateLabel("Habilidades & Proc", 12, Theme.TextPrimary, FontWeights.Bold));
            left.Children.Add(Theme.CreateLabel(string.Format("Proc M1: {0:0.##}  •  HP Base: {1}", _survivor.PrimaryProcCoefficient, _survivor.BaseHp), 10.2, Theme.AccentTeal, FontWeights.SemiBold));

            WrapPanel skillBoxes = new WrapPanel { Margin = new Thickness(0, 8, 0, 6) };
            for (int i = 0; i < _survivor.Skills.Count; i++)
            {
                SkillInfo sk = _survivor.Skills[i];
                if (sk.Slot == "Passiva") continue;
                SolidColorBrush sc = GetSkillSlotColor(sk.Slot);

                Border sb = new Border
                {
                    Width = 44,
                    Height = 44,
                    Background = Theme.BgCard,
                    BorderBrush = sc,
                    BorderThickness = new Thickness(1.3),
                    CornerRadius = new CornerRadius(6),
                    Margin = new Thickness(0, 0, 6, 4),
                    ClipToBounds = true,
                    ToolTip = string.Format("{0} ({1}) — Proc: {2}\n{3}", sk.Name, sk.Slot, sk.ProcCoefficient, sk.Notes)
                };

                System.Windows.Media.Imaging.BitmapImage skImg = AssetIconLoader.GetSkillIcon(_survivor, sk.Slot);
                if (skImg != null)
                {
                    Grid skOverlay = new Grid();
                    Image si = new Image { Source = skImg, Stretch = Stretch.UniformToFill };
                    RenderOptions.SetBitmapScalingMode(si, BitmapScalingMode.HighQuality);
                    skOverlay.Children.Add(si);

                    // Blitz-style Q/W/E/R colored corner key badge!
                    Border keyCorner = new Border
                    {
                        Background = Theme.BrushFromHex("#E60B0F16"),
                        BorderBrush = sc,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(3),
                        Padding = new Thickness(3, 0, 3, 0),
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Child = new TextBlock { Text = sk.Slot == "Shift" ? "S" : sk.Slot, FontFamily = Theme.MainFont, FontSize = 9, FontWeight = FontWeights.ExtraBold, Foreground = sc }
                    };
                    skOverlay.Children.Add(keyCorner);
                    sb.Child = skOverlay;
                }
                else
                {
                    StackPanel inner = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                    inner.Children.Add(new TextBlock { Text = sk.Slot, FontFamily = Theme.MainFont, FontSize = 11, FontWeight = FontWeights.ExtraBold, Foreground = sc, HorizontalAlignment = HorizontalAlignment.Center });
                    inner.Children.Add(new TextBlock { Text = sk.ProcCoefficient, FontFamily = Theme.MonoFont, FontSize = 9, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Center });
                    sb.Child = inner;
                }
                skillBoxes.Children.Add(sb);
            }
            left.Children.Add(skillBoxes);

            TextBlock bio = Theme.CreateLabel(_survivor.Summary, 10.5, Theme.TextSecondary, FontWeights.Normal, true);
            left.Children.Add(bio);
            Grid.SetColumn(left, 0);
            abGrid.Children.Add(left);

            // Right: Skill breakdown matrix + Breakpoint highlights (mirrors Blitz's 1-18 grid area!)
            StackPanel right = new StackPanel();
            for (int i = 0; i < _survivor.Skills.Count; i++)
            {
                SkillInfo sk = _survivor.Skills[i];
                SolidColorBrush sc = GetSkillSlotColor(sk.Slot);

                DockPanel row = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                Border slotB = Theme.CreateBadge(sk.Slot, sc, Theme.BgCard);
                slotB.Width = 52;
                slotB.Margin = new Thickness(0, 0, 6, 0);
                slotB.VerticalAlignment = VerticalAlignment.Top;
                DockPanel.SetDock(slotB, Dock.Left);
                row.Children.Add(slotB);

                Border procB = Theme.CreateBadge("Proc " + sk.ProcCoefficient, Theme.TextSecondary, Theme.BgInput);
                procB.Margin = new Thickness(6, 0, 0, 0);
                procB.VerticalAlignment = VerticalAlignment.Top;
                DockPanel.SetDock(procB, Dock.Right);
                row.Children.Add(procB);

                StackPanel tx = new StackPanel();
                tx.Children.Add(Theme.CreateLabel(sk.Name, 11, Theme.TextPrimary, FontWeights.Bold));
                tx.Children.Add(Theme.CreateLabel(sk.Notes, 10.2, Theme.TextSecondary, FontWeights.Normal, true));
                row.Children.Add(tx);

                right.Children.Add(new Border
                {
                    Background = Theme.BgInput,
                    BorderBrush = Theme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(7, 4, 7, 4),
                    Margin = new Thickness(0, 0, 0, 4),
                    Child = row
                });
            }

            if (_survivor.BreakpointTips.Count > 0)
            {
                TextBlock bp = Theme.CreateLabel("★ " + _survivor.BreakpointTips[0], 10.5, Theme.AccentGold, FontWeights.SemiBold, true);
                bp.Margin = new Thickness(0, 3, 0, 0);
                right.Children.Add(bp);
            }

            Grid.SetColumn(right, 1);
            abGrid.Children.Add(right);
            parent.Children.Add(abGrid);
        }

        private Border BuildBottomSurvivorsGridCard()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(Theme.CreateLabel("Sobreviventes — Todas as Expansoes (21)", 12.5, Theme.TextPrimary, FontWeights.Bold));
            sp.Children.Add(Theme.CreateLabel("Clique em qualquer boneco para alternar instantaneamente a build, Tiers e breakpoints.", 10.5, Theme.TextMuted));

            WrapPanel grid = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            IList<SurvivorInfo> all = SurvivorsCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                SurvivorInfo sv = all[i];
                bool active = string.Equals(sv.Id, _survivor.Id, StringComparison.OrdinalIgnoreCase);
                Border tile = Theme.CreateSurvivorTile(sv, active);
                tile.MouseLeftButtonUp += delegate
                {
                    _run.SelectedSurvivorId = sv.Id;
                    OnRunModified();
                };
                grid.Children.Add(tile);
            }
            sp.Children.Add(grid);

            return Theme.CreateCard(sp, new Thickness(12, 10, 12, 8));
        }

        private Border BuildLiveWorldBlitzCard()
        {
            StackPanel sp = new StackPanel();
            bool hasSelection = (_liveSelection != null && _liveSelection.IsOpen && _liveSelection.OptionItemIds.Count > 0);
            sp.Children.Add(Theme.CreateLabel(
                hasSelection
                    ? string.Format("⚡ AO VIVO — {0} (MELHORES ESCOLHAS P/ {1})", (_liveSelection.Title ?? "SELECAO").ToUpperInvariant(), _survivor.Name.ToUpperInvariant())
                    : "⚡ AO VIVO — ITENS NO CHAO, MULTISHOPS & PRINTERS PROXIMOS",
                12, hasSelection ? Theme.AccentGold : Theme.AccentTeal, FontWeights.ExtraBold));

            if (hasSelection)
            {
                List<ItemInfo> opts = new List<ItemInfo>();
                for (int i = 0; i < _liveSelection.OptionItemIds.Count; i++)
                {
                    ItemInfo it = ItemsCatalog.GetById(_liveSelection.OptionItemIds[i]);
                    if (it != null) opts.Add(it);
                }
                List<TierEvaluation> ranked = TierEngine.RankOptions(opts, _survivor, _run, _stats);
                for (int i = 0; i < ranked.Count && i < 6; i++)
                    sp.Children.Add(BuildTierComparisonRow(ranked[i], i + 1, i == 0, null));
            }
            else
            {
                for (int i = 0; i < _liveGroundItems.Count && i < 4; i++)
                {
                    WorldLootItem gw = _liveGroundItems[i];
                    ItemInfo it = ItemsCatalog.GetById(gw.ItemId);
                    if (it == null) continue;
                    TierEvaluation ev = TierEngine.EvaluateItem(it, _survivor, _run, _stats);
                    string meta = string.Format("{0}{1} • {2:0.0}m", gw.IsTargeted ? "◎ NA MIRA • " : "", gw.SourceKind, gw.DistanceMeters);
                    sp.Children.Add(BuildTierComparisonRow(ev, i + 1, gw.IsTargeted, meta));
                }
            }

            Border c = Theme.CreateCard(sp, new Thickness(12, 9, 12, 9), hasSelection ? Theme.AccentGold : Theme.AccentTeal);
            c.Margin = new Thickness(0, 0, 0, 10);
            return c;
        }

        // =========================================================================
        // VIEW 1: AO VIVO, COMPARADOR DE SELECAO, STATS & DECISOES
        // =========================================================================
        private void RenderLiveDecisionsView()
        {
            _liveDecisionsContent.Children.Clear();

            if ((_liveSelection != null && _liveSelection.IsOpen && _liveSelection.OptionItemIds.Count > 0)
                || (_liveGroundItems != null && _liveGroundItems.Count > 0))
            {
                _liveDecisionsContent.Children.Add(BuildLiveWorldBlitzCard());
            }

            _liveDecisionsContent.Children.Add(BuildManualSelectionComparatorCard());
            RenderCompactLiveStatsAndBreakpoints(_liveDecisionsContent);
            AddDecisionCompactBlock(_liveDecisionsContent, "SCRAPPER — O QUE DAR SCRAP AGORA", Theme.AccentOrange, _report.ScrapRecommendations);
            AddDecisionCompactBlock(_liveDecisionsContent, "PRINTERS & MULTISHOPS — PRIORIDADES", Theme.AccentTeal, _report.PrinterAndMultishopPriorities);
            AddDecisionCompactBlock(_liveDecisionsContent, "BAZAAR, CAULDRONS, VOID & HEXES", Theme.AccentPurple, _report.BazaarAndRunAdvice);
        }

        private void RenderCompactLiveStatsAndBreakpoints(StackPanel parent)
        {
            Grid kpi = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            for (int i = 0; i < 3; i++) kpi.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel off = new StackPanel();
            off.Children.Add(Theme.CreateLabel("OFENSIVO & PROCS", 11, Theme.AccentGold, FontWeights.Bold));
            AddStatRow(off, "Dano Base", string.Format("{0:0.0}", _stats.BaseDamage), Theme.TextPrimary);
            AddStatRow(off, "Crit Chance", _stats.CritConvertedToDamage ? string.Format("{0:0.00}x (Weakpoint)", _stats.CritDamageMultiplier) : string.Format("{0:0.0}% ({1:0.0}x)", _stats.CritChance, _stats.CritDamageMultiplier), Theme.AccentGold);
            AddStatRow(off, _stats.NeedletickActive ? "Collapse M1" : "Bleed M1", string.Format("{0:0.0}%", _stats.NeedletickActive ? _stats.CollapseChanceEffectivePrimary : _stats.BleedChanceEffectivePrimary), Theme.AccentRed);
            AddStatRow(off, "Attack Speed", string.Format("{0:0.0}%", _stats.AttackSpeedMultiplier), Theme.AccentCyan);
            AddStatRow(off, "Sorte (Luck)", (_stats.Luck >= 0 ? "+" : "") + _stats.Luck, _stats.Luck < 0 ? Theme.AccentRed : Theme.AccentTeal);
            Border c1 = Theme.CreateCard(off, new Thickness(10), null, Theme.BgCard);
            c1.Margin = new Thickness(0, 0, 5, 0);
            Grid.SetColumn(c1, 0);
            kpi.Children.Add(c1);

            StackPanel mob = new StackPanel();
            mob.Children.Add(Theme.CreateLabel("MOBILIDADE & CD", 11, Theme.AccentTeal, FontWeights.Bold));
            AddStatRow(mob, "Move Speed", string.Format("{0:0.0}%", _stats.MoveSpeedMultiplier), Theme.AccentTeal);
            AddStatRow(mob, "Sprint Speed", string.Format("{0:0.0}%", _stats.SprintSpeedMultiplier), Theme.AccentTeal);
            AddStatRow(mob, "Pulos Extras", "+" + _stats.ExtraJumps, Theme.AccentCyan);
            AddStatRow(mob, "Cooldown Mult", string.Format("{0:0.0}%", _stats.CooldownMultiplier), Theme.TextPrimary);
            AddStatRow(mob, "Death Mark", string.Format("{0}/4 debuffs", _stats.ActiveDebuffSources), _stats.ActiveDebuffSources >= 4 ? Theme.AccentTeal : Theme.AccentOrange);
            Border c2 = Theme.CreateCard(mob, new Thickness(10), null, Theme.BgCard);
            c2.Margin = new Thickness(3, 0, 3, 0);
            Grid.SetColumn(c2, 1);
            kpi.Children.Add(c2);

            StackPanel def = new StackPanel();
            def.Children.Add(Theme.CreateLabel("DEFESA & OSP", 11, Theme.AccentPurple, FontWeights.Bold));
            AddStatRow(def, "HP / Escudo", string.Format("{0:0} / {1:0}", _stats.MaxHp, _stats.ShieldHp), Theme.TextPrimary);
            AddStatRow(def, "EHP Efetivo", string.Format("{0:0}", _stats.EffectiveHp), Theme.AccentTeal);
            AddStatRow(def, "Armadura / DR", string.Format("{0:0} ({1:0.0}%)", _stats.TotalArmor, _stats.DamageReductionPercent), Theme.AccentPurple);
            AddStatRow(def, _stats.SaferSpacesActive ? "Safer Spaces" : "Block Teddy", _stats.SaferSpacesActive ? string.Format("100% ({0:0.0}s)", _stats.SaferSpacesCooldown) : string.Format("{0:0.0}%", _stats.BlockChancePercent), Theme.TextPrimary);
            AddStatRow(def, "OSP", _stats.HasOneShotProtection ? "ATIVA" : "DESATIVADA!", _stats.HasOneShotProtection ? Theme.AccentTeal : Theme.AccentRed);
            Border c3 = Theme.CreateCard(def, new Thickness(10), null, Theme.BgCard);
            c3.Margin = new Thickness(5, 0, 0, 0);
            Grid.SetColumn(c3, 2);
            kpi.Children.Add(c3);

            parent.Children.Add(kpi);

            // Breakpoints card
            StackPanel bp = new StackPanel();
            bp.Children.Add(Theme.CreateLabel("BREAKPOINTS DA RUN", 11, Theme.AccentGold, FontWeights.Bold));
            if (!_stats.CritConvertedToDamage && !_stats.LostSeerActive)
                bp.Children.Add(CreateProgressRow("Crit Chance (Meta: 100%)", _stats.CritChance, 100.0, Theme.AccentGold));
            if (!_stats.NeedletickActive && (_survivor.IsProcHeavy || _stats.BleedChanceEffectivePrimary > 0))
                bp.Children.Add(CreateProgressRow("Bleed Efetivo M1 (Meta: 100%)", _stats.BleedChanceEffectivePrimary, 100.0, Theme.AccentRed));
            bp.Children.Add(CreateProgressRow("Death Mark Debuffs (Meta: 4)", Math.Min(4, _stats.ActiveDebuffSources), 4.0, Theme.AccentTeal));
            for (int i = 0; i < _stats.BreakpointHighlights.Count; i++)
            {
                TextBlock h = Theme.CreateLabel("▸ " + _stats.BreakpointHighlights[i], 10.8, Theme.TextPrimary, FontWeights.Normal, true);
                h.Margin = new Thickness(0, 4, 0, 0);
                bp.Children.Add(h);
            }
            Border bpCard = Theme.CreateCard(bp, new Thickness(10), null, Theme.BgCard);
            bpCard.Margin = new Thickness(0, 0, 0, 10);
            parent.Children.Add(bpCard);
        }

        private Border BuildManualSelectionComparatorCard()
        {
            StackPanel sp = new StackPanel();
            DockPanel header = new DockPanel { LastChildFill = false };
            header.Children.Add(Theme.CreateLabel("COMPARADOR DE SELECAO (Void Potential / Multishop / Command) — TIERS P/ " + _survivor.Name.ToUpperInvariant(),
                11.5, Theme.AccentGold, FontWeights.Bold));

            if (_manualCompareIds.Count > 0)
            {
                Button clearBtn = Theme.CreateButton("Limpar", Theme.BgInput, Theme.TextSecondary, 10, new Thickness(7, 2, 7, 2));
                clearBtn.Click += delegate { _manualCompareIds.Clear(); RenderLiveDecisionsView(); };
                DockPanel.SetDock(clearBtn, Dock.Right);
                header.Children.Insert(0, clearBtn);
            }
            sp.Children.Add(header);

            TextBlock hint = Theme.CreateLabel("Digite 2-3 letras de cada opcao + Enter (ex: atg, band, wisp) para ranquear por Tier:", 10.5, Theme.TextMuted, FontWeights.Normal, true);
            hint.Margin = new Thickness(0, 4, 0, 0);
            sp.Children.Add(hint);

            TextBox cmpInput = new TextBox
            {
                Background = Theme.BgInput,
                Foreground = Theme.TextPrimary,
                CaretBrush = Theme.AccentTeal,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                FontFamily = Theme.MainFont,
                FontSize = 11.5,
                Padding = new Thickness(7, 4, 7, 4),
                Margin = new Thickness(0, 5, 0, 4)
            };
            cmpInput.PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(cmpInput.Text))
                {
                    List<ItemInfo> found = ItemsCatalog.Search(cmpInput.Text, null);
                    if (found.Count > 0 && !_manualCompareIds.Contains(found[0].Id))
                    {
                        _manualCompareIds.Add(found[0].Id);
                        RenderLiveDecisionsView();
                    }
                    cmpInput.Clear();
                    e.Handled = true;
                }
            };
            sp.Children.Add(cmpInput);

            if (_manualCompareIds.Count > 0)
            {
                List<ItemInfo> opts = new List<ItemInfo>();
                for (int i = 0; i < _manualCompareIds.Count; i++)
                {
                    ItemInfo it = ItemsCatalog.GetById(_manualCompareIds[i]);
                    if (it != null) opts.Add(it);
                }
                List<TierEvaluation> ranked = TierEngine.RankOptions(opts, _survivor, _run, _stats);
                for (int i = 0; i < ranked.Count; i++)
                    sp.Children.Add(BuildTierComparisonRow(ranked[i], i + 1, i == 0, null));
            }

            Border card = Theme.CreateCard(sp, new Thickness(12, 9, 12, 9));
            card.Margin = new Thickness(0, 0, 0, 10);
            return card;
        }

        private Border BuildTierComparisonRow(TierEvaluation eval, int pos, bool highlightBest, string rightMeta)
        {
            SolidColorBrush tfg = Theme.GetTierBrush(eval.Rank);
            SolidColorBrush rfg = Theme.GetRarityBrush(eval.Item.Rarity);

            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Grid icon = Theme.CreateBlitzItemIcon(eval.Item, 38, eval.Rank, eval.CurrentStacks);
            icon.Margin = new Thickness(0, 0, 10, 0);
            Grid.SetColumn(icon, 0);
            row.Children.Add(icon);

            StackPanel st = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            DockPanel top = new DockPanel { LastChildFill = false };
            string prefix = highlightBest ? "#1 MELHOR  •  " : string.Format("#{0}  •  ", pos);
            TextBlock name = Theme.CreateLabel(prefix + eval.Item.Name, 12, rfg, FontWeights.Bold);
            DockPanel.SetDock(name, Dock.Left);
            top.Children.Add(name);

            string metaText = !string.IsNullOrEmpty(rightMeta)
                ? rightMeta
                : (eval.CurrentStacks > 0 ? string.Format("Na bag: x{0}", eval.CurrentStacks) : "Novo na build");
            TextBlock meta = Theme.CreateLabel(metaText, 10.2, Theme.TextMuted, FontWeights.SemiBold);
            DockPanel.SetDock(meta, Dock.Right);
            top.Children.Add(meta);
            st.Children.Add(top);

            st.Children.Add(Theme.CreateLabel(eval.Item.ShortEffect, 10.5, Theme.TextSecondary, FontWeights.Normal, true));
            TextBlock reason = Theme.CreateLabel("▸ " + eval.Reason, 10.6, tfg, FontWeights.SemiBold, true);
            reason.Margin = new Thickness(0, 1, 0, 0);
            st.Children.Add(reason);

            Grid.SetColumn(st, 1);
            row.Children.Add(st);

            return new Border
            {
                Background = highlightBest ? Theme.BrushFromHex("#1FF59E0B") : Theme.BgCard,
                BorderBrush = highlightBest ? Theme.AccentGold : Theme.BorderSubtle,
                BorderThickness = new Thickness(highlightBest ? 1.3 : 1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 6, 0, 0),
                Child = row
            };
        }

        private void AddDecisionCompactBlock(StackPanel parent, string title, SolidColorBrush color, List<DecisionItem> items)
        {
            StackPanel stack = new StackPanel();
            stack.Children.Add(Theme.CreateLabel(title, 11.5, color, FontWeights.Bold));
            for (int i = 0; i < items.Count; i++)
            {
                DecisionItem d = items[i];
                SolidColorBrush sc = Theme.GetSeverityBrush(d.Severity);
                StackPanel s = new StackPanel();
                s.Children.Add(Theme.CreateLabel(d.Title, 11.5, sc, FontWeights.Bold, true));
                s.Children.Add(Theme.CreateLabel(d.Reason, 10.8, Theme.TextSecondary, FontWeights.Normal, true));
                stack.Children.Add(new Border
                {
                    Background = Theme.BgInput,
                    BorderBrush = sc,
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(9, 5, 9, 5),
                    Margin = new Thickness(0, 5, 0, 0),
                    Child = s
                });
            }
            Border c = Theme.CreateCard(stack, new Thickness(11));
            c.Margin = new Thickness(0, 0, 0, 10);
            parent.Children.Add(c);
        }

        // =========================================================================
        // VIEW 2: FULL CATALOG & TIERS (162 ITEMS WITH BLITZ ICON + SHIELD)
        // =========================================================================
        private void RenderCatalogView()
        {
            _catalogContent.Children.Clear();

            WrapPanel filterRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            AddRarityFilterBtn(filterRow, "Todos", null, Theme.TextPrimary);
            AddRarityFilterBtn(filterRow, "Branco", ItemRarity.Common, Theme.GetRarityBrush(ItemRarity.Common));
            AddRarityFilterBtn(filterRow, "Verde", ItemRarity.Uncommon, Theme.GetRarityBrush(ItemRarity.Uncommon));
            AddRarityFilterBtn(filterRow, "Vermelho", ItemRarity.Legendary, Theme.GetRarityBrush(ItemRarity.Legendary));
            AddRarityFilterBtn(filterRow, "Void", ItemRarity.Void, Theme.GetRarityBrush(ItemRarity.Void));
            AddRarityFilterBtn(filterRow, "Boss", ItemRarity.Boss, Theme.GetRarityBrush(ItemRarity.Boss));
            AddRarityFilterBtn(filterRow, "Lunar", ItemRarity.Lunar, Theme.GetRarityBrush(ItemRarity.Lunar));
            AddRarityFilterBtn(filterRow, "Hallowed", ItemRarity.Hallowed, Theme.GetRarityBrush(ItemRarity.Hallowed));
            AddRarityFilterBtn(filterRow, "Hex", ItemRarity.Hex, Theme.GetRarityBrush(ItemRarity.Hex));
            AddRarityFilterBtn(filterRow, "Equip", ItemRarity.Equipment, Theme.GetRarityBrush(ItemRarity.Equipment));
            AddRarityFilterBtn(filterRow, "Paginas", ItemRarity.Page, Theme.GetRarityBrush(ItemRarity.Page));

            Button sortBtn = Theme.CreateButton(
                _catalogSortByTier ? "Ordem: Tier p/ " + _survivor.Name : "Ordenar por Tier",
                _catalogSortByTier ? Theme.AccentTealSoft : Theme.BgCard,
                _catalogSortByTier ? Theme.AccentTeal : Theme.TextSecondary,
                10.5, new Thickness(9, 4, 9, 4));
            sortBtn.BorderBrush = _catalogSortByTier ? Theme.AccentTeal : Theme.BorderSubtle;
            sortBtn.Margin = new Thickness(6, 0, 0, 4);
            sortBtn.Click += delegate { _catalogSortByTier = !_catalogSortByTier; RenderCatalogView(); };
            filterRow.Children.Add(sortBtn);
            _catalogContent.Children.Add(filterRow);

            List<ItemInfo> items = ItemsCatalog.Search(_catalogSearchText, _catalogRarityFilter);
            if (_catalogSortByTier)
            {
                items.Sort(delegate(ItemInfo a, ItemInfo b)
                {
                    TierEvaluation ea = TierEngine.EvaluateItem(a, _survivor, _run, _stats);
                    TierEvaluation eb = TierEngine.EvaluateItem(b, _survivor, _run, _stats);
                    int r = ((int)eb.Rank).CompareTo((int)ea.Rank);
                    if (r != 0) return r;
                    int sc = eb.Score.CompareTo(ea.Score);
                    if (sc != 0) return sc;
                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                });
            }

            for (int i = 0; i < items.Count; i++)
            {
                ItemInfo it = items[i];
                int count = _run.GetCount(it.Id);
                SolidColorBrush rc = Theme.GetRarityBrush(it.Rarity);
                TierEvaluation eval = TierEngine.EvaluateItem(it, _survivor, _run, _stats);

                Grid row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                Grid icon = Theme.CreateBlitzItemIcon(it, 38, eval.Rank, count);
                icon.Margin = new Thickness(0, 0, 10, 0);
                Grid.SetColumn(icon, 0);
                row.Children.Add(icon);

                StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                StackPanel nameLine = new StackPanel { Orientation = Orientation.Horizontal };
                nameLine.Children.Add(Theme.CreateLabel(it.Name, 12, rc, FontWeights.Bold));
                Border rBadge = Theme.CreateBadge(it.GetRarityLabelPt(), rc, Theme.GetRarityBgBrush(it.Rarity));
                rBadge.Margin = new Thickness(6, 0, 0, 0);
                nameLine.Children.Add(rBadge);
                info.Children.Add(nameLine);
                info.Children.Add(Theme.CreateLabel(it.ShortEffect, 11, Theme.TextPrimary, FontWeights.Normal, true));
                info.Children.Add(Theme.CreateLabel("▸ " + eval.Reason + "  |  Stack: " + it.StackFormula, 10.2, Theme.TextSecondary, FontWeights.Normal, true));
                Grid.SetColumn(info, 1);
                row.Children.Add(info);

                StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
                Button sub = Theme.CreateButton("-", Theme.BgInput, Theme.TextPrimary, 12, new Thickness(8, 2, 8, 2));
                sub.Click += delegate { AddItemToRun(it.Id, -1); };
                TextBlock cnt = new TextBlock
                {
                    Text = count.ToString(),
                    FontFamily = Theme.MonoFont,
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = count > 0 ? Theme.AccentTeal : Theme.TextMuted,
                    Width = 28,
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Button add = Theme.CreateButton("+", Theme.BgInput, Theme.AccentTeal, 12, new Thickness(8, 2, 8, 2));
                add.Click += delegate { AddItemToRun(it.Id, 1); };
                btns.Children.Add(sub);
                btns.Children.Add(cnt);
                btns.Children.Add(add);
                Grid.SetColumn(btns, 2);
                row.Children.Add(btns);

                _catalogContent.Children.Add(new Border
                {
                    Background = Theme.BgCard,
                    BorderBrush = count > 0 ? Theme.AccentTeal : Theme.BorderSubtle,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(9, 6, 9, 6),
                    Margin = new Thickness(0, 0, 0, 5),
                    Child = row
                });
            }
        }

        private void AddRarityFilterBtn(WrapPanel parent, string label, ItemRarity? rarity, SolidColorBrush accent)
        {
            bool active = (_catalogRarityFilter == rarity);
            Button b = Theme.CreateButton(label,
                active ? Theme.AccentTealSoft : Theme.BgCard,
                active ? accent : Theme.TextSecondary,
                10.5, new Thickness(9, 4, 9, 4));
            b.BorderBrush = active ? accent : Theme.BorderSubtle;
            b.Margin = new Thickness(0, 0, 5, 4);
            b.Click += delegate { _catalogRarityFilter = rarity; RenderCatalogView(); };
            parent.Children.Add(b);
        }

        // =========================================================================
        // VIEW 3: SETTINGS & LIVE SYNC DIAGNOSTICS
        // =========================================================================
        private void RenderSettingsView()
        {
            _settingsContent.Children.Clear();

            // 1. Live Sync Card
            StackPanel syncStack = new StackPanel();
            syncStack.Children.Add(Theme.CreateLabel("DETECCAO EM TEMPO REAL (BEPINEX + SCANNER VANILLA)", 12, Theme.AccentTeal, FontWeights.Bold));

            LiveSyncStatus st = _syncStatus ?? new LiveSyncStatus();
            TextBlock statusLine = Theme.CreateLabel(
                string.Format("Fonte ativa: {0}  |  BepInEx: {1}  |  Janela RoR2: {2}",
                    st.ActiveSourceLabel,
                    st.BepInExConnected ? "CONECTADO" : "Aguardando",
                    st.DetectedWindowInfo ?? (st.GameWindowDetected ? "Detectada" : "Nao encontrada")),
                11, st.BlackFrameDetected ? Theme.AccentRed : (st.BepInExConnected ? Theme.AccentTeal : Theme.AccentCyan), FontWeights.SemiBold, true);
            statusLine.Margin = new Thickness(0, 5, 0, 4);
            syncStack.Children.Add(statusLine);

            if (st.BlackFrameDetected)
            {
                syncStack.Children.Add(Theme.CreateLabel(
                    "⚠ CAPTURA PRETA: mude o RoR2 para 'Janela sem Bordas (Borderless)' ou use o mini-mod BepInEx!",
                    11, Theme.AccentRed, FontWeights.Bold, true));
            }

            Border diagBox = new Border
            {
                Background = Theme.BgInput,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 2, 0, 6)
            };
            StackPanel diagStack = new StackPanel();
            diagStack.Children.Add(Theme.CreateLabel("Ultimo evento: " + (st.LastEventText ?? "-"), 10.5, Theme.TextPrimary, FontWeights.SemiBold, true));
            diagStack.Children.Add(Theme.CreateLabel("Texto OCR bruto: " + (st.LastRawOcrPreview ?? "-"), 10, Theme.TextSecondary, FontWeights.Normal, true));
            diagStack.Children.Add(Theme.CreateLabel("Diagnostico BepInEx: " + ReadBepInExDiagnosticLine(), 10, Theme.AccentGold, FontWeights.SemiBold, true));
            Button diagScanBtn = Theme.CreateButton("Testar Scan OCR Agora (Alt+S)", Theme.AccentTealSoft, Theme.AccentTeal, 10.5, new Thickness(9, 4, 9, 4));
            diagScanBtn.HorizontalAlignment = HorizontalAlignment.Left;
            diagScanBtn.Margin = new Thickness(0, 5, 0, 0);
            diagScanBtn.Click += delegate { if (RequestScanNow != null) RequestScanNow(); };
            diagStack.Children.Add(diagScanBtn);
            diagBox.Child = diagStack;
            syncStack.Children.Add(diagBox);

            SyncMode curSync = (SyncMode)_settings.SyncModeValue;
            AddSyncModeOptionCard(syncStack, curSync, SyncMode.Auto,
                "Automatico (Recomendado): BepInEx se conectado, senao Scanner Vanilla (OCR)",
                "Com BepInEx recebe stats reais do CharacterBody, inventario, itens no chao e telas de selecao a cada 0.35s.");
            AddSyncModeOptionCard(syncStack, curSync, SyncMode.BepInExOnly,
                "Somente BepInEx Bridge (build-all.bat instala automaticamente)",
                "Usa exclusivamente o mini-mod somente leitura.");
            AddSyncModeOptionCard(syncStack, curSync, SyncMode.ScreenScannerOnly,
                "Somente Scanner Visual Vanilla (100% Sem Mods)",
                "Le banners de coleta, Stage, Tempo e Nivel via Windows OCR.");
            AddSyncModeOptionCard(syncStack, curSync, SyncMode.ManualOnly,
                "Somente Manual",
                "Desliga todas as leituras automaticas.");

            Border syncCard = Theme.CreateCard(syncStack, new Thickness(12), Theme.AccentTeal);
            syncCard.Margin = new Thickness(0, 0, 0, 10);
            _settingsContent.Children.Add(syncCard);

            // 2. Display Modes Card
            StackPanel modeStack = new StackPanel();
            modeStack.Children.Add(Theme.CreateLabel("MODO DE EXIBICAO (Alt+M alterna rapidamente)", 12, Theme.AccentGold, FontWeights.Bold));
            AddModeOptionCard(modeStack, DisplayMode.MiniHudAlwaysOn, "1. Mini-HUD Compacto Sempre Visivel (Click-Through) + Alt+R Painel",
                "HUD compacto por cima do jogo sem atrapalhar a mira + Popup ao vivo de itens no chao/selecoes.");
            AddModeOptionCard(modeStack, DisplayMode.OnDemandOverlay, "2. Sob Demanda (Oculto durante a gameplay)",
                "Aparece apenas quando voce aperta Alt+R.");
            AddModeOptionCard(modeStack, DisplayMode.SecondMonitorWindow, "3. Janela Fixa para Segundo Monitor",
                "Janela interativa normal estilo Blitz no 2o monitor.");
            Border modeCard = Theme.CreateCard(modeStack);
            modeCard.Margin = new Thickness(0, 0, 0, 10);
            _settingsContent.Children.Add(modeCard);

            // 3. Monitor, Anchor, Opacity & Checkboxes
            StackPanel cfgStack = new StackPanel();
            cfgStack.Children.Add(Theme.CreateLabel("MONITOR, POSICAO E TRANSPARENCIA", 12, Theme.AccentCyan, FontWeights.Bold));

            List<MonitorDisplayInfo> monitors = Win32OverlayHelper.GetMonitors();
            WrapPanel monRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 6) };
            monRow.Children.Add(Theme.CreateLabel("Monitor alvo: ", 11, Theme.TextSecondary, FontWeights.SemiBold));
            for (int i = 0; i < monitors.Count; i++)
            {
                int idx = i;
                bool active = (_settings.MonitorIndex == idx);
                Button mb = Theme.CreateButton(monitors[i].DisplayName,
                    active ? Theme.AccentTealSoft : Theme.BgInput,
                    active ? Theme.AccentTeal : Theme.TextSecondary, 10.5, new Thickness(9, 4, 9, 4));
                mb.Margin = new Thickness(4, 0, 4, 3);
                mb.Click += delegate { _settings.MonitorIndex = idx; if (SettingsChanged != null) SettingsChanged(); };
                monRow.Children.Add(mb);
            }
            cfgStack.Children.Add(monRow);

            WrapPanel anchorRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 6) };
            anchorRow.Children.Add(Theme.CreateLabel("Mini-HUD: ", 11, Theme.TextSecondary, FontWeights.SemiBold));
            AddAnchorBtn(anchorRow, "Topo Dir", MiniHudAnchor.TopRight);
            AddAnchorBtn(anchorRow, "Topo Esq", MiniHudAnchor.TopLeft);
            AddAnchorBtn(anchorRow, "Baixo Dir", MiniHudAnchor.BottomRight);
            AddAnchorBtn(anchorRow, "Baixo Esq", MiniHudAnchor.BottomLeft);
            Button lockBtn = Theme.CreateButton(_settings.MiniHudClickThrough ? "Destravar p/ Arrastar (Alt+L)" : "Travar Click-Through (Alt+L)",
                Theme.BrushFromHex("#24F59E0B"), Theme.AccentGold, 10.5, new Thickness(9, 3, 9, 3));
            lockBtn.Margin = new Thickness(6, 0, 0, 0);
            lockBtn.Click += delegate { if (RequestToggleMiniHudLock != null) RequestToggleMiniHudLock(); };
            anchorRow.Children.Add(lockBtn);
            cfgStack.Children.Add(anchorRow);

            cfgStack.Children.Add(CreateOpacityRow("Opacidade do Painel:", _settings.PanelOpacity, delegate(double v)
            {
                _settings.PanelOpacity = v;
                Opacity = v;
                if (SettingsChanged != null) SettingsChanged();
            }));
            cfgStack.Children.Add(CreateOpacityRow("Opacidade do Mini-HUD:", _settings.MiniHudOpacity, delegate(double v)
            {
                _settings.MiniHudOpacity = v;
                if (SettingsChanged != null) SettingsChanged();
            }));

            CheckBox topChk = new CheckBox
            {
                Content = "Manter 'Sempre no Topo' no Modo 2o Monitor",
                IsChecked = _settings.TopmostInSecondMonitor,
                Foreground = Theme.TextPrimary,
                FontFamily = Theme.MainFont,
                FontSize = 11.2,
                Margin = new Thickness(0, 8, 0, 0)
            };
            topChk.Checked += delegate { _settings.TopmostInSecondMonitor = true; if (SettingsChanged != null) SettingsChanged(); };
            topChk.Unchecked += delegate { _settings.TopmostInSecondMonitor = false; if (SettingsChanged != null) SettingsChanged(); };
            cfgStack.Children.Add(topChk);

            CheckBox lootChk = new CheckBox
            {
                Content = "Mostrar Popup Flutuante ao Vivo de Itens no Chao / Multishops / Selecoes com Tiers",
                IsChecked = _settings.ShowLiveLootPopup,
                Foreground = Theme.AccentGold,
                FontFamily = Theme.MainFont,
                FontSize = 11.2,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 6, 0, 0)
            };
            lootChk.Checked += delegate { _settings.ShowLiveLootPopup = true; if (SettingsChanged != null) SettingsChanged(); };
            lootChk.Unchecked += delegate { _settings.ShowLiveLootPopup = false; if (SettingsChanged != null) SettingsChanged(); };
            cfgStack.Children.Add(lootChk);

            _settingsContent.Children.Add(Theme.CreateCard(cfgStack));
        }

        // ================= SMALL HELPERS =================
        private static string ReadBepInExDiagnosticLine()
        {
            try
            {
                string[] candidates = new string[]
                {
                    @"C:\Program Files (x86)\Steam\steamapps\common\Risk of Rain 2",
                    @"C:\Program Files\Steam\steamapps\common\Risk of Rain 2",
                    @"D:\SteamLibrary\steamapps\common\Risk of Rain 2"
                };
                for (int i = 0; i < candidates.Length; i++)
                {
                    string g = candidates[i];
                    if (!System.IO.Directory.Exists(g)) continue;

                    bool hasWinhttp = System.IO.File.Exists(System.IO.Path.Combine(g, "winhttp.dll"));
                    bool hasPlugin = System.IO.File.Exists(System.IO.Path.Combine(g, @"BepInEx\plugins\RoR2CompanionBridge\RoR2CompanionBridge.dll"));
                    string logPath = System.IO.Path.Combine(g, @"BepInEx\LogOutput.log");
                    if (!hasWinhttp || !hasPlugin)
                    {
                        return string.Format("Instalacao incompleta (winhttp={0}, plugin={1}) — rode build-all.bat!", hasWinhttp, hasPlugin);
                    }
                    if (!System.IO.File.Exists(logPath))
                    {
                        return "BepInEx instalado, mas LogOutput.log ainda nao existe (reinicie o Risk of Rain 2 pela Steam!).";
                    }

                    List<string> linesList = new List<string>();
                    using (System.IO.FileStream fs = new System.IO.FileStream(logPath, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite))
                    using (System.IO.StreamReader sr = new System.IO.StreamReader(fs))
                    {
                        string lnRead;
                        while ((lnRead = sr.ReadLine()) != null) linesList.Add(lnRead);
                    }
                    string[] lines = linesList.ToArray();
                    string foundBridge = null;
                    string foundError = null;
                    for (int l = lines.Length - 1; l >= 0; l--)
                    {
                        string ln = lines[l];
                        if (foundBridge == null && ln.IndexOf("RoR2 Companion", StringComparison.OrdinalIgnoreCase) >= 0)
                            foundBridge = ln.Trim();
                        if (foundError == null && (ln.IndexOf("RoR2CompanionBridge", StringComparison.OrdinalIgnoreCase) >= 0 || ln.IndexOf("Error", StringComparison.OrdinalIgnoreCase) >= 0 || ln.IndexOf("Exception", StringComparison.OrdinalIgnoreCase) >= 0))
                            foundError = ln.Trim();
                    }
                    if (foundError != null && foundBridge == null) return "ERRO no BepInEx: " + foundError;
                    if (foundBridge != null) return "OK (" + foundBridge + ")" + (foundError != null ? " | Ultimo erro: " + foundError : "");
                    return "BepInEx rodando (" + lines.Length + " linhas no log), mas plugin RoR2CompanionBridge nao apareceu no log!";
                }
            }
            catch (Exception ex)
            {
                return "Nao foi possivel ler log: " + ex.Message;
            }
            return "Pasta padrao do RoR2 nao encontrada automaticamente.";
        }

        private string BuildItemTooltip(ItemInfo item, TierEvaluation eval)
        {
            return string.Format("{0} [{1}] — Tier p/ {2}: [{3}]\n{4}\nStack: {5}\n▸ {6}\n\nClique Esq: +1  |  Clique Dir: -1",
                item.Name, item.GetRarityLabelPt(), _survivor != null ? _survivor.Name : "Survivor",
                eval.TierLabel, item.ShortEffect, item.StackFormula, eval.Reason);
        }

        private string GetPrimaryBuildName(SurvivorInfo sv)
        {
            if (sv.ScalesWithMaxHealth) return "HP Growth Tank";
            if (sv.ScalesWithDrones) return "Drone Fleet Proc";
            if (sv.ScrapGrantsPassiveBuffs) return "Scrap Brawler";
            if (sv.UsesStationaryTurrets) return "Bungus Turrets";
            if (sv.ConvertsCritToCritDamage) return "Weakpoint One-Shot";
            if (sv.IsBurstHeavy && sv.IsMelee) return "Melee Burst / Bands";
            if (sv.IsBurstHeavy) return "Burst & Bands";
            if (sv.IsProcHeavy) return "On-Hit Proc Chain";
            return "Core Meta";
        }

        private string GetSelectedBuildLabel()
        {
            if (_selectedPlaystyleIndex == 1) return "Eclipse / Defesa";
            if (_selectedPlaystyleIndex == 2) return "Void & Hallowed Endgame";
            return GetPrimaryBuildName(_survivor);
        }

        private List<string> GetPlaystylePreviewIds(int idx)
        {
            if (idx == 1) return new List<string> { "opal", "saferspaces" };
            if (idx == 2) return new List<string> { "polylute", "plasmashrimp" };
            return _survivor.CoreItemIds.Count >= 2
                ? new List<string> { _survivor.CoreItemIds[0], _survivor.CoreItemIds[1] }
                : new List<string> { "glasses", "atg" };
        }

        private int CalcBuildCompletionPct(int idx)
        {
            List<string> target = idx == 0 ? _survivor.CoreItemIds
                : (idx == 1 ? new List<string> { "hoof", "opal", "saferspaces", "feather", "rap", "wungus" }
                    : new List<string> { "polylute", "plasmashrimp", "saferspaces", "clover", "icbm", "stainedscimitar" });
            if (target.Count == 0) return 0;
            int owned = 0;
            for (int i = 0; i < target.Count; i++)
                if (_run.GetCount(target[i]) > 0) owned++;
            return (int)Math.Round((owned * 100.0) / target.Count);
        }

        private List<string> FilterByRarity(List<string> primary, List<string> secondary, ItemRarity rarity, int max)
        {
            List<string> res = new List<string>();
            Action<List<string>> scan = delegate(List<string> src)
            {
                for (int i = 0; i < src.Count && res.Count < max; i++)
                {
                    ItemInfo it = ItemsCatalog.GetById(src[i]);
                    if (it != null && it.Rarity == rarity && !res.Contains(it.Id))
                        res.Add(it.Id);
                }
            };
            scan(primary);
            scan(secondary);
            string[] defaults = new string[] { "hoof", "glasses", "syringe", "gasoline", "opal", "delicatewatch" };
            for (int i = 0; i < defaults.Length && res.Count < max; i++)
                if (!res.Contains(defaults[i]) && !_survivor.AvoidItemIds.Contains(defaults[i]))
                    res.Add(defaults[i]);
            return res;
        }

        private List<string> FilterByHighTier(List<string> primary, List<string> secondary, int max)
        {
            List<string> res = new List<string>();
            Action<List<string>> scan = delegate(List<string> src)
            {
                for (int i = 0; i < src.Count && res.Count < max; i++)
                {
                    ItemInfo it = ItemsCatalog.GetById(src[i]);
                    if (it != null && (it.Rarity == ItemRarity.Legendary || it.Rarity == ItemRarity.Void || it.Rarity == ItemRarity.Boss || it.Rarity == ItemRarity.Hallowed) && !res.Contains(it.Id))
                        res.Add(it.Id);
                }
            };
            scan(primary);
            scan(secondary);
            return res;
        }

        private static SolidColorBrush GetSkillSlotColor(string slot)
        {
            if (slot == "M1") return Theme.AccentRed;
            if (slot == "M2") return Theme.AccentTeal;
            if (slot == "Shift") return Theme.AccentBlue;
            if (slot == "R") return Theme.AccentGold;
            return Theme.AccentPurple;
        }

        private void AddStatRow(StackPanel parent, string label, string value, SolidColorBrush valBrush)
        {
            DockPanel row = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
            TextBlock l = Theme.CreateLabel(label, 11, Theme.TextSecondary);
            TextBlock v = new TextBlock
            {
                Text = value,
                FontFamily = Theme.MonoFont,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = valBrush,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(v, Dock.Right);
            row.Children.Add(v);
            row.Children.Add(l);
            parent.Children.Add(row);
        }

        private UIElement CreateProgressRow(string label, double current, double max, SolidColorBrush fill)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 5, 0, 2) };
            DockPanel top = new DockPanel();
            top.Children.Add(Theme.CreateLabel(label, 10.5, Theme.TextSecondary));
            TextBlock val = new TextBlock
            {
                Text = max == 4.0 ? string.Format("{0:0}/{1:0}", current, max) : string.Format("{0:0.0}%", current),
                FontFamily = Theme.MonoFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = fill
            };
            DockPanel.SetDock(val, Dock.Right);
            top.Children.Insert(0, val);
            sp.Children.Add(top);

            double pct = Math.Max(0.0, Math.Min(1.0, current / max));
            Grid barTrack = new Grid { Height = 6, Margin = new Thickness(0, 3, 0, 0) };
            barTrack.Children.Add(new Border { Background = Theme.BgInput, CornerRadius = new CornerRadius(3) });
            barTrack.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, pct), GridUnitType.Star) });
            barTrack.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, 1.0 - pct), GridUnitType.Star) });
            if (pct > 0.0)
            {
                Border barFill = new Border { Background = fill, CornerRadius = new CornerRadius(3) };
                Grid.SetColumn(barFill, 0);
                barTrack.Children.Add(barFill);
            }
            sp.Children.Add(barTrack);
            return sp;
        }

        private void AddSyncModeOptionCard(StackPanel parent, SyncMode current, SyncMode mode, string title, string desc)
        {
            bool active = (current == mode);
            StackPanel sp = new StackPanel();
            sp.Children.Add(Theme.CreateLabel((active ? "● " : "○ ") + title, 11.2, active ? Theme.AccentTeal : Theme.TextPrimary, FontWeights.Bold, true));
            TextBlock d = Theme.CreateLabel(desc, 10.4, Theme.TextSecondary, FontWeights.Normal, true);
            d.Margin = new Thickness(14, 2, 0, 0);
            sp.Children.Add(d);

            Border card = new Border
            {
                Background = active ? Theme.AccentTealSoft : Theme.BgInput,
                BorderBrush = active ? Theme.AccentTeal : Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 5, 0, 0),
                Cursor = Cursors.Hand,
                Child = sp
            };
            card.MouseLeftButtonUp += delegate
            {
                _settings.SyncModeValue = (int)mode;
                if (SyncModeChanged != null) SyncModeChanged(mode);
            };
            parent.Children.Add(card);
        }

        private void AddModeOptionCard(StackPanel parent, DisplayMode mode, string title, string desc)
        {
            bool active = (_settings.Mode == mode);
            StackPanel sp = new StackPanel();
            sp.Children.Add(Theme.CreateLabel((active ? "● " : "○ ") + title, 11.2, active ? Theme.AccentGold : Theme.TextPrimary, FontWeights.Bold, true));
            TextBlock d = Theme.CreateLabel(desc, 10.4, Theme.TextSecondary, FontWeights.Normal, true);
            d.Margin = new Thickness(14, 2, 0, 0);
            sp.Children.Add(d);

            Border card = new Border
            {
                Background = active ? Theme.BrushFromHex("#1FF59E0B") : Theme.BgInput,
                BorderBrush = active ? Theme.AccentGold : Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 5, 0, 0),
                Cursor = Cursors.Hand,
                Child = sp
            };
            card.MouseLeftButtonUp += delegate { NotifyDisplayMode(mode); };
            parent.Children.Add(card);
        }

        private void AddAnchorBtn(WrapPanel parent, string label, MiniHudAnchor anchor)
        {
            bool active = (_settings.Anchor == anchor);
            Button b = Theme.CreateButton(label,
                active ? Theme.AccentTealSoft : Theme.BgInput,
                active ? Theme.AccentTeal : Theme.TextSecondary, 10.2, new Thickness(8, 3, 8, 3));
            b.Margin = new Thickness(3, 0, 3, 0);
            b.Click += delegate { _settings.Anchor = anchor; if (SettingsChanged != null) SettingsChanged(); };
            parent.Children.Add(b);
        }

        private UIElement CreateOpacityRow(string label, double initial, Action<double> onChange)
        {
            DockPanel row = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
            TextBlock lbl = Theme.CreateLabel(label, 11, Theme.TextSecondary, FontWeights.SemiBold);
            lbl.Width = 160;
            lbl.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(lbl, Dock.Left);
            row.Children.Add(lbl);

            TextBlock pct = new TextBlock
            {
                Text = string.Format("{0:0}%", initial * 100),
                FontFamily = Theme.MonoFont,
                FontSize = 11,
                Foreground = Theme.AccentTeal,
                Width = 42,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(pct, Dock.Right);
            row.Children.Add(pct);

            Slider sl = new Slider
            {
                Minimum = 0.55,
                Maximum = 1.0,
                Value = Math.Max(0.55, Math.Min(1.0, initial)),
                TickFrequency = 0.05,
                IsSnapToTickEnabled = true,
                VerticalAlignment = VerticalAlignment.Center
            };
            sl.ValueChanged += delegate
            {
                pct.Text = string.Format("{0:0}%", sl.Value * 100);
                onChange(sl.Value);
            };
            row.Children.Add(sl);
            return row;
        }
    }
}
