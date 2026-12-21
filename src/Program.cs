using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using RoR2Companion.Data;
using RoR2Companion.Engine;
using RoR2Companion.LiveSync;
using RoR2Companion.UI;

namespace RoR2Companion
{
    public class CompanionApp : Application
    {
        private AppSettings _settings;
        private RunState _run;
        private MainOverlayWindow _mainWindow;
        private MiniHudWindow _miniHud;
        private LiveLootOverlayWindow _liveLootPopup;
        private SelectionBadgesOverlayWindow _selectionBadgesOverlay;
        private Window _hotkeyHostWindow;
        private DispatcherTimer _runTimer;
        private DispatcherTimer _topmostTimer;
        private DispatcherTimer _syncWatchdogTimer;
        private bool _runTimerActive;
        private System.Windows.Forms.NotifyIcon _trayIcon;

        private LocalBridgeServer _bridgeServer;
        private ScreenScannerService _screenScanner;
        private LiveSyncStatus _syncStatus;
        private BridgeLiveStats _liveBodyStats;
        private bool _isInActiveMatch;
        private bool _isGamePaused;
        private bool _mainWindowDirty;
        private string _lastSavedRunSig = "";
        private string _lastGameSurvivorId;
        private DateTime _lastAssetsMarkerUtc;
        private ActiveSelectionState _liveSelection;
        private List<WorldLootItem> _liveGroundItems = new List<WorldLootItem>();

        [STAThread]
        public static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
            {
                RunSelfTest();
                return;
            }

            CompanionApp app = new CompanionApp();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.Run();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _settings = StorageService.LoadSettings();
            _run = StorageService.LoadRunState();
            _syncStatus = new LiveSyncStatus();

            // Invisible host window so global hotkeys work even when UI windows are hidden
            _hotkeyHostWindow = new Window
            {
                Width = 0,
                Height = 0,
                WindowStyle = WindowStyle.None,
                ShowInTaskbar = false,
                ShowActivated = false,
                Visibility = Visibility.Hidden
            };
            Win32OverlayHelper.AttachHotkeys(
                _hotkeyHostWindow,
                OnTogglePanelHotkey,
                OnCycleModeHotkey,
                OnToggleMiniHudLockHotkey,
                OnScanNowHotkey);

            _miniHud = new MiniHudWindow(delegate(double x, double y)
            {
                _settings.Anchor = MiniHudAnchor.Custom;
                _settings.MiniHudX = x;
                _settings.MiniHudY = y;
                StorageService.SaveSettings(_settings);
            });

            _liveLootPopup = new LiveLootOverlayWindow();
            _selectionBadgesOverlay = new SelectionBadgesOverlayWindow();

            _mainWindow = new MainOverlayWindow(_run, _settings);
            _mainWindow.RunStateChanged += RefreshAll;
            _mainWindow.DisplayModeChanged += ApplyDisplayMode;
            _mainWindow.SyncModeChanged += ApplySyncMode;
            _mainWindow.RequestScanNow += OnScanNowHotkey;
            _mainWindow.SettingsChanged += OnSettingsChanged;
            _mainWindow.RequestHide += HideMainPanel;
            _mainWindow.RequestExit += ShutdownCompanion;
            _mainWindow.RequestToggleMiniHudLock += OnToggleMiniHudLockHotkey;
            _mainWindow.NewRunRequested += delegate
            {
                string keepSurvivor = _run.SelectedSurvivorId;
                _run = new RunState { SelectedSurvivorId = keepSurvivor, Level = 1, Stage = 1, Drones = 0, ElapsedSeconds = 0 };
                _liveBodyStats = null;
                _runTimerActive = false;
                _mainWindow.UpdateTimerOnly(0, false);
                RefreshAll();
            };
            _mainWindow.Closing += delegate(object s, System.ComponentModel.CancelEventArgs ce)
            {
                ce.Cancel = true;
                HideMainPanel();
            };

            // Start Dual Live Sync Engines (BepInEx Local Bridge + Vanilla Windows OCR Scanner)
            _bridgeServer = new LocalBridgeServer();
            _bridgeServer.SnapshotReceived += OnLiveSnapshotFromBackground;
            _bridgeServer.Start();

