using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Services;
using Verse;

namespace OrderedWork.Config
{
    /// <summary>
    /// Per-save safe-zone configuration stored by logical zone names (up to five)
    /// in the save's OrderedWorkGameComponent: a global default list and default
    /// enabled flag, an optional per-map override block, and per-pawn per-map list
    /// overrides (on PawnWorkOrder). The legacy shared JSON (schema 3 names /
    /// schema 2 maps / schema 1 entries) is read only once for saves without
    /// per-save data to migrate into that save, and is never written again, so
    /// different saves no longer share the list.
    /// </summary>
    public static class SafeZoneStore
    {
        // Legacy shared config schema read only for one-time migration.
        public const int CurrentSchemaVersion = 3;
        private const string LegacyFileName = "safe-zones.json";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private static int version;

        public sealed class SafeZoneConfig
        {
            public int SchemaVersion { get; set; } = CurrentSchemaVersion;
            // Schema 3: logical zone names in priority order.
            public List<string>? Names { get; set; }
            // Legacy schema 2 per-map lists; read only for migration.
            public List<SafeZoneMapList>? Maps { get; set; }
            // Legacy schema 1 global entry list; read only for migration.
            public List<SafeZoneEntry>? Entries { get; set; }
        }

        public static int Version => version;

        private static string LegacyConfigPath
        {
            get { return Path.Combine(WorkConfigStore.RootDirectory, LegacyFileName); }
        }

        /// <summary>Bumps the store revision so UI caches refresh after game changes.</summary>
        public static void NotifyGameContextChanged()
        {
            version++;
        }

        /// <summary>
        /// Initializes per-save safe-zone defaults once: legacy global names copy
        /// into the save (default [Home]), the legacy mod-setting enabled flag seeds
        /// the per-save default, and legacy pawn-wide own lists migrate into the
        /// per-map collection.
        /// </summary>
        public static void EnsureInitialized(OrderedWorkGameComponent? component)
        {
            if (component == null)
            {
                return;
            }
            bool changed = false;
            if (!component.safeZoneNamesInitialized)
            {
                List<string>? legacy = LoadLegacyStoredNames();
                component.safeZoneNames = SafeZoneRules.ResolveSavedNames(
                    false, null, legacy);
                component.safeZoneNamesInitialized = true;
                changed = true;
            }
            if (!component.safeZoneDefaultEnabledInitialized)
            {
                component.safeZoneDefaultEnabled = OrderedWorkMod.Settings != null
                    && OrderedWorkMod.Settings.safeZonesEnabled;
                component.safeZoneDefaultEnabledInitialized = true;
                changed = true;
            }
            if (!component.safeZoneSourceMapSentinelMigrated)
            {
                component.safeZoneSourceMapUniqueId = SafeZoneRules.NormalizeSourceMapUniqueId(
                    component.safeZoneSourceMapUniqueId, true);
                component.safeZoneSourceMapSentinelMigrated = true;
                changed = true;
            }
            if (component.safeZoneMapOverrides == null)
            {
                component.safeZoneMapOverrides = new List<SafeZoneMapOverride>();
                changed = true;
            }
            else
            {
                PolicyValidation.NormalizeSafeZoneMapOverrides(component.safeZoneMapOverrides);
                if (RemoveMapOverrideRaw(component,
                        SafeZoneService.ResolveSourceMapUniqueId()))
                {
                    changed = true;
                }
            }
            if (MigrateLegacyPawnLists(component))
            {
                changed = true;
            }
            if (changed)
            {
                version++;
            }
        }

