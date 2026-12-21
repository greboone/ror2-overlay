using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using RoR2Companion.Engine;

namespace RoR2Companion.UI
{
    /// <summary>
    /// Blitz.gg-inspired dark obsidian + teal + gold-shield visual design system.
    /// </summary>
    public static class Theme
    {
        // Core Blitz.gg surface hierarchy
        public static readonly SolidColorBrush BgDeep = BrushFromHex("#F50B0F16");       // Outer window canvas
        public static readonly SolidColorBrush BgPanel = BrushFromHex("#FA111720");      // Elevated major cards
        public static readonly SolidColorBrush BgCard = BrushFromHex("#FF151D28");       // Inner tiles & subcards
        public static readonly SolidColorBrush BgCardHover = BrushFromHex("#FF1B2635");  // Hover surface
        public static readonly SolidColorBrush BgInput = BrushFromHex("#FF0D131C");      // Inputs & sunken rows
        public static readonly SolidColorBrush BgMiniHud = BrushFromHex("#EB0C1119");    // Mini-HUD glass

        // Subtle crisp borders (Blitz style)
        public static readonly SolidColorBrush BorderSubtle = BrushFromHex("#FF1E2937");
        public static readonly SolidColorBrush BorderBright = BrushFromHex("#FF2C3B4E");

        // Typography hierarchy
        public static readonly SolidColorBrush TextPrimary = BrushFromHex("#FFF1F5F9");
        public static readonly SolidColorBrush TextSecondary = BrushFromHex("#FF94A3B8");
        public static readonly SolidColorBrush TextMuted = BrushFromHex("#FF64748B");
        public static readonly SolidColorBrush TextDark = BrushFromHex("#FF0B0F16");

        // Blitz accent palette
        public static readonly SolidColorBrush AccentTeal = BrushFromHex("#FF2DD4BF");     // Active build highlight / winrate
        public static readonly SolidColorBrush AccentTealSoft = BrushFromHex("#222DD4BF");
        public static readonly SolidColorBrush AccentGold = BrushFromHex("#FFF59E0B");     // S / S+ Shield & Gold header
        public static readonly SolidColorBrush AccentCyan = BrushFromHex("#FF38BDF8");     // A Shield & Secondary
        public static readonly SolidColorBrush AccentGreen = BrushFromHex("#FF34D399");    // Positive / Live BepInEx
        public static readonly SolidColorBrush AccentRed = BrushFromHex("#FFF87171");      // Avoid / Warning / M1
        public static readonly SolidColorBrush AccentPurple = BrushFromHex("#FFC084FC");   // Prismatic / Void
        public static readonly SolidColorBrush AccentOrange = BrushFromHex("#FFFB923C");   // C Tier / Scrap
        public static readonly SolidColorBrush AccentBlue = BrushFromHex("#FF60A5FA");     // Shift / Lunar

        public static readonly FontFamily MainFont = new FontFamily("Segoe UI");
        public static readonly FontFamily MonoFont = new FontFamily("Consolas");

        public static SolidColorBrush BrushFromHex(string hex)
        {
            Color c = (Color)ColorConverter.ConvertFromString(hex);
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static SolidColorBrush GetRarityBrush(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return BrushFromHex("#FFE2E8F0");
                case ItemRarity.Uncommon: return BrushFromHex("#FF4ADE80");
                case ItemRarity.Legendary: return BrushFromHex("#FFF87171");
                case ItemRarity.Void: return BrushFromHex("#FFC084FC");
                case ItemRarity.Boss: return BrushFromHex("#FFFACC15");
                case ItemRarity.Lunar: return BrushFromHex("#FF60A5FA");
                case ItemRarity.Hallowed: return BrushFromHex("#FFF472B6");
                case ItemRarity.Hex: return BrushFromHex("#FFFB7185");
                case ItemRarity.Equipment: return BrushFromHex("#FFFB923C");
                case ItemRarity.Page: return BrushFromHex("#FF38BDF8");
                default: return TextPrimary;
            }
        }