            _screenScanner = new ScreenScannerService();
            _screenScanner.SnapshotDetected += OnLiveSnapshotFromBackground;
            _screenScanner.DiagnosticLog += delegate(string msg)
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _syncStatus.LastEventText = msg;
                    _syncStatus.BlackFrameDetected = _screenScanner.IsBlackFrameDetected;
                    _syncStatus.DetectedWindowInfo = _screenScanner.DetectedWindowInfo;
                    _syncStatus.LastRawOcrPreview = _screenScanner.LastRawOcrPreview;
                    _mainWindow.UpdateSyncBadge(_syncStatus);
                    RefreshAll();
                }));
            };

            SetupTrayIcon();

            // 1-second local fallback timer (paused automatically when BepInEx is streaming live time)
            _runTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _runTimer.Tick += delegate
            {
                if (_runTimerActive && (_bridgeServer == null || !_bridgeServer.IsConnected))
                {
                    _run.ElapsedSeconds++;
                    RefreshTimerDisplays();
                }
            };
            _runTimer.Start();

            // Gentle 8s topmost reinforcement (avoids frequent SetWindowPos DWM stalls over DirectX!)
            _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
            _topmostTimer.Tick += delegate
            {
                if (_miniHud != null && _miniHud.IsVisible)
                    Win32OverlayHelper.ReinforceTopmost(_miniHud, true);
                if (_liveLootPopup != null && _liveLootPopup.IsVisible)
                    Win32OverlayHelper.ReinforceTopmost(_liveLootPopup, true);
                if (_selectionBadgesOverlay != null && _selectionBadgesOverlay.IsVisible)
                    Win32OverlayHelper.ReinforceTopmost(_selectionBadgesOverlay, true);
                if (_mainWindow != null && _mainWindow.IsVisible && _settings.Mode != DisplayMode.SecondMonitorWindow)
                    Win32OverlayHelper.ReinforceTopmost(_mainWindow, true);
            };
            _topmostTimer.Start();

            // 2-second live sync watchdog (handles Auto fallback + auto-reloads icons when BepInEx exports in-game textures!)
            _syncWatchdogTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _syncWatchdogTimer.Tick += delegate
            {
                try
                {
                    if (System.IO.File.Exists(AssetIconLoader.ExportMarkerPath))
                    {
                        DateTime wt = System.IO.File.GetLastWriteTimeUtc(AssetIconLoader.ExportMarkerPath);
                        if (wt > _lastAssetsMarkerUtc)
                        {
                            _lastAssetsMarkerUtc = wt;
                            AssetIconLoader.ClearCache();
                            RefreshAll();
                        }
                    }
                }
                catch { }
                UpdateSyncRouting();
            };
            _syncWatchdogTimer.Start();

            ApplySyncMode((SyncMode)_settings.SyncModeValue);
            RefreshAll();
            ApplyDisplayMode(_settings.Mode);
            ShowMainPanel();
        }

        private void OnLiveSnapshotFromBackground(LiveRunSnapshot snap)
        {
            if (snap == null) return;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                SyncMode mode = (SyncMode)_settings.SyncModeValue;
                if (mode == SyncMode.ManualOnly) return;
                if (mode == SyncMode.BepInExOnly && snap.Source != "BepInEx") return;
                if (mode == SyncMode.ScreenScannerOnly && snap.Source != "VanillaOCR") return;
                if (mode == SyncMode.Auto && snap.Source == "VanillaOCR" && _bridgeServer != null && _bridgeServer.IsConnected)
                    return; // BepInEx has priority when connected

                bool changed = false;
                bool worldOverlayChanged = false;
                bool timerOnlyChanged = false;

                if (snap.Source == "BepInEx")
                {
                    if (_isInActiveMatch != snap.InRun)
                    {
                        _isInActiveMatch = snap.InRun;
                        changed = true;
                    }
                    if (_isGamePaused != snap.IsPaused)
                    {
                        _isGamePaused = snap.IsPaused;
                        worldOverlayChanged = true;
                    }

                    // Auto-switch survivor both in Character Select Lobby AND in-run whenever the game survivor changes!
                    if (!string.IsNullOrEmpty(snap.SurvivorId))
                    {
                        if (!string.Equals(_lastGameSurvivorId, snap.SurvivorId, StringComparison.OrdinalIgnoreCase))
                        {
                            _lastGameSurvivorId = snap.SurvivorId;
                            if (!string.Equals(_run.SelectedSurvivorId, snap.SurvivorId, StringComparison.OrdinalIgnoreCase))
                            {
                                _run.SelectedSurvivorId = snap.SurvivorId;
                                changed = true;
                            }
                        }
                    }
                    else if (!snap.InRun)
                    {
                        _lastGameSurvivorId = null;
                    }
                }
                else
                {
                    if (snap.Stage.HasValue || snap.Level.HasValue || !string.IsNullOrEmpty(snap.AddedItemId))
                    {
                        if (!_isInActiveMatch) { _isInActiveMatch = true; changed = true; }
                    }
                    if (!string.IsNullOrEmpty(snap.SurvivorId) &&
                        !string.Equals(_run.SelectedSurvivorId, snap.SurvivorId, StringComparison.OrdinalIgnoreCase))
                    {
                        _run.SelectedSurvivorId = snap.SurvivorId;
                        changed = true;
                    }
                }

                if (snap.InRun && snap.Level.HasValue && snap.Level.Value != _run.Level)
                {
                    _run.Level = Math.Max(1, Math.Min(99, snap.Level.Value));
                    changed = true;
                }

                if (snap.InRun && snap.Stage.HasValue && snap.Stage.Value != _run.Stage)
                {
                    _run.Stage = Math.Max(1, Math.Min(99, snap.Stage.Value));
                    changed = true;
                }

                if (snap.InRun && snap.Drones.HasValue && snap.Drones.Value != _run.Drones)
                {
                    _run.Drones = Math.Max(0, Math.Min(50, snap.Drones.Value));
                    changed = true;
                }

                if (snap.InRun && snap.ElapsedSeconds.HasValue && Math.Abs(snap.ElapsedSeconds.Value - _run.ElapsedSeconds) >= 1)
                {
                    _run.ElapsedSeconds = Math.Max(0, snap.ElapsedSeconds.Value);
                    timerOnlyChanged = true;
                }

                if (snap.FullInventoryReplace && snap.InRun)
                {
                    if (!AreInventoriesEqual(_run.Inventory, snap.Inventory))
                    {
                        _run.Inventory = new Dictionary<string, int>(snap.Inventory, StringComparer.OrdinalIgnoreCase);
                        changed = true;
                    }
                }
                else if (!string.IsNullOrEmpty(snap.AddedItemId))
                {
                    _run.AddItem(snap.AddedItemId, 1);
                    changed = true;
                }

                // Update live ground items, real-time CharacterBody stats & open item selection screen
                if (snap.Source == "BepInEx")
                {
                    if (!snap.InRun)
                    {
                        if (_liveBodyStats != null) { _liveBodyStats = null; changed = true; }
                    }
                    else if (snap.LiveStats != null && snap.LiveStats.HasBody)
                    {
                        if (!AreLiveStatsEqual(_liveBodyStats, snap.LiveStats))
                        {
                            _liveBodyStats = snap.LiveStats;
                            changed = true;
                        }
                    }

                    if (!AreGroundListsEqual(_liveGroundItems, snap.NearbyGroundItems))
                    {
                        _liveGroundItems = snap.NearbyGroundItems ?? new List<WorldLootItem>();
                        worldOverlayChanged = true;
                    }
                    if (!AreSelectionsEqual(_liveSelection, snap.ActiveSelection))
                    {
                        _liveSelection = snap.ActiveSelection;
                        worldOverlayChanged = true;
                    }
                }

                _syncStatus.LastEventText = snap.StatusMessage ?? (snap.Source + " atualizado");
                _syncStatus.LastUpdateUtc = DateTime.UtcNow;

                // INSTANT PATH: update on-screen selection badges & loot popup FIRST (<1ms) before any heavy UI/disk work!
                if (worldOverlayChanged && !changed)
                {
                    SurvivorInfo svFast = SurvivorsCatalog.GetById(_run.SelectedSurvivorId);
                    CalculatedStats stFast = ComputeCurrentStats(svFast);
                    UpdateLiveLootPopup(svFast, stFast);
                    if (_mainWindow != null && _mainWindow.IsVisible)
                    {
                        DecisionReport rpFast = DecisionEngine.Evaluate(svFast, _run, stFast);
                        _mainWindow.UpdateAll(svFast, _run, stFast, rpFast, _settings, _syncStatus, _liveSelection, _liveGroundItems);
                    }
                    UpdateSyncRouting();
                    return;
                }

                UpdateSyncRouting();

                if (changed)
                {
                    RefreshAll();
                }
                else
                {
                    if (timerOnlyChanged)
                    {
                        RefreshTimerDisplays();
                    }
                    _mainWindow.UpdateSyncBadge(_syncStatus);
                }
            }));
        }

        private static bool AreLiveStatsEqual(BridgeLiveStats a, BridgeLiveStats b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            return a.HasBody == b.HasBody
                && Math.Abs(a.AttackSpeedPct - b.AttackSpeedPct) < 0.2
                && Math.Abs(a.MoveSpeedPct - b.MoveSpeedPct) < 0.2
                && Math.Abs(a.CritChance - b.CritChance) < 0.2
                && Math.Abs(a.BleedChance - b.BleedChance) < 0.2
                && Math.Abs(a.Armor - b.Armor) < 0.2
                && Math.Abs(a.MaxHealth - b.MaxHealth) < 0.5
                && Math.Abs(a.MaxShield - b.MaxShield) < 0.5
                && Math.Abs(a.Damage - b.Damage) < 0.2
                && a.Luck == b.Luck
                && a.ExtraJumps == b.ExtraJumps;
        }

        private static bool AreGroundListsEqual(List<WorldLootItem> a, List<WorldLootItem> b)
        {
            int ca = a != null ? a.Count : 0;
            int cb = b != null ? b.Count : 0;
            if (ca != cb) return false;
            for (int i = 0; i < ca; i++)
            {
                if (a[i].ItemId != b[i].ItemId || a[i].IsTargeted != b[i].IsTargeted || a[i].SourceKind != b[i].SourceKind)
                    return false;
            }
            return true;
        }

        private static bool AreSelectionsEqual(ActiveSelectionState a, ActiveSelectionState b)
        {
            bool oa = a != null && a.IsOpen;
            bool ob = b != null && b.IsOpen;
            if (oa != ob) return false;
            if (!oa) return true;
            if (a.Title != b.Title) return false;
            int ca = a.OptionSlots != null ? a.OptionSlots.Count : 0;
            int cb = b.OptionSlots != null ? b.OptionSlots.Count : 0;
            if (ca != cb) return false;
            for (int i = 0; i < ca; i++)
            {
                if (a.OptionSlots[i].ItemId != b.OptionSlots[i].ItemId
                    || Math.Abs(a.OptionSlots[i].XPct - b.OptionSlots[i].XPct) > 0.005
                    || Math.Abs(a.OptionSlots[i].YPct - b.OptionSlots[i].YPct) > 0.005)
                    return false;
            }
            return true;
        }

        private static bool AreInventoriesEqual(Dictionary<string, int> a, Dictionary<string, int> b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            if (a.Count != b.Count) return false;
            foreach (var kv in a)
            {
                int bv;
                if (!b.TryGetValue(kv.Key, out bv) || bv != kv.Value)
                    return false;
            }
            return true;
        }

        private void ApplySyncMode(SyncMode mode)
        {
            _settings.SyncModeValue = (int)mode;
            StorageService.SaveSettings(_settings);
            UpdateSyncRouting();
            RefreshAll();
        }

        private void UpdateSyncRouting()
        {
            SyncMode mode = (SyncMode)_settings.SyncModeValue;
            bool bepConnected = (_bridgeServer != null && _bridgeServer.IsConnected);

            bool shouldRunScanner = false;
            if (mode == SyncMode.ScreenScannerOnly)
            {
                shouldRunScanner = true;
            }
            else if (mode == SyncMode.Auto && !bepConnected)
            {
                shouldRunScanner = true;
            }

            bool panelBlockingGame = (_mainWindow != null && _mainWindow.IsVisible && _settings.Mode != DisplayMode.SecondMonitorWindow);
            if (_screenScanner != null)
            {
                _screenScanner.SetEnabled(shouldRunScanner && !panelBlockingGame);
            }

            bool prevBep = _syncStatus.BepInExConnected;
            bool prevWin = _syncStatus.GameWindowDetected;
            bool prevMatch = _syncStatus.IsInActiveMatch;

            bool gameWin = bepConnected || (_screenScanner != null && _screenScanner.IsGameWindowDetected);
            string winInfo = bepConnected
                ? "Conectado via BepInEx"
                : ((_screenScanner != null && !string.IsNullOrEmpty(_screenScanner.DetectedWindowInfo))
                    ? _screenScanner.DetectedWindowInfo
                    : "Aguardando...");

            if (!bepConnected && !gameWin)
            {
                _isInActiveMatch = false;
                _lastGameSurvivorId = null;
            }

            _syncStatus.BepInExConnected = bepConnected;
            _syncStatus.ScannerActive = shouldRunScanner;
            _syncStatus.GameWindowDetected = gameWin;
            _syncStatus.IsInActiveMatch = _isInActiveMatch;
            _syncStatus.DetectedWindowInfo = winInfo;
            if (_screenScanner != null)
            {
                _syncStatus.BlackFrameDetected = _screenScanner.IsBlackFrameDetected;
                _syncStatus.LastRawOcrPreview = _screenScanner.LastRawOcrPreview;
            }

            if (bepConnected && (mode == SyncMode.Auto || mode == SyncMode.BepInExOnly))
            {
                _syncStatus.ActiveSourceLabel = "BepInEx Live Bridge";
            }
            else if (shouldRunScanner)
            {
                _syncStatus.ActiveSourceLabel = gameWin ? "Scanner Vanilla (OCR Ativo)" : "Scanner Vanilla (Aguardando RoR2)";
            }
            else if (mode == SyncMode.BepInExOnly)
            {
                _syncStatus.ActiveSourceLabel = "BepInEx (Aguardando conexao...)";
            }
            else
            {
                _syncStatus.ActiveSourceLabel = "Manual";
            }

            if (_mainWindow != null) _mainWindow.UpdateSyncBadge(_syncStatus);
            if ((prevBep != bepConnected || prevWin != gameWin || prevMatch != _isInActiveMatch) && _miniHud != null && _miniHud.IsVisible)
            {
                SurvivorInfo sv = SurvivorsCatalog.GetById(_run.SelectedSurvivorId);
                CalculatedStats st = ComputeCurrentStats(sv);
                DecisionReport rp = DecisionEngine.Evaluate(sv, _run, st);
                _miniHud.UpdateData(sv, _run, st, rp, _settings, _syncStatus);
            }
        }

        private void OnScanNowHotkey()
        {
            if (_screenScanner != null)
            {
                _syncStatus.LastEventText = "Escaneando tela do Risk of Rain 2...";
                _mainWindow.UpdateSyncBadge(_syncStatus);
                _screenScanner.TriggerManualScanNow();
            }
        }

        private void SetupTrayIcon()
        {
            try
            {
                Icon appIcon = null;
                try
                {
                    string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                    if (!string.IsNullOrEmpty(exePath) && System.IO.File.Exists(exePath))
                        appIcon = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
                }
                catch { }

                _trayIcon = new System.Windows.Forms.NotifyIcon
                {
                    Icon = appIcon ?? SystemIcons.Shield,
                    Text = "RoR2 Companion (Alt+R Painel | Alt+S Scan | Alt+M Modo)",
                    Visible = true
                };

                System.Windows.Forms.ContextMenuStrip menu = new System.Windows.Forms.ContextMenuStrip();
                menu.Items.Add("Abrir / Ocultar Painel (Alt+R)", null, delegate { Dispatcher.Invoke(new Action(OnTogglePanelHotkey)); });
                menu.Items.Add("Escanear Tela Agora (Alt+S)", null, delegate { Dispatcher.Invoke(new Action(OnScanNowHotkey)); });
                menu.Items.Add("-");
                menu.Items.Add("Modo 1: Mini-HUD Sempre Visivel", null, delegate { Dispatcher.Invoke(new Action(delegate { ApplyDisplayMode(DisplayMode.MiniHudAlwaysOn); })); });
                menu.Items.Add("Modo 2: Sob Demanda (Oculto)", null, delegate { Dispatcher.Invoke(new Action(delegate { ApplyDisplayMode(DisplayMode.OnDemandOverlay); })); });
                menu.Items.Add("Modo 3: Janela 2o Monitor", null, delegate { Dispatcher.Invoke(new Action(delegate { ApplyDisplayMode(DisplayMode.SecondMonitorWindow); })); });
                menu.Items.Add("-");
                menu.Items.Add("Travar / Destravar Mini-HUD (Alt+L)", null, delegate { Dispatcher.Invoke(new Action(OnToggleMiniHudLockHotkey)); });
                menu.Items.Add("Sair", null, delegate { Dispatcher.Invoke(new Action(ShutdownCompanion)); });

                _trayIcon.ContextMenuStrip = menu;
                _trayIcon.DoubleClick += delegate { Dispatcher.Invoke(new Action(OnTogglePanelHotkey)); };
            }
            catch { }
        }

        private CalculatedStats ComputeCurrentStats(SurvivorInfo survivor)
        {
            CalculatedStats stats = StatsCalculator.Calculate(survivor, _run);
            if (_bridgeServer != null && _bridgeServer.IsConnected && _liveBodyStats != null && _liveBodyStats.HasBody)
            {
                StatsCalculator.ApplyLiveBodyStats(stats, survivor, _liveBodyStats);
            }
            return stats;
        }

        private void RefreshAll()
        {
            SurvivorInfo survivor = SurvivorsCatalog.GetById(_run.SelectedSurvivorId);
            CalculatedStats stats = ComputeCurrentStats(survivor);
            // Update on-screen selection grid & loot popup FIRST for instant zero-lag response!
            UpdateLiveLootPopup(survivor, stats);

            bool needMain = (_mainWindow != null && _mainWindow.IsVisible);
            bool needMini = (_miniHud != null && _miniHud.IsVisible);
            if (needMain || needMini)
            {
                DecisionReport report = DecisionEngine.Evaluate(survivor, _run, stats);
                if (needMain)
                {
                    _mainWindow.UpdateAll(survivor, _run, stats, report, _settings, _syncStatus, _liveSelection, _liveGroundItems);
                    _mainWindowDirty = false;
                }
                else
                {
                    _mainWindowDirty = true;
                }
                if (needMini)
                {
                    _miniHud.UpdateData(survivor, _run, stats, report, _settings, _syncStatus);
                }
            }
            else
            {
                _mainWindowDirty = true;
            }

            // Only save run_state.json asynchronously when survivor/stage/level/inventory actually changed (NEVER on sprint/armor ticks!)
            SaveRunStateIfChangedAsync();
        }

        private void SaveRunStateIfChangedAsync()
        {
            string sig = string.Format("{0}|{1}|{2}|{3}|{4}",
                _run.SelectedSurvivorId, _run.Stage, _run.Level, _run.Drones, _run.GetTotalItemCount());
            if (string.Equals(sig, _lastSavedRunSig, StringComparison.Ordinal)) return;
            _lastSavedRunSig = sig;

            RunState copy = new RunState
            {
                SelectedSurvivorId = _run.SelectedSurvivorId,
                Level = _run.Level,
                Stage = _run.Stage,
                Drones = _run.Drones,
                ElapsedSeconds = _run.ElapsedSeconds,
                Inventory = new Dictionary<string, int>(_run.Inventory, StringComparer.OrdinalIgnoreCase)
            };
            ThreadPool.QueueUserWorkItem(delegate { StorageService.SaveRunState(copy); });
        }

        private void UpdateLiveLootPopup(SurvivorInfo survivor, CalculatedStats stats)
        {
            bool allowPopup = _settings.ShowLiveLootPopup
                && !_isGamePaused
                && (_bridgeServer != null && _bridgeServer.IsConnected);

            // 1. On-Item Center Grid Tier Badges (works in ALL display modes including 2nd Monitor so the player ALWAYS sees Tier Shields on the Command/Void grid!)
            if (_selectionBadgesOverlay != null)
            {
                if (!allowPopup)
                {
                    _selectionBadgesOverlay.ClearAllVisuals();
                    if (_selectionBadgesOverlay.IsVisible) _selectionBadgesOverlay.Hide();
                }
                else
                {
                    bool hasBadges = _selectionBadgesOverlay.UpdateAndCheckHasBadges(survivor, _run, stats, _liveSelection, _settings);
                    if (hasBadges)
                    {
                        if (!_selectionBadgesOverlay.IsVisible) _selectionBadgesOverlay.Show();
                        Win32OverlayHelper.ReinforceTopmost(_selectionBadgesOverlay, true);
                    }
                    else
                    {
                        _selectionBadgesOverlay.ClearAllVisuals();
                        if (_selectionBadgesOverlay.IsVisible) _selectionBadgesOverlay.Hide();
                    }
                }
            }

            // 2. Left-Side Detailed Popup (top 6 ranked explanations + ground/Multishop info)
            if (_liveLootPopup == null) return;
            bool allowSidePopup = allowPopup && _settings.Mode != DisplayMode.SecondMonitorWindow;
            if (!allowSidePopup)
            {
                if (_liveLootPopup.IsVisible) _liveLootPopup.Hide();
                return;
            }

            bool hasContent = _liveLootPopup.UpdateAndCheckHasContent(survivor, _run, stats, _liveSelection, _liveGroundItems, _settings);
            if (hasContent)
            {
                if (!_liveLootPopup.IsVisible) _liveLootPopup.Show();
                Win32OverlayHelper.ReinforceTopmost(_liveLootPopup, true);
            }
            else if (_liveLootPopup.IsVisible)
            {
                _liveLootPopup.Hide();
            }
        }

        private void RefreshTimerDisplays()
        {
            _mainWindow.UpdateTimerOnly(_run.ElapsedSeconds, _runTimerActive);
            if (_miniHud.IsVisible)
            {
                _miniHud.UpdateTimerOnly(_run.ElapsedSeconds, _run.Level, _run.Stage, _run.Drones, _syncStatus);
            }
        }

        private void OnSettingsChanged()
        {
            StorageService.SaveSettings(_settings);
            _mainWindow.ApplyWindowModeLayout(_settings);
            _miniHud.PositionOnMonitor(_settings);
            RefreshAll();
        }

        private void ApplyDisplayMode(DisplayMode mode)
        {
            _settings.Mode = mode;

            List<MonitorDisplayInfo> monitors = Win32OverlayHelper.GetMonitors();
            if (mode == DisplayMode.SecondMonitorWindow && monitors.Count > 1 && _settings.MonitorIndex == 0)
            {
                _settings.MonitorIndex = 1;
            }
            else if (mode != DisplayMode.SecondMonitorWindow && _settings.MonitorIndex >= monitors.Count)
            {
                _settings.MonitorIndex = 0;
            }

            StorageService.SaveSettings(_settings);
            _mainWindow.ApplyWindowModeLayout(_settings);

            if (mode == DisplayMode.MiniHudAlwaysOn)
            {
                if (!_miniHud.IsVisible) _miniHud.Show();
                _miniHud.SetLocked(_settings.MiniHudClickThrough);
                _miniHud.PositionOnMonitor(_settings);
                Win32OverlayHelper.ReinforceTopmost(_miniHud, true);
            }
            else if (mode == DisplayMode.OnDemandOverlay)
            {
                if (_miniHud.IsVisible) _miniHud.Hide();
            }
            else if (mode == DisplayMode.SecondMonitorWindow)
            {
                if (_miniHud.IsVisible) _miniHud.Hide();
                if (!_mainWindow.IsVisible) _mainWindow.Show();
                _mainWindow.WindowState = WindowState.Normal;
            }

            RefreshAll();
        }

        private void ShowMainPanel()
        {
            _mainWindow.ApplyWindowModeLayout(_settings);
            if (_mainWindowDirty)
            {
                SurvivorInfo sv = SurvivorsCatalog.GetById(_run.SelectedSurvivorId);
                CalculatedStats st = ComputeCurrentStats(sv);
                DecisionReport rp = DecisionEngine.Evaluate(sv, _run, st);
                _mainWindow.UpdateAll(sv, _run, st, rp, _settings, _syncStatus, _liveSelection, _liveGroundItems);
                _mainWindowDirty = false;
            }
            if (!_mainWindow.IsVisible) _mainWindow.Show();
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
            _mainWindow.FocusQuickSearch();
            if (_settings.Mode != DisplayMode.SecondMonitorWindow)
                Win32OverlayHelper.ReinforceTopmost(_mainWindow, true);
        }

        private void HideMainPanel()
        {
            if (_settings.Mode == DisplayMode.SecondMonitorWindow)
            {
                _mainWindow.WindowState = WindowState.Minimized;
            }
            else
            {
                _mainWindow.Hide();
            }
        }

        private void OnTogglePanelHotkey()
        {
            if (_settings.Mode == DisplayMode.SecondMonitorWindow)
            {
                if (!_mainWindow.IsVisible || _mainWindow.WindowState == WindowState.Minimized)
                {
                    ShowMainPanel();
                }
                else
                {
                    _mainWindow.Activate();
                    _mainWindow.FocusQuickSearch();
                }
                return;
            }

            if (_mainWindow.IsVisible) HideMainPanel();
            else ShowMainPanel();
        }

        private void OnCycleModeHotkey()
        {
            int next = ((int)_settings.Mode + 1) % 3;
            ApplyDisplayMode((DisplayMode)next);
        }

        private void OnToggleMiniHudLockHotkey()
        {
            _settings.MiniHudClickThrough = !_settings.MiniHudClickThrough;
            StorageService.SaveSettings(_settings);
            _miniHud.SetLocked(_settings.MiniHudClickThrough);
            RefreshAll();
        }

        private void ShutdownCompanion()
        {
            try
            {
                StorageService.SaveSettings(_settings);
                StorageService.SaveRunState(_run);
                Win32OverlayHelper.DetachHotkeys(_hotkeyHostWindow);
                if (_screenScanner != null) _screenScanner.Dispose();
                if (_bridgeServer != null) _bridgeServer.Dispose();
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
            }
            catch { }
            Shutdown();
        }

        private static void RunSelfTest()
        {
            int failures = 0;

            if (SurvivorsCatalog.All.Count != 21)
            {
                Console.Error.WriteLine("FAIL: Expected 21 survivors, got " + SurvivorsCatalog.All.Count);
                failures++;
            }

            // Test 1: Commando Crit + Bleed + Clover math
            SurvivorInfo commando = SurvivorsCatalog.GetById("commando");
            RunState r1 = new RunState { SelectedSurvivorId = "commando", Level = 10, Stage = 4 };
            r1.AddItem("glasses", 9);
            r1.AddItem("scythe", 1);
            r1.AddItem("predatory", 1);
            r1.AddItem("tritip", 5);
            r1.AddItem("clover", 1);
            CalculatedStats s1 = StatsCalculator.Calculate(commando, r1);
            if (Math.Abs(s1.CritChance - 100.0) > 0.2 || Math.Abs(s1.BleedChanceEffectivePrimary - 75.0) > 0.5)
            {
                Console.Error.WriteLine("FAIL: Commando math failed");
                failures++;
            }

            // Test 2: Railgunner Crit conversion
            SurvivorInfo rail = SurvivorsCatalog.GetById("railgunner");
            RunState r2 = new RunState { SelectedSurvivorId = "railgunner", Level = 5, Stage = 2 };
            r2.AddItem("glasses", 12);
            r2.AddItem("laserscope", 1);
            CalculatedStats s2 = StatsCalculator.Calculate(rail, r2);
            if (!s2.CritConvertedToDamage || Math.Abs(s2.CritDamageMultiplier - 4.21) > 0.02)
            {
                Console.Error.WriteLine("FAIL: Railgunner crit conversion failed");
                failures++;
            }

            // Test 3: Drifter Scrap passive
            SurvivorInfo drifter = SurvivorsCatalog.GetById("drifter");
            RunState r3 = new RunState { SelectedSurvivorId = "drifter", Level = 5, Stage = 3 };
            r3.AddItem("scrap_white", 2);
            r3.AddItem("scrap_red", 1);
            CalculatedStats s3 = StatsCalculator.Calculate(drifter, r3);
            if (Math.Abs(s3.MoveSpeedMultiplier - 112.0) > 0.2 || Math.Abs(s3.AttackSpeedMultiplier - 130.0) > 0.2)
            {
                Console.Error.WriteLine("FAIL: Drifter scrap passive failed");
                failures++;
            }

            // Test 4: Acolyte + Hex + False Son checks
            SurvivorInfo falseSon = SurvivorsCatalog.GetById("falseson");
            RunState r5 = new RunState { SelectedSurvivorId = "falseson", Level = 6, Stage = 2 };
            r5.AddItem("steak", 3);
            DecisionReport rep5 = DecisionEngine.Evaluate(falseSon, r5, StatsCalculator.Calculate(falseSon, r5));
            for (int i = 0; i < rep5.ScrapRecommendations.Count; i++)
            {
                if (rep5.ScrapRecommendations[i].Title.IndexOf("Bison Steak", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Console.Error.WriteLine("FAIL: False Son should never scrap Bison Steak!");
                    failures++;
                }
            }

            // Test 5: BepInEx Bridge Payload (Inventory + Ground Items + Active Void Potential Selection!)
            try
            {
                LiveRunSnapshot received = null;
                using (LocalBridgeServer srv = new LocalBridgeServer())
                {
                    srv.SnapshotReceived += delegate(LiveRunSnapshot s) { received = s; };
                    string payload = "{\"inRun\":true,\"bodyName\":\"OperatorBody(Clone)\",\"survivorDisplayName\":\"Operator\",\"level\":11,\"stage\":4,\"drones\":6,\"elapsedSeconds\":515,"
                        + "\"liveStats\":{\"hasBody\":true,\"attackSpeedPct\":130.0,\"moveSpeedPct\":128.0,\"critChance\":51.0,\"critMultiplier\":2.00,\"bleedChance\":40.0,\"armor\":20.0,\"maxHealth\":440.0,\"maxShield\":35.0,\"damage\":36.0,\"luck\":1,\"extraJumps\":1},"
                        + "\"items\":[{\"internalName\":\"CritGlasses\",\"displayName\":\"Lens-Maker's Glasses\",\"count\":5},{\"internalName\":\"BleedOnHit\",\"displayName\":\"Tri-Tip Dagger\",\"count\":4},{\"internalName\":\"BoxOfDynamite\",\"displayName\":\"Box of Dynamite\",\"count\":1},{\"internalName\":\"HexOfPain\",\"displayName\":\"Hex of Pain\",\"count\":1}],"
                        + "\"groundItems\":[{\"internalName\":\"DroneWeapons\",\"displayName\":\"Spare Drone Parts\",\"sourceKind\":\"Chao\",\"distance\":4.2,\"targeted\":true},{\"internalName\":\"Missile\",\"displayName\":\"AtG Missile Mk. 1\",\"sourceKind\":\"Multishop\",\"distance\":8.5,\"targeted\":false}],"
                        + "\"activeSelection\":{\"isOpen\":true,\"title\":\"Void Potential\",\"options\":[{\"internalName\":\"Squid\",\"displayName\":\"Squid Polyp\",\"count\":1},{\"internalName\":\"Missile\",\"displayName\":\"AtG Missile Mk. 1\",\"count\":1},{\"internalName\":\"FlatHealth\",\"displayName\":\"Bison Steak\",\"count\":1}]}}";
                    bool ok = srv.ProcessSnapshotJson(payload);
                    if (!ok || !srv.IsConnected || received == null || received.SurvivorId != "operator" || received.Stage != 4 || received.Drones != 6
                        || received.LiveStats == null || !received.LiveStats.HasBody || Math.Abs(received.LiveStats.AttackSpeedPct - 130.0) > 0.2
                        || !received.Inventory.ContainsKey("glasses") || received.Inventory["glasses"] != 5
                        || !received.Inventory.ContainsKey("hex_pain") || received.Inventory["hex_pain"] != 1
                        || received.NearbyGroundItems.Count != 2 || !received.NearbyGroundItems[0].IsTargeted
                        || received.ActiveSelection == null || !received.ActiveSelection.IsOpen || received.ActiveSelection.OptionItemIds.Count != 3)
                    {
                        Console.Error.WriteLine("FAIL: LocalBridgeServer ground/selection/liveStats snapshot mapping mismatch");
                        failures++;
                    }
                    else
                    {
                        CalculatedStats liveTestStats = StatsCalculator.Calculate(SurvivorsCatalog.GetById("operator"), new RunState());
                        StatsCalculator.ApplyLiveBodyStats(liveTestStats, SurvivorsCatalog.GetById("operator"), received.LiveStats);
                        if (Math.Abs(liveTestStats.AttackSpeedMultiplier - 130.0) > 0.2 || Math.Abs(liveTestStats.CritChance - 51.0) > 0.2)
                        {
                            Console.Error.WriteLine("FAIL: ApplyLiveBodyStats did not update AttackSpeed/Crit!");
                            failures++;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAIL: LocalBridgeServer test exception: " + ex.Message);
                failures++;
            }

            // Test 5B: Dynamic TierEngine community-build assertions
            try
            {
                SurvivorInfo svFalseSon = SurvivorsCatalog.GetById("falseson");
                RunState rFs = new RunState { SelectedSurvivorId = "falseson", Level = 5, Stage = 2 };
                TierEvaluation fsSteak = TierEngine.EvaluateItem(ItemsCatalog.GetById("steak"), svFalseSon, rFs, StatsCalculator.Calculate(svFalseSon, rFs));
                if (fsSteak.Rank != ItemTierRank.SPlus)
                {
                    Console.Error.WriteLine("FAIL: Bison Steak should be S+ on False Son, got " + fsSteak.TierLabel);
                    failures++;
                }

                SurvivorInfo svCommando = SurvivorsCatalog.GetById("commando");
                RunState rCom = new RunState { SelectedSurvivorId = "commando", Level = 10, Stage = 4 };
                rCom.AddItem("glasses", 10); // Already 100% crit!
                CalculatedStats stCom = StatsCalculator.Calculate(svCommando, rCom);
                TierEvaluation comExtraGlasses = TierEngine.EvaluateItem(ItemsCatalog.GetById("glasses"), svCommando, rCom, stCom);
                if (comExtraGlasses.Rank != ItemTierRank.Avoid)
                {
                    Console.Error.WriteLine("FAIL: 11th Glasses on Commando should be EVITAR (cap 100%), got " + comExtraGlasses.TierLabel);
                    failures++;
                }

                SurvivorInfo svRex = SurvivorsCatalog.GetById("rex");
                RunState rRex = new RunState { SelectedSurvivorId = "rex", Level = 5, Stage = 2 };
                TierEvaluation rexTransc = TierEngine.EvaluateItem(ItemsCatalog.GetById("transcendence"), svRex, rRex, StatsCalculator.Calculate(svRex, rRex));
                if (rexTransc.Rank != ItemTierRank.Avoid)
                {
                    Console.Error.WriteLine("FAIL: Transcendence on REX should be EVITAR, got " + rexTransc.TierLabel);
                    failures++;
                }

                // Rank a Void Potential choice for Operator: AtG vs Squid Polyp vs Bison Steak -> AtG must be #1!
                SurvivorInfo svOp = SurvivorsCatalog.GetById("operator");
                RunState rOp = new RunState { SelectedSurvivorId = "operator", Level = 6, Stage = 3 };
                List<TierEvaluation> rankedOp = TierEngine.RankOptions(
                    new List<ItemInfo> { ItemsCatalog.GetById("squidpolyp"), ItemsCatalog.GetById("atg"), ItemsCatalog.GetById("steak") },
                    svOp, rOp, StatsCalculator.Calculate(svOp, rOp));
                if (rankedOp.Count != 3 || rankedOp[0].Item.Id != "atg")
                {
                    Console.Error.WriteLine("FAIL: Operator selection ranking failed");
                    failures++;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAIL: TierEngine test exception: " + ex.Message);
                failures++;
            }

            // Test 6: Real Windows Native OCR End-to-End Test on synthetic RoR2 HUD Bitmap!
            try
            {
                using (ScreenScannerService scanner = new ScreenScannerService())
                {
                    if (!scanner.IsOcrAvailable)
                    {
                        Console.Error.WriteLine("FAIL: Windows OCR engine unavailable");
                        failures++;
                    }
                    else
                    {
                        using (Bitmap bmp = new Bitmap(680, 300))
                        using (Graphics g = Graphics.FromImage(bmp))
                        {
                            // Simulate colorful RoR2 terrain/sky background behind white HUD text
                            using (System.Drawing.Drawing2D.LinearGradientBrush bg = new System.Drawing.Drawing2D.LinearGradientBrush(
                                new Rectangle(0, 0, 680, 300), Color.FromArgb(40, 88, 120), Color.FromArgb(90, 75, 55), 35f))
                            {
                                g.FillRectangle(bg, 0, 0, 680, 300);
                            }
                            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                            using (Font fBig = new Font("Segoe UI", 24, System.Drawing.FontStyle.Bold))
                            using (Font fMed = new Font("Segoe UI", 20, System.Drawing.FontStyle.Bold))
                            {
                                g.DrawString("Club of the Forsaken", fBig, Brushes.White, 24, 18);
                                g.DrawString("STAGE 4   08:35", fMed, Brushes.White, 380, 22);
                                g.DrawString("Lens-Maker's Glasses", fBig, Brushes.White, 24, 112);
                                g.DrawString("LV. 11", fMed, Brushes.White, 24, 200);
                            }

                            using (Bitmap hc = ScreenScannerService.BuildHighContrastTextBitmap(bmp, 2))
                            {
                                string ocrText = scanner.RecognizeBitmap(hc, false);
                                string foundItem = RoR2InternalMapper.MatchItemFromOcrText(ocrText);
                                string foundSv = RoR2InternalMapper.MatchSurvivorFromOcrText(ocrText);
                                int stg, lvl, secs;
                                bool okStage = ScreenScannerService.TryParseStage(ocrText, out stg);
                                bool okLvl = ScreenScannerService.TryParseLevel(ocrText, out lvl);
                                bool okTime = ScreenScannerService.TryParseTimerSeconds(ocrText, out secs);

                                if (foundItem != "glasses" || foundSv != "falseson" || !okStage || stg != 4 || !okLvl || lvl != 11 || !okTime || secs != 515)
                                {
                                    Console.Error.WriteLine("FAIL: High-Contrast Windows OCR check mismatch. OCR text was:\n" + ocrText);
                                    failures++;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAIL: Windows OCR test exception: " + ex.Message);
                failures++;
            }

            // Test 7: WPF UI instantiation & render smoke test across all 21 survivors
            try
            {
                AppSettings testSettings = new AppSettings();
                RunState testRun = new RunState { Level = 8, Stage = 3, Drones = 4 };
                testRun.AddItem("glasses", 4);
                testRun.AddItem("scrap_green", 5);
                LiveSyncStatus stStatus = new LiveSyncStatus { ActiveSourceLabel = "Auto", BepInExConnected = false, ScannerActive = true };

                MainOverlayWindow mw = new MainOverlayWindow(testRun, testSettings);
                MiniHudWindow hud = new MiniHudWindow(null);
                LiveLootOverlayWindow lootWin = new LiveLootOverlayWindow();
                SelectionBadgesOverlayWindow badgesWin = new SelectionBadgesOverlayWindow();
                ActiveSelectionState testSel = new ActiveSelectionState
                {
                    IsOpen = true,
                    Title = "Void Potential",
                    OptionItemIds = new List<string> { "atg", "runaldsband", "squidpolyp" },
                    OptionSlots = new List<SelectionOptionSlot>
                    {
                        new SelectionOptionSlot { ItemId = "atg", XPct = 0.40, YPct = 0.45, WPct = 0.05, HPct = 0.08 },
                        new SelectionOptionSlot { ItemId = "runaldsband", XPct = 0.47, YPct = 0.45, WPct = 0.05, HPct = 0.08 },
                        new SelectionOptionSlot { ItemId = "squidpolyp", XPct = 0.54, YPct = 0.45, WPct = 0.05, HPct = 0.08 }
                    }
                };
                List<WorldLootItem> testGround = new List<WorldLootItem>
                {
                    new WorldLootItem { ItemId = "glasses", SourceKind = "Chao", DistanceMeters = 3.5, IsTargeted = true }
                };
                for (int i = 0; i < SurvivorsCatalog.All.Count; i++)
                {
                    SurvivorInfo sv = SurvivorsCatalog.All[i];
                    testRun.SelectedSurvivorId = sv.Id;
                    CalculatedStats st = StatsCalculator.Calculate(sv, testRun);
                    DecisionReport rp = DecisionEngine.Evaluate(sv, testRun, st);
                    mw.UpdateAll(sv, testRun, st, rp, testSettings, stStatus, testSel, testGround);
                    hud.UpdateData(sv, testRun, st, rp, testSettings, stStatus);
                    lootWin.UpdateAndCheckHasContent(sv, testRun, st, testSel, testGround, testSettings);
                    if (!badgesWin.UpdateAndCheckHasBadges(sv, testRun, st, testSel, testSettings))
                    {
                        Console.Error.WriteLine("FAIL: SelectionBadgesOverlayWindow did not generate badges");
                        failures++;
                    }
                }

                // Test 8: Sale Star stacking priority drop + Equipment ranking + Pause auto-hide + Pooled grid switch
                SurvivorInfo loader = SurvivorsCatalog.GetById("loader");
                RunState rSale = new RunState { SelectedSurvivorId = "loader", Level = 4, Stage = 1 };
                TierEvaluation sale0 = TierEngine.EvaluateItem(ItemsCatalog.GetById("salestar"), loader, rSale, StatsCalculator.Calculate(loader, rSale));
                rSale.AddItem("salestar", 1);
                TierEvaluation sale1 = TierEngine.EvaluateItem(ItemsCatalog.GetById("salestar"), loader, rSale, StatsCalculator.Calculate(loader, rSale));
                rSale.AddItem("salestar", 1);
                TierEvaluation sale2 = TierEngine.EvaluateItem(ItemsCatalog.GetById("salestar"), loader, rSale, StatsCalculator.Calculate(loader, rSale));
                if (sale0.Rank != ItemTierRank.SPlus || sale1.Rank != ItemTierRank.B || sale2.Rank != ItemTierRank.C)
                {
                    Console.Error.WriteLine(string.Format("FAIL: Sale Star stacking tiers wrong: 0={0}, 1={1}, 2={2}", sale0.Rank, sale1.Rank, sale2.Rank));
                    failures++;
                }

                string eqCardId = RoR2InternalMapper.MapItem("MultiShopCard", "Executive Card");
                string eqCapId = RoR2InternalMapper.MapItem("Lightning", "Royal Capacitor");
                string eqMissId = RoR2InternalMapper.MapItem("CommandMissile", "Disposable Missile Launcher");
                if (eqCardId != "eq_execcard" || eqCapId != "eq_capacitor" || eqMissId != "eq_missile")
                {
                    Console.Error.WriteLine("FAIL: Equipment mapping failed");
                    failures++;
                }
                TierEvaluation eqEval = TierEngine.EvaluateItem(ItemsCatalog.GetById("eq_execcard"), loader, rSale, StatsCalculator.Calculate(loader, rSale));
                if (eqEval.Rank != ItemTierRank.SPlus)
                {
                    Console.Error.WriteLine("FAIL: Executive Card Stage 1 should be S+, got " + eqEval.Rank);
                    failures++;
                }

                BridgeSnapshotPayload pausedPayload = new BridgeSnapshotPayload
                {
                    InRun = true,
                    IsPaused = true,
                    BodyName = "LoaderBody",
                    ActiveSelection = new BridgeSelectionPayload
                    {
                        IsOpen = true,
                        Title = "Artifact of Command",
                        Options = new List<BridgeItemEntry> { new BridgeItemEntry { InternalName = "CritGlasses", XPct = 0.4, YPct = 0.4, WPct = 0.05, HPct = 0.08 } }
                    }
                };
                LiveRunSnapshot pausedSnap = RoR2InternalMapper.ConvertBridgePayload(pausedPayload);
                if (!pausedSnap.IsPaused || pausedSnap.ActiveSelection != null)
                {
                    Console.Error.WriteLine("FAIL: Paused snapshot must suppress ActiveSelection");
                    failures++;
                }

                // Pooled reuse: switch to Equipment grid -> close -> verify clean collapse
                ActiveSelectionState eqSel = new ActiveSelectionState
                {
                    IsOpen = true,
                    Title = "Artifact of Command (Equipamento)",
                    OptionItemIds = new List<string> { "eq_execcard", "eq_capacitor", "eq_radar" },
                    OptionSlots = new List<SelectionOptionSlot>
                    {
                        new SelectionOptionSlot { ItemId = "eq_execcard", XPct = 0.38, YPct = 0.40, WPct = 0.05, HPct = 0.08 },
                        new SelectionOptionSlot { ItemId = "eq_capacitor", XPct = 0.45, YPct = 0.40, WPct = 0.05, HPct = 0.08 },
                        new SelectionOptionSlot { ItemId = "eq_radar", XPct = 0.52, YPct = 0.40, WPct = 0.05, HPct = 0.08 }
                    }
                };
                if (!badgesWin.UpdateAndCheckHasBadges(loader, rSale, StatsCalculator.Calculate(loader, rSale), eqSel, testSettings))
                {
                    Console.Error.WriteLine("FAIL: Equipment selection badges failed");
                    failures++;
                }
                if (badgesWin.UpdateAndCheckHasBadges(loader, rSale, StatsCalculator.Calculate(loader, rSale), null, testSettings))
                {
                    Console.Error.WriteLine("FAIL: Closed selection should return false");
                    failures++;
                }

                // Test 9: Regenerating Scrap breakpoint (5x Bazaar) + Hexes + N'Tormat Blue Pages
                RunState rRegen = new RunState { SelectedSurvivorId = "loader", Level = 8, Stage = 2 };
                TierEvaluation regNoCore = TierEngine.EvaluateItem(ItemsCatalog.GetById("regenscrap"), loader, rRegen, StatsCalculator.Calculate(loader, rRegen));
                rRegen.AddItem("kjarosband", 1);
                TierEvaluation regUnder5 = TierEngine.EvaluateItem(ItemsCatalog.GetById("regenscrap"), loader, rRegen, StatsCalculator.Calculate(loader, rRegen));
                rRegen.AddItem("regenscrap", 5);
                TierEvaluation regAt5 = TierEngine.EvaluateItem(ItemsCatalog.GetById("regenscrap"), loader, rRegen, StatsCalculator.Calculate(loader, rRegen));
                rRegen.AddItem("regenscrap", 5);
                TierEvaluation regAt10 = TierEngine.EvaluateItem(ItemsCatalog.GetById("regenscrap"), loader, rRegen, StatsCalculator.Calculate(loader, rRegen));
                rRegen.Stage = 5;
                TierEvaluation regStg5 = TierEngine.EvaluateItem(ItemsCatalog.GetById("regenscrap"), loader, rRegen, StatsCalculator.Calculate(loader, rRegen));
                if (regNoCore.Rank != ItemTierRank.S || regUnder5.Rank != ItemTierRank.SPlus || regAt5.Rank != ItemTierRank.A || regAt10.Rank != ItemTierRank.B || regStg5.Rank != ItemTierRank.C)
                {
                    Console.Error.WriteLine(string.Format("FAIL: RegenScrap tiers wrong: noCore={0}, <5={1}, @5={2}, @10={3}, stg5={4}",
                        regNoCore.Rank, regUnder5.Rank, regAt5.Rank, regAt10.Rank, regStg5.Rank));
                    failures++;
                }

                string hexStrifeId = RoR2InternalMapper.MapItem("SomeUnknownHex", "Maldicao do Conflito", "Hex of Strife", "ITEM_HEX_STRIFE_NAME");
                string hexGreedId = RoR2InternalMapper.MapItem("SomeUnknownHex2", "Maldicao da Ganancia", "Hex of Greed", "ITEM_HEX_GREED_NAME");
                string pageClarId = RoR2InternalMapper.MapItem("PageSomething", "Clareza", "Clarity", "ITEM_PAGE_CLARITY_NAME");
                string pageReinId = RoR2InternalMapper.MapItem("PageDieCooldown", "Reencarnacao", "Reincarnation", "ITEM_PAGE_REINCARNATION_NAME");
                if (hexStrifeId != "hex_strife" || hexGreedId != "hex_greed" || pageClarId != "page_clarity" || pageReinId != "page_reincarnation")
                {
                    Console.Error.WriteLine("FAIL: Hex or N'Tormat Page mapping failed");
                    failures++;
                }
                TierEvaluation evStrife = TierEngine.EvaluateItem(ItemsCatalog.GetById("hex_strife"), loader, rSale, StatsCalculator.Calculate(loader, rSale));
                TierEvaluation evGreed = TierEngine.EvaluateItem(ItemsCatalog.GetById("hex_greed"), loader, rSale, StatsCalculator.Calculate(loader, rSale));
                TierEvaluation evClarity = TierEngine.EvaluateItem(ItemsCatalog.GetById("page_clarity"), loader, rSale, StatsCalculator.Calculate(loader, rSale));
                TierEvaluation evReinc = TierEngine.EvaluateItem(ItemsCatalog.GetById("page_reincarnation"), loader, rSale, StatsCalculator.Calculate(loader, rSale));
                if (evStrife.Rank != ItemTierRank.SPlus || evGreed.Rank != ItemTierRank.Avoid || evClarity.Rank != ItemTierRank.SPlus || evReinc.Rank != ItemTierRank.Avoid)
                {
                    Console.Error.WriteLine("FAIL: Hex or Page Tier ranking mismatch");
                    failures++;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAIL: WPF UI smoke test failed: " + ex);
                failures++;
            }

            if (failures == 0)
            {
                Console.WriteLine(string.Format("ALL LIVE-SYNC + OCR + UI SELF-TESTS PASSED! Survivors={0}, Items={1}",
                    SurvivorsCatalog.All.Count, ItemsCatalog.All.Count));
            }
            Environment.Exit(failures == 0 ? 0 : 1);
        }
    }
}
