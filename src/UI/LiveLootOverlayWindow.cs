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
    /// Click-through, always-on-top floating popup that automatically appears over Risk of Rain 2 when:
    ///   1) An Item Selection screen (Void Potential, Artifact of Command, Shipping Request) is open -> ranks options by Tier!
    ///   2) Items are on the ground, Multishops, or 3D Printers nearby / under your crosshair -> shows Tier, effect & stack formula!
    /// Automatically hides when nothing is nearby or selected.
    /// </summary>
    public class LiveLootOverlayWindow : Window
    {
        private readonly Border _rootBorder;
        private readonly TextBlock _headerTitle;
        private readonly TextBlock _headerSub;
        private readonly StackPanel _contentStack;

        public LiveLootOverlayWindow()
        {
            Title = "RoR2 Companion Live Loot & Selection";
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
                BorderBrush = Theme.AccentTeal,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(11, 9, 11, 9),
                Width = 392
            };

            StackPanel root = new StackPanel();

            DockPanel hdr = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 6) };
            _headerTitle = Theme.CreateLabel("SELECAO DE ITENS", 12, Theme.AccentGold, FontWeights.ExtraBold);
            DockPanel.SetDock(_headerTitle, Dock.Left);
            hdr.Children.Add(_headerTitle);

            _headerSub = Theme.CreateLabel("Commando", 10.5, Theme.AccentCyan, FontWeights.SemiBold);
            _headerSub.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(_headerSub, Dock.Right);
            hdr.Children.Add(_headerSub);
            root.Children.Add(hdr);

            _contentStack = new StackPanel();
            root.Children.Add(_contentStack);

            _rootBorder.Child = root;
            Content = _rootBorder;

            SourceInitialized += delegate
            {
                // Always click-through and never steals game focus!
                Win32OverlayHelper.SetOverlayStyles(this, true, true, true);
            };
        }

        public bool UpdateAndCheckHasContent(
            SurvivorInfo survivor,
            RunState run,
            CalculatedStats stats,
            ActiveSelectionState selection,
            List<WorldLootItem> groundItems,
            AppSettings settings)
        {
            Opacity = Math.Max(0.55, Math.Min(1.0, settings.MiniHudOpacity + 0.05));
            _contentStack.Children.Clear();
            _headerSub.Text = survivor.Name;

            // Priority 1: Active Item Selection Screen (Void Potential, Command, Shipping Request)
            if (selection != null && selection.IsOpen && selection.OptionItemIds != null && selection.OptionItemIds.Count > 0)
            {
                _rootBorder.BorderBrush = Theme.AccentGold;
                _headerTitle.Text = "★ " + (selection.Title ?? "SELECAO DE ITENS").ToUpperInvariant();
                _headerTitle.Foreground = Theme.AccentGold;

                List<ItemInfo> opts = new List<ItemInfo>();
                for (int i = 0; i < selection.OptionItemIds.Count; i++)
                {
                    ItemInfo it = ItemsCatalog.GetById(selection.OptionItemIds[i]);
                    if (it != null) opts.Add(it);
                }

                List<TierEvaluation> ranked = TierEngine.RankOptions(opts, survivor, run, stats);
                int maxToShow = Math.Min(6, ranked.Count); // Top 6 even in Command so overlay stays compact!
                for (int i = 0; i < maxToShow; i++)
                {
                    _contentStack.Children.Add(BuildRankedOptionCard(ranked[i], i + 1, i == 0));
                }

                if (ranked.Count > maxToShow)
                {
                    TextBlock more = Theme.CreateLabel(
                        string.Format("Mostrando Top {0} de {1} opcoes (ordenadas por Tier para {2})", maxToShow, ranked.Count, survivor.Name),
                        9.8, Theme.TextMuted);
                    more.Margin = new Thickness(0, 3, 0, 0);
                    _contentStack.Children.Add(more);
                }

                PositionOnMonitor(settings);
                return ranked.Count > 0;
            }

            // Priority 2: Nearby / Targeted Ground Items, Multishops & 3D Printers
            if (groundItems != null && groundItems.Count > 0)
            {
                _rootBorder.BorderBrush = Theme.AccentCyan;
                _headerTitle.Text = "ITENS PROXIMOS / NA MIRA";
                _headerTitle.Foreground = Theme.AccentCyan;

                int shown = 0;
                for (int i = 0; i < groundItems.Count && shown < 4; i++)
                {
                    WorldLootItem gw = groundItems[i];
                    ItemInfo it = ItemsCatalog.GetById(gw.ItemId);
                    if (it == null) continue;
                    TierEvaluation eval = TierEngine.EvaluateItem(it, survivor, run, stats);
                    _contentStack.Children.Add(BuildGroundItemCard(gw, eval, gw.IsTargeted || i == 0));
                    shown++;
                }

                if (shown > 0)
                {
                    PositionOnMonitor(settings);
                    return true;
                }
            }

            return false;
        }

        private Border BuildRankedOptionCard(TierEvaluation eval, int position, bool isBest)
        {
            SolidColorBrush tierFg = Theme.GetTierBrush(eval.Rank);
            SolidColorBrush rarityFg = Theme.GetRarityBrush(eval.Item.Rarity);

            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Grid icon = Theme.CreateBlitzItemIcon(eval.Item, 38, eval.Rank, eval.CurrentStacks);
            icon.Margin = new Thickness(0, 0, 9, 0);
            Grid.SetColumn(icon, 0);
            row.Children.Add(icon);

            StackPanel sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            DockPanel top = new DockPanel { LastChildFill = false };
            string titlePrefix = isBest ? "#1 MELHOR • " : string.Format("#{0} • ", position);
            TextBlock name = Theme.CreateLabel(titlePrefix + eval.Item.Name, 11.8, rarityFg, FontWeights.Bold);
            DockPanel.SetDock(name, Dock.Left);
            top.Children.Add(name);
            sp.Children.Add(top);

            TextBlock eff = Theme.CreateLabel(eval.Item.ShortEffect, 10.2, Theme.TextSecondary, FontWeights.Normal, true);
            eff.Margin = new Thickness(0, 1, 0, 0);
            sp.Children.Add(eff);

            TextBlock why = Theme.CreateLabel("▸ " + eval.Reason, 10.2, tierFg, FontWeights.SemiBold, true);
            why.Margin = new Thickness(0, 1, 0, 0);
            sp.Children.Add(why);

            Grid.SetColumn(sp, 1);
            row.Children.Add(sp);

            return new Border
            {
                Background = isBest ? Theme.BrushFromHex("#2400F5D4") : Theme.BgCard,
                BorderBrush = isBest ? Theme.BrushFromHex("#FF00F5D4") : Theme.BorderSubtle,
                BorderThickness = new Thickness(isBest ? 1.6 : 1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 5),
                Child = row
            };
        }

        private Border BuildGroundItemCard(WorldLootItem gw, TierEvaluation eval, bool expanded)
        {
            SolidColorBrush tierFg = Theme.GetTierBrush(eval.Rank);
            SolidColorBrush rarityFg = Theme.GetRarityBrush(eval.Item.Rarity);

            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Grid icon = Theme.CreateBlitzItemIcon(eval.Item, expanded ? 36 : 30, eval.Rank, eval.CurrentStacks);
            icon.Margin = new Thickness(0, 0, 9, 0);
            Grid.SetColumn(icon, 0);
            row.Children.Add(icon);

            StackPanel sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            DockPanel top = new DockPanel { LastChildFill = false };
            string prefix = gw.IsTargeted ? "◎ " : "";
            TextBlock name = Theme.CreateLabel(prefix + eval.Item.Name, 11.4, rarityFg, FontWeights.Bold);
            DockPanel.SetDock(name, Dock.Left);
            top.Children.Add(name);

            string meta = string.Format("{0} • {1:0.0}m", gw.SourceKind, gw.DistanceMeters);
            TextBlock metaLbl = Theme.CreateLabel(meta, 9.6, Theme.TextMuted, FontWeights.SemiBold);
            metaLbl.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(metaLbl, Dock.Right);
            top.Children.Add(metaLbl);
            sp.Children.Add(top);

            if (expanded)
            {
                TextBlock eff = Theme.CreateLabel(eval.Item.ShortEffect, 10.2, Theme.TextSecondary, FontWeights.Normal, true);
                eff.Margin = new Thickness(0, 1, 0, 0);
                sp.Children.Add(eff);

                TextBlock why = Theme.CreateLabel("▸ " + eval.Reason, 10.0, tierFg, FontWeights.SemiBold, true);
                why.Margin = new Thickness(0, 1, 0, 0);
                sp.Children.Add(why);
            }

            Grid.SetColumn(sp, 1);
            row.Children.Add(sp);

            return new Border
            {
                Background = gw.IsTargeted ? Theme.AccentTealSoft : Theme.BgCard,
                BorderBrush = gw.IsTargeted ? Theme.AccentTeal : Theme.BorderSubtle,
                BorderThickness = new Thickness(gw.IsTargeted ? 1.3 : 1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(0, 0, 0, 4),
                Child = row
            };
        }

        public void PositionOnMonitor(AppSettings settings)
        {
            Rect area = Win32OverlayHelper.GetMonitorRectInDips(this, settings.MonitorIndex, false);
            double w = ActualWidth > 10 ? ActualWidth : 376;
            double h = ActualHeight > 10 ? ActualHeight : 220;

            // Place cleanly on the opposite side of Mini-HUD (default: Left-Center so it never covers crosshair or Mini-HUD!)
            if (settings.Anchor == MiniHudAnchor.TopLeft || settings.Anchor == MiniHudAnchor.BottomLeft)
            {
                Left = area.Right - w - 18;
            }
            else
            {
                Left = area.Left + 18;
            }
            Top = area.Top + Math.Max(110, (area.Height - h) * 0.42);
        }
    }
}