        public static SolidColorBrush GetRarityBgBrush(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return BrushFromHex("#1CE2E8F0");
                case ItemRarity.Uncommon: return BrushFromHex("#1F4ADE80");
                case ItemRarity.Legendary: return BrushFromHex("#26F87171");
                case ItemRarity.Void: return BrushFromHex("#26C084FC");
                case ItemRarity.Boss: return BrushFromHex("#24FACC15");
                case ItemRarity.Lunar: return BrushFromHex("#2460A5FA");
                case ItemRarity.Hallowed: return BrushFromHex("#28F472B6");
                case ItemRarity.Hex: return BrushFromHex("#2CFB7185");
                case ItemRarity.Equipment: return BrushFromHex("#28FB923C");
                case ItemRarity.Page: return BrushFromHex("#2838BDF8");
                default: return BgCard;
            }
        }

        public static SolidColorBrush GetSeverityBrush(string severity)
        {
            if (severity == "High") return AccentRed;
            if (severity == "Warning") return AccentOrange;
            if (severity == "Good") return AccentTeal;
            return AccentCyan;
        }

        public static SolidColorBrush GetTierBrush(ItemTierRank rank)
        {
            switch (rank)
            {
                case ItemTierRank.SPlus: return AccentGold;
                case ItemTierRank.S: return BrushFromHex("#FFFBBF24");
                case ItemTierRank.A: return AccentTeal;
                case ItemTierRank.B: return BrushFromHex("#FF94A3B8");
                case ItemTierRank.C: return AccentOrange;
                case ItemTierRank.Avoid: return AccentRed;
                default: return TextPrimary;
            }
        }

        public static SolidColorBrush GetTierBgBrush(ItemTierRank rank)
        {
            switch (rank)
            {
                case ItemTierRank.SPlus: return BrushFromHex("#33F59E0B");
                case ItemTierRank.S: return BrushFromHex("#2CFBBF24");
                case ItemTierRank.A: return BrushFromHex("#262DD4BF");
                case ItemTierRank.B: return BrushFromHex("#2294A3B8");
                case ItemTierRank.C: return BrushFromHex("#2AFB923C");
                case ItemTierRank.Avoid: return BrushFromHex("#33F87171");
                default: return BgCard;
            }
        }

        public static Button CreateButton(string text, SolidColorBrush bg, SolidColorBrush fg, double fontSize = 11.5, Thickness? padding = null)
        {
            Button btn = new Button
            {
                Content = text,
                Background = bg,
                Foreground = fg,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                FontFamily = MainFont,
                FontSize = fontSize,
                FontWeight = FontWeights.SemiBold,
                Padding = padding.HasValue ? padding.Value : new Thickness(9, 4, 9, 4),
                Cursor = Cursors.Hand
            };

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "bd";
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);

