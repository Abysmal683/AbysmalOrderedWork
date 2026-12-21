using System;
using System.Collections.Generic;

namespace OrderedWork.Core
{
    /// <summary>Where a pawn's safe-zone list comes from.</summary>
    public enum SafeZoneMode
    {
        Inherit = 0,
        Own = 1
    }

    /// <summary>Policy used when no candidate reaches the safe threshold.</summary>
    public enum SafeZoneFallbackPolicy
    {
        BestScore = 0,
        KeepCurrent = 1
    }

    /// <summary>One global safe-zone order entry referencing a ZoneDefinition key.</summary>
    public sealed class SafeZoneEntry
    {
        public string Key { get; set; } = "";
        public bool Enabled { get; set; } = true;
    }

    /// <summary>Safe-zone list stored for one map name.</summary>
    public sealed class SafeZoneMapList
    {
        public string MapName { get; set; } = "";
        public List<SafeZoneEntry> Entries { get; set; } = new List<SafeZoneEntry>();
    }

    /// <summary>Resolved state of one stored safe-zone entry on a concrete map.</summary>
    public enum SafeZoneEntryState
    {
        Ok = 0,
        MissingZone = 1,
        MissingArea = 2,
        NoSpace = 3
    }

    /// <summary>Normalized global safe-zone weights (0..100 each).</summary>
    public sealed class SafeZoneWeights
    {
        public const int MinWeight = 0;
        public const int MaxWeight = 100;
        public const int DefaultDanger = 40;
        public const int DefaultTemperature = 25;
        public const int DefaultEnvironment = 15;
        public const int DefaultDistance = 20;

        public int Danger { get; set; } = DefaultDanger;
        public int Temperature { get; set; } = DefaultTemperature;
        public int Environment { get; set; } = DefaultEnvironment;
        public int Distance { get; set; } = DefaultDistance;

        public static SafeZoneWeights Default => new SafeZoneWeights();

        public static SafeZoneWeights Clamped(int danger, int temperature, int environment,
            int distance)
        {
            return new SafeZoneWeights
            {
                Danger = Clamp(danger),
                Temperature = Clamp(temperature),
                Environment = Clamp(environment),
                Distance = Clamp(distance)
            };
        }

        public static int Clamp(int value)
        {
            if (value < MinWeight)
            {
                return MinWeight;
            }
            if (value > MaxWeight)
            {
                return MaxWeight;
            }
            return value;
        }

        public SafeZoneWeights Clamped()
        {
            return Clamped(Danger, Temperature, Environment, Distance);
        }

        public int Total => Clamp(Danger) + Clamp(Temperature) + Clamp(Environment) + Clamp(Distance);
    }

    /// <summary>
    /// One evaluated candidate: every component is a 0..1 safety score (1 = safe).
    /// </summary>
    public sealed class SafeZoneCandidate
    {
        public string Key { get; set; } = "";
        public float Danger { get; set; } = 1f;
        public float Temperature { get; set; } = 1f;
        public float Environment { get; set; } = 1f;
        public float Distance { get; set; } = 1f;
        public float ExternalBonus { get; set; }
    }

    /// <summary>Selection result: chosen key, score and why it was chosen.</summary>
    public sealed class SafeZoneDecision
    {
        public string Key { get; set; } = "";
        public float Score { get; set; }
        public bool HasSelection { get; set; }
        public bool Changed { get; set; }
        public bool Safe { get; set; }
        public bool Fallback { get; set; }
        public bool CurrentMatched { get; set; }
        public bool CurrentSafe { get; set; }
    }

    /// <summary>
    /// Pure safe-zone evaluator: list normalization, effective list resolution,
    /// normalized component scores, weighted score and selection with list-order
    /// tie-break and fallback. No RimWorld or Unity types.
    /// </summary>
    public static class SafeZoneRules
    {
        public const int MaxZones = 5;
        public const string HomeKey = "home";

        public static bool IsHomeKey(string? key)
        {
            return string.Equals((key ?? "").Trim(), HomeKey,
                StringComparison.OrdinalIgnoreCase);
        }

        public static List<SafeZoneEntry> DefaultMapEntries()
        {
            return new List<SafeZoneEntry>
            {
                new SafeZoneEntry { Key = HomeKey, Enabled = true }
            };
        }

