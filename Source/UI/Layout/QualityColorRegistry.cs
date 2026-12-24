using System.Collections.Generic;
using OrderedWork.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI.Layout
{
    /// <summary>
    /// Resolves quality colors from optional Mod Settings overrides and the pure
    /// <see cref="QualityColorRules"/> defaults. The override snapshot is loaded once
    /// and invalidated by the future config color tool after saving settings; no
    /// pawn, thing or game state is cached.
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

        internal static Color GetColor(QualityCategory quality)
        {
            return ToColor(Resolve((int)quality));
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
            OrderedWorkSettings? settings = OrderedWorkMod.Settings;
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
    }
}
