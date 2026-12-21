using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RoR2Companion.Data;
using RoR2Companion.Engine;
using RoR2Companion.LiveSync;

namespace RoR2Companion.UI
{
    /// <summary>
    /// Transparent, 100% click-through overlay aligned directly over the Risk of Rain 2 window.
    /// Uses a pre-allocated pool of reusable WPF visuals so drawing/switching Command grids
    /// (White -> Green -> Red -> Equipment) takes <1ms with zero UI allocations!
    /// </summary>
    public class SelectionBadgesOverlayWindow : Window
    {
        private const int InitialPoolSize = 64;

        private static readonly SolidColorBrush TopPickCyan = Theme.BrushFromHex("#FF00F5D4");
        private static readonly SolidColorBrush TopPickFill = Theme.BrushFromHex("#3400F5D4");
        private static readonly SolidColorBrush TopPickDarkHalo = Theme.BrushFromHex("#EE040910");
        private static readonly SolidColorBrush TopPickTextDark = Theme.BrushFromHex("#FF031214");
        private static readonly SolidColorBrush SPlusSubtleBorder = Theme.BrushFromHex("#88F59E0B");
        private static readonly SolidColorBrush ShieldDarkBorder = Theme.BrushFromHex("#FF0B0F16");

        private class SlotVisual
        {
            public Border OuterHalo;
            public Border Frame;
            public Border Shield;
            public TextBlock ShieldText;
        }

        private readonly Canvas _canvas;
        private readonly List<SlotVisual> _pool = new List<SlotVisual>(InitialPoolSize);
        private readonly Border _topPickPill;
        private readonly TextBlock _topPickPillText;
        private int _lastActiveSlots;

        // Cached game window rect (avoids Process.GetProcessesByName on every Command open!)
        private Rect _cachedTargetRect = Rect.Empty;
        private DateTime _cachedRectUtc = DateTime.MinValue;
        private int _cachedMonitorIdx = -1;

