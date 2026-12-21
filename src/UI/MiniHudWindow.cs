using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RoR2Companion.LiveSync;

namespace RoR2Companion.UI
{
    public class MiniHudWindow : Window
    {
        private readonly Border _rootBorder;
        private readonly TextBlock _survivorLabel;
        private readonly TextBlock _metaLabel;
        private readonly TextBlock _lockLabel;
        private readonly TextBlock _syncLabel;

        private readonly TextBlock _critVal;
        private readonly TextBlock _bleedTitle;
        private readonly TextBlock _bleedVal;
        private readonly TextBlock _atkVal;
        private readonly TextBlock _movVal;
        private readonly TextBlock _drVal;

        private readonly StackPanel _alertsPanel;
        private bool _isLocked;
        private Action<double, double> _onPositionDragged;

        public MiniHudWindow(Action<double, double> onPositionDragged)
        {
            _onPositionDragged = onPositionDragged;
            _isLocked = true;

            Title = "RoR2 Companion Mini-HUD";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;

            _rootBorder = new Border
            {
                Background = Theme.BgMiniHud,
                BorderBrush = Theme.BorderBright,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(11, 8, 11, 8),
                Width = 352
            };

            StackPanel mainStack = new StackPanel();

            // Header row
            DockPanel header = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 7) };
            _survivorLabel = Theme.CreateLabel("Commando", 13.5, Theme.TextPrimary, FontWeights.ExtraBold);
            DockPanel.SetDock(_survivorLabel, Dock.Left);
            header.Children.Add(_survivorLabel);

            _lockLabel = Theme.CreateLabel("TRAVADO", 9, Theme.TextMuted, FontWeights.Bold);
            _lockLabel.VerticalAlignment = VerticalAlignment.Center;
            _lockLabel.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(_lockLabel, Dock.Right);
            header.Children.Add(_lockLabel);

            _metaLabel = Theme.CreateLabel("Nv 1 • Stg 1 • 00:00", 10.5, Theme.AccentTeal, FontWeights.SemiBold);
            _metaLabel.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(_metaLabel, Dock.Right);
            header.Children.Add(_metaLabel);

            mainStack.Children.Add(header);

            // 5-stat KPI strip
            Grid statGrid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            for (int i = 0; i < 5; i++)
                statGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            statGrid.Children.Add(CreateStatPill("CRIT", out _critVal, Theme.AccentGold, 0));
            statGrid.Children.Add(CreateStatPillWithTitle("BLEED", out _bleedTitle, out _bleedVal, Theme.AccentRed, 1));
            statGrid.Children.Add(CreateStatPill("ATK", out _atkVal, Theme.AccentCyan, 2));
            statGrid.Children.Add(CreateStatPill("MOV", out _movVal, Theme.AccentGreen, 3));
            statGrid.Children.Add(CreateStatPill("DR", out _drVal, Theme.AccentPurple, 4));
            mainStack.Children.Add(statGrid);

