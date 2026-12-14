using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Pixelex
{
    internal sealed class CursorTheme
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Subtitle { get; set; }

        // Light surface normal ring
        public Color RingBorderLight { get; set; }
        public Color RingFillLight { get; set; }
        // Dark surface normal ring
        public Color RingBorderDark { get; set; }
        public Color RingFillDark { get; set; }

        // Light surface halo (inner & mid glow)
        public Color HaloInnerLight { get; set; }
        public Color HaloMidLight { get; set; }
        // Dark surface halo
        public Color HaloInnerDark { get; set; }
        public Color HaloMidDark { get; set; }

        // Expanded interactive circle (the black circle on hover)
        public Color ExpandedFill { get; set; }
        public Color ExpandedBorder { get; set; }
        public Color ExpandedText { get; set; }

        // Vertical rectangle when hovering text
        public Color TextBarLight { get; set; }
        public Color TextBarOutlineLight { get; set; }
        public Color TextBarDark { get; set; }
        public Color TextBarOutlineDark { get; set; }

        // Preview swatch pair
        public Color SwatchPrimary { get; set; }
        public Color SwatchAccent { get; set; }
    }

    internal enum ContrastMode
    {
        Auto = 0,
        Light = 1,
        Dark = 2
    }

    internal enum CursorFillStyle
    {
        Filled = 0,
        SoftGlass = 1,
        Ring = 2
    }

    internal sealed class CursorSettings
    {
        public string ThemeId { get; set; }
        public bool Enabled { get; set; }
        public float CursorScale { get; set; }
        public int ExpandedCircleSize { get; set; }
        public bool ShowHalo { get; set; }
        public float HaloOpacity { get; set; }
        public bool ShowHoverLabel { get; set; }
        public ContrastMode Contrast { get; set; }
        public CursorFillStyle FillStyle { get; set; }
        public bool SmartButtonDetection { get; set; }
        public bool ClickRipple { get; set; }
        public float Smoothness { get; set; }
        public bool AutoHideWhenSuppressed { get; set; }

        public CursorSettings()
        {
            ThemeId = "amareh-editorial";
            Enabled = true;
            CursorScale = 1.0f;
            ExpandedCircleSize = 44; // Sleeker & slightly smaller than the 66px web circle
            ShowHalo = true;
            HaloOpacity = 1.0f;
            ShowHoverLabel = true;
            Contrast = ContrastMode.Auto;
            FillStyle = CursorFillStyle.Filled;
            SmartButtonDetection = true;
            ClickRipple = true;
            Smoothness = 1.0f;
            AutoHideWhenSuppressed = false;
        }

        public CursorSettings Clone()
        {
            return (CursorSettings)this.MemberwiseClone();
        }
    }

    internal static class FontHelper
    {
        private static string _displayFamily;
        private static string _bodyFamily;
        private static string _monoFamily;

        public static string DisplayFamily
        {
            get
            {
                if (_displayFamily == null) ResolveFamilies();
                return _displayFamily;
            }
        }

        public static string BodyFamily
        {
            get
            {
                if (_bodyFamily == null) ResolveFamilies();
                return _bodyFamily;
            }
        }

        public static string MonoFamily
        {
            get
            {
                if (_monoFamily == null) ResolveFamilies();
                return _monoFamily;
            }
        }

        private static void ResolveFamilies()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var fc = new System.Drawing.Text.InstalledFontCollection())
                {
                    for (int i = 0; i < fc.Families.Length; i++)
                    {
                        set.Add(fc.Families[i].Name);
                    }
                }
            }
            catch { }

            _displayFamily = PickFirst(set, new string[] { "Segoe UI Variable Display", "Bahnschrift", "Segoe UI" });
            _bodyFamily = PickFirst(set, new string[] { "Segoe UI Variable Text", "Segoe UI", "Calibri" });
            _monoFamily = PickFirst(set, new string[] { "Cascadia Mono", "Cascadia Code", "Consolas" });
        }

        private static string PickFirst(HashSet<string> installed, string[] candidates)
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                if (installed.Contains(candidates[i])) return candidates[i];
            }
            return "Segoe UI";
        }
    }

    internal static class ThemeCatalog
    {
        public static readonly List<CursorTheme> All = new List<CursorTheme>
        {
            new CursorTheme
            {
                Id = "amareh-editorial",
                Name = "Amareh Editorial",
                Subtitle = "Signature yellow glow & ink ring",
                RingBorderLight = Color.FromArgb(245, 13, 13, 13),
                RingFillLight = Color.FromArgb(56, 255, 255, 255),
                RingBorderDark = Color.FromArgb(250, 249, 216, 36),
                RingFillDark = Color.FromArgb(42, 249, 216, 36),
                HaloInnerLight = Color.FromArgb(108, 255, 255, 255),
                HaloMidLight = Color.FromArgb(64, 255, 245, 157),
                HaloInnerDark = Color.FromArgb(90, 249, 216, 36),
                HaloMidDark = Color.FromArgb(38, 249, 216, 36),
                ExpandedFill = Color.FromArgb(245, 13, 13, 13),
                ExpandedBorder = Color.FromArgb(255, 255, 255, 255),
                ExpandedText = Color.FromArgb(255, 249, 216, 36),
                TextBarLight = Color.FromArgb(245, 13, 13, 13),
                TextBarOutlineLight = Color.FromArgb(190, 255, 255, 255),
                TextBarDark = Color.FromArgb(255, 249, 216, 36),
                TextBarOutlineDark = Color.FromArgb(190, 13, 13, 13),
                SwatchPrimary = Color.FromArgb(13, 13, 13),
                SwatchAccent = Color.FromArgb(249, 216, 36)
            },
            new CursorTheme
            {
                Id = "amareh-midnight",
                Name = "Amareh Midnight",
                Subtitle = "Pure gold ring & obsidian core",
                RingBorderLight = Color.FromArgb(250, 236, 200, 13),
                RingFillLight = Color.FromArgb(38, 13, 13, 13),
                RingBorderDark = Color.FromArgb(255, 249, 216, 36),
                RingFillDark = Color.FromArgb(38, 249, 216, 36),
                HaloInnerLight = Color.FromArgb(85, 249, 216, 36),
                HaloMidLight = Color.FromArgb(36, 249, 216, 36),
                HaloInnerDark = Color.FromArgb(95, 249, 216, 36),
                HaloMidDark = Color.FromArgb(42, 249, 216, 36),
                ExpandedFill = Color.FromArgb(248, 12, 12, 14),
                ExpandedBorder = Color.FromArgb(255, 249, 216, 36),
                ExpandedText = Color.FromArgb(255, 249, 216, 36),
                TextBarLight = Color.FromArgb(250, 18, 18, 20),
                TextBarOutlineLight = Color.FromArgb(210, 249, 216, 36),
                TextBarDark = Color.FromArgb(255, 249, 216, 36),
                TextBarOutlineDark = Color.FromArgb(200, 12, 12, 14),
                SwatchPrimary = Color.FromArgb(24, 24, 28),
                SwatchAccent = Color.FromArgb(255, 214, 10)
            },
            new CursorTheme
            {
                Id = "obsidian-minimal",
                Name = "Obsidian Minimal",
                Subtitle = "Crisp monochrome studio style",
                RingBorderLight = Color.FromArgb(245, 20, 20, 22),
                RingFillLight = Color.FromArgb(48, 255, 255, 255),
                RingBorderDark = Color.FromArgb(245, 244, 244, 246),
                RingFillDark = Color.FromArgb(34, 255, 255, 255),
                HaloInnerLight = Color.FromArgb(72, 220, 224, 232),
                HaloMidLight = Color.FromArgb(28, 190, 196, 210),
                HaloInnerDark = Color.FromArgb(64, 255, 255, 255),
                HaloMidDark = Color.FromArgb(24, 210, 215, 225),
                ExpandedFill = Color.FromArgb(245, 14, 14, 16),
                ExpandedBorder = Color.FromArgb(245, 255, 255, 255),
                ExpandedText = Color.FromArgb(255, 255, 255, 255),
                TextBarLight = Color.FromArgb(245, 15, 15, 17),
                TextBarOutlineLight = Color.FromArgb(200, 255, 255, 255),
                TextBarDark = Color.FromArgb(248, 248, 248, 250),
                TextBarOutlineDark = Color.FromArgb(200, 15, 15, 17),
                SwatchPrimary = Color.FromArgb(18, 18, 20),
                SwatchAccent = Color.FromArgb(238, 238, 242)
            },
            new CursorTheme
            {
                Id = "cyber-neon",
                Name = "Cyber Neon",
                Subtitle = "Electric cyan aura & dark badge",
                RingBorderLight = Color.FromArgb(248, 0, 168, 210),
                RingFillLight = Color.FromArgb(40, 0, 240, 255),
                RingBorderDark = Color.FromArgb(255, 0, 240, 255),
                RingFillDark = Color.FromArgb(40, 0, 240, 255),
                HaloInnerLight = Color.FromArgb(84, 0, 225, 255),
                HaloMidLight = Color.FromArgb(34, 56, 189, 248),
                HaloInnerDark = Color.FromArgb(95, 0, 240, 255),
                HaloMidDark = Color.FromArgb(38, 14, 165, 233),
                ExpandedFill = Color.FromArgb(245, 8, 13, 24),
                ExpandedBorder = Color.FromArgb(255, 0, 240, 255),
                ExpandedText = Color.FromArgb(255, 0, 240, 255),
                TextBarLight = Color.FromArgb(245, 6, 118, 155),
                TextBarOutlineLight = Color.FromArgb(200, 255, 255, 255),
                TextBarDark = Color.FromArgb(255, 0, 240, 255),
                TextBarOutlineDark = Color.FromArgb(200, 8, 13, 24),
                SwatchPrimary = Color.FromArgb(8, 16, 30),
                SwatchAccent = Color.FromArgb(0, 240, 255)
            },
            new CursorTheme
            {
                Id = "emerald-matrix",
                Name = "Emerald Matrix",
                Subtitle = "Terminal green precision glow",
                RingBorderLight = Color.FromArgb(248, 5, 150, 82),
                RingFillLight = Color.FromArgb(38, 16, 185, 129),
                RingBorderDark = Color.FromArgb(255, 0, 230, 118),
                RingFillDark = Color.FromArgb(38, 0, 230, 118),
                HaloInnerLight = Color.FromArgb(80, 16, 215, 120),
                HaloMidLight = Color.FromArgb(32, 52, 211, 153),
                HaloInnerDark = Color.FromArgb(92, 0, 230, 118),
                HaloMidDark = Color.FromArgb(38, 16, 185, 129),
                ExpandedFill = Color.FromArgb(245, 7, 22, 15),
                ExpandedBorder = Color.FromArgb(255, 0, 230, 118),
                ExpandedText = Color.FromArgb(255, 110, 255, 178),
                TextBarLight = Color.FromArgb(245, 5, 120, 65),
                TextBarOutlineLight = Color.FromArgb(200, 255, 255, 255),
                TextBarDark = Color.FromArgb(255, 0, 230, 118),
                TextBarOutlineDark = Color.FromArgb(200, 7, 22, 15),
                SwatchPrimary = Color.FromArgb(7, 24, 16),
                SwatchAccent = Color.FromArgb(0, 230, 118)
            },
            new CursorTheme
            {
                Id = "crimson-velvet",
                Name = "Crimson Velvet",
                Subtitle = "Bold ruby ring & ink badge",
                RingBorderLight = Color.FromArgb(248, 220, 28, 66),
                RingFillLight = Color.FromArgb(36, 255, 59, 92),
                RingBorderDark = Color.FromArgb(255, 255, 77, 109),
                RingFillDark = Color.FromArgb(40, 255, 77, 109),
                HaloInnerLight = Color.FromArgb(80, 255, 92, 122),
                HaloMidLight = Color.FromArgb(32, 251, 113, 133),
                HaloInnerDark = Color.FromArgb(90, 255, 59, 92),
                HaloMidDark = Color.FromArgb(38, 225, 29, 72),
                ExpandedFill = Color.FromArgb(245, 20, 8, 14),
                ExpandedBorder = Color.FromArgb(255, 255, 92, 122),
                ExpandedText = Color.FromArgb(255, 255, 160, 178),
                TextBarLight = Color.FromArgb(245, 195, 20, 56),
                TextBarOutlineLight = Color.FromArgb(200, 255, 255, 255),
                TextBarDark = Color.FromArgb(255, 255, 92, 122),
                TextBarOutlineDark = Color.FromArgb(200, 20, 8, 14),
                SwatchPrimary = Color.FromArgb(24, 9, 15),
                SwatchAccent = Color.FromArgb(255, 59, 92)
            },
            new CursorTheme
            {
                Id = "violet-dusk",
                Name = "Violet Dusk",
                Subtitle = "Royal amethyst halo & plum ink",
                RingBorderLight = Color.FromArgb(248, 126, 34, 206),
                RingFillLight = Color.FromArgb(38, 168, 85, 247),
                RingBorderDark = Color.FromArgb(255, 192, 132, 252),
                RingFillDark = Color.FromArgb(40, 168, 85, 247),
                HaloInnerLight = Color.FromArgb(82, 168, 85, 247),
                HaloMidLight = Color.FromArgb(34, 192, 132, 252),
                HaloInnerDark = Color.FromArgb(92, 168, 85, 247),
                HaloMidDark = Color.FromArgb(40, 139, 92, 246),
                ExpandedFill = Color.FromArgb(245, 18, 10, 32),
                ExpandedBorder = Color.FromArgb(255, 216, 180, 254),
                ExpandedText = Color.FromArgb(255, 216, 180, 254),
                TextBarLight = Color.FromArgb(245, 114, 28, 188),
                TextBarOutlineLight = Color.FromArgb(200, 255, 255, 255),
                TextBarDark = Color.FromArgb(255, 204, 153, 255),
                TextBarOutlineDark = Color.FromArgb(200, 18, 10, 32),
                SwatchPrimary = Color.FromArgb(20, 11, 36),
                SwatchAccent = Color.FromArgb(168, 85, 247)
            },
            new CursorTheme
            {
                Id = "solaris-amber",
                Name = "Solaris Amber",
                Subtitle = "Warm sunset orange & espresso",
                RingBorderLight = Color.FromArgb(248, 224, 96, 0),
                RingFillLight = Color.FromArgb(40, 255, 138, 0),
                RingBorderDark = Color.FromArgb(255, 255, 159, 28),
                RingFillDark = Color.FromArgb(42, 255, 138, 0),
                HaloInnerLight = Color.FromArgb(84, 255, 165, 48),
                HaloMidLight = Color.FromArgb(34, 255, 195, 110),
                HaloInnerDark = Color.FromArgb(94, 255, 138, 0),
                HaloMidDark = Color.FromArgb(40, 245, 158, 11),
                ExpandedFill = Color.FromArgb(245, 24, 14, 6),
                ExpandedBorder = Color.FromArgb(255, 255, 178, 72),
                ExpandedText = Color.FromArgb(255, 255, 196, 102),
                TextBarLight = Color.FromArgb(245, 200, 82, 0),
                TextBarOutlineLight = Color.FromArgb(200, 255, 255, 255),
                TextBarDark = Color.FromArgb(255, 255, 168, 38),
                TextBarOutlineDark = Color.FromArgb(200, 24, 14, 6),
                SwatchPrimary = Color.FromArgb(28, 16, 7),
                SwatchAccent = Color.FromArgb(255, 138, 0)
            },
            new CursorTheme
            {
                Id = "arctic-ice",
                Name = "Arctic Ice",
                Subtitle = "Glacial sky blue & slate navy",
                RingBorderLight = Color.FromArgb(248, 2, 132, 199),
                RingFillLight = Color.FromArgb(40, 56, 189, 248),
                RingBorderDark = Color.FromArgb(255, 125, 211, 252),
                RingFillDark = Color.FromArgb(40, 56, 189, 248),
                HaloInnerLight = Color.FromArgb(84, 125, 211, 252),
                HaloMidLight = Color.FromArgb(34, 186, 230, 253),
                HaloInnerDark = Color.FromArgb(90, 56, 189, 248),
                HaloMidDark = Color.FromArgb(36, 14, 165, 233),
                ExpandedFill = Color.FromArgb(245, 10, 20, 34),
                ExpandedBorder = Color.FromArgb(255, 186, 230, 253),
                ExpandedText = Color.FromArgb(255, 125, 211, 252),
                TextBarLight = Color.FromArgb(245, 2, 114, 175),
                TextBarOutlineLight = Color.FromArgb(200, 255, 255, 255),
                TextBarDark = Color.FromArgb(255, 125, 211, 252),
                TextBarOutlineDark = Color.FromArgb(200, 10, 20, 34),
                SwatchPrimary = Color.FromArgb(11, 21, 36),
                SwatchAccent = Color.FromArgb(56, 189, 248)
            },
            new CursorTheme
            {
                Id = "rose-quartz",
                Name = "Rose Quartz",
                Subtitle = "Soft coral pink & dark charcoal",
                RingBorderLight = Color.FromArgb(248, 219, 39, 119),
                RingFillLight = Color.FromArgb(38, 251, 113, 133),
                RingBorderDark = Color.FromArgb(255, 253, 164, 175),
                RingFillDark = Color.FromArgb(40, 251, 113, 133),
                HaloInnerLight = Color.FromArgb(82, 253, 164, 175),
                HaloMidLight = Color.FromArgb(34, 254, 205, 211),
                HaloInnerDark = Color.FromArgb(88, 251, 113, 133),
                HaloMidDark = Color.FromArgb(36, 244, 63, 94),
                ExpandedFill = Color.FromArgb(245, 24, 12, 18),
                ExpandedBorder = Color.FromArgb(255, 254, 205, 211),
                ExpandedText = Color.FromArgb(255, 253, 164, 175),
                TextBarLight = Color.FromArgb(245, 195, 32, 102),
                TextBarOutlineLight = Color.FromArgb(200, 255, 255, 255),
                TextBarDark = Color.FromArgb(255, 253, 164, 175),
                TextBarOutlineDark = Color.FromArgb(200, 24, 12, 18),
                SwatchPrimary = Color.FromArgb(26, 13, 20),
                SwatchAccent = Color.FromArgb(251, 113, 133)
            },
            new CursorTheme
            {
                Id = "paper-ink",
                Name = "Paper & Ink",
                Subtitle = "Ultra-subtle halo for pure focus",
                RingBorderLight = Color.FromArgb(250, 15, 15, 15),
                RingFillLight = Color.FromArgb(42, 255, 255, 255),
                RingBorderDark = Color.FromArgb(250, 240, 236, 224),
                RingFillDark = Color.FromArgb(30, 240, 236, 224),
                HaloInnerLight = Color.FromArgb(34, 255, 250, 230),
                HaloMidLight = Color.FromArgb(14, 244, 240, 228),
                HaloInnerDark = Color.FromArgb(36, 244, 240, 228),
                HaloMidDark = Color.FromArgb(14, 244, 240, 228),
                ExpandedFill = Color.FromArgb(248, 14, 14, 14),
                ExpandedBorder = Color.FromArgb(245, 244, 240, 228),
                ExpandedText = Color.FromArgb(255, 244, 240, 228),
                TextBarLight = Color.FromArgb(248, 14, 14, 14),
                TextBarOutlineLight = Color.FromArgb(210, 255, 255, 255),
                TextBarDark = Color.FromArgb(248, 244, 240, 228),
                TextBarOutlineDark = Color.FromArgb(210, 14, 14, 14),
                SwatchPrimary = Color.FromArgb(16, 16, 16),
                SwatchAccent = Color.FromArgb(244, 240, 228)
            },
            new CursorTheme
            {
                Id = "mint-breeze",
                Name = "Mint Breeze",
                Subtitle = "Clean aqua teal & deep slate",
                RingBorderLight = Color.FromArgb(248, 13, 148, 136),
                RingFillLight = Color.FromArgb(38, 45, 212, 191),
                RingBorderDark = Color.FromArgb(255, 94, 234, 212),
                RingFillDark = Color.FromArgb(38, 45, 212, 191),
                HaloInnerLight = Color.FromArgb(82, 94, 234, 212),
                HaloMidLight = Color.FromArgb(32, 153, 246, 228),
                HaloInnerDark = Color.FromArgb(90, 45, 212, 191),
                HaloMidDark = Color.FromArgb(36, 20, 184, 166),
                ExpandedFill = Color.FromArgb(245, 8, 26, 25),
                ExpandedBorder = Color.FromArgb(255, 153, 246, 228),
                ExpandedText = Color.FromArgb(255, 94, 234, 212),
                TextBarLight = Color.FromArgb(245, 15, 118, 110),
                TextBarOutlineLight = Color.FromArgb(200, 255, 255, 255),
                TextBarDark = Color.FromArgb(255, 94, 234, 212),
                TextBarOutlineDark = Color.FromArgb(200, 8, 26, 25),
                SwatchPrimary = Color.FromArgb(8, 28, 27),
                SwatchAccent = Color.FromArgb(45, 212, 191)
            },
            new CursorTheme
            {
                Id = "gold-luxe",
                Name = "Gold Luxe",
                Subtitle = "Champagne gold & matte black",
                RingBorderLight = Color.FromArgb(248, 161, 98, 7),
                RingFillLight = Color.FromArgb(42, 250, 204, 21),
                RingBorderDark = Color.FromArgb(255, 250, 204, 21),
                RingFillDark = Color.FromArgb(40, 234, 179, 8),
                HaloInnerLight = Color.FromArgb(86, 253, 224, 71),
                HaloMidLight = Color.FromArgb(36, 254, 240, 138),
                HaloInnerDark = Color.FromArgb(92, 234, 179, 8),
                HaloMidDark = Color.FromArgb(38, 202, 138, 4),
                ExpandedFill = Color.FromArgb(248, 10, 10, 12),
                ExpandedBorder = Color.FromArgb(255, 253, 224, 71),
                ExpandedText = Color.FromArgb(255, 253, 224, 71),
                TextBarLight = Color.FromArgb(245, 133, 77, 14),
                TextBarOutlineLight = Color.FromArgb(200, 255, 255, 255),
                TextBarDark = Color.FromArgb(255, 250, 204, 21),
                TextBarOutlineDark = Color.FromArgb(200, 10, 10, 12),
                SwatchPrimary = Color.FromArgb(12, 12, 14),
                SwatchAccent = Color.FromArgb(234, 179, 8)
            },
            new CursorTheme
            {
                Id = "ghost-glass",
                Name = "Ghost Glass",
                Subtitle = "Frosted moonlit ring & smoked core",
                RingBorderLight = Color.FromArgb(235, 71, 85, 105),
                RingFillLight = Color.FromArgb(65, 255, 255, 255),
                RingBorderDark = Color.FromArgb(240, 226, 232, 240),
                RingFillDark = Color.FromArgb(45, 255, 255, 255),
                HaloInnerLight = Color.FromArgb(92, 255, 255, 255),
                HaloMidLight = Color.FromArgb(40, 226, 232, 240),
                HaloInnerDark = Color.FromArgb(75, 226, 232, 240),
                HaloMidDark = Color.FromArgb(28, 148, 163, 184),
                ExpandedFill = Color.FromArgb(228, 18, 22, 30),
                ExpandedBorder = Color.FromArgb(235, 241, 245, 249),
                ExpandedText = Color.FromArgb(255, 248, 250, 252),
                TextBarLight = Color.FromArgb(240, 30, 41, 59),
                TextBarOutlineLight = Color.FromArgb(215, 255, 255, 255),
                TextBarDark = Color.FromArgb(245, 241, 245, 249),
                TextBarOutlineDark = Color.FromArgb(200, 15, 23, 42),
                SwatchPrimary = Color.FromArgb(30, 41, 59),
                SwatchAccent = Color.FromArgb(226, 232, 240)
            }
        };

        public static CursorTheme GetById(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < All.Count; i++)
                {
                    if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase))
                        return All[i];
                }
            }
            return All[0];
        }
    }

    internal static class SettingsStorage
    {
        private static readonly string AppFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Pixelex");

        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "Pixelex";

        public static string GetSettingsPath()
        {
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string localSettings = Path.Combine(exeDir, "settings.json");
                if (File.Exists(localSettings))
                {
                    return localSettings;
                }
            }
            catch { }

            return Path.Combine(AppFolder, "settings.json");
        }

        public static CursorSettings Load()
        {
            try
            {
                string path = GetSettingsPath();
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    var ser = new JavaScriptSerializer();
                    var loaded = ser.Deserialize<CursorSettings>(json);
                    if (loaded != null)
                    {
                        if (loaded.CursorScale < 0.65f || loaded.CursorScale > 1.6f) loaded.CursorScale = 1.0f;
                        if (loaded.ExpandedCircleSize < 28 || loaded.ExpandedCircleSize > 72) loaded.ExpandedCircleSize = 44;
                        if (loaded.HaloOpacity < 0.1f || loaded.HaloOpacity > 1.5f) loaded.HaloOpacity = 1.0f;
                        if (loaded.Smoothness < 0.4f || loaded.Smoothness > 2.0f) loaded.Smoothness = 1.0f;
                        return loaded;
                    }
                }
            }
            catch { }
            return new CursorSettings();
        }

        public static void Save(CursorSettings settings)
        {
            try
            {
                string path = GetSettingsPath();
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var ser = new JavaScriptSerializer();
                File.WriteAllText(path, ser.Serialize(settings));
            }
            catch { }
        }

        public static bool IsStartupEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(RunValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetStartupEnabled(bool enable, string exePath)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        key.SetValue(RunValueName, "\"" + exePath + "\" --minimized");
                    }
                    else
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
            catch { }
        }
    }
}
