using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// Owns passion-weight defaults and persistence helpers.
    /// The actual passion registry and metadata live in <see cref="PassionSource"/>.
    /// </summary>
    public static class PassionWeightPolicy
    {
        public static void EnsureDefaults(AbysmalOrderedWorkSettings? settings)
        {
            if (settings == null)
            {
                return;
            }
            if (settings.passionWeights == null)
            {
                settings.passionWeights = new List<PassionWeightEntry>();
            }
            foreach (PassionSource.PassionInfo info in PassionSource.Registered)
            {
                PassionWeightEntry entry = settings.passionWeights
                    .FirstOrDefault(e => e != null && e.defName == info.DefName);
                if (entry == null)
                {
                    settings.passionWeights.Add(DefaultEntry(info));
                }
            }
        }

        public static bool HasChangesFromDefaults(AbysmalOrderedWorkSettings settings)
        {
            if (settings == null)
            {
                return false;
            }
            EnsureDefaults(settings);
            List<PassionSource.PassionInfo> registered = PassionSource.Registered;
            if (settings.passionWeights.Count != registered.Count)
            {
                return true;
            }
            foreach (PassionSource.PassionInfo info in registered)
            {
                PassionWeightEntry current = settings.passionWeights
                    .FirstOrDefault(e => e != null && e.defName == info.DefName);
                PassionWeightEntry expected = DefaultEntry(info);
                if (current == null
                    || current.level0Score != expected.level0Score
                    || current.perLevelBonus != expected.perLevelBonus
                    || current.minLevel != expected.minLevel)
                {
                    return true;
                }
            }
            return false;
        }
        public static void ResetToDefaults(AbysmalOrderedWorkSettings settings)
        {
            if (settings == null)
            {
                return;
            }
            settings.passionWeights = PassionSource.Registered.Select(DefaultEntry).ToList();
        }

        public static PassionWeightEntry? Find(AbysmalOrderedWorkSettings? settings, Passion passion)
        {
            if (settings == null)
            {
                return null;
            }
            EnsureDefaults(settings);
            string defName = PassionSource.DefNameOf(passion);
            PassionWeightEntry entry = settings.passionWeights
                .FirstOrDefault(e => e != null && e.defName == defName);
            if (entry == null)
            {
                PassionSource.PassionInfo info = PassionSource.Registered
                    .FirstOrDefault(p => p.DefName == defName);
                if (info != null)
                {
                    entry = DefaultEntry(info);
                    settings.passionWeights.Add(entry);
                }
            }
            return entry;
        }

        private static PassionWeightEntry DefaultEntry(PassionSource.PassionInfo info)
        {
            PassionWeightEntry entry = BuildDefaultEntry(info);
            entry.SyncBuffers();
            return entry;
        }

        private static PassionWeightEntry BuildDefaultEntry(PassionSource.PassionInfo info)
        {
            string name = info.DefName ?? "";
            if (name == "Major")
            {
                return new PassionWeightEntry { defName = name, level0Score = 3, perLevelBonus = 4, minLevel = 0 };
            }
            if (name == "Minor")
            {
                return new PassionWeightEntry { defName = name, level0Score = 1, perLevelBonus = 2, minLevel = 0 };
            }
            if (name == "None"
                || name.IndexOf("Disabled", System.StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Desinterested", System.StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Disinterested", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return new PassionWeightEntry { defName = name, level0Score = -3, perLevelBonus = 0, minLevel = 0 };
            }

            float learnRate = PassionSource.LearnRateOf(info.Passion);
            if (learnRate > 0f)
            {
                int level0 = Mathf.Clamp(Mathf.RoundToInt(learnRate * 4f - 3f), -20, 20);
                int perLevel = Mathf.Clamp(Mathf.RoundToInt(learnRate * 4f - 2f), -20, 20);
                return new PassionWeightEntry
                {
                    defName = name,
                    level0Score = level0,
                    perLevelBonus = perLevel,
                    minLevel = 0
                };
            }
            return new PassionWeightEntry { defName = name, level0Score = 0, perLevelBonus = 0, minLevel = 0 };
        }

    }
}