            // Live alerts stack
            _alertsPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 5) };
            mainStack.Children.Add(_alertsPanel);

            // Footer hint + live sync badge
            DockPanel footer = new DockPanel { LastChildFill = false };
            _syncLabel = Theme.CreateLabel("● AUTO", 9.5, Theme.AccentCyan, FontWeights.Bold);
            DockPanel.SetDock(_syncLabel, Dock.Left);
            footer.Children.Add(_syncLabel);

            TextBlock hint = Theme.CreateLabel("Alt+R Painel • Alt+S Scan • Alt+M Modo", 9.2, Theme.TextMuted);
            DockPanel.SetDock(hint, Dock.Right);
            footer.Children.Add(hint);
            mainStack.Children.Add(footer);

            _rootBorder.Child = mainStack;
            Content = _rootBorder;

            MouseLeftButtonDown += OnMouseDragStart;
            SourceInitialized += delegate { ApplyWin32LockStyle(); };
        }

        private Border CreateStatPill(string title, out TextBlock valueBlock, SolidColorBrush accent, int col)
        {
            TextBlock unusedTitle;
            return CreateStatPillWithTitle(title, out unusedTitle, out valueBlock, accent, col);
        }

        private Border CreateStatPillWithTitle(string title, out TextBlock titleBlock, out TextBlock valueBlock, SolidColorBrush accent, int col)
        {
            StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            titleBlock = new TextBlock
            {
                Text = title,
                FontFamily = Theme.MainFont,
                FontSize = 8.5,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.TextMuted,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            valueBlock = new TextBlock
            {
                Text = "0%",
                FontFamily = Theme.MonoFont,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = accent,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            sp.Children.Add(titleBlock);
            sp.Children.Add(valueBlock);

            Border b = new Border
            {
                Background = Theme.BgCard,
                BorderBrush = Theme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(3, 3, 3, 3),
                Margin = new Thickness(col == 0 ? 0 : 2, 0, col == 4 ? 0 : 2, 0),
                Child = sp
            };
            Grid.SetColumn(b, col);
            return b;
        }

        private void OnMouseDragStart(object sender, MouseButtonEventArgs e)
        {
            if (!_isLocked && e.ButtonState == MouseButtonState.Pressed)
            {
                try
                {
                    DragMove();
                    if (_onPositionDragged != null)
                        _onPositionDragged(Left, Top);
                }
                catch { }
            }
        }

        public void SetLocked(bool locked)
        {
            _isLocked = locked;
            _lockLabel.Text = locked ? "CLICK-THROUGH" : "ARRASTE";
            _lockLabel.Foreground = locked ? Theme.TextMuted : Theme.AccentGold;
            _rootBorder.BorderBrush = locked ? Theme.BorderBright : Theme.AccentGold;
            ApplyWin32LockStyle();
        }

        private void ApplyWin32LockStyle()
        {
            Win32OverlayHelper.SetOverlayStyles(this, _isLocked, true, _isLocked);
        }

        public void PositionOnMonitor(AppSettings settings)
        {
            Rect area = Win32OverlayHelper.GetMonitorRectInDips(this, settings.MonitorIndex, false);
            double w = ActualWidth > 10 ? ActualWidth : 342;
            double h = ActualHeight > 10 ? ActualHeight : 135;
            double pad = 18;

            switch (settings.Anchor)
            {
                case MiniHudAnchor.TopLeft:
                    Left = area.Left + pad;
                    Top = area.Top + pad;
                    break;
                case MiniHudAnchor.TopRight:
                    Left = area.Right - w - pad;
                    Top = area.Top + pad;
                    break;
                case MiniHudAnchor.BottomLeft:
                    Left = area.Left + pad;
                    Top = area.Bottom - h - pad;
                    break;
                case MiniHudAnchor.BottomRight:
                    Left = area.Right - w - pad;
                    Top = area.Bottom - h - pad;
                    break;
                case MiniHudAnchor.Custom:
                    Left = settings.MiniHudX;
                    Top = settings.MiniHudY;
                    break;
            }
        }

        public void UpdateTimerOnly(int elapsedSeconds, int level, int stage, int drones, LiveSyncStatus syncStatus)
        {
            int mins = elapsedSeconds / 60;
            int secs = elapsedSeconds % 60;
            if (syncStatus != null && syncStatus.IsInActiveMatch)
            {
                string dronePart = drones > 0 ? string.Format(" • {0}D", drones) : "";
                _metaLabel.Text = string.Format("Nv {0} • Stg {1}{2} • {3:00}:{4:00}", level, stage, dronePart, mins, secs);
            }
            else
            {
                _metaLabel.Text = "Fora de partida";
            }
        }

        public void UpdateData(SurvivorInfo survivor, RunState run, CalculatedStats stats, DecisionReport report, AppSettings settings, LiveSyncStatus syncStatus)
        {
            Opacity = Math.Max(0.45, Math.Min(1.0, settings.MiniHudOpacity));
            _survivorLabel.Text = string.Format("{0} [{1}]", survivor.Name, survivor.GetDlcLabel());

            if (syncStatus != null)
            {
                if (syncStatus.BepInExConnected)
                {
                    _syncLabel.Text = "● BEPINEX";
                    _syncLabel.Foreground = Theme.AccentGreen;
                }
                else if (syncStatus.ScannerActive)
                {
                    if (syncStatus.BlackFrameDetected)
                    {
                        _syncLabel.Text = "⚠ TELA PRETA";
                        _syncLabel.Foreground = Theme.AccentRed;
                    }
                    else
                    {
                        _syncLabel.Text = syncStatus.GameWindowDetected ? "● OCR LIVE" : "○ OCR (Aguard.)";
                        _syncLabel.Foreground = syncStatus.GameWindowDetected ? Theme.AccentCyan : Theme.TextMuted;
                    }
                }
                else
                {
                    _syncLabel.Text = "○ MANUAL";
                    _syncLabel.Foreground = Theme.TextMuted;
                }
            }

            int mins = run.ElapsedSeconds / 60;
            int secs = run.ElapsedSeconds % 60;
            if (syncStatus != null && syncStatus.IsInActiveMatch)
            {
                string dronePart = run.Drones > 0 ? string.Format(" • {0}D", run.Drones) : "";
                _metaLabel.Text = string.Format("Nv {0} • Stg {1}{2} • {3:00}:{4:00}", run.Level, run.Stage, dronePart, mins, secs);
            }
            else
            {
                _metaLabel.Text = "Fora de partida";
            }

            if (stats.CritConvertedToDamage)
            {
                _critVal.Text = string.Format("{0:0.0}x", stats.CritDamageMultiplier);
            }
            else if (stats.LostSeerActive)
            {
                _critVal.Text = string.Format("{0:0.0}%*", stats.LostSeerInstantKillChance);
            }
            else
            {
                _critVal.Text = string.Format("{0:0}%", stats.CritChance);
            }

            if (stats.NeedletickActive)
            {
                _bleedTitle.Text = "CLPS";
                _bleedVal.Text = string.Format("{0:0}%", stats.CollapseChanceEffectivePrimary);
                _bleedVal.Foreground = Theme.AccentPurple;
            }
            else
            {
                _bleedTitle.Text = "BLEED";
                _bleedVal.Text = string.Format("{0:0}%", stats.BleedChanceEffectivePrimary);
                _bleedVal.Foreground = Theme.AccentRed;
            }

            _atkVal.Text = string.Format("{0:0}%", stats.AttackSpeedMultiplier);
            _movVal.Text = string.Format("{0:0}%", stats.MoveSpeedMultiplier);
            _drVal.Text = string.Format("{0:0}%", stats.DamageReductionPercent);

            _alertsPanel.Children.Clear();
            int shown = 0;
            for (int i = 0; i < report.MiniHudAlerts.Count && shown < 2; i++)
            {
                Border alertBox = new Border
                {
                    Background = Theme.AccentTealSoft,
                    BorderBrush = Theme.AccentTeal,
                    BorderThickness = new Thickness(2.5, 0, 0, 0),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(7, 3, 7, 3),
                    Margin = new Thickness(0, 0, 0, 3),
                    Child = Theme.CreateLabel(report.MiniHudAlerts[i], 10.2, Theme.TextPrimary, FontWeights.SemiBold, true)
                };
                _alertsPanel.Children.Add(alertBox);
                shown++;
            }
        }
    }
}