        /// <summary>
        /// R39: legacy pawn-wide Own lists copy into an entry per currently loaded
        /// map once, then the legacy fallback fields are cleared so removing a
        /// per-map Own list returns to Inherit. Keeps the fallback when no map exists.
        /// </summary>
        public static bool MigrateLegacyPawnLists(OrderedWorkGameComponent? component)
        {
            if (component?.entries == null)
            {
                return false;
            }
            bool changed = false;
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                if (entry == null || entry.safeZoneMode != SafeZoneMode.Own)
                {
                    continue;
                }
                List<int> mapIds = new List<int>();
                if (Find.Maps != null)
                {
                    for (int m = 0; m < Find.Maps.Count; m++)
                    {
                        Map? map = Find.Maps[m];
                        if (map != null && !map.Disposed)
                        {
                            mapIds.Add(map.uniqueID);
                        }
                    }
                }
                if (mapIds.Count == 0 && entry.pawn?.Map != null)
                {
                    mapIds.Add(entry.pawn.Map.uniqueID);
                }
                if (mapIds.Count == 0)
                {
                    continue;
                }
                if (entry.safeZoneMapLists == null)
                {
                    entry.safeZoneMapLists = new List<PawnSafeZoneList>();
                }
                List<string> legacyNames = SafeZoneRules.CopyNamesForOverride(
                    entry.safeZoneKeys);
                for (int m = 0; m < mapIds.Count; m++)
                {
                    int mapId = mapIds[m];
                    if (!SafeZoneRules.ShouldMigrateLegacyPawnList(true,
                            FindPawnMapList(entry, mapId) != null))
                    {
                        continue;
                    }
                    entry.safeZoneMapLists.Add(new PawnSafeZoneList
                    {
                        mapUniqueId = mapId,
                        names = new List<string>(legacyNames)
                    });
                    changed = true;
                }
                entry.safeZoneMode = SafeZoneMode.Inherit;
                entry.safeZoneKeys = new List<string>();
                changed = true;
            }
            return changed;
        }

        /// <summary>
        /// Legacy stored name list, or null when the legacy file/list is unset
        /// (which resolves to the default [Home] during migration).
        /// </summary>
        private static List<string>? LoadLegacyStoredNames()
        {
            try
            {
                string path = LegacyConfigPath;
                if (!File.Exists(path))
                {
                    return null;
                }
                SafeZoneConfig? config = JsonSerializer.Deserialize<SafeZoneConfig>(
                    File.ReadAllText(path), JsonOptions);
                if (config == null || config.SchemaVersion < 1
                    || config.SchemaVersion > CurrentSchemaVersion)
                {
                    Log.Warning("[Ordered Work] Ignoring legacy safe-zone config with unsupported schema: "
                        + path);
                    return null;
                }
                if (config.SchemaVersion == 3)
                {
                    return config.Names == null
                        ? null
                        : SafeZoneRules.NormalizeNames(config.Names);
                }
                Dictionary<string, string> legacyNames =
                    ZoneDefinitionStore.LegacyKeyToNameMap();
                if (config.SchemaVersion == 2)
                {
                    return SafeZoneRules.MigrateMapLists(config.Maps, legacyNames);
                }
                return config.Entries == null
                    ? null
                    : SafeZoneRules.MigrateLegacyNames(
                        EntriesToKeys(config.Entries), legacyNames);
            }
            catch (Exception exception)
            {
                Log.Warning("[Ordered Work] Could not read legacy safe-zone config: "
                    + exception.Message);
                return null;
            }
        }

        private static IEnumerable<string> EntriesToKeys(List<SafeZoneEntry> entries)
        {
            foreach (SafeZoneEntry entry in entries)
            {
                if (entry != null)
                {
                    yield return entry.Key ?? "";
                }
            }
        }

