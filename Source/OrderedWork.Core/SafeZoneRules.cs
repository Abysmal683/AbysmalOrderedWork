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

    /// <summary>S46: per-pawn override of the global safe-zone default.</summary>
    public enum SafeZoneEnabledOverride
    {
        Inherit = 0,
        On = 1,
        Off = 2
    }

    /// <summary>Policy used when no candidate reaches the safe threshold.</summary>
    public enum SafeZoneFallbackPolicy
    {
        BestScore = 0,
        KeepCurrent = 1
    }

    /// <summary>What a calm restore should apply for a remembered previous restriction.</summary>
    public enum SafeZoneRestoreTarget
    {
        Area = 0,
        Unrestricted = 1,
        MissingArea = 2
    }

    /// <summary>Legacy schema 1/2 safe-zone entry (Key holds the old definition key). Read only for migration.</summary>
    public sealed class SafeZoneEntry
    {
        public string Key { get; set; } = "";
        public bool Enabled { get; set; } = true;
    }

    /// <summary>Legacy schema 2 safe-zone list stored for one map name. Read only for migration.</summary>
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
        NoSpace = 2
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
        public const int DefaultComfort = 15;

        public int Danger { get; set; } = DefaultDanger;
        public int Temperature { get; set; } = DefaultTemperature;
        public int Environment { get; set; } = DefaultEnvironment;
        public int Distance { get; set; } = DefaultDistance;
        public int Comfort { get; set; } = DefaultComfort;

        public static SafeZoneWeights Default => new SafeZoneWeights();

        public static SafeZoneWeights Clamped(int danger, int temperature, int environment,
            int distance, int comfort = DefaultComfort)
        {
            return new SafeZoneWeights
            {
                Danger = Clamp(danger),
                Temperature = Clamp(temperature),
                Environment = Clamp(environment),
                Distance = Clamp(distance),
                Comfort = Clamp(comfort)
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
            return Clamped(Danger, Temperature, Environment, Distance, Comfort);
        }

        public int BaseTotal => Clamp(Danger) + Clamp(Temperature) + Clamp(Environment)
            + Clamp(Distance);

        public int Total => BaseTotal + Clamp(Comfort);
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
        public float Comfort { get; set; } = 1f;
        public float Food { get; set; }
        public bool EnemyInside { get; set; }
        public float ExternalBonus { get; set; }
    }

    /// <summary>R39: pure description of one loaded map for source-map selection.</summary>
    public sealed class SafeZoneSourceMap
    {
        public int UniqueId { get; set; }
        public bool IsPlayerHome { get; set; }
        public bool IsSettlement { get; set; }
        public bool Available { get; set; } = true;
    }

    /// <summary>R40: one map-local zone name before cross-map aggregation.</summary>
    public sealed class SafeZoneZoneSource
    {
        public string Name { get; set; } = "";
        public string Label { get; set; } = "";
        public string MapLabel { get; set; } = "";
    }

    /// <summary>R40: one unique zone name aggregated across all maps.</summary>
    public sealed class SafeZoneZoneName
    {
        public string Name { get; set; } = "";
        public string Label { get; set; } = "";
        public List<string> MapLabels { get; set; } = new List<string>();
    }

    /// <summary>R39: where safe-zone list/enable edits are written in the Zone Manager.</summary>
    public enum SafeZoneEditScope
    {
        InheritedReadOnly = 0,
        GlobalDefault = 1,
        MapOverride = 2
    }

    /// <summary>R43 S62: two visual states of the unified scope/source control.</summary>
    public enum SafeZoneScopeControlState
    {
        Unavailable = 0,
        Inherits = 1,
        Override = 2
    }

    /// <summary>R43 S62/R44 S64: entries offered by the scope picker dialog.</summary>
    public enum SafeZoneScopeMenuEntryKind
    {
        ToggleOverride = 0,
        SelectSourceMap = 1,
        ResetAllOverrides = 2,
        ResetAllPawnOverrides = 3,
        ResetAllMapOverrides = 4,
        ResetPawnOverridesOnMap = 5,
        ResetPawnMapOverride = 6
    }

    /// <summary>R43 S62/R44 S64: one deterministic entry in the scope picker.</summary>
    public sealed class SafeZoneScopeMenuEntry
    {
        public SafeZoneScopeMenuEntryKind Kind { get; set; }
        public int MapUniqueId { get; set; } = -1;
        public bool Enabled { get; set; }
        public bool Selected { get; set; }
    }

    /// <summary>R39/R46: pure clipboard list override for one pawn+map snapshot.</summary>
    public sealed class SafeZoneClipboardList
    {
        public int MapUniqueId { get; set; }
        public List<string> Names { get; set; } = new List<string>();
        public SafeZoneEnabledOverride EnabledOverride { get; set; } =
            SafeZoneEnabledOverride.Inherit;
    }

    /// <summary>R46 S70 / R47 S76: how a pawn's normal zone resolves on one map.</summary>
    public enum NormalZoneResolutionKind
    {
        None = 0,
        Shared = 1,
        Override = 2
    }

    /// <summary>
    /// R46 S70 / R47 S76: pure effective normal-zone resolution for one pawn+map.
    /// An unlinked map's explicit per-map override wins (including explicit
    /// Unrestricted); a linked map inherits the pawn's shared normal-zone
    /// assignment by area name (an explicit shared Unrestricted included). None
    /// means no saved binding applies and the caller should leave any live
    /// vanilla restriction alone.
    /// </summary>
    public sealed class NormalZoneResolution
    {
        public NormalZoneResolutionKind Kind { get; init; }
        public ZoneBinding? Binding { get; init; }

        public bool HasResolution => Kind != NormalZoneResolutionKind.None;
        public bool IsOverride => Kind == NormalZoneResolutionKind.Override;
        public bool IsShared => Kind == NormalZoneResolutionKind.Shared;
        public bool Unrestricted => Binding == null || Binding.Unrestricted;
    }

    /// <summary>R47 S76: pure result of migrating legacy per-map bindings to the linked model.</summary>
    public sealed class NormalZoneMigrationResult
    {
        public bool HasShared { get; init; }
        public bool SharedUnrestricted { get; init; }
        public string SharedAreaName { get; init; } = "";
        public List<ZoneBinding> Overrides { get; init; } = new List<ZoneBinding>();
    }

    /// <summary>R39 / R47 S76: pure snapshot of one pawn's complete zone configuration.</summary>
    public sealed class PawnZoneClipboardSnapshot
    {
        public string SourceLabel { get; set; } = "";
        public bool HasSharedNormalZone { get; set; }
        public bool SharedNormalZoneUnrestricted { get; set; }
        public string SharedNormalZoneArea { get; set; } = "";
        public List<ZoneBinding> Bindings { get; set; } = new List<ZoneBinding>();
        public List<SafeZoneClipboardList> SafeLists { get; set; } =
            new List<SafeZoneClipboardList>();
        public SafeZoneEnabledOverride EnabledOverride { get; set; } =
            SafeZoneEnabledOverride.Inherit;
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
        public const string HomeName = "Home";
        public const int UnsetMapUniqueId = -1;

        public static bool IsHomeKey(string? key)
        {
            return string.Equals((key ?? "").Trim(), HomeKey,
                StringComparison.OrdinalIgnoreCase);
        }

        public static bool NameEquals(string? left, string? right)
        {
            string a = (left ?? "").Trim();
            string b = (right ?? "").Trim();
            return a.Length > 0 && b.Length > 0
                && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// S27: a safe-zone name matches a map area by trimmed case-insensitive
        /// label; the reserved Home name/key also matches the map's Home area.
        /// </summary>
        public static bool MatchesAreaName(string? name, string? areaLabel, bool isHomeArea)
        {
            string trimmed = (name ?? "").Trim();
            if (trimmed.Length == 0)
            {
                return false;
            }
            if (NameEquals(trimmed, areaLabel))
            {
                return true;
            }
            return isHomeArea && IsHomeKey(trimmed);
        }

        public static List<string> DefaultNames()
        {
            return new List<string> { HomeName };
        }

        /// <summary>
        /// Normalizes global safe-zone names: trimmed, deduped case-insensitively,
        /// max five, first casing/order kept; Home aliases canonicalize to Home.
        /// </summary>
        public static List<string> NormalizeNames(IEnumerable<string>? names)
        {
            List<string> result = new List<string>();
            if (names == null)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string? raw in names)
            {
                if (result.Count >= MaxZones)
                {
                    break;
                }
                string name = (raw ?? "").Trim();
                if (name.Length == 0)
                {
                    continue;
                }
                if (IsHomeKey(name))
                {
                    name = HomeName;
                }
                if (!seen.Add(name))
                {
                    continue;
                }
                result.Add(name);
            }
            return result;
        }

        /// <summary>
        /// Effective global list: a null stored list means unset and resolves to
        /// the default [Home]; an explicit empty list stays empty.
        /// </summary>
        public static List<string> EffectiveNames(IEnumerable<string>? storedNames)
        {
            return storedNames == null
                ? DefaultNames()
                : NormalizeNames(storedNames);
        }

        public static List<string> EffectiveNames(SafeZoneMode mode,
            IEnumerable<string>? ownNames, IEnumerable<string>? globalNames)
        {
            return mode == SafeZoneMode.Own
                ? NormalizeNames(ownNames)
                : EffectiveNames(globalNames);
        }

        /// <summary>
        /// R39 / R47 S73 linked maps: effective map-level names. A present map
        /// override (unlinked map) wins (an explicit empty list stays empty); a
        /// linked map (no override) uses the shared global default (unset = [Home]).
        /// No map is special and no source map exists.
        /// </summary>
        public static List<string> MapEffectiveNames(bool hasMapOverride,
            IEnumerable<string>? mapOverrideNames, IEnumerable<string>? globalNames)
        {
            return UseMapOverride(hasMapOverride)
                ? NormalizeNames(mapOverrideNames)
                : EffectiveNames(globalNames);
        }

        /// <summary>
        /// R47 S73: the map override applies whenever the map has one; every map
        /// can be unlinked and linked maps use the shared config.
        /// </summary>
        public static bool UseMapOverride(bool hasMapOverride)
        {
            return hasMapOverride;
        }

        /// <summary>
        /// R47 S73 linked maps scope: editing an unlinked map (active map override)
        /// writes its isolated block; a linked map (no override) edits the shared
        /// global default for every linked map. Any map can be unlinked.
        /// </summary>
        public static SafeZoneEditScope ResolveEditScope(bool isUniqueMap,
            bool isSourceMap = false)
        {
            return isUniqueMap ? SafeZoneEditScope.MapOverride
                : SafeZoneEditScope.GlobalDefault;
        }

        /// <summary>
        /// R47 S73: the enable-safe-zones switch follows the same scope as list
        /// edits: a linked map edits the shared global default; an unlinked map
        /// edits its isolated enabled default.
        /// </summary>
        public static SafeZoneEditScope ResolveEnabledSwitchScope(bool isUniqueMap,
            bool isSourceMap = false)
        {
            return ResolveEditScope(isUniqueMap, isSourceMap);
        }

        /// <summary>
        /// R39/R40 S59: follow-map-view toggle. Only moves the game view when the
        /// toggle is on, a valid panel map is selected and it is not already the
        /// current map; off or no panel map never moves the view.
        /// </summary>
        public static bool ShouldFollowMapView(bool followEnabled,
            int currentMapUniqueId, int selectedMapUniqueId, bool hasSelectedMap)
        {
            return followEnabled && hasSelectedMap && selectedMapUniqueId >= 0
                && currentMapUniqueId != selectedMapUniqueId;
        }

        /// <summary>
        /// R47 S73: any concrete map can link/unlink its own override; there is no
        /// special source map restriction.
        /// </summary>
        public static bool CanToggleMapOverride(bool hasMap, bool isSourceMap = false)
        {
            return hasMap;
        }

        /// <summary>
        /// R43 S62 / R47 S73: unified link/override control state. A map with an
        /// active override (unlinked) shows the own/override state; a linked map
        /// shows the shared/inherits state; no map is unavailable.
        /// </summary>
        public static SafeZoneScopeControlState ResolveScopeControlState(bool hasMap,
            bool hasMapOverride, bool isSourceMap = false)
        {
            if (!hasMap)
            {
                return SafeZoneScopeControlState.Unavailable;
            }
            return UseMapOverride(hasMapOverride)
                ? SafeZoneScopeControlState.Override
                : SafeZoneScopeControlState.Inherits;
        }

        /// <summary>
        /// R43 S62: label text for the unified control. Inheriting shows the shared
        /// label; override shows the own/override label.
        /// </summary>
        public static string ScopeControlLabel(SafeZoneScopeControlState state,
            string? sharedLabel, string? overrideLabel, string? unavailableLabel)
        {
            switch (state)
            {
                case SafeZoneScopeControlState.Override:
                    return (overrideLabel ?? "").Trim();
                case SafeZoneScopeControlState.Inherits:
                    return (sharedLabel ?? "").Trim();
                default:
                    return (unavailableLabel ?? "").Trim();
            }
        }

        /// <summary>R47 S73: source-map heir options are retired; there is no source map.</summary>
        public static bool ShouldShowSourceMapOptions(SafeZoneScopeControlState state)
        {
            return false;
        }

        /// <summary>
        /// R43 S62/R44 S64/R47 S73: deterministic scope picker entries: override
        /// link toggle and the two-phase reset actions (all overrides, pawns only,
        /// maps only, optionally pawn overrides on this map). Source-map heir
        /// choices were removed with the linked maps model; the legacy sourceMaps
        /// and resolvedSourceMapUniqueId parameters are kept only so the UI keeps
        /// compiling until its linked-maps update.
        /// </summary>
        public static List<SafeZoneScopeMenuEntry> BuildScopeMenuEntries(
            SafeZoneScopeControlState state, bool canToggleOverride,
            bool hasAnyMapOverrides, bool hasAnyPawnOverrides,
            IEnumerable<SafeZoneSourceMap>? sourceMaps,
            int resolvedSourceMapUniqueId, bool includeMapPawnReset = false,
            bool hasMapPawnOverrides = false)
        {
            List<SafeZoneScopeMenuEntry> result = new List<SafeZoneScopeMenuEntry>
            {
                new SafeZoneScopeMenuEntry
                {
                    Kind = SafeZoneScopeMenuEntryKind.ToggleOverride,
                    Enabled = canToggleOverride,
                    Selected = state == SafeZoneScopeControlState.Override
                }
            };
            result.Add(new SafeZoneScopeMenuEntry
            {
                Kind = SafeZoneScopeMenuEntryKind.ResetAllOverrides,
                Enabled = hasAnyMapOverrides || hasAnyPawnOverrides
            });
            result.Add(new SafeZoneScopeMenuEntry
            {
                Kind = SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides,
                Enabled = hasAnyPawnOverrides
            });
            if (includeMapPawnReset)
            {
                result.Add(new SafeZoneScopeMenuEntry
                {
                    Kind = SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap,
                    Enabled = hasMapPawnOverrides
                });
            }
            result.Add(new SafeZoneScopeMenuEntry
            {
                Kind = SafeZoneScopeMenuEntryKind.ResetAllMapOverrides,
                Enabled = hasAnyMapOverrides
            });
            return result;
        }

        /// <summary>
        /// R46 S70: deterministic scope picker entries for one pawn+map: the
        /// Inherit/Own toggle (enabling copies the effective map list and
        /// enabled state into a pawn override) and resetting all of this pawn's
        /// overrides on the map (safe-zone list/enable and normal zone).
        /// </summary>
        public static List<SafeZoneScopeMenuEntry> BuildPawnScopeMenuEntries(
            bool hasMap, bool hasPawnMapOverride, bool hasAnyPawnOverrideOnMap)
        {
            return new List<SafeZoneScopeMenuEntry>
            {
                new SafeZoneScopeMenuEntry
                {
                    Kind = SafeZoneScopeMenuEntryKind.ToggleOverride,
                    Enabled = hasMap,
                    Selected = hasMap && hasPawnMapOverride
                },
                new SafeZoneScopeMenuEntry
                {
                    Kind = SafeZoneScopeMenuEntryKind.ResetPawnMapOverride,
                    Enabled = hasMap && hasAnyPawnOverrideOnMap
                }
            };
        }

        /// <summary>
        /// R41 S52: primary line of a safe-zone candidate row: the trimmed zone
        /// label, falling back to the stored name.
        /// </summary>
        public static string CandidateRowLabel(string? label, string? name)
        {
            string trimmed = (label ?? "").Trim();
            return trimmed.Length > 0 ? trimmed : (name ?? "").Trim();
        }

        /// <summary>
        /// R41 S52: secondary line of a candidate row: every map label that
        /// contains the zone, deduped in order and comma-separated.
        /// </summary>
        public static string CandidateMapsDetail(IEnumerable<string>? mapLabels)
        {
            return string.Join(", ", DistinctLabels(mapLabels));
        }

        /// <summary>
        /// R41 S52: candidate tooltip map list wrapped into rows of at most
        /// <paramref name="perRow"/> labels so many maps stay readable.
        /// </summary>
        public static string CandidateMapsTooltip(IEnumerable<string>? mapLabels,
            int perRow = 3)
        {
            List<string> labels = DistinctLabels(mapLabels);
            if (labels.Count == 0)
            {
                return "";
            }
            int width = perRow > 0 ? perRow : 1;
            List<string> rows = new List<string>();
            for (int i = 0; i < labels.Count; i += width)
            {
                rows.Add(string.Join(", ",
                    labels.GetRange(i, Math.Min(width, labels.Count - i))));
            }
            return string.Join("\n", rows);
        }

        /// <summary>
        /// R41 S52: complete tooltip for a candidate row: zone name, maps heading
        /// and every map label wrapped into readable rows.
        /// </summary>
        public static string CandidateTooltip(string? label, string? name,
            string? mapsHeading, IEnumerable<string>? mapLabels, int perRow = 3)
        {
            string title = CandidateRowLabel(label, name);
            string maps = CandidateMapsTooltip(mapLabels, perRow);
            if (maps.Length == 0)
            {
                return title;
            }
            string heading = (mapsHeading ?? "").Trim();
            return heading.Length == 0
                ? title + "\n" + maps
                : title + "\n" + heading + "\n" + maps;
        }

        /// <summary>
        /// R41 S52: picker search matches the zone label, stored name or any map
        /// label containing the zone.
        /// </summary>
        public static bool CandidateMatchesSearch(string? term, string? label,
            string? name, IEnumerable<string>? mapLabels)
        {
            string query = (term ?? "").Trim();
            if (query.Length == 0)
            {
                return true;
            }
            if ((label ?? "").Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if ((name ?? "").Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (mapLabels != null)
            {
                foreach (string? map in mapLabels)
                {
                    if ((map ?? "").Contains(query,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static List<string> DistinctLabels(IEnumerable<string>? labels)
        {
            List<string> result = new List<string>();
            if (labels == null)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string? raw in labels)
            {
                string trimmed = (raw ?? "").Trim();
                if (trimmed.Length == 0 || !seen.Add(trimmed))
                {
                    continue;
                }
                result.Add(trimmed);
            }
            return result;
        }

        public static List<SafeZoneZoneName> AggregateZoneNames(
            IEnumerable<SafeZoneZoneSource>? sources,
            IEnumerable<string>? presentNames = null)
        {
            List<SafeZoneZoneName> result = new List<SafeZoneZoneName>();
            if (sources == null)
            {
                return result;
            }
            List<string> present = NormalizeNames(presentNames);
            Dictionary<string, int> byName =
                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (SafeZoneZoneSource? source in sources)
            {
                if (source == null)
                {
                    continue;
                }
                string name = (source.Name ?? "").Trim();
                if (name.Length == 0)
                {
                    continue;
                }
                if (IsHomeKey(name))
                {
                    name = HomeName;
                }
                if (ContainsName(present, name))
                {
                    continue;
                }
                string label = (source.Label ?? "").Trim();
                string mapLabel = (source.MapLabel ?? "").Trim();
                if (byName.TryGetValue(name, out int index))
                {
                    SafeZoneZoneName existing = result[index];
                    if (existing.Label.Length == 0 && label.Length > 0)
                    {
                        existing.Label = label;
                    }
                    if (mapLabel.Length > 0 && !ContainsName(existing.MapLabels, mapLabel))
                    {
                        existing.MapLabels.Add(mapLabel);
                    }
                    continue;
                }
                SafeZoneZoneName entry = new SafeZoneZoneName
                {
                    Name = name,
                    Label = label.Length > 0 ? label : name
                };
                if (mapLabel.Length > 0)
                {
                    entry.MapLabels.Add(mapLabel);
                }
                byName[name] = result.Count;
                result.Add(entry);
            }
            return result;
        }

        /// <summary>
        /// R39 layered names: pawn-map Own ?? legacy pawn-wide Own fallback ??
        /// present map override ?? global default.
        /// </summary>
        public static List<string> EffectiveNames(bool hasPawnMapOwn,
            IEnumerable<string>? pawnMapNames, bool legacyOwn,
            IEnumerable<string>? legacyOwnNames, bool hasMapOverride,
            IEnumerable<string>? mapOverrideNames, IEnumerable<string>? globalNames)
        {
            if (hasPawnMapOwn)
            {
                return NormalizeNames(pawnMapNames);
            }
            if (legacyOwn)
            {
                return NormalizeNames(legacyOwnNames);
            }
            return MapEffectiveNames(hasMapOverride, mapOverrideNames, globalNames);
        }

        /// <summary>
        /// R46 S68/S69 / R47 S73: effective enabled for one pawn on one map. A
        /// per-pawn per-map override entry wins (Inherit falls back to the
        /// effective map enabled); only when no per-map entry exists does the
        /// legacy pawn-wide enable override apply. A linked map uses the shared
        /// global default; an unlinked map with an override uses its own.
        /// </summary>
        public static bool EffectivePawnEnabled(bool globalDefault,
            bool hasMapOverride, bool mapEnabledDefault, bool hasPawnMapOverride,
            SafeZoneEnabledOverride pawnMapEnabledOverride,
            SafeZoneEnabledOverride legacyPawnEnabledOverride)
        {
            bool inheritedMapEnabled = IsEnabled(globalDefault, hasMapOverride,
                mapEnabledDefault, SafeZoneEnabledOverride.Inherit);
            SafeZoneEnabledOverride active = hasPawnMapOverride
                ? NormalizeEnabledOverride(pawnMapEnabledOverride)
                : NormalizeEnabledOverride(legacyPawnEnabledOverride);
            if (active == SafeZoneEnabledOverride.Inherit)
            {
                return inheritedMapEnabled;
            }
            return IsEnabled(inheritedMapEnabled, active);
        }

        /// <summary>R46: explicit per-map enable override copied from an effective map state.</summary>
        public static SafeZoneEnabledOverride EnabledOverrideFor(bool effectiveEnabled)
        {
            return effectiveEnabled
                ? SafeZoneEnabledOverride.On
                : SafeZoneEnabledOverride.Off;
        }

        /// <summary>
        /// R46 migration: resolves the enabled override a loaded map entry gets
        /// from legacy pawn-wide data without overwriting an explicit per-map value.
        /// </summary>
        public static SafeZoneEnabledOverride ResolveLegacyPawnEnabledOverride(
            bool hasMapEntry, SafeZoneEnabledOverride mapEntryEnabled,
            SafeZoneEnabledOverride legacyPawnEnabled)
        {
            SafeZoneEnabledOverride existing = NormalizeEnabledOverride(mapEntryEnabled);
            if (hasMapEntry && existing != SafeZoneEnabledOverride.Inherit)
            {
                return existing;
            }
            SafeZoneEnabledOverride legacy = NormalizeEnabledOverride(legacyPawnEnabled);
            return legacy != SafeZoneEnabledOverride.Inherit ? legacy : existing;
        }

        /// <summary>R46 migration: legacy pawn-wide enable migrates into loaded map entries that need it.</summary>
        public static bool ShouldMigrateLegacyPawnEnabled(
            SafeZoneEnabledOverride legacyPawnEnabled, bool hasMapEntry,
            SafeZoneEnabledOverride mapEntryEnabled)
        {
            SafeZoneEnabledOverride legacy = NormalizeEnabledOverride(legacyPawnEnabled);
            if (legacy == SafeZoneEnabledOverride.Inherit)
            {
                return false;
            }
            return !hasMapEntry
                || NormalizeEnabledOverride(mapEntryEnabled) == SafeZoneEnabledOverride.Inherit;
        }

        /// <summary>
        /// R47 S76: pure normal-zone resolution for one pawn+map under the linked
        /// maps model. An unlinked map's per-map override wins (including explicit
        /// Unrestricted); a linked map inherits the pawn's shared assignment by
        /// area name (explicit shared Unrestricted included). No shared binding and
        /// no override resolves to None so live vanilla restrictions remain.
        /// </summary>
        public static NormalZoneResolution ResolveNormalZone(
            bool hasShared, bool sharedUnrestricted, string? sharedAreaName,
            IReadOnlyList<ZoneBinding>? overrides, int mapUniqueId)
        {
            if (mapUniqueId < 0)
            {
                return new NormalZoneResolution
                {
                    Kind = NormalZoneResolutionKind.None
                };
            }
            ZoneBinding? overrideBinding = ZonePolicyRules.FindBinding(overrides,
                mapUniqueId);
            if (overrideBinding != null)
            {
                return new NormalZoneResolution
                {
                    Kind = NormalZoneResolutionKind.Override,
                    Binding = CopyZoneBinding(overrideBinding, mapUniqueId)
                };
            }
            if (!hasShared)
            {
                return new NormalZoneResolution
                {
                    Kind = NormalZoneResolutionKind.None
                };
            }
            if (sharedUnrestricted)
            {
                return new NormalZoneResolution
                {
                    Kind = NormalZoneResolutionKind.Shared,
                    Binding = new ZoneBinding
                    {
                        MapUniqueId = mapUniqueId,
                        Unrestricted = true
                    }
                };
            }
            string name = NormalizeSharedAreaName(sharedAreaName);
            if (name.Length == 0)
            {
                return new NormalZoneResolution
                {
                    Kind = NormalZoneResolutionKind.None
                };
            }
            return new NormalZoneResolution
            {
                Kind = NormalZoneResolutionKind.Shared,
                Binding = new ZoneBinding
                {
                    MapUniqueId = mapUniqueId,
                    AreaId = 0,
                    AreaUniqueId = "",
                    AreaLabel = name,
                    ZoneKey = name,
                    Unrestricted = false
                }
            };
        }

        /// <summary>R47 S76: trims a shared normal-zone area name (Home key canonicalizes).</summary>
        public static string NormalizeSharedAreaName(string? areaName)
        {
            string trimmed = (areaName ?? "").Trim();
            if (trimmed.Length == 0)
            {
                return "";
            }
            return IsHomeKey(trimmed) ? HomeName : trimmed;
        }

        public static string NormalZoneAreaName(ZoneBinding? binding)
        {
            if (binding == null)
            {
                return "";
            }
            string key = (binding.ZoneKey ?? "").Trim();
            if (key.Length > 0)
            {
                return key;
            }
            return (binding.AreaLabel ?? "").Trim();
        }

        private static ZoneBinding CopyZoneBinding(ZoneBinding binding, int mapUniqueId)
        {
            return new ZoneBinding
            {
                MapUniqueId = mapUniqueId,
                AreaId = binding.Unrestricted ? 0 : binding.AreaId,
                AreaUniqueId = binding.Unrestricted ? "" : (binding.AreaUniqueId ?? ""),
                AreaLabel = binding.Unrestricted ? "" : (binding.AreaLabel ?? ""),
                Unrestricted = binding.Unrestricted,
                ZoneKey = binding.Unrestricted ? "" : (binding.ZoneKey ?? "")
            };
        }

        /// <summary>
        /// R47 S76: creates the per-map override base used when unlinking a map for
        /// a pawn: copies the inherited effective assignment (by area name or
        /// explicit Unrestricted); without a shared binding the base is explicit
        /// none (Unrestricted).
        /// </summary>
        public static ZoneBinding? CreateNormalZoneOverrideFromInherited(
            bool hasShared, bool sharedUnrestricted, string? sharedAreaName,
            int mapUniqueId)
        {
            if (mapUniqueId < 0)
            {
                return null;
            }
            if (!hasShared || sharedUnrestricted)
            {
                return new ZoneBinding { MapUniqueId = mapUniqueId, Unrestricted = true };
            }
            string name = NormalizeSharedAreaName(sharedAreaName);
            if (name.Length == 0)
            {
                return new ZoneBinding { MapUniqueId = mapUniqueId, Unrestricted = true };
            }
            return new ZoneBinding
            {
                MapUniqueId = mapUniqueId,
                AreaLabel = name,
                ZoneKey = name
            };
        }

        /// <summary>R47 S76: upserts one map's normal-zone override (unrestricted or area name).</summary>
        public static List<ZoneBinding> UpsertNormalZoneOverride(
            IEnumerable<ZoneBinding>? overrides, int mapUniqueId, bool unrestricted,
            string? areaName)
        {
            if (unrestricted)
            {
                return ZonePolicyRules.UpsertBinding(overrides, mapUniqueId,
                    ZoneTarget.UnrestrictedTarget);
            }
            string name = NormalizeSharedAreaName(areaName);
            if (name.Length == 0)
            {
                return ZonePolicyRules.UpsertBinding(overrides, mapUniqueId,
                    ZoneTarget.UnrestrictedTarget);
            }
            return ZonePolicyRules.UpsertBinding(overrides, mapUniqueId,
                ZoneTarget.ForArea(0, "", name, name));
        }

        /// <summary>R47 S76: removes one map's normal-zone override (relink).</summary>
        public static List<ZoneBinding> RemoveNormalZoneOverride(
            IEnumerable<ZoneBinding>? overrides, int mapUniqueId)
        {
            List<ZoneBinding> result = new List<ZoneBinding>();
            if (overrides == null)
            {
                return result;
            }
            foreach (ZoneBinding? binding in overrides)
            {
                if (binding == null)
                {
                    continue;
                }
                if (mapUniqueId >= 0 && binding.MapUniqueId == mapUniqueId)
                {
                    continue;
                }
                result.Add(CopyZoneBinding(binding, binding.MapUniqueId));
            }
            return result;
        }

        /// <summary>R47 S76: removes every per-map normal-zone override (relink all maps).</summary>
        public static List<ZoneBinding> RemoveAllNormalZoneOverrides(
            IEnumerable<ZoneBinding>? overrides)
        {
            return new List<ZoneBinding>();
        }

        public static bool HasNormalZoneOverrides(IEnumerable<ZoneBinding>? overrides)
        {
            if (overrides == null)
            {
                return false;
            }
            foreach (ZoneBinding? binding in overrides)
            {
                if (binding != null && binding.MapUniqueId >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasNormalZoneOverrideForMap(IEnumerable<ZoneBinding>? overrides,
            int mapUniqueId)
        {
            if (overrides == null || mapUniqueId < 0)
            {
                return false;
            }
            foreach (ZoneBinding? binding in overrides)
            {
                if (binding != null && binding.MapUniqueId == mapUniqueId)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// R47 S76 migration: legacy per-map normal-zone bindings become one shared
        /// binding plus explicit per-map overrides. The shared binding is derived
        /// from the previous principal/source map binding when present, otherwise
        /// from the first binding (preferring loaded maps); overrides equal to the
        /// shared binding are dropped, differing ones stay as explicit overrides.
        /// </summary>
        public static NormalZoneMigrationResult MigrateNormalZoneBindings(
            IEnumerable<ZoneBinding>? bindings, int legacyPrincipalMapUniqueId,
            IEnumerable<int>? availableMapIds = null)
        {
            List<ZoneBinding> legacy = new List<ZoneBinding>();
            if (bindings != null)
            {
                foreach (ZoneBinding? binding in bindings)
                {
                    if (binding != null && binding.MapUniqueId >= 0)
                    {
                        legacy.Add(CopyZoneBinding(binding, binding.MapUniqueId));
                    }
                }
            }
            if (legacy.Count == 0)
            {
                return new NormalZoneMigrationResult();
            }
            HashSet<int> available = new HashSet<int>();
            if (availableMapIds != null)
            {
                foreach (int mapId in availableMapIds)
                {
                    if (mapId >= 0)
                    {
                        available.Add(mapId);
                    }
                }
            }
            ZoneBinding? source = null;
            if (legacyPrincipalMapUniqueId >= 0)
            {
                for (int i = 0; i < legacy.Count; i++)
                {
                    if (legacy[i].MapUniqueId == legacyPrincipalMapUniqueId)
                    {
                        source = legacy[i];
                        break;
                    }
                }
            }
            if (source == null && available.Count > 0)
            {
                for (int i = 0; i < legacy.Count; i++)
                {
                    if (available.Contains(legacy[i].MapUniqueId))
                    {
                        source = legacy[i];
                        break;
                    }
                }
            }
            if (source == null)
            {
                source = legacy[0];
            }
            bool sharedUnrestricted = source.Unrestricted;
            string sharedName = sharedUnrestricted ? "" : NormalZoneAreaName(source);
            if (!sharedUnrestricted && sharedName.Length == 0)
            {
                return new NormalZoneMigrationResult
                {
                    HasShared = false,
                    Overrides = legacy
                };
            }
            List<ZoneBinding> overrides = new List<ZoneBinding>();
            for (int i = 0; i < legacy.Count; i++)
            {
                ZoneBinding binding = legacy[i];
                bool equalsShared = sharedUnrestricted
                    ? binding.Unrestricted
                    : !binding.Unrestricted
                        && NameEquals(NormalZoneAreaName(binding), sharedName);
                if (equalsShared)
                {
                    continue;
                }
                overrides.Add(CopyZoneBinding(binding, binding.MapUniqueId));
            }
            return new NormalZoneMigrationResult
            {
                HasShared = true,
                SharedUnrestricted = sharedUnrestricted,
                SharedAreaName = sharedName,
                Overrides = overrides
            };
        }

        /// <summary>
        /// R39: copies the inherited effective list into a new override block.
        /// An unset inherited list resolves to the default [Home]; explicit empty
        /// stays empty.
        /// </summary>
        public static List<string> CopyNamesForOverride(
            IEnumerable<string>? inheritedEffectiveNames)
        {
            return inheritedEffectiveNames == null
                ? DefaultNames()
                : NormalizeNames(inheritedEffectiveNames);
        }

        /// <summary>
        /// R39: legacy pawn-wide Own names migrate only when that map has no
        /// per-map list yet, and remain a fallback elsewhere.
        /// </summary>
        public static bool ShouldMigrateLegacyPawnList(bool legacyOwn,
            bool hasMapList)
        {
            return legacyOwn && !hasMapList;
        }

        /// <summary>
        /// S34: per-save safe-zone names. An initialized save always uses its own
        /// stored list (including explicit empty), so legacy global names never
        /// leak again; an older save without per-save data migrates the legacy
        /// global stored list once (absent legacy = default Home).
        /// </summary>
        public static List<string> ResolveSavedNames(bool saveInitialized,
            IEnumerable<string>? saveNames, IEnumerable<string>? legacyStoredNames)
        {
            if (saveInitialized)
            {
                return EffectiveNames(saveNames);
            }
            return legacyStoredNames == null
                ? DefaultNames()
                : NormalizeNames(legacyStoredNames);
        }

        public static bool ContainsName(IEnumerable<string>? names, string? name)
        {
            string trimmed = (name ?? "").Trim();
            if (trimmed.Length == 0 || names == null)
            {
                return false;
            }
            if (IsHomeKey(trimmed))
            {
                trimmed = HomeName;
            }
            foreach (string? existing in names)
            {
                if (NameEquals(existing, trimmed))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Toggles a zone name in a safe-zone list: present removes it; absent adds
        /// it when there is room (max 5), preserving order and normalization.
        /// </summary>
        public static List<string> ToggleName(IEnumerable<string>? names, string? name)
        {
            List<string> result = NormalizeNames(names);
            string trimmed = (name ?? "").Trim();
            if (trimmed.Length == 0)
            {
                return result;
            }
            if (IsHomeKey(trimmed))
            {
                trimmed = HomeName;
            }
            for (int i = 0; i < result.Count; i++)
            {
                if (NameEquals(result[i], trimmed))
                {
                    result.RemoveAt(i);
                    return result;
                }
            }
            if (result.Count < MaxZones)
            {
                result.Add(trimmed);
            }
            return result;
        }

        /// <summary>
        /// Follows an area rename in stored safe-zone names, preserving order and
        /// collapsing duplicates.</summary>
        public static List<string> RenameName(IEnumerable<string>? names,
            string? oldName, string? newName)
        {
            List<string> result = new List<string>();
            if (names != null)
            {
                string oldTrimmed = (oldName ?? "").Trim();
                string newTrimmed = (newName ?? "").Trim();
                if (IsHomeKey(newTrimmed))
                {
                    newTrimmed = HomeName;
                }
                foreach (string? raw in names)
                {
                    string name = (raw ?? "").Trim();
                    if (name.Length == 0)
                    {
                        continue;
                    }
                    if (oldTrimmed.Length > 0 && newTrimmed.Length > 0
                        && NameEquals(name, oldTrimmed))
                    {
                        result.Add(newTrimmed);
                    }
                    else
                    {
                        result.Add(name);
                    }
                }
            }
            return NormalizeNames(result);
        }

        public static string ResolveLegacyName(string? legacyKey,
            IReadOnlyDictionary<string, string>? keyToLabel)
        {
            string key = (legacyKey ?? "").Trim();
            if (key.Length == 0)
            {
                return "";
            }
            if (IsHomeKey(key))
            {
                return HomeName;
            }
            string label = LookupLegacyLabel(keyToLabel, key);
            return label.Length > 0 ? label : key;
        }

        /// <summary>
        /// S27 migration: legacy definition keys / Home key become global logical
        /// zone names (definition label when known, the key itself otherwise).
        /// </summary>
        public static List<string> MigrateLegacyNames(IEnumerable<string>? legacyKeys,
            IReadOnlyDictionary<string, string>? keyToLabel)
        {
            List<string> result = new List<string>();
            if (legacyKeys == null)
            {
                return result;
            }
            foreach (string? raw in legacyKeys)
            {
                if (result.Count >= MaxZones)
                {
                    break;
                }
                string name = ResolveLegacyName(raw, keyToLabel);
                if (name.Length > 0)
                {
                    result.Add(name);
                }
            }
            return NormalizeNames(result);
        }

        /// <summary>
        /// S27 migration: schema 2 per-map lists collapse into one global ordered
        /// name list (union in stored map/entry order, first casing wins, max 5).
        /// Returns null when no map list exists (unset); an explicit empty list
        /// returns an empty name list.
        /// </summary>
        public static List<string>? MigrateMapLists(IEnumerable<SafeZoneMapList>? maps,
            IReadOnlyDictionary<string, string>? keyToLabel)
        {
            if (maps == null)
            {
                return null;
            }
            bool hasMap = false;
            List<string> keys = new List<string>();
            foreach (SafeZoneMapList? map in maps)
            {
                if (map == null)
                {
                    continue;
                }
                hasMap = true;
                if (map.Entries == null)
                {
                    continue;
                }
                foreach (SafeZoneEntry? entry in map.Entries)
                {
                    if (entry != null)
                    {
                        keys.Add(entry.Key ?? "");
                    }
                }
            }
            return hasMap ? MigrateLegacyNames(keys, keyToLabel) : null;
        }

        private static string LookupLegacyLabel(IReadOnlyDictionary<string, string>? map,
            string key)
        {
            if (map == null)
            {
                return "";
            }
            if (map.TryGetValue(key, out string? direct))
            {
                return (direct ?? "").Trim();
            }
            foreach (KeyValuePair<string, string> pair in map)
            {
                if (string.Equals((pair.Key ?? "").Trim(), key,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return (pair.Value ?? "").Trim();
                }
            }
            return "";
        }
        public const float DefaultSafeThreshold = 0.5f;
        public const float DefaultDangerThreshold = 0.5f;
        public const float DefaultDangerCapacity = 3f;
        public const float DefaultDistanceRange = 60f;
        public const float DefaultTemperatureTolerance = 15f;
        public const float EnvironmentRoofWeight = 0.4f;
        public const float EnvironmentLightWeight = 0.3f;
        public const float EnvironmentTerrainWeight = 0.3f;
        public const float DefaultAreaCapacity = 120f;
        public const float DefaultBuildingCapacity = 12f;
        public const float DefaultItemCapacity = 24f;
        public const float DefaultFoodCapacity = 24f;
        public const float DefaultBedCapacity = 6f;
        public const float ComfortAreaWeight = 0.30f;
        public const float ComfortBuildingWeight = 0.25f;
        public const float ComfortItemWeight = 0.15f;
        public const float ComfortFoodWeight = 0.20f;
        public const float ComfortBedWeight = 0.10f;
        public const float EnemyInsideScoreMultiplier = 0.25f;
        public const float ScoreTieEpsilon = 0.0001f;

        /// <summary>
        /// S27 entry state on the current map: missing area means the named zone is
        /// absent on this map; an existing area with zero cells has no space.
        /// </summary>
        public static SafeZoneEntryState ResolveEntryState(bool hasArea, int cellCount)
        {
            if (!hasArea)
            {
                return SafeZoneEntryState.MissingZone;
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

        /// <summary>
        /// S41: combined master and already-resolved per-pawn flag.
        /// </summary>
        public static bool IsEnabled(bool masterEnabled, bool pawnEnabled = true)
        {
            return masterEnabled && pawnEnabled;
        }

        /// <summary>S46: invalid override values fall back to Inherit.</summary>
        public static SafeZoneEnabledOverride NormalizeEnabledOverride(
            SafeZoneEnabledOverride value)
        {
            if (value == SafeZoneEnabledOverride.On || value == SafeZoneEnabledOverride.Off)
            {
                return value;
            }
            return SafeZoneEnabledOverride.Inherit;
        }

        /// <summary>
        /// S45/S46: effective enabled state = explicit per-pawn override when not
        /// Inherit, otherwise the global default. A global toggle never rewrites an
        /// explicit override.
        /// </summary>
        public static bool IsEnabled(bool globalDefault,
            SafeZoneEnabledOverride pawnOverride)
        {
            switch (NormalizeEnabledOverride(pawnOverride))
            {
                case SafeZoneEnabledOverride.On:
                    return true;
                case SafeZoneEnabledOverride.Off:
                    return false;
                default:
                    return globalDefault;
            }
        }

        /// <summary>
        /// R39 / R47 S73 layered enabled: pawn enable override ?? present map
        /// enabledDefault (unlinked map) ?? shared global default (linked map).
        /// </summary>
        public static bool IsEnabled(bool globalDefault, bool hasMapOverride,
            bool mapEnabledDefault, SafeZoneEnabledOverride pawnOverride)
        {
            bool inherited = UseMapOverride(hasMapOverride)
                ? mapEnabledDefault
                : globalDefault;
            return IsEnabled(inherited, pawnOverride);
        }

        /// <summary>
        /// S47: resetting overrides resets an explicit per-pawn override back to
        /// Inherit; toggling the global default leaves it intact.
        /// </summary>
        public static bool ShouldResetOverrideForApplyToAll(bool resetRequested,
            SafeZoneEnabledOverride current)
        {
            return resetRequested
                && NormalizeEnabledOverride(current) != SafeZoneEnabledOverride.Inherit;
        }

        /// <summary>
        /// S42: a remembered pawn under safe mode restores its pre-safe area when
        /// drafted (draft has no influence); the memory is kept for undraft.
        /// </summary>
        public static bool ShouldRestoreForDraft(bool masterEnabled, bool drafted,
            bool hasMemory)
        {
            return IsEnabled(masterEnabled) && drafted && hasMemory;
        }

        /// <summary>
        /// S42: after undraft, a remembered pawn reactivates safe mode when a threat
        /// is present and the master switch is on.
        /// </summary>
        public static bool ShouldReactivateAfterDraft(bool masterEnabled, bool drafted,
            bool hasMemory, bool threatPresent)
        {
            return IsEnabled(masterEnabled) && !drafted && hasMemory && threatPresent;
        }

        /// <summary>S42: a draft restore keeps the remembered area for undraft; calm clears it.</summary>
        public static bool ShouldClearMemoryAfterRestore(bool draftRestore)
        {
            return !draftRestore;
        }

        /// <summary>
        /// S39b: calm trigger is the falling edge of the map threat state
        /// (initialized map had real threats and the fresh snapshot has none).
        /// </summary>
        public static bool IsCalmTransition(bool initialized, bool previousThreatPresent,
            bool currentThreatPresent)
        {
            return initialized && previousThreatPresent && !currentThreatPresent;
        }

        /// <summary>S39a: only the first safe-mode assignment remembers the previous area.</summary>
        public static bool ShouldRememberPreviousArea(bool hasMemory)
        {
            return !hasMemory;
        }

        /// <summary>S39a/S39b: a remembered pawn restores only while the map is calm.</summary>
        public static bool ShouldRestoreRememberedArea(bool hasMemory, bool threatPresent)
        {
            return hasMemory && !threatPresent;
        }

        /// <summary>
        /// S39a: no previous area -> unrestricted; deleted remembered area -> behave
        /// like vanilla deletion (unrestricted); live remembered area -> restore it.
        /// </summary>
        public static SafeZoneRestoreTarget ResolveRestoreTarget(bool hadArea,
            bool areaResolved)
        {
            if (!hadArea)
            {
                return SafeZoneRestoreTarget.Unrestricted;
            }
            return areaResolved
                ? SafeZoneRestoreTarget.Area
                : SafeZoneRestoreTarget.MissingArea;
        }

        public const int ThreatSnapshotMaxAgeTicks = 250;

        /// <summary>
        /// S35: only a live hostile enemy or manhunter pawn present on the map is a
        /// real threat. Fires, neutral/ambient animals and non-pawn attack targets
        /// never create a threat need.
        /// </summary>
        public static bool IsRealThreat(bool isPawn, bool hostileToPlayer, bool manhunter,
            bool dead, bool spawned)
        {
            if (!isPawn || dead || !spawned)
            {
                return false;
            }
            return hostileToPlayer || manhunter;
        }

        public static bool HasThreatNeed(int threatCount)
        {
            return threatCount > 0;
        }

        /// <summary>
        /// S35: cached map threat snapshots are only valid within the TTL and when
        /// the tick did not move backwards (reload/new game); stale snapshots are
        /// rebuilt instead of leaking old threats into calm periods.
        /// </summary>
        public static bool IsThreatSnapshotFresh(int builtTick, int currentTick,
            int maxAge = ThreatSnapshotMaxAgeTicks)
        {
            if (builtTick < 0 || currentTick < builtTick || maxAge <= 0)
            {
                return false;
            }
            return currentTick - builtTick < maxAge;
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
            // Legacy four-component overload keeps its original normalization so
            // callers without comfort input keep their previous scores.
            SafeZoneWeights normalized = (weights ?? SafeZoneWeights.Default).Clamped();
            int total = normalized.BaseTotal;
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

        public static float WeightedScore(float danger, float temperature, float environment,
            float distance, float comfort, SafeZoneWeights? weights = null,
            float externalBonus = 0f, bool enemyInside = false)
        {
            SafeZoneWeights normalized = (weights ?? SafeZoneWeights.Default).Clamped();
            int total = normalized.Total;
            float score;
            if (total <= 0)
            {
                score = Clamp01(externalBonus);
            }
            else
            {
                float weighted = Clamp01(danger) * normalized.Danger
                    + Clamp01(temperature) * normalized.Temperature
                    + Clamp01(environment) * normalized.Environment
                    + Clamp01(distance) * normalized.Distance
                    + Clamp01(comfort) * normalized.Comfort;
                score = Clamp01(weighted / total
                    + (float.IsNaN(externalBonus) ? 0f : externalBonus));
            }
            if (enemyInside)
            {
                score = Clamp01(score * EnemyInsideScoreMultiplier);
            }
            return score;
        }

        public static float WeightedScore(SafeZoneCandidate? candidate, SafeZoneWeights? weights)
        {
            if (candidate == null)
            {
                return 0f;
            }
            return WeightedScore(candidate.Danger, candidate.Temperature, candidate.Environment,
                candidate.Distance, candidate.Comfort, weights, candidate.ExternalBonus,
                candidate.EnemyInside);
        }

        public static bool IsSafe(SafeZoneCandidate? candidate, SafeZoneWeights? weights = null,
            float safeThreshold = DefaultSafeThreshold,
            float dangerThreshold = DefaultDangerThreshold)
        {
            if (candidate == null || candidate.EnemyInside)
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
            float bestComfort = -1f;
            float bestFood = -1f;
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
                // Higher score wins; on an equal-score tie higher food wins, then
                // richer comfort, then the earlier list entry wins (S43).
                bool better = bestIndex < 0
                    || score > bestScore + ScoreTieEpsilon
                    || (Math.Abs(score - bestScore) <= ScoreTieEpsilon
                        && (candidate.Food > bestFood + ScoreTieEpsilon
                            || (Math.Abs(candidate.Food - bestFood) <= ScoreTieEpsilon
                                && candidate.Comfort > bestComfort + ScoreTieEpsilon)));
                if (better)
                {
                    bestIndex = i;
                    bestScore = score;
                    bestComfort = candidate.Comfort;
                    bestFood = candidate.Food;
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

        /// <summary>
        /// R39: eligibility keeps only the player/caravan/no-map and explicit
        /// draft guards; mental state, downed and incapable pawns still receive
        /// the allowed area so they head to the safe zone on recovery.
        /// </summary>
        public static bool CanAutoAssign(bool isFreeColonist, bool isPrisoner, bool drafted,
            bool inMentalState, bool spawned, bool hasMap, bool worldPawn,
            bool downed = false, bool incapable = false)
        {
            if (!isFreeColonist || isPrisoner || drafted)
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

        public static float FoodScore(int foodCount, float capacity = DefaultFoodCapacity)
        {
            if (float.IsNaN(capacity) || capacity <= 0f || foodCount <= 0)
            {
                return 0f;
            }
            return Clamp01(foodCount / capacity);
        }

        /// <summary>
        /// S40: values bigger and richer areas from cell count plus building, item,
        /// food (ingestible/nutrition) and bed contents. Monotonic in every count.
        /// </summary>
        public static float ComfortScore(int cellCount, int buildingCount, int itemCount,
            int foodCount, int bedCount)
        {
            return Clamp01(ComfortAreaWeight * CountFraction(cellCount, DefaultAreaCapacity)
                + ComfortBuildingWeight * CountFraction(buildingCount, DefaultBuildingCapacity)
                + ComfortItemWeight * CountFraction(itemCount, DefaultItemCapacity)
                + ComfortFoodWeight * FoodScore(foodCount)
                + ComfortBedWeight * CountFraction(bedCount, DefaultBedCapacity));
        }

        private static float CountFraction(int count, float capacity)
        {
            if (count <= 0 || capacity <= 0f)
            {
                return 0f;
            }
            return Clamp01(count / capacity);
        }

        /// <summary>R47 S73: source map retired; never a fallback.</summary>
        public static bool IsSourceMapFallback(int storedSourceMapUniqueId,
            int resolvedSourceMapUniqueId)
        {
            return false;
        }

        public static List<ZoneBinding> CopyClipboardBindings(
            IEnumerable<ZoneBinding>? bindings)
        {
            List<ZoneBinding> result = new List<ZoneBinding>();
            if (bindings == null)
            {
                return result;
            }
            Dictionary<int, int> positions = new Dictionary<int, int>();
            foreach (ZoneBinding? binding in bindings)
            {
                if (binding == null || binding.MapUniqueId < 0)
                {
                    continue;
                }
                ZoneBinding copy = binding.Unrestricted
                    ? new ZoneBinding
                    {
                        MapUniqueId = binding.MapUniqueId,
                        Unrestricted = true
                    }
                    : new ZoneBinding
                    {
                        MapUniqueId = binding.MapUniqueId,
                        AreaId = binding.AreaId,
                        AreaUniqueId = (binding.AreaUniqueId ?? "").Trim(),
                        AreaLabel = (binding.AreaLabel ?? "").Trim(),
                        ZoneKey = (binding.ZoneKey ?? "").Trim()
                    };
                if (positions.TryGetValue(copy.MapUniqueId, out int at))
                {
                    result[at] = copy;
                }
                else
                {
                    positions[copy.MapUniqueId] = result.Count;
                    result.Add(copy);
                }
            }
            return result;
        }

        public static List<SafeZoneClipboardList> CopyClipboardSafeLists(
            IEnumerable<SafeZoneClipboardList>? lists)
        {
            List<SafeZoneClipboardList> result = new List<SafeZoneClipboardList>();
            if (lists == null)
            {
                return result;
            }
            Dictionary<int, int> positions = new Dictionary<int, int>();
            foreach (SafeZoneClipboardList? list in lists)
            {
                if (list == null || list.MapUniqueId < 0)
                {
                    continue;
                }
                SafeZoneClipboardList copy = new SafeZoneClipboardList
                {
                    MapUniqueId = list.MapUniqueId,
                    Names = NormalizeNames(list.Names),
                    EnabledOverride = NormalizeEnabledOverride(list.EnabledOverride)
                };
                if (positions.TryGetValue(copy.MapUniqueId, out int at))
                {
                    result[at] = copy;
                }
                else
                {
                    positions[copy.MapUniqueId] = result.Count;
                    result.Add(copy);
                }
            }
            return result;
        }

        public static PawnZoneClipboardSnapshot CopyClipboardSnapshot(
            string? sourceLabel, IEnumerable<ZoneBinding>? bindings,
            IEnumerable<SafeZoneClipboardList>? safeLists,
            SafeZoneEnabledOverride enabledOverride)
        {
            return CopyClipboardSnapshot(sourceLabel, false, false, "", bindings,
                safeLists, enabledOverride);
        }

        /// <summary>
        /// R47 S76: clipboard snapshot carrying the pawn's shared normal-zone
        /// assignment (area name or explicit Unrestricted, distinct from "no shared
        /// binding") plus its per-map normal-zone overrides.
        /// </summary>
        public static PawnZoneClipboardSnapshot CopyClipboardSnapshot(
            string? sourceLabel, bool hasSharedNormalZone,
            bool sharedNormalZoneUnrestricted, string? sharedNormalZoneArea,
            IEnumerable<ZoneBinding>? bindings,
            IEnumerable<SafeZoneClipboardList>? safeLists,
            SafeZoneEnabledOverride enabledOverride)
        {
            string sharedArea = hasSharedNormalZone && !sharedNormalZoneUnrestricted
                ? NormalizeSharedAreaName(sharedNormalZoneArea)
                : "";
            bool normalizedHasShared = hasSharedNormalZone
                && (sharedNormalZoneUnrestricted || sharedArea.Length > 0);
            return new PawnZoneClipboardSnapshot
            {
                SourceLabel = (sourceLabel ?? "").Trim(),
                HasSharedNormalZone = normalizedHasShared,
                SharedNormalZoneUnrestricted = normalizedHasShared
                    && sharedNormalZoneUnrestricted,
                SharedNormalZoneArea = sharedArea,
                Bindings = CopyClipboardBindings(bindings),
                SafeLists = CopyClipboardSafeLists(safeLists),
                EnabledOverride = NormalizeEnabledOverride(enabledOverride)
            };
        }
    }
}
