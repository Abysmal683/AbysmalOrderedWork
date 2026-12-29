using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>
    /// Resolves quality colors from optional Mod Settings overrides and the pure
    /// <see cref="QualityColorRules"/> defaults. Overrides can target any
    /// non-negative quality slot; the snapshot loads once and updates live on
    /// every persisted edit, with no pawn, thing or game state cached.
    /// </summary>
    internal static class QualityColorRegistry
    {
        private static readonly Dictionary<int, QualityColor> overrides =
            new Dictionary<int, QualityColor>();
        private static bool loaded;

        internal static void Invalidate()
        {
            loaded = false;
            overrides.Clear();
        }

        internal static bool HasAnyOverride
        {
            get
            {
                EnsureLoaded();
                return overrides.Count > 0;
            }
        }

        internal static bool HasOverride(int quality)
        {
            EnsureLoaded();
            return overrides.ContainsKey(QualityColorRules.ClampQuality(quality));
        }

        internal static Color GetColor(QualityCategory quality)
        {
            return GetColor((int)quality);
        }

        internal static Color GetColor(int quality)
        {
            return ToColor(Resolve(quality));
        }

        internal static bool TryGetColor(Thing? thing, out Color color)
        {
            if (thing != null && thing.TryGetQuality(out QualityCategory quality))
            {
                color = GetColor(quality);
                return true;
            }
            color = default(Color);
            return false;
        }

        internal static void SetOverride(int quality, Color color)
        {
            EnsureLoaded();
            int slot = QualityColorRules.ClampQuality(quality);
            overrides[slot] = QualityColorRules.ClampColor(color.r, color.g, color.b);
            SaveToSettings();
        }

        internal static void ClearOverride(int quality)
        {
            EnsureLoaded();
            int slot = QualityColorRules.ClampQuality(quality);
            if (overrides.Remove(slot))
            {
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
            SaveToSettings();
        }

        private static QualityColor Resolve(int quality)
        {
            EnsureLoaded();
            int slot = QualityColorRules.ClampQuality(quality);
            if (overrides.TryGetValue(slot, out QualityColor value))
            {
                return QualityColorRules.ClampColor(value.R, value.G, value.B);
            }
            return QualityColorRules.Default(slot);
        }

        private static Color ToColor(QualityColor color)
        {
            return new Color(color.R, color.G, color.B, 1f);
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
            if (settings == null || settings.qualityColors == null)
            {
                return;
            }
            foreach (QualityColorEntry entry in settings.qualityColors)
            {
                if (entry == null)
                {
                    continue;
                }
                int slot = QualityColorRules.ClampQuality(entry.quality);
                overrides[slot] = QualityColorRules.ClampColor(entry.r, entry.g, entry.b);
            }
        }

        private static void SaveToSettings()
        {
            AbysmalOrderedWorkSettings? settings = AbysmalOrderedWorkMod.Settings;
            if (settings == null)
            {
                return;
            }
            if (settings.qualityColors == null)
            {
                settings.qualityColors = new List<QualityColorEntry>();
            }
            settings.qualityColors.Clear();
            List<int> slots = new List<int>(overrides.Keys);
            slots.Sort();
            foreach (int slot in slots)
            {
                QualityColor color = overrides[slot];
                settings.qualityColors.Add(new QualityColorEntry
                {
                    quality = slot,
                    r = color.R,
                    g = color.G,
                    b = color.B
                });
            }
        }
    }
}