        /// <summary>Effective names for this save: default [Home] when unset, explicit empty stays empty.</summary>
        public static List<string> CopyEffectiveNames()
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return SafeZoneRules.DefaultNames();
            }
            EnsureInitialized(component);
            return SafeZoneRules.ResolveSavedNames(true, component.safeZoneNames, null);
        }

        /// <summary>Stores the normalized global default safe-zone names in the current save only.</summary>
        public static bool SaveNames(IEnumerable<string>? names)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return false;
            }
            EnsureInitialized(component);
            component.safeZoneNames = SafeZoneRules.NormalizeNames(names);
            component.safeZoneNamesInitialized = true;
            version++;
            return true;
        }

        /// <summary>Per-save global default enabled (falls back to legacy setting without a game).</summary>
        public static bool CopyDefaultEnabled()
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return OrderedWorkMod.Settings != null
                    && OrderedWorkMod.Settings.safeZonesEnabled;
            }
            EnsureInitialized(component);
            return component.safeZoneDefaultEnabled;
        }

        /// <summary>Stores the per-save global default enabled flag.</summary>
        public static bool SaveDefaultEnabled(bool enabled)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                if (OrderedWorkMod.Settings != null)
                {
                    OrderedWorkMod.Settings.safeZonesEnabled = enabled;
                }
                return false;
            }
            EnsureInitialized(component);
            if (component.safeZoneDefaultEnabled != enabled)
            {
                component.safeZoneDefaultEnabled = enabled;
                version++;
            }
            return true;
        }

        /// <summary>Stored per-save source-map unique id (-1 = automatic first settlement/home).</summary>
        public static int CopySourceMapUniqueId()
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return SafeZoneRules.UnsetMapUniqueId;
            }
            EnsureInitialized(component);
            return component.safeZoneSourceMapUniqueId < 0
                ? SafeZoneRules.UnsetMapUniqueId
                : component.safeZoneSourceMapUniqueId;
        }

        /// <summary>
        /// Stores the chosen safe-zone source map unique id for this save. The
        /// source map cannot use a per-map override, so any override on the new
        /// or old source map is cleared (the old source returns to inherit).
        /// </summary>
        public static bool SaveSourceMapUniqueId(int mapUniqueId)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null || mapUniqueId < SafeZoneRules.UnsetMapUniqueId)
            {
                return false;
            }
            EnsureInitialized(component);
            int oldResolved = SafeZoneService.ResolveSourceMapUniqueId();
            bool changed = false;
            if (component.safeZoneSourceMapUniqueId != mapUniqueId)
            {
                component.safeZoneSourceMapUniqueId = mapUniqueId;
                changed = true;
            }
            component.safeZoneSourceMapSentinelMigrated = true;
            if (RemoveMapOverrideRaw(component, oldResolved))
            {
                changed = true;
            }
            if (RemoveMapOverrideRaw(component, mapUniqueId))
            {
                changed = true;
            }
            int newResolved = SafeZoneService.ResolveSourceMapUniqueId();
            if (RemoveMapOverrideRaw(component, newResolved))
            {
                changed = true;
            }
            if (changed)
            {
                version++;
            }
            return true;
        }

        private static SafeZoneMapOverride? FindMapOverrideRaw(
            OrderedWorkGameComponent? component, int mapUniqueId)
        {
            if (component?.safeZoneMapOverrides == null || mapUniqueId < 0)
            {
                return null;
            }
            for (int i = 0; i < component.safeZoneMapOverrides.Count; i++)
            {
                SafeZoneMapOverride? entry = component.safeZoneMapOverrides[i];
                if (entry != null && entry.mapUniqueId == mapUniqueId)
                {
                    return entry;
                }
            }
            return null;
        }

        private static bool RemoveMapOverrideRaw(OrderedWorkGameComponent? component,
            int mapUniqueId)
        {
            SafeZoneMapOverride? entry = FindMapOverrideRaw(component, mapUniqueId);
            if (entry == null)
            {
                return false;
            }
            component!.safeZoneMapOverrides.Remove(entry);
            return true;
        }

        private static bool IsSourceMap(OrderedWorkGameComponent? component,
            int mapUniqueId)
        {
            if (component == null || mapUniqueId < 0)
            {
                return false;
            }
            int sourceId = SafeZoneService.ResolveSourceMapUniqueId();
            return sourceId >= 0 && sourceId == mapUniqueId;
        }

        internal static SafeZoneMapOverride? FindMapOverride(
            OrderedWorkGameComponent? component, int mapUniqueId)
        {
            if (component?.safeZoneMapOverrides == null || mapUniqueId < 0
                || IsSourceMap(component, mapUniqueId))
            {
                return null;
            }
            return FindMapOverrideRaw(component, mapUniqueId);
        }

        public static bool HasMapOverride(int mapUniqueId)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return false;
            }
            EnsureInitialized(component);
            return FindMapOverride(component, mapUniqueId) != null;
        }

        /// <summary>Map override names, or null when the map inherits the global default.</summary>
        public static List<string>? CopyMapOverrideNames(int mapUniqueId)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return null;
            }
            EnsureInitialized(component);
            SafeZoneMapOverride? mapOverride = FindMapOverride(component, mapUniqueId);
            return mapOverride != null
                ? SafeZoneRules.NormalizeNames(mapOverride.names)
                : null;
        }

        /// <summary>Map override enabled default, or null when the map inherits.</summary>
        public static bool? CopyMapOverrideEnabled(int mapUniqueId)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return null;
            }
            EnsureInitialized(component);
            SafeZoneMapOverride? mapOverride = FindMapOverride(component, mapUniqueId);
            return mapOverride != null ? mapOverride.enabledDefault : (bool?)null;
        }

        /// <summary>
        /// Enables the optional per-map override: copies the inherited global default
        /// names and enabled default into its own editable block.
        /// </summary>
        public static bool EnableMapOverride(int mapUniqueId)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null || mapUniqueId < 0)
            {
                return false;
            }
            EnsureInitialized(component);
            if (IsSourceMap(component, mapUniqueId))
            {
                if (RemoveMapOverrideRaw(component, mapUniqueId))
                {
                    version++;
                }
                return false;
            }
            if (FindMapOverrideRaw(component, mapUniqueId) != null)
            {
                return false;
            }
            if (component.safeZoneMapOverrides == null)
            {
                component.safeZoneMapOverrides = new List<SafeZoneMapOverride>();
            }
            component.safeZoneMapOverrides.Add(new SafeZoneMapOverride
            {
                mapUniqueId = mapUniqueId,
                names = SafeZoneRules.CopyNamesForOverride(
                    SafeZoneRules.ResolveSavedNames(true, component.safeZoneNames, null)),
                enabledDefault = component.safeZoneDefaultEnabled
            });
            version++;
            return true;
        }

        /// <summary>Stores an existing (or new) per-map override block.</summary>
        public static bool SaveMapOverride(int mapUniqueId, IEnumerable<string>? names,
            bool enabledDefault)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null || mapUniqueId < 0)
            {
                return false;
            }
            EnsureInitialized(component);
            if (IsSourceMap(component, mapUniqueId))
            {
                if (RemoveMapOverrideRaw(component, mapUniqueId))
                {
                    version++;
                }
                return false;
            }
            if (component.safeZoneMapOverrides == null)
            {
                component.safeZoneMapOverrides = new List<SafeZoneMapOverride>();
            }
            SafeZoneMapOverride? mapOverride = FindMapOverrideRaw(component, mapUniqueId);
            if (mapOverride == null)
            {
                mapOverride = new SafeZoneMapOverride { mapUniqueId = mapUniqueId };
                component.safeZoneMapOverrides.Add(mapOverride);
            }
            mapOverride.names = SafeZoneRules.NormalizeNames(names);
            mapOverride.enabledDefault = enabledDefault;
            version++;
            return true;
        }

        /// <summary>Removes the per-map override so the map returns to inherit the global default.</summary>
        public static bool DisableMapOverride(int mapUniqueId)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null || mapUniqueId < 0)
            {
                return false;
            }
            EnsureInitialized(component);
            SafeZoneMapOverride? mapOverride = FindMapOverrideRaw(component, mapUniqueId);
            if (mapOverride == null)
            {
                return false;
            }
            component.safeZoneMapOverrides.Remove(mapOverride);
            version++;
            return true;
        }

        /// <summary>
        /// R41 S53: resolves the layer a list/enable edit writes to and auto-isolates
        /// a non-source map that still inherits: its override is created first,
        /// copying the inherited effective list and enabled default, so the edit is
        /// applied to the map override and the Unique toggle stays in sync.
        /// </summary>
        public static SafeZoneEditScope PrepareMapEdit(int mapUniqueId)
        {
            if (mapUniqueId < 0)
            {
                return SafeZoneEditScope.InheritedReadOnly;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return SafeZoneEditScope.InheritedReadOnly;
            }
            EnsureInitialized(component);
            int sourceId = SafeZoneService.ResolveSourceMapUniqueId();
            bool isSource = sourceId >= 0 && sourceId == mapUniqueId;
            bool isUnique = FindMapOverride(component, mapUniqueId) != null;
            SafeZoneEditScope scope = SafeZoneRules.ResolveEditScope(isUnique, isSource);
            if (scope == SafeZoneEditScope.MapOverride && !isUnique
                && SafeZoneRules.EditAutoIsolatesMap(isUnique, isSource))
            {
                EnableMapOverride(mapUniqueId);
            }
            return scope;
        }

        /// <summary>Map-level effective names: own map override when present, else global default.</summary>
        public static List<string> CopyEffectiveMapNames(int mapUniqueId)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return SafeZoneRules.DefaultNames();
            }
            EnsureInitialized(component);
            SafeZoneMapOverride? mapOverride = FindMapOverride(component, mapUniqueId);
            if (mapOverride != null)
            {
                return SafeZoneRules.NormalizeNames(mapOverride.names);
            }
            return SafeZoneRules.ResolveSavedNames(true, component.safeZoneNames, null);
        }

        /// <summary>Map-level effective enabled default: map override when present, else global default.</summary>
        public static bool CopyEffectiveMapEnabled(int mapUniqueId)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return OrderedWorkMod.Settings != null
                    && OrderedWorkMod.Settings.safeZonesEnabled;
            }
            EnsureInitialized(component);
            SafeZoneMapOverride? mapOverride = FindMapOverride(component, mapUniqueId);
            return mapOverride != null
                ? mapOverride.enabledDefault
                : component.safeZoneDefaultEnabled;
        }

        internal static PawnSafeZoneList? FindPawnMapList(PawnWorkOrder? entry,
            int mapUniqueId)
        {
            if (entry?.safeZoneMapLists == null || mapUniqueId < 0)
            {
                return null;
            }
            for (int i = 0; i < entry.safeZoneMapLists.Count; i++)
            {
                PawnSafeZoneList? list = entry.safeZoneMapLists[i];
                if (list != null && list.mapUniqueId == mapUniqueId)
                {
                    return list;
                }
            }
            return null;
        }

        /// <summary>Per-pawn list mode for one map; presence in the map collection wins, legacy Own falls back.</summary>
        public static SafeZoneMode ResolvePawnListMode(PawnWorkOrder? entry,
            int mapUniqueId)
        {
            if (entry == null || mapUniqueId < 0)
            {
                return SafeZoneMode.Inherit;
            }
            if (FindPawnMapList(entry, mapUniqueId) != null)
            {
                return SafeZoneMode.Own;
            }
            return entry.safeZoneMode == SafeZoneMode.Own
                ? SafeZoneMode.Own
                : SafeZoneMode.Inherit;
        }

        /// <summary>Own names for one map (including the legacy pawn-wide fallback).</summary>
        public static List<string> CopyPawnMapNames(PawnWorkOrder? entry,
            int mapUniqueId)
        {
            if (entry == null || mapUniqueId < 0)
            {
                return new List<string>();
            }
            PawnSafeZoneList? list = FindPawnMapList(entry, mapUniqueId);
            if (list != null)
            {
                return SafeZoneRules.NormalizeNames(list.names);
            }
            if (entry.safeZoneMode == SafeZoneMode.Own)
            {
                return SafeZoneRules.NormalizeNames(entry.safeZoneKeys);
            }
            return new List<string>();
        }

        /// <summary>
        /// Effective safe-zone names for a pawn on a map:
        /// pawn-map Own ?? legacy pawn-wide Own fallback ?? map override ?? global default.
        /// </summary>
        public static List<string> CopyEffectivePawnNames(
            OrderedWorkGameComponent? component, PawnWorkOrder? entry,
            int mapUniqueId, IEnumerable<string>? globalNames = null)
        {
            PawnSafeZoneList? pawnList = FindPawnMapList(entry, mapUniqueId);
            bool legacyOwn = entry != null && entry.safeZoneMode == SafeZoneMode.Own;
            SafeZoneMapOverride? mapOverride = FindMapOverride(component, mapUniqueId);
            List<string> global = globalNames != null
                ? SafeZoneRules.NormalizeNames(globalNames)
                : CopyEffectiveNames();
            return SafeZoneRules.EffectiveNames(pawnList != null, pawnList?.names,
                legacyOwn, entry?.safeZoneKeys, mapOverride != null,
                mapOverride?.names, global);
        }

        /// <summary>
        /// Sets the per-pawn list mode for one map. Enabling Own copies the inherited
        /// effective list (map override when present, else global default). Inherit
        /// removes the map entry (and clears legacy fallback) so it returns to inherit.
        /// </summary>
        public static bool SetPawnMapMode(PawnWorkOrder? entry, int mapUniqueId,
            SafeZoneMode mode)
        {
            if (entry == null || mapUniqueId < 0)
            {
                return false;
            }
            if (entry.safeZoneMapLists == null)
            {
                entry.safeZoneMapLists = new List<PawnSafeZoneList>();
            }
            PawnSafeZoneList? existing = FindPawnMapList(entry, mapUniqueId);
            if (mode == SafeZoneMode.Own)
            {
                if (existing != null)
                {
                    return false;
                }
                entry.safeZoneMapLists.Add(new PawnSafeZoneList
                {
                    mapUniqueId = mapUniqueId,
                    names = SafeZoneRules.CopyNamesForOverride(
                        CopyEffectiveMapNames(mapUniqueId))
                });
                version++;
                return true;
            }
            bool changed = false;
            if (existing != null)
            {
                entry.safeZoneMapLists.Remove(existing);
                changed = true;
            }
            if (entry.safeZoneMode == SafeZoneMode.Own)
            {
                entry.safeZoneMode = SafeZoneMode.Inherit;
                entry.safeZoneKeys = new List<string>();
                changed = true;
            }
            if (changed)
            {
                version++;
            }
            return changed;
        }

        /// <summary>Stores normalized Own names for this pawn+map list (creating the entry if needed).</summary>
        public static bool SavePawnMapNames(PawnWorkOrder? entry, int mapUniqueId,
            IEnumerable<string>? names)
        {
            if (entry == null || mapUniqueId < 0)
            {
                return false;
            }
            if (entry.safeZoneMapLists == null)
            {
                entry.safeZoneMapLists = new List<PawnSafeZoneList>();
            }
            PawnSafeZoneList? existing = FindPawnMapList(entry, mapUniqueId);
            if (existing == null)
            {
                existing = new PawnSafeZoneList { mapUniqueId = mapUniqueId };
                entry.safeZoneMapLists.Add(existing);
            }
            existing.names = SafeZoneRules.NormalizeNames(names);
            version++;
            return true;
        }

        /// <summary>
        /// Follows an area rename in every stored safe-zone name list: the save's
        /// global default, per-map overrides, per-pawn map lists and legacy pawn
        /// lists. Writes only when the old name was stored.
        /// </summary>
        public static bool RenameName(string? oldName, string? newName)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return false;
            }
            EnsureInitialized(component);
            string oldTrimmed = (oldName ?? "").Trim();
            string newTrimmed = (newName ?? "").Trim();
            if (oldTrimmed.Length == 0 || newTrimmed.Length == 0
                || string.Equals(oldTrimmed, newTrimmed, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            bool changed = false;
            if (SafeZoneRules.ContainsName(component.safeZoneNames, oldTrimmed))
            {
                component.safeZoneNames = SafeZoneRules.RenameName(component.safeZoneNames,
                    oldTrimmed, newTrimmed);
                changed = true;
            }
            if (component.safeZoneMapOverrides != null)
            {
                for (int i = 0; i < component.safeZoneMapOverrides.Count; i++)
                {
                    SafeZoneMapOverride? mapOverride = component.safeZoneMapOverrides[i];
                    if (mapOverride == null
                        || !SafeZoneRules.ContainsName(mapOverride.names, oldTrimmed))
                    {
                        continue;
                    }
                    mapOverride.names = SafeZoneRules.RenameName(mapOverride.names,
                        oldTrimmed, newTrimmed);
                    changed = true;
                }
            }
            if (component.entries != null)
            {
                for (int i = 0; i < component.entries.Count; i++)
                {
                    PawnWorkOrder? entry = component.entries[i];
                    if (entry == null)
                    {
                        continue;
                    }
                    if (entry.safeZoneMapLists != null)
                    {
                        for (int m = 0; m < entry.safeZoneMapLists.Count; m++)
                        {
                            PawnSafeZoneList? list = entry.safeZoneMapLists[m];
                            if (list == null
                                || !SafeZoneRules.ContainsName(list.names, oldTrimmed))
                            {
                                continue;
                            }
                            list.names = SafeZoneRules.RenameName(list.names,
                                oldTrimmed, newTrimmed);
                            changed = true;
                        }
                    }
                    if (SafeZoneRules.ContainsName(entry.safeZoneKeys, oldTrimmed))
                    {
                        entry.safeZoneKeys = SafeZoneRules.RenameName(entry.safeZoneKeys,
                            oldTrimmed, newTrimmed);
                        changed = true;
                    }
                }
            }
            if (changed)
            {
                version++;
            }
            return changed;
        }
    }
}