            tpl.VisualTree = border;

            Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.OpacityProperty, 0.88, "bd"));
            tpl.Triggers.Add(hover);

            Trigger pressed = new Trigger { Property = Button.IsPressedProperty, Value = true };
            pressed.Setters.Add(new Setter(Border.OpacityProperty, 0.72, "bd"));
            tpl.Triggers.Add(pressed);

            btn.Template = tpl;
            return btn;
        }

        public static Border CreateCard(UIElement child, Thickness? padding = null, SolidColorBrush borderBrush = null, SolidColorBrush bg = null)
        {
            return new Border
            {
                Background = bg ?? BgPanel,
                BorderBrush = borderBrush ?? BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = padding.HasValue ? padding.Value : new Thickness(12),
                Child = child
            };
        }

        public static TextBlock CreateLabel(string text, double fontSize = 12, SolidColorBrush fg = null, FontWeight? weight = null, bool wrap = false)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = MainFont,
                FontSize = fontSize,
                Foreground = fg ?? TextPrimary,
                FontWeight = weight.HasValue ? weight.Value : FontWeights.Normal,
                TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap
            };
        }

        public static Border CreateBadge(string text, SolidColorBrush fg, SolidColorBrush bg)
        {
            return new Border
            {
                Background = bg,
                BorderBrush = fg,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(5, 1, 5, 1),
                Child = new TextBlock
                {
                    Text = text,
                    FontFamily = MainFont,
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    Foreground = fg
                }
            };
        }

        /// <summary>
        /// Blitz.gg signature square icon with rarity glow, stylized glyph/monogram,
        /// optional stack counter (x3) top-right, and Blitz pentagonal Tier Shield (S+, S, A, B, C, X) anchored at bottom!
        /// </summary>
        public static Grid CreateBlitzItemIcon(ItemInfo item, double size, ItemTierRank? tierRank, int ownedCount)
        {
            Grid host = new Grid
            {
                Width = size,
                Height = tierRank.HasValue ? size + 8 : size
            };

            SolidColorBrush rarityFg = GetRarityBrush(item.Rarity);
            SolidColorBrush rarityBg = GetRarityBgBrush(item.Rarity);

            // Square icon frame with subtle top-to-bottom rarity gradient
            LinearGradientBrush iconFill = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1)
            };
            iconFill.GradientStops.Add(new GradientStop(rarityBg.Color, 0.0));
            iconFill.GradientStops.Add(new GradientStop(Color.FromRgb(14, 20, 30), 1.0));

            Border frame = new Border
            {
                Width = size,
                Height = size,
                VerticalAlignment = VerticalAlignment.Top,
                Background = iconFill,
                BorderBrush = rarityFg,
                BorderThickness = new Thickness(1.3),
                CornerRadius = new CornerRadius(6)
            };

            // Load real PNG from in-game BepInEx export or wiki bundle via AssetIconLoader; fallback to stylized glyph
            BitmapImage itemImg = AssetIconLoader.GetItemIcon(item);
            if (itemImg != null)
            {
                Border imgClip = new Border
                {
                    CornerRadius = new CornerRadius(5),
                    ClipToBounds = true,
                    Padding = new Thickness(2),
                    Child = new Image
                    {
                        Source = itemImg,
                        Stretch = Stretch.Uniform
                    }
                };
                RenderOptions.SetBitmapScalingMode(imgClip, BitmapScalingMode.HighQuality);
                frame.Child = imgClip;
            }
            else
            {
                frame.Child = BuildGlyphContent(item, rarityFg, size);
            }

            host.Children.Add(frame);

            // Owned stack badge (top-right corner, glowing teal/gold)
            if (ownedCount > 0)
            {
                Border stackBadge = new Border
                {
                    Background = BrushFromHex("#EE0B0F16"),
                    BorderBrush = AccentTeal,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(3, 0, 3, 0),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, -3, -3, 0),
                    Child = new TextBlock
                    {
                        Text = "x" + ownedCount,
                        FontFamily = MonoFont,
                        FontSize = 9,
                        FontWeight = FontWeights.ExtraBold,
                        Foreground = AccentTeal
                    }
                };
                host.Children.Add(stackBadge);
            }

            // Blitz.gg signature Tier Shield anchored at bottom center
            if (tierRank.HasValue)
            {
                Border shield = CreateTierShield(tierRank.Value);
                shield.HorizontalAlignment = HorizontalAlignment.Center;
                shield.VerticalAlignment = VerticalAlignment.Bottom;
                host.Children.Add(shield);
            }

            return host;
        }

        public static Border CreateTierShield(ItemTierRank rank)
        {
            SolidColorBrush fill = GetTierBrush(rank);
            bool darkText = (rank == ItemTierRank.SPlus || rank == ItemTierRank.S || rank == ItemTierRank.A || rank == ItemTierRank.C);
            string label = rank == ItemTierRank.Avoid ? "X" : TierEvaluation.RankToLabel(rank);

            return new Border
            {
                Background = fill,
                BorderBrush = BrushFromHex("#FF0B0F16"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(3, 3, 6, 6),
                MinWidth = 17,
                Height = 15,
                Padding = new Thickness(3, 0, 3, 0),
                Child = new TextBlock
                {
                    Text = label,
                    FontFamily = MainFont,
                    FontSize = 8.8,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = darkText ? TextDark : TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
        }

        private static UIElement BuildGlyphContent(ItemInfo item, SolidColorBrush fg, double size)
        {
            string sym = GetCategorySymbol(item);
            string code = BuildShortCode(item.Name);

            StackPanel sp = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(new TextBlock
            {
                Text = sym,
                FontFamily = MainFont,
                FontSize = size >= 36 ? 12 : 10,
                Foreground = fg,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, -1, 0, -2)
            });
            sp.Children.Add(new TextBlock
            {
                Text = code,
                FontFamily = MonoFont,
                FontSize = size >= 36 ? 9.5 : 8.2,
                FontWeight = FontWeights.ExtraBold,
                Foreground = TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            return sp;
        }

        private static string GetCategorySymbol(ItemInfo item)
        {
            if (item.Rarity == ItemRarity.Hex) return "☠";
            if (item.Rarity == ItemRarity.Hallowed) return "✦";
            if (item.HasTag("Crit")) return "◎";
            if (item.HasTag("Bleed")) return "◆";
            if (item.HasTag("AttackSpeed")) return "⚡";
            if (item.HasTag("Mobility") || item.HasTag("MoveSpeed")) return "»";
            if (item.HasTag("Defense") || item.HasTag("Shield")) return "⛨";
            if (item.HasTag("Healing") || item.HasTag("Health")) return "+";
            if (item.HasTag("Burst")) return "★";
            if (item.HasTag("Drone") || item.HasTag("Minion")) return "❖";
            if (item.HasTag("AoE")) return "✸";
            if (item.HasTag("Scrap")) return "⚙";
            if (item.HasTag("Cooldown")) return "↻";
            return "◈";
        }

        private static string BuildShortCode(string name)
        {
            if (string.IsNullOrEmpty(name)) return "IT";
            string[] words = name.Replace("'", "").Replace("-", " ").Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 1)
                return words[0].Substring(0, Math.Min(3, words[0].Length)).ToUpperInvariant();
            string res = "";
            for (int i = 0; i < words.Length && res.Length < 3; i++)
            {
                if (words[i].Equals("of", StringComparison.OrdinalIgnoreCase) || words[i].Equals("the", StringComparison.OrdinalIgnoreCase))
                    continue;
                res += char.ToUpperInvariant(words[i][0]);
            }
            if (res.Length < 2)
                res = words[0].Substring(0, Math.Min(2, words[0].Length)).ToUpperInvariant();
            return res;
        }

        /// <summary>
        /// Blitz-style survivor portrait tile (used in the bottom "Sobreviventes" grid!).
        /// </summary>
        public static Border CreateSurvivorTile(SurvivorInfo sv, bool active)
        {
            SolidColorBrush accent = GetSurvivorAccent(sv);
            LinearGradientBrush bg = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1)
            };
            bg.GradientStops.Add(new GradientStop(Color.FromArgb(70, accent.Color.R, accent.Color.G, accent.Color.B), 0.0));
            bg.GradientStops.Add(new GradientStop(Color.FromRgb(15, 22, 32), 1.0));

            StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

            Border avatar = new Border
            {
                Width = 48,
                Height = 48,
                CornerRadius = new CornerRadius(7),
                Background = bg,
                BorderBrush = active ? AccentTeal : accent,
                BorderThickness = new Thickness(active ? 2.0 : 1.1),
                Margin = new Thickness(0, 0, 0, 4),
                ClipToBounds = true
            };

            BitmapImage portrait = AssetIconLoader.GetSurvivorPortrait(sv);
            if (portrait != null)
            {
                Image img = new Image
                {
                    Source = portrait,
                    Stretch = Stretch.UniformToFill
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                avatar.Child = img;
            }
            else
            {
                avatar.Child = new TextBlock
                {
                    Text = BuildShortCode(sv.Name),
                    FontFamily = MainFont,
                    FontSize = 13,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = active ? AccentTeal : TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            sp.Children.Add(avatar);

            TextBlock nm = CreateLabel(sv.Name, 10.5, active ? AccentTeal : TextPrimary, active ? FontWeights.Bold : FontWeights.SemiBold);
            nm.HorizontalAlignment = HorizontalAlignment.Center;
            sp.Children.Add(nm);

            TextBlock dlc = CreateLabel(sv.GetDlcLabel(), 8.8, TextMuted);
            dlc.HorizontalAlignment = HorizontalAlignment.Center;
            sp.Children.Add(dlc);

            return new Border
            {
                Width = 86,
                Background = active ? BrushFromHex("#202DD4BF") : BgCard,
                BorderBrush = active ? AccentTeal : BorderSubtle,
                BorderThickness = new Thickness(active ? 1.4 : 1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(5, 6, 5, 5),
                Margin = new Thickness(0, 0, 6, 6),
                Cursor = Cursors.Hand,
                Child = sp
            };
        }

        public static SolidColorBrush GetSurvivorAccent(SurvivorInfo sv)
        {
            if (sv == null) return AccentTeal;
            switch (sv.Dlc)
            {
                case DlcExpansion.SurvivorsOfTheVoid: return AccentPurple;
                case DlcExpansion.SeekersOfTheStorm: return AccentTeal;
                case DlcExpansion.AlloyedCollective: return AccentGold;
                case DlcExpansion.HallowedConcepts: return BrushFromHex("#FFF472B6");
                default: return AccentCyan;
            }
        }
    }
}
