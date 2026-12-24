using System;
using System.Globalization;

namespace OrderedWork.Core
{
    /// <summary>Engine-free RGBA color used by the pure quality color palette.</summary>
    public struct QualityColor
    {
        private readonly float r;
        private readonly float g;
        private readonly float b;
        private readonly float a;

        public float R { get { return r; } }
        public float G { get { return g; } }
        public float B { get { return b; } }
        public float A { get { return a; } }

        public QualityColor(float r, float g, float b, float a = 1f)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }
    }

    /// <summary>
    /// Seven-slot quality palette shared by clothing/equipment UI and future color
    /// overrides. Slots match QualityCategory order (Awful 0 .. Legendary 6).
    /// </summary>
    public static class QualityColorRules
    {
        public const int MinQuality = 0;
        public const int MaxQuality = 6;
        public const int SlotCount = 7;

        public const int Awful = 0;
        public const int Poor = 1;
        public const int Normal = 2;
        public const int Good = 3;
        public const int Excellent = 4;
        public const int Masterwork = 5;
        public const int Legendary = 6;

        public static readonly QualityColor AwfulColor =
            new QualityColor(0.52f, 0.50f, 0.48f, 1f);
        public static readonly QualityColor PoorColor =
            new QualityColor(0.68f, 0.52f, 0.36f, 1f);
        public static readonly QualityColor NormalColor =
            new QualityColor(0.82f, 0.82f, 0.80f, 1f);
        public static readonly QualityColor GoodColor =
            new QualityColor(0.45f, 0.78f, 0.42f, 1f);
        public static readonly QualityColor ExcellentColor =
            new QualityColor(0.38f, 0.68f, 0.95f, 1f);
        public static readonly QualityColor MasterworkColor =
            new QualityColor(0.72f, 0.48f, 0.95f, 1f);
        public static readonly QualityColor LegendaryColor =
            new QualityColor(0.98f, 0.80f, 0.28f, 1f);

        private static readonly QualityColor[] Defaults =
        {
            AwfulColor,
            PoorColor,
            NormalColor,
            GoodColor,
            ExcellentColor,
            MasterworkColor,
            LegendaryColor
        };

        public static int ClampQuality(int quality)
        {
            if (quality < MinQuality)
            {
                return MinQuality;
            }
            if (quality > MaxQuality)
            {
                return MaxQuality;
            }
            return quality;
        }

        public static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value <= 0f)
            {
                return 0f;
            }
            if (value >= 1f)
            {
                return 1f;
            }
            return value;
        }

        public static QualityColor Default(int quality)
        {
            return Defaults[ClampQuality(quality)];
        }

        public static QualityColor ClampColor(float r, float g, float b)
        {
            return new QualityColor(Clamp01(r), Clamp01(g), Clamp01(b), 1f);
        }

        public static QualityColor Resolve(int quality, bool hasOverride,
            QualityColor overrideColor)
        {
            return hasOverride
                ? ClampColor(overrideColor.R, overrideColor.G, overrideColor.B)
                : Default(quality);
        }

        public static float RelativeLuminance(QualityColor color)
        {
            return 0.2126f * Clamp01(color.R)
                + 0.7152f * Clamp01(color.G)
                + 0.0722f * Clamp01(color.B);
        }

        public static string ToHex(QualityColor color)
        {
            return "#" + ToByte(color.R).ToString("X2", CultureInfo.InvariantCulture)
                + ToByte(color.G).ToString("X2", CultureInfo.InvariantCulture)
                + ToByte(color.B).ToString("X2", CultureInfo.InvariantCulture);
        }

        public static bool TryParseHex(string? hex, out QualityColor color)
        {
            color = new QualityColor(0f, 0f, 0f, 1f);
            if (string.IsNullOrWhiteSpace(hex))
            {
                return false;
            }
            string value = hex!.Trim();
            if (value.Length > 0 && value[0] == '#')
            {
                value = value.Substring(1);
            }
            if (value.Length != 6)
            {
                return false;
            }
            if (!int.TryParse(value.Substring(0, 2), NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture, out int r)
                || !int.TryParse(value.Substring(2, 2), NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture, out int g)
                || !int.TryParse(value.Substring(4, 2), NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture, out int b))
            {
                return false;
            }
            color = new QualityColor(r / 255f, g / 255f, b / 255f, 1f);
            return true;
        }

        private static int ToByte(float value)
        {
            int scaled = (int)Math.Round(Clamp01(value) * 255f,
                MidpointRounding.AwayFromZero);
            if (scaled < 0)
            {
                return 0;
            }
            return scaled > 255 ? 255 : scaled;
        }
    }
}
