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
            // R47 S73: the source map is retired with the linked maps model. The
            // stored id is read once for the normal-zone migration, then cleared.
            int legacyPrincipalMapId = component.safeZoneSourceMapUniqueId < 0
                ? SafeZoneRules.UnsetMapUniqueId
                : component.safeZoneSourceMapUniqueId;
            if (component.safeZoneSourceMapUniqueId != SafeZoneRules.UnsetMapUniqueId
                || !component.safeZoneSourceMapSentinelMigrated)
            {
                component.safeZoneSourceMapUniqueId = SafeZoneRules.UnsetMapUniqueId;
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
            }
            if (MigrateNormalZoneBindings(component, legacyPrincipalMapId))
            {
                changed = true;
            }
            if (MigrateLegacyPawnLists(component))
            {
                changed = true;
            }
            if (MigrateLegacyPawnEnabledOverrides(component))
            {
                changed = true;
            }
            if (changed)
            {
                version++;
            }
        }

        private static List<int> CollectLoadedMapIds(PawnWorkOrder? entry)
        {
            List<int> mapIds = new List<int>();
            HashSet<int> seen = new HashSet<int>();
            if (Find.Maps != null)
            {
                for (int m = 0; m < Find.Maps.Count; m++)
                {
                    Map? map = Find.Maps[m];
                    if (map != null && !map.Disposed && seen.Add(map.uniqueID))
                    {
                        mapIds.Add(map.uniqueID);
                    }
                }
            }
            Map? pawnMap = entry?.pawn?.Map;
            if (pawnMap != null && seen.Add(pawnMap.uniqueID))
            {
                mapIds.Add(pawnMap.uniqueID);
            }
            return mapIds;
        }

        private static List<string> EffectiveMapNamesRaw(
            OrderedWorkGameComponent? component, int mapUniqueId)
        {
            if (component == null)
            {
                return SafeZoneRules.DefaultNames();
            }
            SafeZoneMapOverride? mapOverride = FindMapOverride(component, mapUniqueId);
            if (mapOverride != null)
            {
                return SafeZoneRules.NormalizeNames(mapOverride.names);
            }
            return SafeZoneRules.ResolveSavedNames(true, component.safeZoneNames, null);
        }

        private static bool EffectiveMapEnabledRaw(
            OrderedWorkGameComponent? component, int mapUniqueId)
        {
            if (component == null)
            {
                return OrderedWorkMod.Settings != null
                    && OrderedWorkMod.Settings.safeZonesEnabled;
            }
            SafeZoneMapOverride? mapOverride = FindMapOverride(component, mapUniqueId);
            return mapOverride != null
                ? mapOverride.enabledDefault
                : component.safeZoneDefaultEnabled;
        }

        /// <summary>
        /// R47 S76: migrates legacy per-map normal-zone bindings (principal base +
        /// overrides) to the linked maps model: one shared assignment derived from
        /// the old principal/source map binding (or the first available binding)
        /// plus explicit overrides only where a legacy binding differed from the
        /// shared one. Runs once per pawn entry (policy schema < 8).
        /// </summary>
        public static bool MigrateNormalZoneBindings(OrderedWorkGameComponent? component,
            int legacyPrincipalMapUniqueId)
        {
            if (component?.entries == null)
            {
                return false;
            }
            bool changed = false;
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                if (entry == null
                    || entry.loadedPolicySchemaVersion >= PawnWorkOrder.CurrentPolicySchemaVersion)
                {
                    continue;
                }
                List<ZoneBinding> legacy = new List<ZoneBinding>();
                if (entry.zones != null)
                {
                    for (int z = 0; z < entry.zones.Count; z++)
                    {
                        PawnZoneBinding? binding = entry.zones[z];
                        if (binding == null || binding.mapUniqueId < 0)
                        {
                            continue;
                        }
                        legacy.Add(new ZoneBinding
                        {
                            MapUniqueId = binding.mapUniqueId,
                            AreaId = binding.areaId,
                            AreaUniqueId = binding.areaUniqueId ?? "",
                            AreaLabel = binding.areaLabel ?? "",
                            Unrestricted = binding.unrestricted,
                            ZoneKey = binding.zoneKey ?? ""
                        });
                    }
                }
                NormalZoneMigrationResult result = SafeZoneRules.MigrateNormalZoneBindings(
                    legacy, legacyPrincipalMapUniqueId, CollectLoadedMapIds(entry));
                entry.hasSharedNormalZone = result.HasShared;
                entry.sharedNormalZoneUnrestricted = result.HasShared
                    && result.SharedUnrestricted;
                entry.sharedNormalZoneArea = result.HasShared
                    && !result.SharedUnrestricted ? result.SharedAreaName : "";
                entry.zones = new List<PawnZoneBinding>();
                for (int o = 0; o < result.Overrides.Count; o++)
                {
                    ZoneBinding binding = result.Overrides[o];
                    entry.zones.Add(new PawnZoneBinding
                    {
                        mapUniqueId = binding.MapUniqueId,
                        areaId = binding.AreaId,
                        areaUniqueId = binding.AreaUniqueId ?? "",
                        areaLabel = binding.AreaLabel ?? "",
                        unrestricted = binding.Unrestricted,
                        source = PolicySource.Manual,
                        zoneKey = binding.ZoneKey ?? ""
                    });
                }
                entry.loadedPolicySchemaVersion = PawnWorkOrder.CurrentPolicySchemaVersion;
                changed = true;
            }
            return changed;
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
                List<int> mapIds = CollectLoadedMapIds(entry);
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
        /// R46 S69: legacy pawn-wide safeZoneEnabledOverride migrates into one
        /// per-map override entry for each loaded map (copying the effective map
        /// list when the map had no entry), then the legacy field is cleared.
        /// With no loaded maps the legacy field stays as read-only fallback.
        /// </summary>
        public static bool MigrateLegacyPawnEnabledOverrides(
            OrderedWorkGameComponent? component)
        {
            if (component?.entries == null)
            {
                return false;
            }
            bool changed = false;
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                if (entry == null)
                {
                    continue;
                }
                SafeZoneEnabledOverride legacy = SafeZoneRules.NormalizeEnabledOverride(
                    entry.safeZoneEnabledOverride);
                if (legacy == SafeZoneEnabledOverride.Inherit)
                {
                    continue;
                }
                List<int> mapIds = CollectLoadedMapIds(entry);
                if (mapIds.Count == 0)
                {
                    continue;
                }
                if (entry.safeZoneMapLists == null)
                {
                    entry.safeZoneMapLists = new List<PawnSafeZoneList>();
                }
                for (int m = 0; m < mapIds.Count; m++)
                {
                    int mapId = mapIds[m];
                    PawnSafeZoneList? mapEntry = FindPawnMapList(entry, mapId);
                    if (!SafeZoneRules.ShouldMigrateLegacyPawnEnabled(legacy,
                            mapEntry != null,
                            mapEntry != null ? mapEntry.enabledOverride
                                : SafeZoneEnabledOverride.Inherit))
                    {
                        continue;
                    }
                    if (mapEntry == null)
                    {
                        mapEntry = new PawnSafeZoneList
                        {
                            mapUniqueId = mapId,
                            names = SafeZoneRules.CopyNamesForOverride(
                                EffectiveMapNamesRaw(component, mapId))
                        };
                        entry.safeZoneMapLists.Add(mapEntry);
                    }
                    mapEntry.enabledOverride = SafeZoneRules.ResolveLegacyPawnEnabledOverride(
                        true, mapEntry.enabledOverride, legacy);
                    changed = true;
                }
                entry.safeZoneEnabledOverride = SafeZoneEnabledOverride.Inherit;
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

        /// <summary>Stored legacy source-map unique id; retired (always unset) under the linked maps model.</summary>
        public static int CopySourceMapUniqueId()
        {
            return SafeZoneRules.UnsetMapUniqueId;
        }

        /// <summary>R47 S73: source map retired; stored selections are ignored (kept only for the compiling UI).</summary>
        public static bool SaveSourceMapUniqueId(int mapUniqueId)
        {
            return false;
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

        internal static SafeZoneMapOverride? FindMapOverride(
            OrderedWorkGameComponent? component, int mapUniqueId)
        {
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

        /// <summary>
        /// R47 S73: unlinks a map by enabling its per-map override, copying the
        /// shared global default names and enabled default into its own editable
        /// block. Any map can be unlinked (no source map restriction).
        /// </summary>
        public static bool EnableMapOverride(int mapUniqueId)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null || mapUniqueId < 0)
            {
                return false;
            }
            EnsureInitialized(component);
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

        /// <summary>Stores an existing (or new) per-map override block (unlinked map).</summary>
        public static bool SaveMapOverride(int mapUniqueId, IEnumerable<string>? names,
            bool enabledDefault)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null || mapUniqueId < 0)
            {
                return false;
            }
            EnsureInitialized(component);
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

        /// <summary>Removes the per-map override so the map is linked to the shared config again.</summary>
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
        /// R47 S73 linked maps: resolves the layer a list/enable edit writes to. A
        /// linked map (no active override) edits the shared global default so every
        /// linked map follows; only an unlinked map (active override) edits its
        /// isolated block. Never auto-creates a map override on edit.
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
            bool isUnique = FindMapOverride(component, mapUniqueId) != null;
            return SafeZoneRules.ResolveEditScope(isUnique);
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

        public static PawnSafeZoneList? FindPawnMapList(PawnWorkOrder? entry,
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
        /// R46 S69: whether the pawn has a per-map safe-zone override entry.
        /// </summary>
        public static bool HasPawnMapOverride(PawnWorkOrder? entry, int mapUniqueId)
        {
            return FindPawnMapList(entry, mapUniqueId) != null;
        }

        /// <summary>R46 S69: effective enabled for this pawn+map (per-map entry then legacy fallback).</summary>
        public static bool CopyEffectivePawnEnabled(OrderedWorkGameComponent? component,
            PawnWorkOrder? entry, int mapUniqueId)
        {
            if (component == null)
            {
                return EffectiveMapEnabledRaw(null, mapUniqueId);
            }
            EnsureInitialized(component);
            SafeZoneMapOverride? mapOverride = FindMapOverride(component, mapUniqueId);
            bool global = component.safeZoneDefaultEnabled;
            bool hasMapOverride = mapOverride != null;
            bool mapEnabled = mapOverride != null
                ? mapOverride.enabledDefault
                : global;
            PawnSafeZoneList? mapEntry = FindPawnMapList(entry, mapUniqueId);
            SafeZoneEnabledOverride legacy = entry != null
                ? SafeZoneRules.NormalizeEnabledOverride(entry.safeZoneEnabledOverride)
                : SafeZoneEnabledOverride.Inherit;
            SafeZoneEnabledOverride pawnMap = mapEntry != null
                ? SafeZoneRules.NormalizeEnabledOverride(mapEntry.enabledOverride)
                : SafeZoneEnabledOverride.Inherit;
            return SafeZoneRules.EffectivePawnEnabled(global, hasMapOverride,
                mapEnabled, mapEntry != null, pawnMap, legacy);
        }

        /// <summary>
        /// R46 S69: enable override shown for a pawn+map; a per-map entry wins
        /// even when it is Inherit, otherwise legacy pawn-wide override is fallback.
        /// </summary>
        public static SafeZoneEnabledOverride ResolvePawnMapEnabledOverride(
            PawnWorkOrder? entry, int mapUniqueId)
        {
            PawnSafeZoneList? mapEntry = FindPawnMapList(entry, mapUniqueId);
            if (mapEntry != null)
            {
                return SafeZoneRules.NormalizeEnabledOverride(mapEntry.enabledOverride);
            }
            return entry != null
                ? SafeZoneRules.NormalizeEnabledOverride(entry.safeZoneEnabledOverride)
                : SafeZoneEnabledOverride.Inherit;
        }

        /// <summary>
        /// R46 S69: enables the per-pawn per-map override by copying the effective
        /// map list and effective map enabled state into a new block. An existing
        /// list-only block upgrades its Inherit enable to the copied map state.
        /// </summary>
        public static bool CopyPawnMapOverride(PawnWorkOrder? entry, int mapUniqueId)
        {
            if (entry == null || mapUniqueId < 0)
            {
                return false;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component != null)
            {
                EnsureInitialized(component);
            }
            if (entry.safeZoneMapLists == null)
            {
                entry.safeZoneMapLists = new List<PawnSafeZoneList>();
            }
            PawnSafeZoneList? existing = FindPawnMapList(entry, mapUniqueId);
            if (existing != null)
            {
                if (existing.enabledOverride != SafeZoneEnabledOverride.Inherit)
                {
                    return false;
                }
                existing.enabledOverride = SafeZoneRules.EnabledOverrideFor(
                    EffectiveMapEnabledRaw(component, mapUniqueId));
                version++;
                return true;
            }
            entry.safeZoneMapLists.Add(new PawnSafeZoneList
            {
                mapUniqueId = mapUniqueId,
                names = SafeZoneRules.CopyNamesForOverride(
                    EffectiveMapNamesRaw(component, mapUniqueId)),
                enabledOverride = SafeZoneRules.EnabledOverrideFor(
                    EffectiveMapEnabledRaw(component, mapUniqueId))
            });
            version++;
            return true;
        }

        /// <summary>
        /// R46 S69: removes a per-pawn per-map override so the pawn inherits the
        /// effective map config again. Legacy pawn-wide fallback fields are cleared
        /// so they cannot resurface as a hidden override.
        /// </summary>
        public static bool DisablePawnMapOverride(PawnWorkOrder? entry, int mapUniqueId)
        {
            if (entry == null || mapUniqueId < 0)
            {
                return false;
            }
            bool changed = false;
            PawnSafeZoneList? existing = FindPawnMapList(entry, mapUniqueId);
            if (existing != null && entry.safeZoneMapLists != null)
            {
                entry.safeZoneMapLists.Remove(existing);
                changed = true;
            }
            if (entry.safeZoneMode == SafeZoneMode.Own)
            {
                entry.safeZoneMode = SafeZoneMode.Inherit;
                changed = true;
            }
            if (entry.safeZoneKeys != null && entry.safeZoneKeys.Count > 0)
            {
                entry.safeZoneKeys.Clear();
                changed = true;
            }
            if (SafeZoneRules.NormalizeEnabledOverride(entry.safeZoneEnabledOverride)
                != SafeZoneEnabledOverride.Inherit)
            {
                entry.safeZoneEnabledOverride = SafeZoneEnabledOverride.Inherit;
                changed = true;
            }
            if (changed)
            {
                version++;
            }
            return changed;
        }

        /// <summary>
        /// R46 S69: stores the per-pawn per-map enable override. Creating the
        /// entry copies the effective map list + enabled state; Inherit on an
        /// existing entry keeps the own list and follows the effective map enabled.
        /// </summary>
        public static bool SavePawnMapEnabled(PawnWorkOrder? entry, int mapUniqueId,
            SafeZoneEnabledOverride enabled)
        {
            if (entry == null || mapUniqueId < 0)
            {
                return false;
            }
            SafeZoneEnabledOverride normalized = SafeZoneRules.NormalizeEnabledOverride(enabled);
            PawnSafeZoneList? existing = FindPawnMapList(entry, mapUniqueId);
            if (existing == null)
            {
                if (normalized == SafeZoneEnabledOverride.Inherit)
                {
                    return false;
                }
                OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
                if (component != null)
                {
                    EnsureInitialized(component);
                }
                if (entry.safeZoneMapLists == null)
                {
                    entry.safeZoneMapLists = new List<PawnSafeZoneList>();
                }
                entry.safeZoneMapLists.Add(new PawnSafeZoneList
                {
                    mapUniqueId = mapUniqueId,
                    names = SafeZoneRules.CopyNamesForOverride(
                        EffectiveMapNamesRaw(component, mapUniqueId)),
                    enabledOverride = normalized
                });
                version++;
                return true;
            }
            if (existing.enabledOverride == normalized)
            {
                return false;
            }
            existing.enabledOverride = normalized;
            version++;
            return true;
        }

        /// <summary>R46 S69 helper: adds a normalized own zone name to this pawn+map list.</summary>
        public static bool AddPawnMapName(PawnWorkOrder? entry, int mapUniqueId,
            string? name)
        {
            if (entry == null || mapUniqueId < 0)
            {
                return false;
            }
            string trimmed = (name ?? "").Trim();
            if (trimmed.Length == 0)
            {
                return false;
            }
            if (SafeZoneRules.IsHomeKey(trimmed))
            {
                trimmed = SafeZoneRules.HomeName;
            }
            PawnSafeZoneList? existing = FindPawnMapList(entry, mapUniqueId);
            if (existing == null)
            {
                CopyPawnMapOverride(entry, mapUniqueId);
                existing = FindPawnMapList(entry, mapUniqueId);
            }
            if (existing == null)
            {
                return false;
            }
            existing.names = SafeZoneRules.NormalizeNames(existing.names);
            if (existing.names.Count >= SafeZoneRules.MaxZones
                || SafeZoneRules.ContainsName(existing.names, trimmed))
            {
                return false;
            }
            existing.names.Add(trimmed);
            version++;
            return true;
        }

        /// <summary>R46 S69 helper: removes a normalized own zone name from this pawn+map list.</summary>
        public static bool RemovePawnMapName(PawnWorkOrder? entry, int mapUniqueId,
            string? name)
        {
            PawnSafeZoneList? existing = FindPawnMapList(entry, mapUniqueId);
            if (existing == null || string.IsNullOrWhiteSpace(name))
            {
                return false;
            }
            List<string> normalized = SafeZoneRules.NormalizeNames(existing.names);
            string? removed = null;
            List<string> result = new List<string>();
            for (int i = 0; i < normalized.Count; i++)
            {
                if (removed == null && SafeZoneRules.NameEquals(normalized[i], name))
                {
                    removed = normalized[i];
                    continue;
                }
                result.Add(normalized[i]);
            }
            if (removed == null)
            {
                return false;
            }
            existing.names = result;
            version++;
            return true;
        }

        /// <summary>
        /// Sets the per-pawn list mode for one map. Own is the full per-map
        /// override toggle (copies effective map list + enabled); Inherit removes
        /// the map entry (and clears legacy fallback) so it returns to inherit.
        /// </summary>
        public static bool SetPawnMapMode(PawnWorkOrder? entry, int mapUniqueId,
            SafeZoneMode mode)
        {
            if (entry == null || mapUniqueId < 0)
            {
                return false;
            }
            if (mode == SafeZoneMode.Own)
            {
                return CopyPawnMapOverride(entry, mapUniqueId);
            }
            return DisablePawnMapOverride(entry, mapUniqueId);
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
                OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
                if (component != null)
                {
                    EnsureInitialized(component);
                }
                existing = new PawnSafeZoneList
                {
                    mapUniqueId = mapUniqueId,
                    names = SafeZoneRules.NormalizeNames(names),
                    enabledOverride = SafeZoneRules.EnabledOverrideFor(
                        EffectiveMapEnabledRaw(component, mapUniqueId))
                };
                entry.safeZoneMapLists.Add(existing);
                version++;
                return true;
            }
            existing.names = SafeZoneRules.NormalizeNames(names);
            version++;
            return true;
        }

        /// <summary>R46 S69/S71: clears every safe-zone override of one pawn (returns cleared records).</summary>
        public static int ClearPawnSafeZoneOverrides(PawnWorkOrder? entry)
        {
            if (entry == null)
            {
                return 0;
            }
            int reset = 0;
            if (entry.safeZoneMapLists != null && entry.safeZoneMapLists.Count > 0)
            {
                for (int i = 0; i < entry.safeZoneMapLists.Count; i++)
                {
                    if (entry.safeZoneMapLists[i] != null)
                    {
                        reset++;
                    }
                }
                entry.safeZoneMapLists.Clear();
            }
            if (entry.safeZoneMode == SafeZoneMode.Own)
            {
                entry.safeZoneMode = SafeZoneMode.Inherit;
                reset++;
            }
            entry.safeZoneKeys = new List<string>();
            if (SafeZoneRules.NormalizeEnabledOverride(entry.safeZoneEnabledOverride)
                != SafeZoneEnabledOverride.Inherit)
            {
                entry.safeZoneEnabledOverride = SafeZoneEnabledOverride.Inherit;
                reset++;
            }
            if (reset > 0)
            {
                version++;
            }
            return reset;
        }

        /// <summary>R46 S71: clears one map's per-pawn safe-zone override entry.</summary>
        public static bool ClearPawnSafeZoneOverrideForMap(PawnWorkOrder? entry,
            int mapUniqueId)
        {
            PawnSafeZoneList? existing = FindPawnMapList(entry, mapUniqueId);
            if (existing == null || entry == null || entry.safeZoneMapLists == null)
            {
                return false;
            }
            entry.safeZoneMapLists.Remove(existing);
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
