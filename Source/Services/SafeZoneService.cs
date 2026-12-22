using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Data;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace OrderedWork.Services
{
    /// <summary>Trigger kinds accepted by <see cref="SafeZoneTriggers.Notify"/>.</summary>
    public enum SafeZoneTrigger
    {
        Manual = 0,
        Draft = 1,
        Undraft = 2,
        Threat = 3,
        ThreatChanged = Threat,
        HostileChange = Threat,
        MapChange = 4,
        MapChanged = MapChange,
        Spawn = 5,
        Spawned = Spawn,
        Load = 6,
        Loaded = Load,
        Periodic = 7,
        Calm = 8
    }

    /// <summary>Public trigger facade usable by other modules and Harmony patches.</summary>
    public static class SafeZoneTriggers
    {
        public static void Notify(SafeZoneTrigger kind, Map? map = null)
        {
            SafeZoneService.HandleTrigger(kind, map);
        }
    }

    /// <summary>Result of evaluating one pawn's effective safe-zone candidates.</summary>
    public sealed class SafeZoneEvaluation
    {
        public string CurrentKey { get; set; } = "";
        public bool Eligible { get; set; }
        public bool Disabled { get; set; }
        public bool SkippedDraft { get; set; }
        public bool Applied { get; set; }
        public bool RememberedPrevious { get; set; }
        public string PreviousArea { get; set; } = "";
        public int MapUniqueId { get; set; }
        public SafeZoneDecision Decision { get; set; } = new SafeZoneDecision();
    }

    /// <summary>
    /// RimWorld adapter for safe-zone evaluation: cached threat snapshot per map,
    /// normalized candidate scoring, allowed-area application for undrafted free
    /// colonists and trigger processing. Called only from triggers and the 250-tick
    /// game component tick; no per-frame work.
    /// </summary>
    public static class SafeZoneService
    {
        private const int PeriodicTicks = 250;
        private const int SampleCells = 16;
        private const float ThreatRadius = 12f;

        private struct ThreatPoint
        {
            public IntVec3 Cell;
            public float Weight;
        }

        private sealed class MapThreatSnapshot
        {
            public int BuiltTick = -1;
            public int HostileCount;
            public int ManhunterCount;
            public List<ThreatPoint> Points = new List<ThreatPoint>();
            public Dictionary<Area, AreaContentStats> AreaContents =
                new Dictionary<Area, AreaContentStats>();
        }

        private sealed class MapThreatState
        {
            public bool Initialized;
            public bool LastThreatPresent;
        }

        private sealed class AreaContentStats
        {
            public int CellCount;
            public int BuildingCount;
            public int ItemCount;
            public int FoodCount;
            public int BedCount;
            public float Comfort;
            public float Food;
        }

        private sealed class DraftState
        {
            public bool Drafted;
        }

        private sealed class CandidateArea
        {
            public string Key = "";
            public Area Area = null!;
        }

        private sealed class InternalResult
        {
            public SafeZoneEvaluation Public = new SafeZoneEvaluation();
            public Area? CurrentArea;
            public Area? SelectedArea;
            public bool ThreatPresent;
            public int ThreatCount;
            public int HostileCount;
            public int ManhunterCount;
            public int SnapshotTick = -1;
            public int SnapshotAgeTicks;
            public string CandidateScores = "";
            public string Weights = "";
        }

        private static ConditionalWeakTable<Map, MapThreatSnapshot> threatSnapshots =
            new ConditionalWeakTable<Map, MapThreatSnapshot>();
        private static ConditionalWeakTable<Map, MapThreatState> threatStates =
            new ConditionalWeakTable<Map, MapThreatState>();
        private static ConditionalWeakTable<Pawn, DraftState> draftStates =
            new ConditionalWeakTable<Pawn, DraftState>();
        private static int lastMapSignature = int.MinValue;
        private static int lastTickProcessed = -1;

        private static bool LogEnabled => OrderedWorkMod.Settings != null
            && (OrderedWorkMod.Settings.logCategories
                & (int)OrderedWorkLogCategory.SafeZone) != 0;

        private static bool IsPawnEnabled(OrderedWorkGameComponent? component,
            PawnWorkOrder? entry, int mapUniqueId)
        {
            return SafeZoneStore.CopyEffectivePawnEnabled(component, entry,
                mapUniqueId);
        }

        private static bool HasAnyEnabledSource()
        {
            if (SafeZoneStore.CopyDefaultEnabled())
            {
                return true;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return false;
            }
            if (component.safeZoneMapOverrides != null)
            {
                for (int i = 0; i < component.safeZoneMapOverrides.Count; i++)
                {
                    SafeZoneMapOverride? mapOverride = component.safeZoneMapOverrides[i];
                    if (mapOverride != null && mapOverride.enabledDefault)
                    {
                        return true;
                    }
                }
            }
            if (component.entries == null)
            {
                return false;
            }
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                if (entry == null)
                {
                    continue;
                }
                if (SafeZoneRules.NormalizeEnabledOverride(
                        entry.safeZoneEnabledOverride) == SafeZoneEnabledOverride.On)
                {
                    return true;
                }
                if (entry.safeZoneMapLists == null)
                {
                    continue;
                }
                for (int m = 0; m < entry.safeZoneMapLists.Count; m++)
                {
                    PawnSafeZoneList? mapList = entry.safeZoneMapLists[m];
                    if (mapList != null && SafeZoneRules.NormalizeEnabledOverride(
                            mapList.enabledOverride) == SafeZoneEnabledOverride.On)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static void LogMessage(string message)
        {
            if (!LogEnabled)
            {
                return;
            }
            OrderedWorkMod.DebugLog("[SafeZone] " + message,
                OrderedWorkLogCategory.SafeZone);
        }

        private static string PawnName(Pawn? pawn)
        {
            if (pawn == null)
            {
                return "-";
            }
            string label = pawn.LabelShort;
            return string.IsNullOrEmpty(label) ? pawn.GetUniqueLoadID() : label;
        }

        private static void LogSkip(Pawn pawn, SafeZoneTrigger trigger, string reason,
            InternalResult? result, string? source = null)
        {
            if (!LogEnabled)
            {
                return;
            }
            string detail = "pawn=" + PawnName(pawn) + " trigger=" + trigger
                + " skip=" + reason;
            if (!string.IsNullOrEmpty(source))
            {
                detail += " source=" + source;
            }
            if (result != null)
            {
                SafeZoneEvaluation evaluation = result.Public;
                detail += " current=" + (string.IsNullOrEmpty(evaluation.CurrentKey)
                        ? "-" : evaluation.CurrentKey)
                    + " target=" + (string.IsNullOrEmpty(evaluation.Decision.Key)
                        ? "-" : evaluation.Decision.Key)
                    + " hasSelection=" + evaluation.Decision.HasSelection
                    + " currentMatched=" + evaluation.Decision.CurrentMatched
                    + " currentSafe=" + evaluation.Decision.CurrentSafe
                    + " score=" + evaluation.Decision.Score.ToString("0.000",
                        System.Globalization.CultureInfo.InvariantCulture)
                    + " fallback=" + evaluation.Decision.Fallback
                    + ThreatDiagnostics(result);
            }
            detail += " drafted=" + pawn.Drafted + " mental=" + pawn.InMentalState
                + " downed=" + pawn.Downed;
            OrderedWorkMod.DebugLog("[SafeZone] " + detail,
                OrderedWorkLogCategory.SafeZone);
        }

        private static void LogAssign(Pawn pawn, SafeZoneTrigger trigger,
            InternalResult result, string? source = null)
        {
            if (!LogEnabled)
            {
                return;
            }
            string detail = "pawn=" + PawnName(pawn) + " trigger=" + trigger
                + " assign from=" + (string.IsNullOrEmpty(result.Public.CurrentKey)
                    ? "-" : result.Public.CurrentKey)
                + " to=" + (string.IsNullOrEmpty(result.Public.Decision.Key)
                    ? "-" : result.Public.Decision.Key)
                + " area=" + (result.SelectedArea?.Label ?? "-")
                + " score=" + result.Public.Decision.Score.ToString("0.000",
                    System.Globalization.CultureInfo.InvariantCulture)
                + " fallback=" + result.Public.Decision.Fallback
                + " hasSelection=" + result.Public.Decision.HasSelection
                + " currentMatched=" + result.Public.Decision.CurrentMatched
                + " currentSafe=" + result.Public.Decision.CurrentSafe
                + " previous=" + (string.IsNullOrEmpty(result.Public.PreviousArea)
                    ? "-" : result.Public.PreviousArea)
                + " remembered=" + result.Public.RememberedPrevious
                + ThreatDiagnostics(result);
            if (!string.IsNullOrEmpty(source))
            {
                detail += " source=" + source;
            }
            OrderedWorkMod.DebugLog("[SafeZone] " + detail,
                OrderedWorkLogCategory.SafeZone);
        }

        private static void LogRestore(Pawn pawn, Map map, SafeZoneTrigger trigger,
            string fromLabel, string toLabel, PawnSafeZoneMemory memory, bool missingArea,
            bool changed, MapThreatSnapshot snapshot)
        {
            if (!LogEnabled)
            {
                return;
            }
            string detail = "pawn=" + PawnName(pawn) + " trigger=" + trigger
                + " map=" + map.uniqueID + " calm=true restore from=" + fromLabel
                + " to=" + toLabel + " hadArea=" + memory.hadArea
                + " rememberedArea=" + MemoryLabel(memory)
                + " missingArea=" + missingArea + " changed=" + changed
                + " threats=" + snapshot.Points.Count
                + " hostile=" + snapshot.HostileCount
                + " manhunter=" + snapshot.ManhunterCount
                + " snapshotTick=" + snapshot.BuiltTick;
            OrderedWorkMod.DebugLog("[SafeZone] " + detail,
                OrderedWorkLogCategory.SafeZone);
        }

        private static void LogDraftRestore(Pawn pawn, Map map, SafeZoneTrigger trigger,
            string fromLabel, string toLabel, PawnSafeZoneMemory memory, bool changed,
            MapThreatSnapshot snapshot)
        {
            if (!LogEnabled)
            {
                return;
            }
            string detail = "pawn=" + PawnName(pawn) + " trigger=" + trigger
                + " map=" + map.uniqueID + " draft=true draft_restore=true from="
                + fromLabel + " to=" + toLabel + " hadArea=" + memory.hadArea
                + " rememberedArea=" + MemoryLabel(memory)
                + " memoryKept=true changed=" + changed
                + " threats=" + snapshot.Points.Count
                + " hostile=" + snapshot.HostileCount
                + " manhunter=" + snapshot.ManhunterCount
                + " snapshotTick=" + snapshot.BuiltTick;
            OrderedWorkMod.DebugLog("[SafeZone] " + detail,
                OrderedWorkLogCategory.SafeZone);
        }

        private static string ThreatDiagnostics(InternalResult result)
        {
            return " threatNeed=" + result.ThreatPresent
                + " threats=" + result.ThreatCount
                + " hostile=" + result.HostileCount
                + " manhunter=" + result.ManhunterCount
                + " cacheTick=" + result.SnapshotTick
                + " cacheAge=" + result.SnapshotAgeTicks
                + " weights=" + (string.IsNullOrEmpty(result.Weights)
                    ? "-" : result.Weights)
                + " scores=" + (string.IsNullOrEmpty(result.CandidateScores)
                    ? "-" : result.CandidateScores);
        }

        private static int CurrentTick()
        {
            return Find.TickManager != null ? Find.TickManager.TicksGame : 0;
        }

        private static string FormatWeights(SafeZoneWeights weights)
        {
            return weights.Danger + "/" + weights.Temperature + "/"
                + weights.Environment + "/" + weights.Distance + "/" + weights.Comfort;
        }

        private static string AppendCandidateScores(List<CandidateArea> candidates,
            List<SafeZoneCandidate> scored, SafeZoneWeights weights)
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < scored.Count && i < candidates.Count; i++)
            {
                SafeZoneCandidate candidate = scored[i];
                if (i > 0)
                {
                    builder.Append(';');
                }
                builder.Append(candidates[i].Key);
                builder.Append('=');
                builder.Append(SafeZoneRules.WeightedScore(candidate, weights)
                    .ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
                builder.Append("[d=");
                builder.Append(candidate.Danger.ToString("0.000",
                    System.Globalization.CultureInfo.InvariantCulture));
                builder.Append(",t=");
                builder.Append(candidate.Temperature.ToString("0.000",
                    System.Globalization.CultureInfo.InvariantCulture));
                builder.Append(",e=");
                builder.Append(candidate.Environment.ToString("0.000",
                    System.Globalization.CultureInfo.InvariantCulture));
                builder.Append(",dist=");
                builder.Append(candidate.Distance.ToString("0.000",
                    System.Globalization.CultureInfo.InvariantCulture));
                builder.Append(",comfort=");
                builder.Append(candidate.Comfort.ToString("0.000",
                    System.Globalization.CultureInfo.InvariantCulture));
                builder.Append(",food=");
                builder.Append(candidate.Food.ToString("0.000",
                    System.Globalization.CultureInfo.InvariantCulture));
                builder.Append(",enemyInside=");
                builder.Append(candidate.EnemyInside);
                builder.Append(']');
            }
            return builder.ToString();
        }

        private static string SkipReason(InternalResult result, bool explicitApply)
        {
            if (result.Public.Disabled)
            {
                return "disabled";
            }
            if (!result.Public.Eligible)
            {
                return "ineligible";
            }
            if (!result.Public.Decision.HasSelection)
            {
                return "no_selection";
            }
            if (result.SelectedArea == null)
            {
                return "unresolved_area";
            }
            if (result.Public.Decision.CurrentMatched && result.Public.Decision.CurrentSafe)
            {
                return "current_safe";
            }
            if (!(result.ThreatPresent || explicitApply))
            {
                return "no_threat_need";
            }
            return "rule_rejected";
        }

        public static void Reset()
        {
            threatSnapshots = new ConditionalWeakTable<Map, MapThreatSnapshot>();
            threatStates = new ConditionalWeakTable<Map, MapThreatState>();
            draftStates = new ConditionalWeakTable<Pawn, DraftState>();
            lastMapSignature = int.MinValue;
            lastTickProcessed = -1;
        }

        /// <summary>Periodic entry point; called by the game component every 250 ticks.</summary>
        public static void Tick()
        {
            if (Find.TickManager == null || Find.Maps == null)
            {
                return;
            }
            int tick = Find.TickManager.TicksGame;
            if (tick == lastTickProcessed)
            {
                return;
            }
            lastTickProcessed = tick;
            int mapSignature = ComputeMapSignature();
            if (lastMapSignature == int.MinValue)
            {
                lastMapSignature = mapSignature;
            }
            else if (mapSignature != lastMapSignature)
            {
                lastMapSignature = mapSignature;
                HandleTrigger(SafeZoneTrigger.MapChange, null);
                return;
            }
            if (DetectDraftChange(out Map? draftMap, out bool drafted))
            {
                HandleTrigger(drafted ? SafeZoneTrigger.Draft : SafeZoneTrigger.Undraft,
                    draftMap);
                return;
            }
            HandleTrigger(SafeZoneTrigger.Periodic, null);
        }

        internal static void HandleTrigger(SafeZoneTrigger kind, Map? map)
        {
            if (!HasAnyEnabledSource())
            {
                LogMessage("trigger=" + kind + " map="
                    + (map != null ? map.uniqueID.ToString() : "all")
                    + " disabled=true reason=global_default");
                return;
            }
            LogMessage("trigger=" + kind + " map="
                + (map != null ? map.uniqueID.ToString() : "all"));
            PruneSafeZoneMemories();
            // S35: every trigger evaluates live threats; never reuse a snapshot from
            // a previous threat window (fires, dead hostiles or stale TTL).
            InvalidateThreatSnapshot(map);
            if (kind == SafeZoneTrigger.Load || kind == SafeZoneTrigger.Spawn
                || kind == SafeZoneTrigger.MapChange)
            {
                lastMapSignature = ComputeMapSignature();
            }
            if (map != null)
            {
                ProcessMap(map, true, kind);
                return;
            }
            if (Find.Maps == null)
            {
                return;
            }
            for (int i = 0; i < Find.Maps.Count; i++)
            {
                Map? current = Find.Maps[i];
                if (current != null)
                {
                    ProcessMap(current, true, kind);
                }
            }
        }

        public static SafeZoneEvaluation? Evaluate(Pawn? pawn, bool force = false)
        {
            InternalResult? result = EvaluateInternal(pawn, force);
            if (pawn != null && result != null)
            {
                LogMessage("evaluate pawn=" + PawnName(pawn) + " trigger=Api"
                    + " current=" + (string.IsNullOrEmpty(result.Public.CurrentKey)
                        ? "-" : result.Public.CurrentKey)
                    + " target=" + (string.IsNullOrEmpty(result.Public.Decision.Key)
                        ? "-" : result.Public.Decision.Key)
                    + " hasSelection=" + result.Public.Decision.HasSelection
                    + " score=" + result.Public.Decision.Score.ToString("0.000",
                        System.Globalization.CultureInfo.InvariantCulture)
                    + ThreatDiagnostics(result));
            }
            return result != null ? result.Public : null;
        }

        public static bool ApplySafeZone(Pawn? pawn)
        {
            InternalResult? result = EvaluateInternal(pawn, true);
            if (result == null || !ShouldApply(result, true))
            {
                if (pawn != null)
                {
                    LogSkip(pawn, SafeZoneTrigger.Manual,
                        result == null ? "no_evaluation" : SkipReason(result, true),
                        result, "explicit");
                }
                return false;
            }
            bool changed = ApplyResult(pawn!, result);
            if (changed)
            {
                LogAssign(pawn!, SafeZoneTrigger.Manual, result, "explicit");
            }
            else
            {
                LogSkip(pawn!, SafeZoneTrigger.Manual, "same_area", result, "explicit");
            }
            return changed;
        }

        public static List<string> EffectiveKeys(Pawn? pawn)
        {
            if (pawn == null)
            {
                return new List<string>();
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            int mapUniqueId = pawn.Map != null
                ? pawn.Map.uniqueID
                : SafeZoneRules.UnsetMapUniqueId;
            return SafeZoneStore.CopyEffectivePawnNames(component, entry, mapUniqueId,
                SafeZoneStore.CopyEffectiveNames());
        }

        /// <summary>
        /// R39: resolves the save's safe-zone source map. The stored map wins when
        /// it exists and is accessible; otherwise fallback prefers the first
        /// settlement or player-home map, then the first accessible map.
        /// </summary>
        public static Map? ResolveSourceMap()
        {
            if (Find.Maps == null)
            {
                return null;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            int saved = component != null
                ? SafeZoneRules.NormalizeSourceMapUniqueId(
                    component.safeZoneSourceMapUniqueId,
                    !component.safeZoneSourceMapSentinelMigrated)
                : SafeZoneRules.UnsetMapUniqueId;
            List<SafeZoneSourceMap> candidates = new List<SafeZoneSourceMap>();
            List<Map> maps = new List<Map>();
            for (int i = 0; i < Find.Maps.Count; i++)
            {
                Map? map = Find.Maps[i];
                if (map == null)
                {
                    continue;
                }
                bool isHome = false;
                bool isSettlement = false;
                try
                {
                    isHome = map.IsPlayerHome;
                }
                catch (Exception)
                {
                    // Pocket or partially loaded maps: keep the default false.
                }
                try
                {
                    isSettlement = map.Parent is Settlement;
                }
                catch (Exception)
                {
                    // Map parent not ready yet: keep the default false.
                }
                bool available = !map.Disposed && map.mapPawns != null;
                candidates.Add(new SafeZoneSourceMap
                {
                    UniqueId = map.uniqueID,
                    IsPlayerHome = isHome,
                    IsSettlement = isSettlement,
                    Available = available
                });
                maps.Add(map);
            }
            int uniqueId = SafeZoneRules.ResolveSourceMapUniqueId(saved, candidates);
            if (uniqueId < 0)
            {
                return null;
            }
            for (int i = 0; i < maps.Count; i++)
            {
                if (maps[i].uniqueID == uniqueId)
                {
                    return maps[i];
                }
            }
            return null;
        }

        public static int ResolveSourceMapUniqueId()
        {
            Map? map = ResolveSourceMap();
            return map != null ? map.uniqueID : SafeZoneRules.UnsetMapUniqueId;
        }

        /// <summary>R43 S62: whether any per-map safe-zone override block exists.</summary>
        public static bool HasAnyMapOverrides()
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.safeZoneMapOverrides == null)
            {
                return false;
            }
            for (int i = 0; i < component.safeZoneMapOverrides.Count; i++)
            {
                SafeZoneMapOverride? mapOverride = component.safeZoneMapOverrides[i];
                if (mapOverride != null && mapOverride.mapUniqueId >= 0
                    && SafeZoneStore.HasMapOverride(mapOverride.mapUniqueId))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>R43 S62: whether any pawn has an explicit safe-zone override.</summary>
        public static bool HasAnyPawnOverrides()
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries == null)
            {
                return false;
            }
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                if (entry == null)
                {
                    continue;
                }
                if (SafeZoneRules.NormalizeEnabledOverride(
                        entry.safeZoneEnabledOverride) != SafeZoneEnabledOverride.Inherit
                    || entry.safeZoneMode == SafeZoneMode.Own
                    || (entry.safeZoneMapLists != null
                        && entry.safeZoneMapLists.Count > 0)
                    || ZoneAssignmentService.HasNormalZoneOverrides(entry))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>R46 S71: whether any pawn has an override tied to one map.</summary>
        public static bool HasPawnOverridesOnMap(int mapUniqueId)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries == null || mapUniqueId < 0)
            {
                return false;
            }
            int principal = ResolveSourceMapUniqueId();
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                if (entry == null)
                {
                    continue;
                }
                if (SafeZoneStore.FindPawnMapList(entry, mapUniqueId) != null
                    || SafeZoneRules.HasNormalZoneOverrideForMap(
                        ToCoreBindings(entry.zones), mapUniqueId, principal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// R44 S64: resets every per-map override block only.
        /// </summary>
        public static int ResetAllMapOverrides()
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.safeZoneMapOverrides == null
                || component.safeZoneMapOverrides.Count == 0)
            {
                return 0;
            }
            int reset = 0;
            for (int i = 0; i < component.safeZoneMapOverrides.Count; i++)
            {
                SafeZoneMapOverride? mapOverride = component.safeZoneMapOverrides[i];
                if (mapOverride != null && mapOverride.mapUniqueId >= 0)
                {
                    reset++;
                }
            }
            component.safeZoneMapOverrides.Clear();
            if (reset > 0)
            {
                SafeZoneStore.NotifyGameContextChanged();
            }
            return reset;
        }

        /// <summary>
        /// R44 S64/R46: resets every pawn override across all maps: safe-zone
        /// per-map lists (including per-map enable overrides), legacy fallback
        /// fields and normal-zone per-map overrides.
        /// </summary>
        public static int ResetAllPawnOverrides()
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries == null)
            {
                return 0;
            }
            int principal = ResolveSourceMapUniqueId();
            int reset = 0;
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                if (entry != null)
                {
                    reset += ResetPawnOverridesInternal(entry, principal);
                }
            }
            if (reset > 0)
            {
                SafeZoneStore.NotifyGameContextChanged();
            }
            return reset;
        }

        /// <summary>
        /// R46 S71: resets all overrides of the current pawn (safe-zone per-map
        /// lists/enable states, legacy fallback and normal-zone per-map overrides).
        /// </summary>
        public static int ResetPawnOverrides(Pawn? pawn)
        {
            if (pawn == null)
            {
                return 0;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            if (entry == null)
            {
                return 0;
            }
            int reset = ResetPawnOverridesInternal(entry, ResolveSourceMapUniqueId());
            if (reset > 0)
            {
                SafeZoneStore.NotifyGameContextChanged();
            }
            return reset;
        }

        /// <summary>
        /// R46 S70: resets all overrides of one pawn on one map (safe-zone
        /// per-map list/enable entry and normal-zone per-map override) and
        /// refreshes the pawn's live normal-zone restriction when it is on
        /// that map. Other maps keep their overrides.
        /// </summary>
        public static int ResetPawnOverridesOnMap(Pawn? pawn, int mapUniqueId)
        {
            if (pawn == null || mapUniqueId < 0)
            {
                return 0;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            if (entry == null)
            {
                return 0;
            }
            int reset = 0;
            if (SafeZoneStore.ClearPawnSafeZoneOverrideForMap(entry, mapUniqueId))
            {
                reset++;
            }
            reset += ZoneAssignmentService.ResetNormalZoneOverrideForMap(entry,
                mapUniqueId, ResolveSourceMapUniqueId());
            if (reset > 0)
            {
                if (pawn.Map != null && pawn.Map.uniqueID == mapUniqueId)
                {
                    ZoneAssignmentService.ApplyEffectiveNormalZone(pawn, true);
                }
                SafeZoneStore.NotifyGameContextChanged();
            }
            return reset;
        }

        /// <summary>
        /// R46 S71: resets all pawn overrides tied to one map for every pawn
        /// (the per-map safe-zone list/enable entry and that map's normal-zone
        /// override); other maps keep their overrides.
        /// </summary>
        public static int ResetAllPawnOverridesOnMap(int mapUniqueId)
        {
            if (mapUniqueId < 0)
            {
                return 0;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries == null)
            {
                return 0;
            }
            int principal = ResolveSourceMapUniqueId();
            int reset = 0;
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                if (entry == null)
                {
                    continue;
                }
                if (SafeZoneStore.ClearPawnSafeZoneOverrideForMap(entry, mapUniqueId))
                {
                    reset++;
                }
                reset += ZoneAssignmentService.ResetNormalZoneOverrideForMap(entry,
                    mapUniqueId, principal);
                Pawn? pawn = entry.pawn;
                if (pawn != null && pawn.Map != null
                    && pawn.Map.uniqueID == mapUniqueId)
                {
                    ZoneAssignmentService.ApplyEffectiveNormalZone(pawn, true);
                }
            }
            if (reset > 0)
            {
                SafeZoneStore.NotifyGameContextChanged();
            }
            return reset;
        }

        private static int ResetPawnOverridesInternal(PawnWorkOrder entry,
            int principalMapUniqueId)
        {
            int reset = SafeZoneStore.ClearPawnSafeZoneOverrides(entry);
            reset += ZoneAssignmentService.ResetNormalZoneOverrides(entry,
                principalMapUniqueId);
            if (reset > 0 && entry.pawn != null)
            {
                ZoneAssignmentService.ApplyEffectiveNormalZone(entry.pawn, true);
            }
            return reset;
        }

        private static List<ZoneBinding> ToCoreBindings(
            List<PawnZoneBinding>? zones)
        {
            List<ZoneBinding> result = new List<ZoneBinding>();
            if (zones == null)
            {
                return result;
            }
            for (int i = 0; i < zones.Count; i++)
            {
                PawnZoneBinding? binding = zones[i];
                if (binding == null)
                {
                    continue;
                }
                result.Add(new ZoneBinding
                {
                    MapUniqueId = binding.mapUniqueId,
                    AreaId = binding.areaId,
                    AreaUniqueId = binding.areaUniqueId ?? "",
                    AreaLabel = binding.areaLabel ?? "",
                    Unrestricted = binding.unrestricted,
                    ZoneKey = binding.zoneKey ?? ""
                });
            }
            return result;
        }

        /// <summary>
        /// R39/R44/R46: explicit reset clears every layered override back to the
        /// global default: map unique blocks, per-pawn safe-zone overrides and
        /// normal-zone per-map overrides. Returns the number of cleared records.
        /// </summary>
        public static int ResetAllOverrides()
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return 0;
            }
            int reset = 0;
            if (component.safeZoneMapOverrides != null
                && component.safeZoneMapOverrides.Count > 0)
            {
                for (int i = 0; i < component.safeZoneMapOverrides.Count; i++)
                {
                    SafeZoneMapOverride? mapOverride = component.safeZoneMapOverrides[i];
                    if (mapOverride != null && mapOverride.mapUniqueId >= 0)
                    {
                        reset++;
                    }
                }
                component.safeZoneMapOverrides.Clear();
            }
            int principal = ResolveSourceMapUniqueId();
            if (component.entries != null)
            {
                for (int i = 0; i < component.entries.Count; i++)
                {
                    PawnWorkOrder? entry = component.entries[i];
                    if (entry != null)
                    {
                        reset += ResetPawnOverridesInternal(entry, principal);
                    }
                }
            }
            if (reset > 0)
            {
                SafeZoneStore.NotifyGameContextChanged();
            }
            return reset;
        }

        /// <summary>R46 S71: explicit name for resetting map and pawn overrides across the save.</summary>
        public static int ResetEverything()
        {
            return ResetAllOverrides();
        }

        private static bool ShouldApply(InternalResult result, bool explicitApply)
        {
            SafeZoneDecision decision = result.Public.Decision;
            if (!result.Public.Eligible || !decision.HasSelection
                || result.SelectedArea == null)
            {
                return false;
            }
            return SafeZoneRules.ShouldAssign(decision.HasSelection, decision.CurrentMatched,
                decision.CurrentSafe, result.ThreatPresent || explicitApply);
        }

        private static void ProcessMap(Map map, bool forceThreatRefresh,
            SafeZoneTrigger trigger)
        {
            if (!SafeZoneRules.IsMapUsable(true, map.Disposed) || map.mapPawns == null)
            {
                return;
            }
            ZoneAssignmentService.RefreshEffectiveNormalZones(map, false);
            MapThreatSnapshot snapshot = GetThreatSnapshot(map, forceThreatRefresh);
            int snapshotAge = CurrentTick() - snapshot.BuiltTick;
            bool threatPresent = SafeZoneRules.HasThreatNeed(snapshot.Points.Count);
            MapThreatState state = GetThreatState(map);
            bool threatStarted = state.Initialized && !state.LastThreatPresent && threatPresent;
            bool calmTransition = SafeZoneRules.IsCalmTransition(state.Initialized,
                state.LastThreatPresent, threatPresent);
            state.Initialized = true;
            state.LastThreatPresent = threatPresent;
            SafeZoneTrigger effectiveTrigger = calmTransition
                ? SafeZoneTrigger.Calm : trigger;
            if (threatStarted)
            {
                LogMessage("threat_start map=" + map.uniqueID + " trigger=" + trigger
                    + " hostile=" + snapshot.HostileCount
                    + " manhunter=" + snapshot.ManhunterCount
                    + " threats=" + snapshot.Points.Count);
            }
            if (calmTransition)
            {
                LogMessage("calm map=" + map.uniqueID + " trigger=Calm"
                    + " hostile=0 manhunter=0"
                    + " snapshotTick=" + snapshot.BuiltTick
                    + " cacheAge=" + snapshotAge);
            }
            List<Pawn>? pawns = map.mapPawns.FreeColonists;
            if (pawns == null || pawns.Count == 0)
            {
                return;
            }
            LogMessage("threat map=" + map.uniqueID + " points=" + snapshot.Points.Count
                + " hostile=" + snapshot.HostileCount
                + " manhunter=" + snapshot.ManhunterCount
                + " snapshotTick=" + snapshot.BuiltTick
                + " cacheAge=" + snapshotAge
                + " threatNeed=" + threatPresent);
            List<string> globalNames = SafeZoneStore.CopyEffectiveNames();
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            int eligible = 0;
            int assigned = 0;
            int restored = 0;
            int skipped = 0;
            int ineligible = 0;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn? pawn = pawns[i];
                if (pawn == null || pawn.Map != map)
                {
                    ineligible++;
                    if (pawn != null)
                    {
                        LogSkip(pawn, effectiveTrigger, "ineligible", null);
                    }
                    continue;
                }
                PawnWorkOrder? entry = component?.GetEntry(pawn);
                PawnSafeZoneMemory? memory = FindMemory(entry, map.uniqueID);
                bool enabled = IsPawnEnabled(component, entry, map.uniqueID);
                if (!enabled)
                {
                    skipped++;
                    LogSkip(pawn, effectiveTrigger, "disabled", null);
                    continue;
                }
                // S42: a drafted pawn under safe mode immediately returns to its
                // pre-safe remembered area without clearing the memory, so undraft
                // can reactivate safe mode when a threat is still present.
                if (SafeZoneRules.ShouldRestoreForDraft(enabled, pawn.Drafted,
                        memory != null))
                {
                    if (RestorePawn(pawn, map, entry!, memory!, effectiveTrigger,
                            snapshot, draftRestore: true))
                    {
                        restored++;
                        continue;
                    }
                }
                if (!IsEligiblePawn(pawn, map))
                {
                    ineligible++;
                    bool pendingRestore = !threatPresent && memory != null;
                    LogSkip(pawn, effectiveTrigger,
                        pendingRestore ? "restore_ineligible" : "ineligible", null);
                    continue;
                }
                eligible++;
                if (memory != null && threatPresent)
                {
                    memory.threatSeen = true;
                }
                if (trigger == SafeZoneTrigger.Undraft && memory != null
                    && SafeZoneRules.ShouldReactivateAfterDraft(enabled,
                        pawn.Drafted, true, threatPresent))
                {
                    LogMessage("trigger=" + effectiveTrigger + " reactivate pawn="
                        + PawnName(pawn) + " map=" + map.uniqueID
                        + " remembered=" + MemoryLabel(memory)
                        + " threatNeed=true");
                }
                if (memory != null && memory.threatSeen
                    && SafeZoneRules.ShouldRestoreRememberedArea(true, threatPresent))
                {
                    if (RestorePawn(pawn, map, entry!, memory, effectiveTrigger, snapshot))
                    {
                        restored++;
                        continue;
                    }
                }
                InternalResult? result = EvaluateForMap(pawn, map, snapshot,
                    globalNames, component);
                if (result == null)
                {
                    skipped++;
                    LogSkip(pawn, effectiveTrigger, "no_evaluation", null);
                    continue;
                }
                if (!ShouldApply(result, false))
                {
                    skipped++;
                    LogSkip(pawn, effectiveTrigger, SkipReason(result, false), result);
                    continue;
                }
                if (ApplyResult(pawn, result))
                {
                    assigned++;
                    LogAssign(pawn, effectiveTrigger, result);
                }
                else
                {
                    skipped++;
                    LogSkip(pawn, effectiveTrigger, "same_area", result);
                }
            }
            LogMessage("trigger=" + effectiveTrigger + " map=" + map.uniqueID
                + " summary pawns=" + pawns.Count + " eligible=" + eligible
                + " assigned=" + assigned + " restored=" + restored
                + " skipped=" + skipped
                + " ineligible=" + ineligible + " threats=" + snapshot.Points.Count
                + " hostile=" + snapshot.HostileCount
                + " manhunter=" + snapshot.ManhunterCount
                + " snapshotTick=" + snapshot.BuiltTick
                + " cacheAge=" + snapshotAge
                + " threatNeed=" + threatPresent);
        }

        private static InternalResult? EvaluateInternal(Pawn? pawn, bool force)
        {
            if (pawn == null)
            {
                return null;
            }
            InternalResult result = new InternalResult();
            Map? map = pawn.Map;
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            int initialMapId = map != null
                ? map.uniqueID
                : SafeZoneRules.UnsetMapUniqueId;
            if (!IsPawnEnabled(component, entry, initialMapId))
            {
                result.Public.Eligible = false;
                result.Public.Disabled = true;
                result.Public.SkippedDraft = pawn.Drafted;
                result.Public.MapUniqueId = map != null
                    ? map.uniqueID
                    : SafeZoneRules.UnsetMapUniqueId;
                return result;
            }
            if (!SafeZoneRules.IsMapUsable(map != null, map?.Disposed == true)
                || pawn.playerSettings == null)
            {
                result.Public.Eligible = false;
                result.Public.SkippedDraft = pawn.Drafted;
                return result;
            }
            int mapId = map!.uniqueID;
            result.Public.MapUniqueId = mapId;
            result.Public.Eligible = IsEligiblePawn(pawn, map);
            result.Public.SkippedDraft = pawn.Drafted;
            if (!result.Public.Eligible)
            {
                return result;
            }
            MapThreatSnapshot snapshot = GetThreatSnapshot(map, force);
            List<string> globalNames = SafeZoneStore.CopyEffectiveNames();
            InternalResult? evaluated = EvaluateForMap(pawn, map, snapshot, globalNames,
                component, result);
            return evaluated ?? result;
        }

        private static InternalResult? EvaluateForMap(Pawn pawn, Map map,
            MapThreatSnapshot snapshot, List<string> globalNames,
            OrderedWorkGameComponent? component, InternalResult? reuse = null)
        {
            InternalResult result = reuse ?? new InternalResult();
            result.Public.MapUniqueId = map.uniqueID;
            result.Public.Eligible = IsEligiblePawn(pawn, map);
            result.Public.SkippedDraft = pawn.Drafted;
            result.ThreatCount = snapshot.Points.Count;
            result.HostileCount = snapshot.HostileCount;
            result.ManhunterCount = snapshot.ManhunterCount;
            result.SnapshotTick = snapshot.BuiltTick;
            result.SnapshotAgeTicks = CurrentTick() - snapshot.BuiltTick;
            result.ThreatPresent = SafeZoneRules.HasThreatNeed(snapshot.Points.Count);
            if (!result.Public.Eligible)
            {
                return result;
            }
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            if (!IsPawnEnabled(component, entry, map.uniqueID))
            {
                result.Public.Disabled = true;
                result.Public.Eligible = false;
                return result;
            }
            List<string> names = SafeZoneStore.CopyEffectivePawnNames(component, entry,
                map.uniqueID, globalNames);
            List<CandidateArea> candidates = ResolveCandidates(names, map);
            Area? currentArea = pawn.playerSettings?.AreaRestrictionInPawnCurrentMap;
            result.CurrentArea = currentArea;
            result.Public.CurrentKey = "";
            if (currentArea != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (SameArea(currentArea, candidates[i].Area))
                    {
                        result.Public.CurrentKey = candidates[i].Key;
                        break;
                    }
                }
            }
            if (candidates.Count == 0)
            {
                result.Public.Decision = new SafeZoneDecision
                {
                    Key = result.Public.CurrentKey,
                    HasSelection = false,
                    Changed = false,
                    Safe = false,
                    Fallback = false,
                    Score = 0f
                };
                result.SelectedArea = null;
                result.Weights = "";
                result.CandidateScores = "";
                return result;
            }
            SafeZoneWeights weights = OrderedWorkSettings.CurrentSafeZoneWeights;
            List<SafeZoneCandidate> scored = new List<SafeZoneCandidate>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++)
            {
                CandidateArea candidate = candidates[i];
                scored.Add(ScoreCandidate(pawn, map, candidate, snapshot, weights));
            }
            result.Weights = FormatWeights(weights);
            result.CandidateScores = AppendCandidateScores(candidates, scored, weights);
            SafeZoneDecision decision = SafeZoneRules.Select(result.Public.CurrentKey, scored,
                weights);
            result.Public.Decision = decision;
            result.SelectedArea = null;
            if (decision.HasSelection)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (string.Equals(candidates[i].Key, decision.Key,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        result.SelectedArea = candidates[i].Area;
                        break;
                    }
                }
            }
            return result;
        }

        private static List<CandidateArea> ResolveCandidates(List<string> names, Map map)
        {
            List<CandidateArea> result = new List<CandidateArea>();
            if (names == null || names.Count == 0)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < names.Count; i++)
            {
                string name = names[i];
                if (string.IsNullOrEmpty(name) || !seen.Add(name))
                {
                    continue;
                }
                Area? area = ZoneAssignmentService.ResolveSafeZoneArea(map, name);
                if (area == null)
                {
                    continue;
                }
                result.Add(new CandidateArea { Key = name, Area = area });
            }
            return result;
        }

        private static SafeZoneCandidate ScoreCandidate(Pawn pawn, Map map,
            CandidateArea candidate, MapThreatSnapshot snapshot, SafeZoneWeights weights)
        {
            Area area = candidate.Area;
            List<IntVec3> cells = SampleAreaCells(area, SampleCells);
            float dangerLoad = ThreatLoad(snapshot, area, cells);
            bool enemyInside = ThreatInside(snapshot, area);
            float danger = SafeZoneRules.DangerScore(dangerLoad);
            float temperature = TemperatureScore(pawn, map, cells);
            float environment = EnvironmentScore(map, cells);
            float distance = SafeZoneRules.DistanceScore(
                DistanceToArea(pawn.Position, area, cells));
            AreaContentStats content = GetAreaContentStats(map, area, snapshot);
            float comfort = content.Comfort;
            float food = content.Food;
            SafeZoneRuleContext context = new SafeZoneRuleContext
            {
                Key = candidate.Key,
                AreaLabel = area.Label ?? "",
                Danger = danger,
                Temperature = temperature,
                Environment = environment,
                Distance = distance,
                Comfort = comfort,
                Food = food,
                EnemyInside = enemyInside,
                AreaSize = content.CellCount,
                BuildingCount = content.BuildingCount,
                ItemCount = content.ItemCount,
                FoodCount = content.FoodCount,
                BedCount = content.BedCount,
                BaseScore = SafeZoneRules.WeightedScore(danger, temperature, environment,
                    distance, comfort, weights, 0f, enemyInside)
            };
            float bonus = SafeZoneApi.InvokeRules(pawn, context);
            return new SafeZoneCandidate
            {
                Key = candidate.Key,
                Danger = danger,
                Temperature = temperature,
                Environment = environment,
                Distance = distance,
                Comfort = comfort,
                Food = food,
                EnemyInside = enemyInside,
                ExternalBonus = bonus
            };
        }

        private static bool ApplyResult(Pawn pawn, InternalResult result)
        {
            if (pawn.playerSettings == null || result.SelectedArea == null)
            {
                return false;
            }
            if (SameArea(result.CurrentArea, result.SelectedArea))
            {
                result.Public.Applied = true;
                return false;
            }
            Map? map = pawn.Map;
            if (map == null)
            {
                return false;
            }
            RememberPreviousArea(pawn, map, result.ThreatPresent, out bool saved,
                out string previousLabel);
            result.Public.RememberedPrevious = saved;
            result.Public.PreviousArea = previousLabel;
            string oldKey = result.Public.CurrentKey;
            pawn.playerSettings.AreaRestrictionInPawnCurrentMap = result.SelectedArea;
            result.Public.Applied = true;
            result.Public.Decision.Changed = true;
            SafeZoneApi.RaiseChanged(new SafeZoneChangedEventArgs
            {
                Pawn = pawn,
                Map = map,
                OldKey = oldKey,
                NewKey = result.Public.Decision.Key,
                Score = result.Public.Decision.Score,
                Fallback = result.Public.Decision.Fallback
            });
            return true;
        }

        private static PawnSafeZoneMemory? FindMemory(PawnWorkOrder? entry, int mapUniqueId)
        {
            if (entry?.safeZoneRestore == null)
            {
                return null;
            }
            for (int i = 0; i < entry.safeZoneRestore.Count; i++)
            {
                PawnSafeZoneMemory memory = entry.safeZoneRestore[i];
                if (memory != null && memory.mapUniqueId == mapUniqueId)
                {
                    return memory;
                }
            }
            return null;
        }

        private static string MemoryLabel(PawnSafeZoneMemory? memory)
        {
            if (memory == null)
            {
                return "-";
            }
            if (!memory.hadArea)
            {
                return "Unrestricted";
            }
            string label = (memory.areaLabel ?? "").Trim();
            if (label.Length > 0)
            {
                return label;
            }
            if (memory.areaId != 0)
            {
                return "Area_" + memory.areaId;
            }
            return string.IsNullOrEmpty(memory.areaUniqueId)
                ? "Area" : memory.areaUniqueId;
        }

        private static string DescribeArea(Area? area)
        {
            if (area == null)
            {
                return "Unrestricted";
            }
            string label = (area.Label ?? "").Trim();
            return label.Length > 0 ? label : "Area_" + area.ID;
        }

        private static PawnSafeZoneMemory? RememberPreviousArea(Pawn pawn, Map map,
            bool threatPresent, out bool saved, out string previousLabel)
        {
            saved = false;
            previousLabel = "Unrestricted";
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return null;
            }
            if (entry.safeZoneRestore == null)
            {
                entry.safeZoneRestore = new List<PawnSafeZoneMemory>();
            }
            PawnSafeZoneMemory? existing = FindMemory(entry, map.uniqueID);
            if (!SafeZoneRules.ShouldRememberPreviousArea(existing != null)
                && existing != null)
            {
                if (threatPresent)
                {
                    existing.threatSeen = true;
                }
                previousLabel = MemoryLabel(existing);
                return existing;
            }
            Area? previous = pawn.playerSettings?.AreaRestrictionInPawnCurrentMap;
            PawnSafeZoneMemory memory = new PawnSafeZoneMemory
            {
                mapUniqueId = map.uniqueID,
                hadArea = previous != null,
                threatSeen = threatPresent
            };
            if (previous != null)
            {
                memory.areaId = previous.ID;
                memory.areaUniqueId = previous.GetUniqueLoadID() ?? "";
                memory.areaLabel = (previous.Label ?? "").Trim();
            }
            entry.safeZoneRestore.Add(memory);
            saved = true;
            previousLabel = MemoryLabel(memory);
            return memory;
        }

        private static bool RestorePawn(Pawn pawn, Map map, PawnWorkOrder entry,
            PawnSafeZoneMemory memory, SafeZoneTrigger trigger,
            MapThreatSnapshot snapshot, bool draftRestore = false)
        {
            if (pawn.playerSettings == null)
            {
                return false;
            }
            Area? current = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            string fromLabel = DescribeArea(current);
            Area? target = null;
            bool areaResolved = false;
            if (memory.hadArea)
            {
                target = ZoneAssignmentService.ResolveRememberedArea(map, memory);
                areaResolved = target != null;
            }
            SafeZoneRestoreTarget targetKind = SafeZoneRules.ResolveRestoreTarget(
                memory.hadArea, areaResolved);
            bool missingArea = targetKind == SafeZoneRestoreTarget.MissingArea;
            if (targetKind != SafeZoneRestoreTarget.Area)
            {
                target = null;
            }
            string toLabel = DescribeArea(target);
            bool changed = !SameArea(current, target);
            if (changed)
            {
                pawn.playerSettings.AreaRestrictionInPawnCurrentMap = target;
                SafeZoneApi.RaiseChanged(new SafeZoneChangedEventArgs
                {
                    Pawn = pawn,
                    Map = map,
                    OldKey = fromLabel,
                    NewKey = toLabel,
                    Score = 0f,
                    Fallback = false,
                    Restored = true
                });
            }
            if (SafeZoneRules.ShouldClearMemoryAfterRestore(draftRestore))
            {
                entry.safeZoneRestore?.Remove(memory);
            }
            if (draftRestore)
            {
                if (changed || trigger == SafeZoneTrigger.Draft)
                {
                    LogDraftRestore(pawn, map, trigger, fromLabel, toLabel, memory,
                        changed, snapshot);
                }
            }
            else
            {
                LogRestore(pawn, map, trigger, fromLabel, toLabel, memory, missingArea,
                    changed, snapshot);
            }
            return true;
        }

        private static void PruneSafeZoneMemories()
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries == null)
            {
                return;
            }
            HashSet<int>? liveMaps = null;
            if (Find.Maps != null)
            {
                liveMaps = new HashSet<int>();
                for (int i = 0; i < Find.Maps.Count; i++)
                {
                    Map? map = Find.Maps[i];
                    if (map != null)
                    {
                        liveMaps.Add(map.uniqueID);
                    }
                }
            }
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                if (entry?.safeZoneRestore == null || entry.safeZoneRestore.Count == 0)
                {
                    continue;
                }
                Pawn? pawn = entry.pawn;
                if (pawn == null || pawn.Destroyed || pawn.Dead)
                {
                    entry.safeZoneRestore.Clear();
                    continue;
                }
                if (liveMaps == null)
                {
                    continue;
                }
                entry.safeZoneRestore.RemoveAll(memory =>
                    memory == null || !liveMaps.Contains(memory.mapUniqueId));
            }
        }

        private static bool IsEligiblePawn(Pawn pawn, Map map)
        {
            if (pawn == null || pawn.Dead || pawn.Map != map
                || pawn.playerSettings == null)
            {
                return false;
            }
            bool worldPawn = !pawn.Spawned;
            try
            {
                worldPawn = worldPawn || pawn.IsWorldPawn();
            }
            catch (Exception)
            {
                // IsWorldPawn is an extension with no side effects; keep spawned guard.
            }
            // R39: mental state, downed and incapable pawns still receive the
            // allowed area so they head for the safe zone on recovery.
            return SafeZoneRules.CanAutoAssign(
                pawn.IsFreeColonist,
                pawn.IsPrisoner,
                pawn.Drafted,
                pawn.InMentalState,
                pawn.Spawned,
                pawn.Map != null,
                worldPawn,
                pawn.Downed,
                false);
        }

        private static List<IntVec3> SampleAreaCells(Area area, int maxSamples)
        {
            List<IntVec3> cells = new List<IntVec3>();
            if (area == null || maxSamples <= 0)
            {
                return cells;
            }
            int total = area.TrueCount;
            if (total <= 0)
            {
                return cells;
            }
            int step = Math.Max(1, total / maxSamples);
            int index = 0;
            foreach (IntVec3 cell in area.ActiveCells)
            {
                if (index % step == 0 && cells.Count < maxSamples)
                {
                    cells.Add(cell);
                }
                index++;
                if (cells.Count >= maxSamples)
                {
                    break;
                }
            }
            return cells;
        }

        private static float ThreatLoad(MapThreatSnapshot snapshot, Area area,
            List<IntVec3> cells)
        {
            if (snapshot.Points.Count == 0 || cells.Count == 0)
            {
                return 0f;
            }
            float load = 0f;
            for (int i = 0; i < snapshot.Points.Count; i++)
            {
                ThreatPoint point = snapshot.Points[i];
                if (area[point.Cell])
                {
                    load += point.Weight;
                    continue;
                }
                float nearest = float.MaxValue;
                for (int c = 0; c < cells.Count; c++)
                {
                    float distance = cells[c].DistanceTo(point.Cell);
                    if (distance < nearest)
                    {
                        nearest = distance;
                    }
                }
                if (nearest < ThreatRadius)
                {
                    load += point.Weight * (1f - nearest / ThreatRadius);
                }
            }
            return load;
        }

        private static bool ThreatInside(MapThreatSnapshot snapshot, Area area)
        {
            for (int i = 0; i < snapshot.Points.Count; i++)
            {
                if (area[snapshot.Points[i].Cell])
                {
                    return true;
                }
            }
            return false;
        }

        private static float TemperatureScore(Pawn pawn, Map map, List<IntVec3> cells)
        {
            if (cells.Count == 0)
            {
                return 0f;
            }
            FloatRange comfort = GenTemperature.ComfortableTemperatureRange(pawn);
            float total = 0f;
            for (int i = 0; i < cells.Count; i++)
            {
                float temperature;
                if (!GenTemperature.TryGetTemperatureForCell(cells[i], map,
                    out temperature))
                {
                    temperature = GenTemperature.GetTemperatureForCell(cells[i], map);
                }
                total += SafeZoneRules.TemperatureScore(temperature, comfort.min,
                    comfort.max);
            }
            return SafeZoneRules.Clamp01(total / cells.Count);
        }

        private static float EnvironmentScore(Map map, List<IntVec3> cells)
        {
            if (cells.Count == 0)
            {
                return 0f;
            }
            float roofed = 0f;
            float light = 0f;
            float standable = 0f;
            for (int i = 0; i < cells.Count; i++)
            {
                IntVec3 cell = cells[i];
                if (map.roofGrid != null && map.roofGrid.Roofed(cell))
                {
                    roofed += 1f;
                }
                if (map.glowGrid != null)
                {
                    light += SafeZoneRules.Clamp01(
                        map.glowGrid.GroundGlowAt(cell, false, false));
                }
                TerrainDef? terrain = map.terrainGrid?.TerrainAt(cell);
                if (terrain != null && terrain.passability == Traversability.Standable)
                {
                    standable += 1f;
                }
            }
            return SafeZoneRules.EnvironmentScore(roofed / cells.Count, light / cells.Count,
                standable / cells.Count);
        }

        private static AreaContentStats GetAreaContentStats(Map map, Area area,
            MapThreatSnapshot snapshot)
        {
            if (snapshot.AreaContents == null)
            {
                snapshot.AreaContents = new Dictionary<Area, AreaContentStats>();
            }
            if (snapshot.AreaContents.TryGetValue(area, out AreaContentStats? cached)
                && cached != null)
            {
                return cached;
            }
            AreaContentStats stats = new AreaContentStats
            {
                CellCount = Math.Max(0, area.TrueCount)
            };
            if (map.listerThings?.AllThings != null)
            {
                foreach (Thing thing in map.listerThings.AllThings)
                {
                    if (thing == null || thing.Destroyed || thing is Pawn
                        || !area[thing.Position])
                    {
                        continue;
                    }
                    if (thing is Building building)
                    {
                        stats.BuildingCount++;
                        if (building is Building_Bed)
                        {
                            stats.BedCount++;
                        }
                        continue;
                    }
                    ThingDef? def = thing.def;
                    if (def == null)
                    {
                        continue;
                    }
                    int stack = Math.Max(1, thing.stackCount);
                    if (def.IsIngestible)
                    {
                        stats.FoodCount += stack;
                    }
                    else if (def.category == ThingCategory.Item)
                    {
                        stats.ItemCount += stack;
                    }
                }
            }
            stats.Food = SafeZoneRules.FoodScore(stats.FoodCount);
            stats.Comfort = SafeZoneRules.ComfortScore(stats.CellCount,
                stats.BuildingCount, stats.ItemCount, stats.FoodCount, stats.BedCount);
            snapshot.AreaContents[area] = stats;
            return stats;
        }

        private static float DistanceToArea(IntVec3 position, Area area,
            List<IntVec3> cells)
        {
            if (area[position])
            {
                return 0f;
            }
            if (cells.Count == 0)
            {
                return SafeZoneRules.DefaultDistanceRange;
            }
            float nearest = float.MaxValue;
            for (int i = 0; i < cells.Count; i++)
            {
                float distance = position.DistanceTo(cells[i]);
                if (distance < nearest)
                {
                    nearest = distance;
                }
            }
            return nearest;
        }

        private static MapThreatState GetThreatState(Map map)
        {
            if (threatStates.TryGetValue(map, out MapThreatState? found) && found != null)
            {
                return found;
            }
            MapThreatState state = new MapThreatState();
            threatStates.Add(map, state);
            return state;
        }

        private static MapThreatSnapshot GetThreatSnapshot(Map map, bool force)
        {
            MapThreatSnapshot? found;
            MapThreatSnapshot snapshot;
            if (threatSnapshots.TryGetValue(map, out found) && found != null)
            {
                snapshot = found;
            }
            else
            {
                snapshot = new MapThreatSnapshot();
                threatSnapshots.Add(map, snapshot);
            }
            int tick = CurrentTick();
            if (force || !SafeZoneRules.IsThreatSnapshotFresh(snapshot.BuiltTick, tick,
                    PeriodicTicks))
            {
                snapshot.Points = BuildThreatPoints(map, out int hostileCount,
                    out int manhunterCount);
                snapshot.HostileCount = hostileCount;
                snapshot.ManhunterCount = manhunterCount;
                snapshot.AreaContents = new Dictionary<Area, AreaContentStats>();
                snapshot.BuiltTick = tick;
            }
            return snapshot;
        }

        private static void InvalidateThreatSnapshot(Map? map)
        {
            if (map != null)
            {
                threatSnapshots.Remove(map);
                return;
            }
            threatSnapshots = new ConditionalWeakTable<Map, MapThreatSnapshot>();
        }

        private static List<ThreatPoint> BuildThreatPoints(Map map, out int hostileCount,
            out int manhunterCount)
        {
            // S35: strict threat set = live hostile enemy pawns or manhunter pawns
            // on this map. Fires, neutral/ambient animals and non-pawn targets from
            // the attack-target cache never create a threat need.
            List<ThreatPoint> points = new List<ThreatPoint>();
            hostileCount = 0;
            manhunterCount = 0;
            Faction? player = Faction.OfPlayer;
            if (map.mapPawns?.AllPawnsSpawned == null)
            {
                return points;
            }
            IReadOnlyList<Pawn> spawned = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < spawned.Count; i++)
            {
                Pawn? pawn = spawned[i];
                if (pawn == null || pawn.Map != map)
                {
                    continue;
                }
                bool hostile = player != null && pawn.Faction != null
                    && pawn.Faction.HostileTo(player);
                MentalStateDef? state = pawn.InMentalState ? pawn.MentalStateDef : null;
                bool manhunter = state == MentalStateDefOf.Manhunter
                    || state == MentalStateDefOf.ManhunterPermanent
                    || state == MentalStateDefOf.ManhunterBloodRain;
                if (!SafeZoneRules.IsRealThreat(true, hostile, manhunter, pawn.Dead,
                    pawn.Spawned))
                {
                    continue;
                }
                if (hostile)
                {
                    hostileCount++;
                }
                if (manhunter)
                {
                    manhunterCount++;
                }
                float weight = hostile ? 1.5f : 1f;
                points.Add(new ThreatPoint { Cell = pawn.Position, Weight = weight });
            }
            return points;
        }

        private static bool DetectDraftChange(out Map? changedMap, out bool drafted)
        {
            changedMap = null;
            drafted = false;
            if (Find.Maps == null)
            {
                return false;
            }
            for (int m = 0; m < Find.Maps.Count; m++)
            {
                Map? map = Find.Maps[m];
                if (map?.mapPawns?.FreeColonists == null)
                {
                    continue;
                }
                List<Pawn> pawns = map.mapPawns.FreeColonists;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn? pawn = pawns[i];
                    if (pawn == null || pawn.Dead)
                    {
                        continue;
                    }
                    bool isDrafted = pawn.Drafted;
                    DraftState? foundState;
                    DraftState state;
                    if (draftStates.TryGetValue(pawn, out foundState))
                    {
                        state = foundState;
                    }
                    else
                    {
                        state = new DraftState { Drafted = isDrafted };
                        draftStates.Add(pawn, state);
                        continue;
                    }
                    if (state.Drafted != isDrafted)
                    {
                        state.Drafted = isDrafted;
                        changedMap = map;
                        drafted = isDrafted;
                        return true;
                    }
                }
            }
            return false;
        }

        private static int ComputeMapSignature()
        {
            if (Find.Maps == null)
            {
                return 0;
            }
            int hash = 17;
            for (int i = 0; i < Find.Maps.Count; i++)
            {
                Map? map = Find.Maps[i];
                if (map != null)
                {
                    hash = unchecked(hash * 31 + map.uniqueID);
                }
            }
            return hash;
        }

        private static bool SameArea(Area? left, Area? right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }
            if (left == null || right == null)
            {
                return false;
            }
            if (left.Map != right.Map)
            {
                return false;
            }
            if (left.ID != 0 && left.ID == right.ID)
            {
                return true;
            }
            return string.Equals(left.GetUniqueLoadID(), right.GetUniqueLoadID(),
                StringComparison.Ordinal);
        }
    }
}
