using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using UnityEngine;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>
    /// Resolves skill capacity tint colors from optional Mod Settings
    /// <c>skillTintColors</c> overrides and the pure <see cref="SkillTintRules"/>
    /// defaults. The palette snapshot loads once and is rebuilt on override changes;
    /// no pawn or game state is cached.
    /// </summary>
    internal static class WorkTypeTintRegistry
    {
        private static readonly Dictionary<int, TintColor> overrides =
            new Dictionary<int, TintColor>();
        private static SkillTintPalette palette = SkillTintRules.DefaultPalette();
        private static bool loaded;

        internal static void Invalidate()
        {
            loaded = false;
            overrides.Clear();
            palette = SkillTintRules.DefaultPalette();
        }

        internal static bool HasAnyOverride
        {
            get
            {
                EnsureLoaded();
                return overrides.Count > 0;
            }
        }

        internal static bool HasOverride(int stop)
        {
            EnsureLoaded();
            return overrides.ContainsKey(SkillTintRules.ClampStop(stop));
        }

        internal static Color GetColor(int stop)
        {
            EnsureLoaded();
            return ToColor(palette.Get(stop));
        }

        internal static Color GetDefaultColor(int stop)
        {
            return ToColor(SkillTintRules.Default(stop));
        }

        internal static Color Evaluate(int level, int maxLevel, int passion,
            int minLevel = WorkTypeTint.DefaultMinLevel,
            int maxPassion = WorkTypeTint.DefaultMaxPassion)
        {
            EnsureLoaded();
            return ToColor(palette.Evaluate(level, maxLevel, passion, minLevel,
                maxPassion));
        }

        internal static void SetOverride(int stop, Color color)
        {
            EnsureLoaded();
            int slot = SkillTintRules.ClampStop(stop);
            overrides[slot] = SkillTintRules.ClampColor(color.r, color.g, color.b);
            RebuildPalette();
            SaveToSettings();
        }

        internal static void ClearOverride(int stop)
        {
            EnsureLoaded();
            int slot = SkillTintRules.ClampStop(stop);
            if (overrides.Remove(slot))
            {
                RebuildPalette();
                SaveToSettings();
            }
        }

        internal static void ClearAllOverrides()
        {
            EnsureLoaded();
            if (overrides.Count == 0)
            {
                return;
            }
            overrides.Clear();
            RebuildPalette();
            SaveToSettings();
        }

        private static void EnsureLoaded()
        {
            if (loaded)
            {
                return;
            }
            loaded = true;
            overrides.Clear();
            AbysmalOrderedWorkSettings? settings = AbysmalOrderedWorkMod.Settings;
            if (settings != null && settings.skillTintColors != null)
            {
                foreach (SkillTintColorEntry entry in settings.skillTintColors)
                {
                    if (entry == null)
                    {
                        continue;
                    }
                    int slot = SkillTintRules.ClampStop(entry.stop);
                    overrides[slot] = SkillTintRules.ClampColor(entry.r, entry.g, entry.b);
                }
            }
            RebuildPalette();
        }

        private static void RebuildPalette()
        {
            List<SkillTintOverride> list = new List<SkillTintOverride>();
            for (int stop = SkillTintRules.MinStop; stop <= SkillTintRules.MaxStop; stop++)
            {
                if (overrides.TryGetValue(stop, out TintColor color))
                {
                    list.Add(new SkillTintOverride(stop, color.R, color.G, color.B));
                }
            }
            palette = SkillTintRules.BuildPalette(list);
        }

        private static void SaveToSettings()
        {
            AbysmalOrderedWorkSettings? settings = AbysmalOrderedWorkMod.Settings;
            if (settings == null)
            {
                return;
            }
            if (settings.skillTintColors == null)
            {
                settings.skillTintColors = new List<SkillTintColorEntry>();
            }
            settings.skillTintColors.Clear();
            for (int stop = SkillTintRules.MinStop; stop <= SkillTintRules.MaxStop; stop++)
            {
                if (overrides.TryGetValue(stop, out TintColor color))
                {
                    settings.skillTintColors.Add(new SkillTintColorEntry
                    {
                        stop = stop,
                        r = color.R,
                        g = color.G,
                        b = color.B
                    });
                }
            }
        }

        private static Color ToColor(TintColor color)
        {
            return new Color(color.R, color.G, color.B, 1f);
        }
    }
}