        /// <summary>True when the map name owns a stored list, even an empty one.</summary>
        public static bool HasStoredMapList(IEnumerable<SafeZoneMapList>? maps, string? mapName)
        {
            string name = NormalizeMapName(mapName);
            if (name.Length == 0)
            {
                return false;
            }
            List<SafeZoneMapList> normalized = NormalizeMapLists(maps);
            for (int i = 0; i < normalized.Count; i++)
            {
                if (string.Equals(normalized[i].MapName, name,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Effective safe-zone list for a map: the stored list when the map owns one
        /// (including an explicit empty list), otherwise the default Home entry.
        /// </summary>
        public static List<SafeZoneEntry> EffectiveMapEntries(
            IEnumerable<SafeZoneMapList>? maps, string? mapName)
        {
            string name = NormalizeMapName(mapName);
            if (name.Length == 0)
            {
                return new List<SafeZoneEntry>();
            }
            List<SafeZoneMapList> normalized = NormalizeMapLists(maps);
            for (int i = 0; i < normalized.Count; i++)
            {
                if (string.Equals(normalized[i].MapName, name,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return NormalizeEntries(normalized[i].Entries);
                }
            }
            return DefaultMapEntries();
        }
        public const float DefaultSafeThreshold = 0.5f;
        public const float DefaultDangerThreshold = 0.5f;
        public const float DefaultDangerCapacity = 3f;
        public const float DefaultDistanceRange = 60f;
        public const float DefaultTemperatureTolerance = 15f;
        public const float DefaultComfortMin = 16f;
        public const float DefaultComfortMax = 26f;
        public const float EnvironmentRoofWeight = 0.4f;
        public const float EnvironmentLightWeight = 0.3f;
        public const float EnvironmentTerrainWeight = 0.3f;

        public static List<string> NormalizeKeys(IEnumerable<string>? keys)
        {
            List<string> result = new List<string>();
            if (keys == null)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string? raw in keys)
            {
                if (result.Count >= MaxZones)
                {
                    break;
                }
                string key = (raw ?? "").Trim();
                if (key.Length == 0 || !seen.Add(key))
                {
                    continue;
                }
                result.Add(key);
            }
            return result;
        }

        public static bool ContainsKey(IEnumerable<SafeZoneEntry>? entries, string? key)
        {
            string trimmed = (key ?? "").Trim();
            if (trimmed.Length == 0 || entries == null)
            {
                return false;
            }
            foreach (SafeZoneEntry? entry in entries)
            {
                if (entry != null && string.Equals((entry.Key ?? "").Trim(), trimmed,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// R21: toggles a zone key in a safe-zone list: present removes it; absent
        /// adds it when there is room (max 5), preserving order and normalization.
        /// </summary>
        public static List<SafeZoneEntry> ToggleEntry(IEnumerable<SafeZoneEntry>? entries,
            string? key)
        {
            List<SafeZoneEntry> result = NormalizeEntries(entries);
            string trimmed = (key ?? "").Trim();
            if (trimmed.Length == 0)
            {
                return result;
            }
            for (int i = 0; i < result.Count; i++)
            {
                if (string.Equals(result[i].Key, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    result.RemoveAt(i);
                    return result;
                }
            }
            if (result.Count < MaxZones)
            {
                result.Add(new SafeZoneEntry { Key = trimmed, Enabled = true });
            }
            return result;
        }

        public static List<SafeZoneEntry> NormalizeEntries(IEnumerable<SafeZoneEntry>? entries)
        {
            List<SafeZoneEntry> result = new List<SafeZoneEntry>();
            if (entries == null)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SafeZoneEntry? entry in entries)
            {
                if (result.Count >= MaxZones)
                {
                    break;
                }
                if (entry == null)
                {
                    continue;
                }
                string key = (entry.Key ?? "").Trim();
                if (key.Length == 0 || !seen.Add(key))
                {
                    continue;
                }
                result.Add(new SafeZoneEntry { Key = key, Enabled = entry.Enabled });
            }
            return result;
        }

        /// <summary>
        /// Effective ordered keys for a pawn: own list when mode is Own, otherwise
        /// the enabled global entries. Both paths are normalized and capped.
        /// </summary>
        public static List<string> EffectiveKeys(SafeZoneMode mode, IEnumerable<string>? ownKeys,
            IEnumerable<SafeZoneEntry>? globalEntries)
        {
            if (mode == SafeZoneMode.Own)
            {
                return NormalizeKeys(ownKeys);
            }
            List<SafeZoneEntry> entries = NormalizeEntries(globalEntries);
            List<string> keys = new List<string>(entries.Count);
            foreach (SafeZoneEntry entry in entries)
            {
                if (entry.Enabled)
                {
                    keys.Add(entry.Key);
                }
            }
            return keys;
        }

        public static string NormalizeMapName(string? mapName)
        {
            return (mapName ?? "").Trim();
        }

        public static List<SafeZoneMapList> NormalizeMapLists(
            IEnumerable<SafeZoneMapList>? maps)
        {
            List<SafeZoneMapList> result = new List<SafeZoneMapList>();
            if (maps == null)
            {
                return result;
            }
            Dictionary<string, int> indexByName = new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);
            foreach (SafeZoneMapList? map in maps)
            {
                if (map == null)
                {
                    continue;
                }
                string name = NormalizeMapName(map.MapName);
                if (name.Length == 0)
                {
                    continue;
                }
                if (!indexByName.TryGetValue(name, out int index))
                {
                    index = result.Count;
                    indexByName[name] = index;
                    result.Add(new SafeZoneMapList { MapName = name, Entries = new List<SafeZoneEntry>() });
                }
                List<SafeZoneEntry> combined = new List<SafeZoneEntry>(result[index].Entries);
                if (map.Entries != null)
                {
                    combined.AddRange(map.Entries);
                }
                List<SafeZoneEntry> normalizedEntries = NormalizeEntries(combined);
                // Map-scoped entries have no enable toggle: every stored slot is active.
                for (int e = 0; e < normalizedEntries.Count; e++)
                {
                    normalizedEntries[e].Enabled = true;
                }
                result[index].Entries = normalizedEntries;
            }
            return result;
        }

        public static List<SafeZoneEntry> EntriesForMap(
            IEnumerable<SafeZoneMapList>? maps, string? mapName)
        {
            string name = NormalizeMapName(mapName);
            if (name.Length == 0)
            {
                return new List<SafeZoneEntry>();
            }
            List<SafeZoneMapList> normalized = NormalizeMapLists(maps);
            for (int i = 0; i < normalized.Count; i++)
            {
                if (string.Equals(normalized[i].MapName, name,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return NormalizeEntries(normalized[i].Entries);
                }
            }
            return new List<SafeZoneEntry>();
        }

        public static List<SafeZoneMapList> WithMapEntries(
            IEnumerable<SafeZoneMapList>? maps, string? mapName,
            IEnumerable<SafeZoneEntry>? entries)
        {
            List<SafeZoneMapList> normalized = NormalizeMapLists(maps);
            string name = NormalizeMapName(mapName);
            if (name.Length == 0)
            {
                return normalized;
            }
            List<SafeZoneEntry> normalizedEntries = NormalizeEntries(entries);
            for (int e = 0; e < normalizedEntries.Count; e++)
            {
                normalizedEntries[e].Enabled = true;
            }
            int existing = -1;
            for (int i = 0; i < normalized.Count; i++)
            {
                if (string.Equals(normalized[i].MapName, name,
                    StringComparison.OrdinalIgnoreCase))
                {
                    existing = i;
                    break;
                }
            }
            if (normalizedEntries.Count == 0)
            {
                // Keep an explicit empty list so the default Home entry is not re-applied.
                if (existing >= 0)
                {
                    normalized[existing].MapName = name;
                    normalized[existing].Entries = new List<SafeZoneEntry>();
                    return normalized;
                }
                normalized.Add(new SafeZoneMapList
                {
                    MapName = name,
                    Entries = new List<SafeZoneEntry>()
                });
                return normalized;
            }
            if (existing >= 0)
            {
                normalized[existing].MapName = name;
                normalized[existing].Entries = normalizedEntries;
                return normalized;
            }
            normalized.Add(new SafeZoneMapList { MapName = name, Entries = normalizedEntries });
            return normalized;
        }

        public static List<string> EffectiveKeys(SafeZoneMode mode,
            IEnumerable<string>? ownKeys, IEnumerable<SafeZoneMapList>? maps,
            string? mapName)
        {
            if (mode == SafeZoneMode.Own)
            {
                return NormalizeKeys(ownKeys);
            }
            return EffectiveKeys(mode, ownKeys, EffectiveMapEntries(maps, mapName));
        }

        public static SafeZoneEntryState ResolveEntryState(bool hasDefinition,
            bool hasArea, int cellCount)
        {
            if (!hasDefinition)
            {
                return SafeZoneEntryState.MissingZone;
            }
            if (!hasArea)
            {
                return SafeZoneEntryState.MissingArea;
            }
            if (cellCount <= 0)
            {
                return SafeZoneEntryState.NoSpace;
            }
            return SafeZoneEntryState.Ok;
        }

        /// <summary>
        /// Assignment rule: a missing candidate list never applies; no automatic
        /// assignment happens without a genuine threat need (explicit apply passes
        /// true); a matched safe current zone is always a no-op. R19: an unsafe
        /// current zone only falls back when a real threat need exists, so calm
        /// periodic/load triggers cannot reassign pawns in bulk.
        /// </summary>
        public static bool ShouldAssign(bool hasSelection, bool currentMatched,
            bool currentSafe, bool hasThreatNeed)
        {
            if (!hasSelection || !hasThreatNeed)
            {
                return false;
            }
            if (currentMatched && currentSafe)
            {
                return false;
            }
            return true;
        }

        public static float Clamp01(float value)
        {
            if (float.IsNaN(value))
            {
                return 0f;
            }
            if (value < 0f)
            {
                return 0f;
            }
            if (value > 1f)
            {
                return 1f;
            }
            return value;
        }

        public static float WeightedScore(float danger, float temperature, float environment,
            float distance, SafeZoneWeights? weights = null, float externalBonus = 0f)
        {
            SafeZoneWeights normalized = (weights ?? SafeZoneWeights.Default).Clamped();
            int total = normalized.Total;
            if (total <= 0)
            {
                return Clamp01(externalBonus);
            }
            float weighted = Clamp01(danger) * normalized.Danger
                + Clamp01(temperature) * normalized.Temperature
                + Clamp01(environment) * normalized.Environment
                + Clamp01(distance) * normalized.Distance;
            return Clamp01(weighted / total + (float.IsNaN(externalBonus) ? 0f : externalBonus));
        }

        public static float WeightedScore(SafeZoneCandidate? candidate, SafeZoneWeights? weights)
        {
            if (candidate == null)
            {
                return 0f;
            }
            return WeightedScore(candidate.Danger, candidate.Temperature, candidate.Environment,
                candidate.Distance, weights, candidate.ExternalBonus);
        }

        public static bool IsSafe(SafeZoneCandidate? candidate, SafeZoneWeights? weights = null,
            float safeThreshold = DefaultSafeThreshold,
            float dangerThreshold = DefaultDangerThreshold)
        {
            if (candidate == null)
            {
                return false;
            }
            return WeightedScore(candidate, weights) >= safeThreshold
                && Clamp01(candidate.Danger) >= dangerThreshold;
        }

        public static SafeZoneDecision Select(string? currentKey,
            IReadOnlyList<SafeZoneCandidate>? candidates, SafeZoneWeights? weights = null,
            float safeThreshold = DefaultSafeThreshold,
            SafeZoneFallbackPolicy fallback = SafeZoneFallbackPolicy.BestScore,
            float dangerThreshold = DefaultDangerThreshold)
        {
            SafeZoneDecision decision = new SafeZoneDecision
            {
                Key = currentKey ?? "",
                HasSelection = false,
                Changed = false,
                Safe = false,
                Fallback = false,
                CurrentMatched = false,
                CurrentSafe = false,
                Score = 0f
            };
            if (candidates == null || candidates.Count == 0)
            {
                return decision;
            }
            int currentIndex = -1;
            int bestIndex = -1;
            float bestScore = -1f;
            bool currentSafe = false;
            bool bestSafe = false;
            for (int i = 0; i < candidates.Count; i++)
            {
                SafeZoneCandidate? candidate = candidates[i];
                if (candidate == null)
                {
                    continue;
                }
                float score = WeightedScore(candidate, weights);
                bool safe = IsSafe(candidate, weights, safeThreshold, dangerThreshold);
                if (currentIndex < 0 && !string.IsNullOrEmpty(currentKey)
                    && string.Equals(candidate.Key ?? "", currentKey,
                        StringComparison.OrdinalIgnoreCase))
                {
                    currentIndex = i;
                    currentSafe = safe;
                    decision.Score = score;
                }
                // Strictly greater keeps the first list entry on equal scores.
                if (bestIndex < 0 || score > bestScore)
                {
                    bestIndex = i;
                    bestScore = score;
                    bestSafe = safe;
                }
            }
            decision.CurrentMatched = currentIndex >= 0;
            decision.CurrentSafe = currentIndex >= 0 && currentSafe;
            if (currentIndex >= 0 && currentSafe)
            {
                decision.Key = candidates[currentIndex]!.Key ?? "";
                decision.HasSelection = true;
                decision.Changed = !string.Equals(decision.Key, currentKey,
                    StringComparison.OrdinalIgnoreCase);
                decision.Safe = true;
                decision.Fallback = false;
                return decision;
            }
            if (bestIndex < 0)
            {
                return decision;
            }
            if (!bestSafe && fallback == SafeZoneFallbackPolicy.KeepCurrent && currentIndex >= 0)
            {
                decision.Key = candidates[currentIndex]!.Key ?? "";
                decision.Score = WeightedScore(candidates[currentIndex], weights);
                decision.HasSelection = true;
                decision.Changed = false;
                decision.Safe = false;
                decision.Fallback = true;
                return decision;
            }
            decision.Key = candidates[bestIndex]!.Key ?? "";
            decision.Score = bestScore;
            decision.HasSelection = true;
            decision.Changed = !string.Equals(decision.Key, currentKey ?? "",
                StringComparison.OrdinalIgnoreCase);
            decision.Safe = bestSafe;
            decision.Fallback = !bestSafe;
            return decision;
        }

        public static string SelectKey(string? currentKey,
            IReadOnlyList<SafeZoneCandidate>? candidates, SafeZoneWeights? weights = null,
            float safeThreshold = DefaultSafeThreshold,
            SafeZoneFallbackPolicy fallback = SafeZoneFallbackPolicy.BestScore)
        {
            SafeZoneDecision decision = Select(currentKey, candidates, weights, safeThreshold,
                fallback);
            return decision.HasSelection ? decision.Key : "";
        }

        public static bool ShouldSkipDraft(bool drafted)
        {
            return drafted;
        }

        public static bool CanAutoAssign(bool isFreeColonist, bool isPrisoner, bool drafted,
            bool inMentalState, bool spawned, bool hasMap, bool worldPawn)
        {
            if (!isFreeColonist || isPrisoner || drafted || inMentalState)
            {
                return false;
            }
            if (!spawned || !hasMap || worldPawn)
            {
                return false;
            }
            return true;
        }

        public static bool IsMapUsable(bool hasMap, bool disposed)
        {
            return hasMap && !disposed;
        }

        public static float DangerScore(float threatLoad,
            float capacity = DefaultDangerCapacity)
        {
            if (float.IsNaN(threatLoad))
            {
                return 0f;
            }
            if (float.IsInfinity(threatLoad) || threatLoad >= capacity)
            {
                return 0f;
            }
            if (threatLoad <= 0f)
            {
                return 1f;
            }
            if (capacity <= 0f)
            {
                return 0f;
            }
            return Clamp01(1f - threatLoad / capacity);
        }

        public static float TemperatureScore(float temperature, float comfortMin,
            float comfortMax, float tolerance = DefaultTemperatureTolerance)
        {
            if (float.IsNaN(temperature) || float.IsNaN(comfortMin)
                || float.IsNaN(comfortMax))
            {
                return 0f;
            }
            if (comfortMax < comfortMin)
            {
                float swap = comfortMin;
                comfortMin = comfortMax;
                comfortMax = swap;
            }
            if (temperature >= comfortMin && temperature <= comfortMax)
            {
                return 1f;
            }
            if (tolerance <= 0f)
            {
                return 0f;
            }
            float distance = temperature < comfortMin
                ? comfortMin - temperature
                : temperature - comfortMax;
            return Clamp01(1f - distance / tolerance);
        }

        public static float DistanceScore(float distance,
            float maxDistance = DefaultDistanceRange)
        {
            if (float.IsNaN(distance) || distance <= 0f)
            {
                return float.IsNaN(distance) ? 0f : 1f;
            }
            if (maxDistance <= 0f)
            {
                return 0f;
            }
            return Clamp01(1f - distance / maxDistance);
        }

        public static float EnvironmentScore(float roofedFraction, float lightFraction,
            float standableFraction)
        {
            return Clamp01(EnvironmentRoofWeight * Clamp01(roofedFraction)
                + EnvironmentLightWeight * Clamp01(lightFraction)
                + EnvironmentTerrainWeight * Clamp01(standableFraction));
        }
    }
}