        public SelectionBadgesOverlayWindow()
        {
            Title = "RoR2 Companion On-Item Tier Badges";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            IsHitTestVisible = false;
            ResizeMode = ResizeMode.NoResize;

            _canvas = new Canvas
            {
                Background = Brushes.Transparent,
                IsHitTestVisible = false
            };

            // Pre-allocate reusable slot visuals ONCE so opening/switching Command menus is instant!
            for (int i = 0; i < InitialPoolSize; i++)
            {
                _pool.Add(CreatePooledSlot());
            }

            // Dedicated unmistakable "#1" crown pill (always on top z-order)
            _topPickPillText = new TextBlock
            {
                Text = "★ #1",
                FontFamily = Theme.MainFont,
                FontSize = 11,
                FontWeight = FontWeights.ExtraBold,
                Foreground = TopPickTextDark,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _topPickPill = new Border
            {
                Background = TopPickCyan,
                BorderBrush = TopPickDarkHalo,
                BorderThickness = new Thickness(1.6),
                CornerRadius = new CornerRadius(4),
                Width = 44,
                Height = 18,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Child = _topPickPillText
            };
            Panel.SetZIndex(_topPickPill, 100);
            _canvas.Children.Add(_topPickPill);

            Content = _canvas;

            SourceInitialized += delegate
            {
                Win32OverlayHelper.SetOverlayStyles(this, true, true, true);
            };
        }

        private SlotVisual CreatePooledSlot()
        {
            Border halo = new Border
            {
                BorderBrush = TopPickDarkHalo,
                BorderThickness = new Thickness(2.2),
                CornerRadius = new CornerRadius(6),
                Background = Brushes.Transparent,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };
            Panel.SetZIndex(halo, 18);

            Border frame = new Border
            {
                CornerRadius = new CornerRadius(5),
                Background = Brushes.Transparent,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };
            Panel.SetZIndex(frame, 20);

            TextBlock shieldTxt = new TextBlock
            {
                FontFamily = Theme.MainFont,
                FontSize = 10,
                FontWeight = FontWeights.ExtraBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            Border shield = new Border
            {
                CornerRadius = new CornerRadius(3, 3, 7, 7),
                Width = 26,
                Height = 17,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Child = shieldTxt
            };
            Panel.SetZIndex(shield, 30);

            _canvas.Children.Add(halo);
            _canvas.Children.Add(frame);
            _canvas.Children.Add(shield);

            return new SlotVisual
            {
                OuterHalo = halo,
                Frame = frame,
                Shield = shield,
                ShieldText = shieldTxt
            };
        }

        public void ClearAllVisuals()
        {
            for (int i = 0; i < _lastActiveSlots && i < _pool.Count; i++)
            {
                SlotVisual sv = _pool[i];
                sv.OuterHalo.Visibility = Visibility.Collapsed;
                sv.Frame.Visibility = Visibility.Collapsed;
                sv.Shield.Visibility = Visibility.Collapsed;
            }
            _lastActiveSlots = 0;
            _topPickPill.Visibility = Visibility.Collapsed;
        }

        public bool UpdateAndCheckHasBadges(
            SurvivorInfo survivor,
            RunState run,
            CalculatedStats stats,
            ActiveSelectionState selection,
            AppSettings settings)
        {
            if (selection == null || !selection.IsOpen || selection.OptionSlots == null || selection.OptionSlots.Count == 0)
            {
                ClearAllVisuals();
                return false;
            }

            // Collect slots with valid screen rects
            List<SelectionOptionSlot> validSlots = new List<SelectionOptionSlot>(selection.OptionSlots.Count);
            for (int i = 0; i < selection.OptionSlots.Count; i++)
            {
                if (selection.OptionSlots[i].HasScreenRect)
                    validSlots.Add(selection.OptionSlots[i]);
            }
            if (validSlots.Count == 0)
            {
                ClearAllVisuals();
                return false;
            }

            // Grow pool if an unusual modded picker has >64 options
            while (_pool.Count < validSlots.Count)
            {
                _pool.Add(CreatePooledSlot());
            }

            // Align overlay ONLY to the tight bounding box of the active picker grid (+28px padding).
            // Shrinking the WS_EX_LAYERED alpha window from 1920x1080 down to ~450x550 cuts Windows DWM overhead by ~88%!
            Rect gameRect = ResolveGameOverlayRectInDips(settings);
            double minX = double.MaxValue, minY = double.MaxValue;
            double maxX = double.MinValue, maxY = double.MinValue;
            for (int i = 0; i < validSlots.Count; i++)
            {
                double sx = validSlots[i].XPct * gameRect.Width;
                double sy = validSlots[i].YPct * gameRect.Height;
                double sw = validSlots[i].WPct * gameRect.Width;
                double sh = validSlots[i].HPct * gameRect.Height;
                if (sx < minX) minX = sx;
                if (sy < minY) minY = sy;
                if (sx + sw > maxX) maxX = sx + sw;
                if (sy + sh > maxY) maxY = sy + sh;
            }
            const double pad = 28.0;
            double boxLeft = Math.Max(0.0, minX - pad);
            double boxTop = Math.Max(0.0, minY - pad);
            double boxRight = Math.Min(gameRect.Width, maxX + pad);
            double boxBottom = Math.Min(gameRect.Height, maxY + pad);
            double winLeft = gameRect.Left + boxLeft;
            double winTop = gameRect.Top + boxTop;
            double winW = Math.Max(80.0, boxRight - boxLeft);
            double winH = Math.Max(80.0, boxBottom - boxTop);

            if (Math.Abs(Left - winLeft) > 0.5 || Math.Abs(Top - winTop) > 0.5
                || Math.Abs(Width - winW) > 0.5 || Math.Abs(Height - winH) > 0.5)
            {
                Left = winLeft;
                Top = winTop;
                Width = winW;
                Height = winH;
                _canvas.Width = winW;
                _canvas.Height = winH;
            }

            // Evaluate all items and find the #1 top pick
            List<TierEvaluation> evals = new List<TierEvaluation>(validSlots.Count);
            int bestScore = -1;
            int bestRank = -1;
            int bestIndex = -1;

            for (int i = 0; i < validSlots.Count; i++)
            {
                ItemInfo it = ItemsCatalog.GetById(validSlots[i].ItemId);
                TierEvaluation ev = TierEngine.EvaluateItem(it, survivor, run, stats);
                evals.Add(ev);
                if (it != null)
                {
                    if ((int)ev.Rank > bestRank || ((int)ev.Rank == bestRank && ev.Score > bestScore))
                    {
                        bestRank = (int)ev.Rank;
                        bestScore = ev.Score;
                        bestIndex = i;
                    }
                }
            }

            bool placedTopPick = false;
            int used = 0;

            for (int i = 0; i < validSlots.Count; i++)
            {
                SelectionOptionSlot slot = validSlots[i];
                TierEvaluation ev = evals[i];
                if (ev == null || ev.Item == null) continue;

                SlotVisual vis = _pool[used];
                used++;

                double bx = slot.XPct * gameRect.Width - boxLeft;
                double by = slot.YPct * gameRect.Height - boxTop;
                double bw = slot.WPct * gameRect.Width;
                double bh = slot.HPct * gameRect.Height;

                bool isTopPick = (i == bestIndex);
                bool isSPlus = (ev.Rank == ItemTierRank.SPlus);

                if (isTopPick)
                {
                    // Unmistakable Electric Cyan double-contrast highlight for #1 (pops even on bright Red/Orange grids!)
                    vis.OuterHalo.Width = bw + 8;
                    vis.OuterHalo.Height = bh + 8;
                    Canvas.SetLeft(vis.OuterHalo, bx - 4);
                    Canvas.SetTop(vis.OuterHalo, by - 4);
                    vis.OuterHalo.Visibility = Visibility.Visible;

                    vis.Frame.Width = bw + 4;
                    vis.Frame.Height = bh + 4;
                    vis.Frame.BorderBrush = TopPickCyan;
                    vis.Frame.BorderThickness = new Thickness(3.2);
                    vis.Frame.Background = TopPickFill;
                    Panel.SetZIndex(vis.Frame, 50);
                    Canvas.SetLeft(vis.Frame, bx - 2);
                    Canvas.SetTop(vis.Frame, by - 2);
                    vis.Frame.Visibility = Visibility.Visible;

                    // Bold centered "★ #1" crown pill on top edge of the #1 icon
                    double pillW = _topPickPill.Width;
                    Canvas.SetLeft(_topPickPill, bx + (bw - pillW) / 2.0);
                    Canvas.SetTop(_topPickPill, by - 11);
                    _topPickPill.Visibility = Visibility.Visible;
                    placedTopPick = true;
                }
                else if (isSPlus)
                {
                    // Subtle thin gold frame on secondary S+ items so #1 stays the unmistakable brightest spot!
                    vis.OuterHalo.Visibility = Visibility.Collapsed;

                    vis.Frame.Width = bw + 2;
                    vis.Frame.Height = bh + 2;
                    vis.Frame.BorderBrush = SPlusSubtleBorder;
                    vis.Frame.BorderThickness = new Thickness(1.1);
                    vis.Frame.Background = Brushes.Transparent;
                    Panel.SetZIndex(vis.Frame, 20);
                    Canvas.SetLeft(vis.Frame, bx - 1);
                    Canvas.SetTop(vis.Frame, by - 1);
                    vis.Frame.Visibility = Visibility.Visible;
                }
                else
                {
                    vis.OuterHalo.Visibility = Visibility.Collapsed;
                    vis.Frame.Visibility = Visibility.Collapsed;
                }

                // Update pooled Blitz Tier Shield (zero allocations!)
                SolidColorBrush fill = isTopPick ? TopPickCyan : Theme.GetTierBrush(ev.Rank);
                bool darkText = isTopPick || (ev.Rank == ItemTierRank.SPlus || ev.Rank == ItemTierRank.S || ev.Rank == ItemTierRank.A || ev.Rank == ItemTierRank.C);
                string label = ev.Rank == ItemTierRank.Avoid ? "X" : TierEvaluation.RankToLabel(ev.Rank);

                vis.Shield.Background = fill;
                vis.Shield.BorderBrush = isTopPick ? TopPickDarkHalo : ShieldDarkBorder;
                vis.Shield.BorderThickness = new Thickness(isTopPick ? 1.6 : 1.2);
                vis.Shield.Width = (label.Length >= 2) ? 28 : 22;
                vis.ShieldText.Text = label;
                vis.ShieldText.Foreground = darkText ? Theme.TextDark : Theme.TextPrimary;
                Panel.SetZIndex(vis.Shield, isTopPick ? 60 : 30);

                double sw = vis.Shield.Width;
                double sh = vis.Shield.Height;
                Canvas.SetLeft(vis.Shield, bx + (bw - sw) / 2.0);
                Canvas.SetTop(vis.Shield, by + bh - sh + 5);
                vis.Shield.Visibility = Visibility.Visible;
            }

            // Collapse any extra slots left over from a larger previous grid (e.g., 35 White -> 27 Equipment)
            for (int i = used; i < _lastActiveSlots && i < _pool.Count; i++)
            {
                SlotVisual sv = _pool[i];
                sv.OuterHalo.Visibility = Visibility.Collapsed;
                sv.Frame.Visibility = Visibility.Collapsed;
                sv.Shield.Visibility = Visibility.Collapsed;
            }
            _lastActiveSlots = used;

            if (!placedTopPick)
            {
                _topPickPill.Visibility = Visibility.Collapsed;
            }

            return used > 0;
        }

        private Rect ResolveGameOverlayRectInDips(AppSettings settings)
        {
            int monIdx = settings != null ? settings.MonitorIndex : 0;
            if (!_cachedTargetRect.IsEmpty && _cachedMonitorIdx == monIdx && (DateTime.UtcNow - _cachedRectUtc).TotalSeconds < 3.0)
            {
                return _cachedTargetRect;
            }

            Rect result;
            System.Drawing.Rectangle pxRect;
            if (ScreenScannerService.TryFindRoR2Window(out pxRect) && pxRect.Width >= 320 && pxRect.Height >= 200)
            {
                double scaleX = 1.0;
                double scaleY = 1.0;
                try
                {
                    PresentationSource src = PresentationSource.FromVisual(this);
                    if (src != null && src.CompositionTarget != null)
                    {
                        Matrix m = src.CompositionTarget.TransformFromDevice;
                        scaleX = m.M11;
                        scaleY = m.M22;
                    }
                }
                catch { }
                result = new Rect(pxRect.Left * scaleX, pxRect.Top * scaleY, pxRect.Width * scaleX, pxRect.Height * scaleY);
            }
            else
            {
                result = Win32OverlayHelper.GetMonitorRectInDips(this, monIdx, false);
            }

            _cachedTargetRect = result;
            _cachedMonitorIdx = monIdx;
            _cachedRectUtc = DateTime.UtcNow;
            return result;
        }
    }
}
