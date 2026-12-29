using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// One user override for a skill capacity tint stop: stop 0..4 (Lowest, Low,
    /// Mid, High, Above cap) and RGB components.
    /// </summary>
    public readonly struct SkillTintOverride
    {
        private readonly int stop;
        private readonly float r;
        private readonly float g;
        private readonly float b;

        public int Stop { get { return stop; } }
        public float R { get { return r; } }
        public float G { get { return g; } }
        public float B { get { return b; } }

        public SkillTintOverride(int stop, float r, float g, float b)
        {
            this.stop = stop;
            this.r = r;
            this.g = g;
            this.b = b;
        }
    }

    /// <summary>
    /// Engine-free five-stop skill capacity palette (Lowest, Low, Mid, High,
    /// Above cap). Defaults mirror <see cref="WorkTypeTint"/>; overrides replace
    /// individual stops with opaque clamped colors and keep the same smooth
    /// progress interpolation and overcap rule.
    /// </summary>
    public sealed class SkillTintPalette
    {
        private static readonly float[] StopPositions = { 0f, 1f / 3f, 2f / 3f, 1f };
        private readonly TintColor[] stops;

        public SkillTintPalette() : this(null)
        {
        }

        public SkillTintPalette(IEnumerable<SkillTintOverride>? overrides)
        {
            stops = new TintColor[SkillTintRules.StopCount];
            for (int i = 0; i < stops.Length; i++)
            {
                stops[i] = SkillTintRules.Default(i);
            }
            if (overrides == null)
            {
                return;
            }
            foreach (SkillTintOverride item in overrides)
            {
                stops[SkillTintRules.ClampStop(item.Stop)] =
                    SkillTintRules.ClampColor(item.R, item.G, item.B);
            }
        }

        public TintColor Get(int stop)
        {
            return stops[SkillTintRules.ClampStop(stop)];
        }

        public TintColor EvaluateAt(float progress)
        {
            float clamped = SkillTintRules.Clamp01(progress);
            for (int i = 0; i < StopPositions.Length - 1; i++)
            {
                float start = StopPositions[i];
                float end = StopPositions[i + 1];
                if (clamped <= end || i == StopPositions.Length - 2)
                {
                    float segment = end > start
                        ? SkillTintRules.Clamp01((clamped - start) / (end - start))
                        : 1f;
                    float smooth = segment * segment * (3f - 2f * segment);
                    return Lerp(stops[i], stops[i + 1], smooth);
                }
            }
            return stops[SkillTintRules.High];
        }

        public TintColor Evaluate(int level, int maxLevel, int passion,
            int minLevel = WorkTypeTint.DefaultMinLevel,
            int maxPassion = WorkTypeTint.DefaultMaxPassion)
        {
            if (WorkTypeTint.IsOvercap(level, maxLevel))
            {
                return stops[SkillTintRules.AboveCap];
            }
            return EvaluateAt(WorkTypeTint.Progress(level, maxLevel, passion,
                minLevel, maxPassion));
        }

        private static TintColor Lerp(TintColor a, TintColor b, float t)
        {
            return new TintColor(
                a.R + (b.R - a.R) * t,
                a.G + (b.G - a.G) * t,
                a.B + (b.B - a.B) * t,
                a.A + (b.A - a.A) * t);
        }
    }

    /// <summary>
    /// Pure rules for the five skill capacity tint stops shared by Work Control
    /// and Work Panel skill/passion border colors: defaults, clamping, override
    /// resolution and palette building.
    /// </summary>
    public static class SkillTintRules
    {
        public const int MinStop = 0;
        public const int MaxStop = 4;
        public const int StopCount = 5;
        public const int Lowest = 0;
        public const int Low = 1;
        public const int Mid = 2;
        public const int High = 3;
        public const int AboveCap = 4;

        public static int ClampStop(int stop)
        {
            if (stop < MinStop)
            {
                return MinStop;
            }
            return stop > MaxStop ? MaxStop : stop;
        }

        public static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value <= 0f)
            {
                return 0f;
            }
            return value >= 1f ? 1f : value;
        }

        public static TintColor Default(int stop)
        {
            switch (ClampStop(stop))
            {
                case Low:
                    return WorkTypeTint.DarkRed;
                case Mid:
                    return WorkTypeTint.Orange;
                case High:
                    return WorkTypeTint.Best;
                case AboveCap:
                    return WorkTypeTint.Overcap;
                default:
                    return WorkTypeTint.Worst;
            }
        }

        public static TintColor ClampColor(float r, float g, float b)
        {
            return new TintColor(Clamp01(r), Clamp01(g), Clamp01(b), 1f);
        }

        public static TintColor Resolve(int stop, bool hasOverride,
            TintColor overrideColor)
        {
            return hasOverride
                ? ClampColor(overrideColor.R, overrideColor.G, overrideColor.B)
                : Default(stop);
        }

        public static SkillTintPalette DefaultPalette()
        {
            return new SkillTintPalette();
        }

        public static SkillTintPalette BuildPalette(
            IEnumerable<SkillTintOverride>? overrides)
        {
            return new SkillTintPalette(overrides);
        }
    }
}
