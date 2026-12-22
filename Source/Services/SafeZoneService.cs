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
        Periodic = 7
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
        public bool SkippedDraft { get; set; }
        public bool Applied { get; set; }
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
        private static ConditionalWeakTable<Pawn, DraftState> draftStates =
            new ConditionalWeakTable<Pawn, DraftState>();
        private static int lastMapSignature = int.MinValue;
        private static int lastTickProcessed = -1;

        private static bool LogEnabled => OrderedWorkMod.Settings != null
            && (OrderedWorkMod.Settings.logCategories
                & (int)OrderedWorkLogCategory.SafeZone) != 0;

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
                + ThreatDiagnostics(result);
            if (!string.IsNullOrEmpty(source))
            {
                detail += " source=" + source;
            }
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
                + weights.Environment + "/" + weights.Distance;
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
                builder.Append(']');
            }
            return builder.ToString();
        }

        private static string SkipReason(InternalResult result, bool explicitApply)
        {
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
            LogMessage("trigger=" + kind + " map="
                + (map != null ? map.uniqueID.ToString() : "all"));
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
            PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            SafeZoneMode mode = entry != null ? entry.safeZoneMode : SafeZoneMode.Inherit;
            return SafeZoneRules.EffectiveNames(mode, entry?.safeZoneKeys,
                SafeZoneStore.CopyEffectiveNames());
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
            List<Pawn>? pawns = map.mapPawns.FreeColonists;
            if (pawns == null || pawns.Count == 0)
            {
                return;
            }
            MapThreatSnapshot snapshot = GetThreatSnapshot(map, forceThreatRefresh);
            int snapshotAge = CurrentTick() - snapshot.BuiltTick;
            LogMessage("threat map=" + map.uniqueID + " points=" + snapshot.Points.Count
                + " hostile=" + snapshot.HostileCount
                + " manhunter=" + snapshot.ManhunterCount
                + " snapshotTick=" + snapshot.BuiltTick
                + " cacheAge=" + snapshotAge
                + " threatNeed=" + SafeZoneRules.HasThreatNeed(snapshot.Points.Count));
            List<string> globalNames = SafeZoneStore.CopyEffectiveNames();
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            int eligible = 0;
            int assigned = 0;
            int skipped = 0;
            int ineligible = 0;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn? pawn = pawns[i];
                if (pawn == null || pawn.Map != map || !IsEligiblePawn(pawn, map))
                {
                    ineligible++;
                    if (pawn != null)
                    {
                        LogSkip(pawn, trigger, "ineligible", null);
                    }
                    continue;
                }
                eligible++;
                InternalResult? result = EvaluateForMap(pawn, map, snapshot,
                    globalNames, component);
                if (result == null)
                {
                    skipped++;
                    LogSkip(pawn, trigger, "no_evaluation", null);
                    continue;
                }
                if (!ShouldApply(result, false))
                {
                    skipped++;
                    LogSkip(pawn, trigger, SkipReason(result, false), result);
                    continue;
                }
                if (ApplyResult(pawn, result))
                {
                    assigned++;
                    LogAssign(pawn, trigger, result);
                }
                else
                {
                    skipped++;
                    LogSkip(pawn, trigger, "same_area", result);
                }
            }
            LogMessage("trigger=" + trigger + " map=" + map.uniqueID
                + " summary pawns=" + pawns.Count + " eligible=" + eligible
                + " assigned=" + assigned + " skipped=" + skipped
                + " ineligible=" + ineligible + " threats=" + snapshot.Points.Count
                + " hostile=" + snapshot.HostileCount
                + " manhunter=" + snapshot.ManhunterCount
                + " snapshotTick=" + snapshot.BuiltTick
                + " cacheAge=" + snapshotAge
                + " threatNeed=" + SafeZoneRules.HasThreatNeed(snapshot.Points.Count));
        }

        private static InternalResult? EvaluateInternal(Pawn? pawn, bool force)
        {
            if (pawn == null)
            {
                return null;
            }
            InternalResult result = new InternalResult();
            Map? map = pawn.Map;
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
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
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
            SafeZoneMode mode = entry != null ? entry.safeZoneMode : SafeZoneMode.Inherit;
            List<string> names = SafeZoneRules.EffectiveNames(mode, entry?.safeZoneKeys,
                globalNames);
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
            float danger = SafeZoneRules.DangerScore(dangerLoad);
            float temperature = TemperatureScore(pawn, map, cells);
            float environment = EnvironmentScore(map, cells);
            float distance = SafeZoneRules.DistanceScore(
                DistanceToArea(pawn.Position, area, cells));
            SafeZoneRuleContext context = new SafeZoneRuleContext
            {
                Key = candidate.Key,
                AreaLabel = area.Label ?? "",
                Danger = danger,
                Temperature = temperature,
                Environment = environment,
                Distance = distance,
                BaseScore = SafeZoneRules.WeightedScore(danger, temperature, environment,
                    distance, weights)
            };
            float bonus = SafeZoneApi.InvokeRules(pawn, context);
            return new SafeZoneCandidate
            {
                Key = candidate.Key,
                Danger = danger,
                Temperature = temperature,
                Environment = environment,
                Distance = distance,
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
            string oldKey = result.Public.CurrentKey;
            pawn.playerSettings.AreaRestrictionInPawnCurrentMap = result.SelectedArea;
            result.Public.Applied = true;
            result.Public.Decision.Changed = true;
            SafeZoneApi.RaiseChanged(new SafeZoneChangedEventArgs
            {
                Pawn = pawn,
                Map = pawn.Map,
                OldKey = oldKey,
                NewKey = result.Public.Decision.Key,
                Score = result.Public.Decision.Score,
                Fallback = result.Public.Decision.Fallback
            });
            return true;
        }

        private static bool IsEligiblePawn(Pawn pawn, Map map)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || pawn.Map != map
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
            return SafeZoneRules.CanAutoAssign(
                pawn.IsFreeColonist,
                pawn.IsPrisoner,
                pawn.Drafted,
                pawn.InMentalState,
                pawn.Spawned,
                pawn.Map != null,
                worldPawn);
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

        private static MapThreatSnapshot GetThreatSnapshot(Map map, bool force)
        {
            MapThreatSnapshot? found;
            MapThreatSnapshot snapshot;
            if (threatSnapshots.TryGetValue(map, out found))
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
