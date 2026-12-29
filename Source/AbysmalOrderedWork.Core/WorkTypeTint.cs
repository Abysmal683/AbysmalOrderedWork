namespace AbysmalOrderedWork.Core
{
    /// <summary>Engine-free color value used by the pure WorkType tint scale.</summary>
    public struct TintColor
    {
        private readonly float r;
        private readonly float g;
        private readonly float b;
        private readonly float a;

        public float R { get { return r; } }
        public float G { get { return g; } }
        public float B { get { return b; } }
        public float A { get { return a; } }

        public TintColor(float r, float g, float b, float a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }
    }

    /// <summary>
    /// Data-driven WorkType card tint scale: near-black at the worst combination
    /// of skill level and passion, through dark red and orange, up to gold at the
    /// best. Skill range (min/max level) and passion range are parameters, so
    /// modded caps or shifted ranges rescale the gradient without hardcoded
    /// per-level thresholds.
    /// </summary>
    public static class WorkTypeTint
    {
        public const int DefaultMinLevel = 0;
        public const int DefaultMaxLevel = 20;
        public const int DefaultMaxPassion = 2;
        public const float SkillWeight = 0.75f;
        public const float PassionWeight = 0.25f;

        public static readonly TintColor Worst = new TintColor(0.03f, 0.03f, 0.04f, 1f);
        public static readonly TintColor DarkRed = new TintColor(0.35f, 0.04f, 0.04f, 1f);
        public static readonly TintColor Orange = new TintColor(0.86f, 0.38f, 0.08f, 1f);
        public static readonly TintColor Best = new TintColor(0.95f, 0.80f, 0.30f, 1f);
        /// <summary>
        /// R16: bright cyan/white-blue reserved for skills above the reference cap.
        /// It is deliberately outside the black -> dark red -> orange -> gold cap
        /// gradient (B above R) so surpassing the vanilla barrier reads as distinct
        /// from reaching it.
        /// </summary>
        public static readonly TintColor Overcap = new TintColor(0.45f, 0.88f, 1f, 1f);

        private static readonly float[] StopPositions = { 0f, 1f / 3f, 2f / 3f, 1f };
        private static readonly TintColor[] StopColors = { Worst, DarkRed, Orange, Best };

        /// <summary>
        /// R16: the reference cap is min(20, game max level): a vanilla cap of 20,
        /// lowered when a mod lowers SkillRecord.MaxLevel, and still 20 when a mod
        /// raises or removes the cap.
        /// </summary>
        public static int ReferenceCap(int gameMaxLevel,
            int referenceMaxLevel = DefaultMaxLevel)
        {
            int cap = referenceMaxLevel > DefaultMinLevel
                ? referenceMaxLevel : DefaultMaxLevel;
            if (gameMaxLevel <= DefaultMinLevel)
            {
                return cap;
            }
            return gameMaxLevel < cap ? gameMaxLevel : cap;
        }

        /// <summary>True when the skill level sits above the supplied reference cap.</summary>
        public static bool IsOvercap(int level, int maxLevel)
        {
            return level > maxLevel;
        }

        public static float NormalizeSkillLevel(int level, int maxLevel,
            int minLevel = DefaultMinLevel)
        {
            if (maxLevel <= minLevel)
            {
                return 0f;
            }
            float range = maxLevel - minLevel;
            float normalized = (level - minLevel) / range;
            return Clamp01(normalized);
        }

        public static float NormalizePassion(int passion,
            int maxPassion = DefaultMaxPassion)
        {
            if (maxPassion <= 0)
            {
                return 0f;
            }
            return Clamp01(passion / (float)maxPassion);
        }

        /// <summary>
        /// Combined 0..1 gradient position: 75% skill position (relative to the
        /// supplied level range) plus 25% passion position (relative to the
        /// supplied passion range).
        /// </summary>
        public static float Progress(int level, int maxLevel, int passion,
            int minLevel = DefaultMinLevel, int maxPassion = DefaultMaxPassion)
        {
            float skill = NormalizeSkillLevel(level, maxLevel, minLevel);
            float passionNorm = NormalizePassion(passion, maxPassion);
            return Clamp01(skill * SkillWeight + passionNorm * PassionWeight);
        }

        public static TintColor Evaluate(int level, int maxLevel, int passion,
            int minLevel = DefaultMinLevel, int maxPassion = DefaultMaxPassion)
        {
            if (IsOvercap(level, maxLevel))
            {
                return Overcap;
            }
            return EvaluateAt(Progress(level, maxLevel, passion, minLevel, maxPassion));
        }

        /// <summary>
        /// Evaluates the gradient with a custom five-stop palette, keeping the same
        /// progress and overcap rules as the default scale.
        /// </summary>
        public static TintColor Evaluate(int level, int maxLevel, int passion,
            int minLevel, int maxPassion, SkillTintPalette? palette)
        {
            return palette != null
                ? palette.Evaluate(level, maxLevel, passion, minLevel, maxPassion)
                : Evaluate(level, maxLevel, passion, minLevel, maxPassion);
        }

        public static TintColor EvaluateAt(float progress)
        {
            float clamped = Clamp01(progress);
            for (int i = 0; i < StopPositions.Length - 1; i++)
            {
                float start = StopPositions[i];
                float end = StopPositions[i + 1];
                if (clamped <= end || i == StopPositions.Length - 2)
                {
                    float segment = end > start
                        ? Clamp01((clamped - start) / (end - start))
                        : 1f;
                    float smooth = segment * segment * (3f - 2f * segment);
                    return Lerp(StopColors[i], StopColors[i + 1], smooth);
                }
            }
            return Best;
        }

        /// <summary>Evaluates a custom palette gradient at the given progress.</summary>
        public static TintColor EvaluateAt(float progress, SkillTintPalette? palette)
        {
            return palette != null ? palette.EvaluateAt(progress) : EvaluateAt(progress);
        }

        private static TintColor Lerp(TintColor a, TintColor b, float t)
        {
            return new TintColor(
                a.R + (b.R - a.R) * t,
                a.G + (b.G - a.G) * t,
                a.B + (b.B - a.B) * t,
                a.A + (b.A - a.A) * t);
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value < 0f)
            {
                return 0f;
            }
            return value > 1f ? 1f : value;
        }
    }
}
