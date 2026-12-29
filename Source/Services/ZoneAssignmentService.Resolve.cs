using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.Services
{
    public static partial class ZoneAssignmentService
    {
        private static bool? lastZoneSystemEnabled;

        internal static void ResetFeatureState()
        {
            lastZoneSystemEnabled = null;
        }

        /// <summary>
        /// Reconciles the zones-system master switch with live restrictions. When
        /// the system is off, only managed normal-zone restrictions are released;
        /// when it turns on (or loads enabled) stored bindings are applied again
        /// through the normal effective-zone path. Stored bindings are untouched.
        /// </summary>
        public static void ReconcileFeatureState()
        {
            bool enabled = AbysmalOrderedWorkSettings.ZoneSystemEnabled;
            bool? previous = lastZoneSystemEnabled;
            lastZoneSystemEnabled = enabled;
            if (!enabled)
            {
                if (previous != false)
                {
                    ReleaseManagedNormalZones(null);
                }
                return;
            }
            if (previous != true)
            {
                RefreshEffectiveNormalZones(null, false);
            }
        }

        private static int ReleaseManagedNormalZones(Map? map)
        {
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            if (component?.entries == null)
            {
                return 0;
            }
            int changed = 0;
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                Pawn? pawn = entry?.pawn;
                if (pawn == null || pawn.Map == null || pawn.Dead || pawn.Destroyed)
                {
                    continue;
                }
                if (map != null && pawn.Map.uniqueID != map.uniqueID)
                {
                    continue;
                }
                if (ReleaseManagedNormalZone(pawn, entry))
                {
                    changed++;
                }
            }
            return changed;
        }

        private static bool ReleaseManagedNormalZone(Pawn pawn,
            PawnWorkOrder? entry)
        {
            Map? map = pawn.Map;
            if (map == null || pawn.playerSettings == null)
            {
                return false;
            }
            NormalZoneResolution resolution = ResolveEffectiveNormalZone(entry,
                map.uniqueID);
            if (!resolution.HasResolution || resolution.Unrestricted)
            {
                return false;
            }
            Area? effective = ResolveEffectiveNormalArea(map, entry,
                out bool hasResolution);
            if (!hasResolution || effective == null)
            {
                return false;
            }
            Area? current = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            bool matches = SameArea(current, effective);
            if (!ZoneFeatureRules.ShouldReleaseManagedNormalZone(
                AbysmalOrderedWorkSettings.ZoneSystemEnabled, hasResolution,
                resolution.Unrestricted, matches))
            {
                return false;
            }
            pawn.playerSettings.AreaRestrictionInPawnCurrentMap = null;
            return true;
        }

        /// <summary>Finds the concrete map area behind a zone manager row.</summary>
        public static Area? ResolveEntryArea(Map? map, ZoneListEntry? entry)
        {
            if (entry == null)
            {
                return null;
            }
            Area? byId = null;
            Area? byLabel = null;
            string label = (entry.Label ?? "").Trim();
            foreach (Area area in CollectMapAreas(map))
            {
                if (entry.AreaId != 0 && area.ID == entry.AreaId)
                {
                    byId = area;
                }
                if (!string.IsNullOrEmpty(entry.AreaUniqueId)
                    && string.Equals(area.GetUniqueLoadID(), entry.AreaUniqueId,
                        StringComparison.Ordinal))
                {
                    return area;
                }
                if (byLabel == null && label.Length > 0
                    && string.Equals((area.Label ?? "").Trim(), label,
                        StringComparison.OrdinalIgnoreCase))
                {
                    byLabel = area;
                }
            }
            return byId ?? byLabel;
        }

        public static bool IsAreaLabelAvailable(Map? map, string? label, Area? ignore)
        {
            string trimmed = (label ?? "").Trim();
            if (!ZonePolicyRules.IsValidAreaLabel(trimmed))
            {
                return false;
            }
            if (map?.areaManager?.AllAreas == null)
            {
                return true;
            }
            Area? home = map.areaManager.Home;
            if (home != null && home != ignore
                && string.Equals((home.Label ?? "").Trim(), trimmed,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            foreach (Area area in map.areaManager.AllAreas)
            {
                if (area == null || area == ignore)
                {
                    continue;
                }
                if (string.Equals((area.Label ?? "").Trim(), trimmed,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// S27: resolves a stored safe-zone name on a map by matching an important
        /// area label (allowed or Home), trimmed case-insensitively. Technical
        /// vanilla areas are never returned; a missing name returns null.
        /// </summary>
        public static Area? ResolveSafeZoneArea(Map? map, string? name)
        {
            if (map == null || string.IsNullOrWhiteSpace(name))
            {
                return null;
            }
            string trimmed = name.Trim();
            foreach (Area area in CollectMapAreas(map))
            {
                if (area != null
                    && SafeZoneRules.MatchesAreaName(trimmed, area.Label,
                        area is Area_Home))
                {
                    return area;
                }
            }
            return null;
        }

        /// <summary>
        /// R46 S70 / R47 S76: pure effective normal-zone resolution for one pawn+map
        /// under the linked maps model. Linked maps inherit the pawn's shared
        /// assignment by area name; unlinked maps use their own override (including
        /// explicit Unrestricted).
        /// </summary>
        public static NormalZoneResolution ResolveEffectiveNormalZone(
            PawnWorkOrder? entry, int mapUniqueId)
        {
            return SafeZoneRules.ResolveNormalZone(
                entry != null && entry.hasSharedNormalZone,
                entry != null && entry.sharedNormalZoneUnrestricted,
                entry?.sharedNormalZoneArea,
                ToCoreBindings(entry?.zones),
                mapUniqueId);
        }

        /// <summary>
        /// R46 S70 / R47 S76: resolves the pawn's effective normal zone area on a
        /// map. Overrides use the saved binding; shared/linked bindings resolve the
        /// shared area name on this map. hasResolution is false when no saved
        /// binding applies so live vanilla restrictions stay untouched.
        /// </summary>
        public static Area? ResolveEffectiveNormalArea(Map? map, PawnWorkOrder? entry,
            out bool hasResolution)
        {
            hasResolution = false;
            if (map == null)
            {
                return null;
            }
            NormalZoneResolution resolution = ResolveEffectiveNormalZone(entry,
                map.uniqueID);
            if (!resolution.HasResolution)
            {
                return null;
            }
            hasResolution = true;
            if (resolution.Unrestricted || resolution.Binding == null)
            {
                return null;
            }
            return ResolveArea(map, ToPawnBinding(resolution.Binding));
        }

        public static Area? ResolveEffectiveNormalArea(Pawn? pawn, Map? map,
            out bool hasResolution)
        {
            hasResolution = false;
            if (pawn == null || map == null)
            {
                return null;
            }
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            return ResolveEffectiveNormalArea(map, entry, out hasResolution);
        }

        /// <summary>
        /// R46 S70/S71 / R47 S76: applies the pawn's effective normal zone to its
        /// live restriction on the current map. Skips pawns under active safe-zone
        /// memory unless force is requested; when no saved binding resolves and
        /// force is false, leaves the live vanilla restriction untouched.
        /// </summary>
        public static bool ApplyEffectiveNormalZone(Pawn? pawn, bool force = false)
        {
            if (pawn?.Map == null || pawn.playerSettings == null)
            {
                return false;
            }
            Map map = pawn.Map;
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            if (!AbysmalOrderedWorkSettings.ZoneSystemEnabled)
            {
                return ReleaseManagedNormalZone(pawn, entry);
            }
            if (!force && SafeZoneService.FindMemory(entry, map.uniqueID) != null)
            {
                return false;
            }
            Area? target = ResolveEffectiveNormalArea(map, entry, out bool hasResolution);
            if (!hasResolution && !force)
            {
                return false;
            }
            Area? current = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            if (SameArea(current, target))
            {
                return false;
            }
            pawn.playerSettings.AreaRestrictionInPawnCurrentMap = target;
            return true;
        }

        /// <summary>Refreshes effective normal zones for spawned pawn entries (optionally one map).</summary>
        public static int RefreshEffectiveNormalZones(Map? map = null, bool force = false)
        {
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            if (!AbysmalOrderedWorkSettings.ZoneSystemEnabled)
            {
                return ReleaseManagedNormalZones(map);
            }
            if (component?.entries == null)
            {
                return 0;
            }
            int changed = 0;
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                Pawn? pawn = entry?.pawn;
                if (pawn == null || pawn.Map == null || pawn.Dead || pawn.Destroyed)
                {
                    continue;
                }
                if (map != null && pawn.Map.uniqueID != map.uniqueID)
                {
                    continue;
                }
                if (ApplyEffectiveNormalZone(pawn, force))
                {
                    changed++;
                }
            }
            return changed;
        }

        /// <summary>
        /// R46 S71 / R47 S76: removes every normal-zone per-map override of the
        /// pawn, relinking all maps to the pawn's shared assignment.
        /// </summary>
        public static int ResetNormalZoneOverrides(PawnWorkOrder? entry)
        {
            if (entry == null)
            {
                return 0;
            }
            List<ZoneBinding> current = ToCoreBindings(entry.zones);
            List<ZoneBinding> cleared = SafeZoneRules.RemoveAllNormalZoneOverrides(current);
            int removed = current.Count - cleared.Count;
            if (removed > 0)
            {
                ApplyBindings(entry, cleared, PolicySource.Manual);
            }
            return removed;
        }

        /// <summary>R46 S71 / R47 S76: removes one map's normal-zone override, relinking that map to the shared assignment.</summary>
        public static int ResetNormalZoneOverrideForMap(PawnWorkOrder? entry,
            int mapUniqueId)
        {
            if (entry == null || mapUniqueId < 0)
            {
                return 0;
            }
            List<ZoneBinding> current = ToCoreBindings(entry.zones);
            List<ZoneBinding> cleared = SafeZoneRules.RemoveNormalZoneOverride(
                current, mapUniqueId);
            int removed = current.Count - cleared.Count;
            if (removed > 0)
            {
                ApplyBindings(entry, cleared, PolicySource.Manual);
            }
            return removed;
        }

        /// <summary>
        /// R47 S76: links/unlinks one map for this pawn's normal zone. Unlinking
        /// copies the inherited effective assignment (including explicit none as an
        /// explicit Unrestricted base); linking clears the override (relink).
        /// Returns true when the number of overrides changed.
        /// </summary>
        public static bool ToggleNormalZoneLink(Pawn? pawn, int mapUniqueId)
        {
            if (pawn == null || mapUniqueId < 0)
            {
                return false;
            }
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return false;
            }
            if (SafeZoneRules.HasNormalZoneOverrideForMap(ToCoreBindings(entry.zones),
                mapUniqueId))
            {
                int removed = ResetNormalZoneOverrideForMap(entry, mapUniqueId);
                if (removed > 0)
                {
                    if (pawn.Map != null)
                    {
                        ApplyEffectiveNormalZone(pawn, true);
                    }
                    return true;
                }
                return false;
            }
            ZoneBinding? inherited = SafeZoneRules.CreateNormalZoneOverrideFromInherited(
                entry.hasSharedNormalZone, entry.sharedNormalZoneUnrestricted,
                entry.sharedNormalZoneArea, mapUniqueId);
            if (inherited == null)
            {
                return false;
            }
            List<ZoneBinding> current = ToCoreBindings(entry.zones);
            List<ZoneBinding> updated = SafeZoneRules.UpsertNormalZoneOverride(current,
                mapUniqueId, inherited.Unrestricted,
                SafeZoneRules.NormalZoneAreaName(inherited));
            ApplyBindings(entry, updated, PolicySource.Manual);
            if (pawn.Map != null)
            {
                ApplyEffectiveNormalZone(pawn, true);
            }
            return true;
        }

        private static void SetSharedNormalZone(PawnWorkOrder entry, Area? area)
        {
            if (area == null)
            {
                entry.hasSharedNormalZone = true;
                entry.sharedNormalZoneUnrestricted = true;
                entry.sharedNormalZoneArea = "";
                return;
            }
            string name = SafeZoneRules.NormalizeSharedAreaName(area.Label);
            entry.hasSharedNormalZone = name.Length > 0;
            entry.sharedNormalZoneUnrestricted = false;
            entry.sharedNormalZoneArea = name;
        }

        private static void SetNormalZoneOverride(PawnWorkOrder entry, int mapUniqueId,
            Area? area)
        {
            List<ZoneBinding> current = ToCoreBindings(entry.zones);
            List<ZoneBinding> updated = SafeZoneRules.UpsertNormalZoneOverride(current,
                mapUniqueId, area == null,
                area == null ? null : area.Label);
            ApplyBindings(entry, updated, PolicySource.Manual);
        }

        /// <summary>R46 S71: clears the current pawn's normal-zone overrides and refreshes its live restriction.</summary>
        public static int ResetNormalZoneOverrides(Pawn? pawn)
        {
            if (pawn == null)
            {
                return 0;
            }
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            if (entry == null)
            {
                return 0;
            }
            int removed = ResetNormalZoneOverrides(entry);
            if (removed > 0)
            {
                ApplyEffectiveNormalZone(pawn, true);
            }
            return removed;
        }

        /// <summary>R46 S71 / R47 S76: clears one map's normal-zone override (relinks it) and refreshes live.</summary>
        public static int ClearNormalZoneOverride(Pawn? pawn, int mapUniqueId)
        {
            if (pawn == null)
            {
                return 0;
            }
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            if (entry == null)
            {
                return 0;
            }
            int removed = ResetNormalZoneOverrideForMap(entry, mapUniqueId);
            if (removed > 0)
            {
                ApplyEffectiveNormalZone(pawn, true);
            }
            return removed;
        }

        /// <summary>
        /// R46 clipboard paste / R47 S76: replaces the target pawn's shared normal
        /// zone assignment and per-map overrides, and safe-zone per-map overrides
        /// (lists + enable states), keeps safe-zone restore memories, and
        /// refreshes the live restriction on its current map.
        /// </summary>
        public static bool ApplyPawnZoneClipboard(Pawn? pawn,
            PawnZoneClipboardSnapshot? snapshot)
        {
            if (pawn == null || snapshot == null)
            {
                return false;
            }
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return false;
            }
            entry.hasSharedNormalZone = snapshot.HasSharedNormalZone;
            entry.sharedNormalZoneUnrestricted = snapshot.HasSharedNormalZone
                && snapshot.SharedNormalZoneUnrestricted;
            entry.sharedNormalZoneArea = snapshot.HasSharedNormalZone
                && !snapshot.SharedNormalZoneUnrestricted
                    ? SafeZoneRules.NormalizeSharedAreaName(snapshot.SharedNormalZoneArea)
                    : "";
            if (entry.hasSharedNormalZone && !entry.sharedNormalZoneUnrestricted
                && entry.sharedNormalZoneArea.Length == 0)
            {
                entry.hasSharedNormalZone = false;
            }
            entry.zones = new List<PawnZoneBinding>();
            foreach (ZoneBinding binding in SafeZoneRules.CopyClipboardBindings(
                snapshot.Bindings))
            {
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
            entry.safeZoneMapLists = new List<PawnSafeZoneList>();
            foreach (SafeZoneClipboardList list in SafeZoneRules.CopyClipboardSafeLists(
                snapshot.SafeLists))
            {
                entry.safeZoneMapLists.Add(new PawnSafeZoneList
                {
                    mapUniqueId = list.MapUniqueId,
                    names = new List<string>(list.Names),
                    enabledOverride = SafeZoneRules.NormalizeEnabledOverride(
                        list.EnabledOverride)
                });
            }
            SafeZoneStore.NotifyGameContextChanged();
            ApplyEffectiveNormalZone(pawn, true);
            return true;
        }

        public static bool HasNormalZoneOverrides(PawnWorkOrder? entry)
        {
            return SafeZoneRules.HasNormalZoneOverrides(ToCoreBindings(entry?.zones));
        }

        public static bool HasNormalZoneOverrideForMap(PawnWorkOrder? entry,
            int mapUniqueId)
        {
            return SafeZoneRules.HasNormalZoneOverrideForMap(
                ToCoreBindings(entry?.zones), mapUniqueId);
        }

        /// <summary>R47 S75/S76: a map is linked to the pawn's shared normal-zone assignment when it has no override.</summary>
        public static bool IsNormalZoneLinked(PawnWorkOrder? entry, int mapUniqueId)
        {
            return SafeZoneRules.IsNormalZoneLinked(ToCoreBindings(entry?.zones),
                mapUniqueId);
        }

        /// <summary>One option of the safe-zone add menu, aggregated across all maps.</summary>
        public sealed class SafeZoneCandidate
        {
            public string Name { get; init; } = "";
            public string Label { get; init; } = "";
            public List<string> MapLabels { get; init; } = new List<string>();
        }

        /// <summary>
        /// R40: safe-zone add candidates aggregated from every loaded map, one row
        /// per unique zone name (trimmed case-insensitive, Home canonicalized) with
        /// the reference map labels as detail. Technical vanilla areas are never offered.
        /// </summary>
        public static List<SafeZoneCandidate> SafeZoneCandidates(
            IEnumerable<string>? presentNames)
        {
            List<SafeZoneZoneSource> sources = new List<SafeZoneZoneSource>();
            if (Find.Maps != null)
            {
                for (int m = 0; m < Find.Maps.Count; m++)
                {
                    Map? map = Find.Maps[m];
                    if (map == null || map.Disposed)
                    {
                        continue;
                    }
                    string mapLabel = MapDisplayLabel(map);
                    Area_Home? home = map.areaManager?.Home as Area_Home;
                    if (home != null)
                    {
                        string homeLabel = (home.Label ?? "").Trim();
                        sources.Add(new SafeZoneZoneSource
                        {
                            Name = SafeZoneRules.HomeName,
                            Label = homeLabel.Length > 0
                                ? homeLabel
                                : SafeZoneRules.HomeName,
                            MapLabel = mapLabel
                        });
                    }
                    foreach (Area area in AssignableAreas(map))
                    {
                        if (!(area is Area_Allowed allowed))
                        {
                            continue;
                        }
                        string areaLabel = (allowed.Label ?? "").Trim();
                        if (areaLabel.Length == 0
                            || !ZonePolicyRules.IsValidAreaLabel(areaLabel))
                        {
                            continue;
                        }
                        sources.Add(new SafeZoneZoneSource
                        {
                            Name = areaLabel,
                            Label = areaLabel,
                            MapLabel = mapLabel
                        });
                    }
                }
            }
            List<SafeZoneZoneName> aggregated = SafeZoneRules.AggregateZoneNames(
                sources, presentNames);
            List<SafeZoneCandidate> result = new List<SafeZoneCandidate>(aggregated.Count);
            for (int i = 0; i < aggregated.Count; i++)
            {
                SafeZoneZoneName entry = aggregated[i];
                result.Add(new SafeZoneCandidate
                {
                    Name = entry.Name,
                    Label = entry.Label,
                    MapLabels = entry.MapLabels
                });
            }
            return result;
        }

        private static string MapDisplayLabel(Map? map)
        {
            return map == null ? "—" : map.ToString();
        }

        /// <summary>
        /// S39a: resolves a remembered safe-zone previous area by live area ID or
        /// unique load ID only. A deleted area returns null so the caller restores
        /// unrestricted, matching vanilla Notify_AreaRemoved.
        /// </summary>
        public static Area? ResolveRememberedArea(Map? map, PawnSafeZoneMemory? memory)
        {
            if (map?.areaManager == null || memory == null || !memory.hadArea)
            {
                return null;
            }
            if (map.areaManager.AllAreas != null)
            {
                foreach (Area area in map.areaManager.AllAreas)
                {
                    if (MatchesRememberedArea(area, memory))
                    {
                        return area;
                    }
                }
            }
            Area? home = map.areaManager.Home;
            return home != null && MatchesRememberedArea(home, memory) ? home : null;
        }

        private static bool MatchesRememberedArea(Area? area, PawnSafeZoneMemory memory)
        {
            return MatchesAreaIdentity(area, memory.areaId, memory.areaUniqueId);
        }

        /// <summary>
        /// Resolves a saved binding on a map by live area ID or unique load ID first,
        /// then by its stored zone name against a matching important area label.
        /// </summary>
        public static Area? ResolveArea(Map? map, PawnZoneBinding? binding)
        {
            if (map == null || binding == null || binding.unrestricted)
            {
                return null;
            }
            List<Area> areas = CollectMapAreas(map);
            if (areas.Count == 0)
            {
                return null;
            }
            for (int i = 0; i < areas.Count; i++)
            {
                Area area = areas[i];
                if (MatchesAreaIdentity(area, binding.areaId, binding.areaUniqueId))
                {
                    return area;
                }
            }
            string zoneName = (binding.zoneKey ?? "").Trim();
            if (zoneName.Length > 0)
            {
                for (int i = 0; i < areas.Count; i++)
                {
                    if (SafeZoneRules.MatchesAreaName(zoneName, areas[i].Label,
                        areas[i] is Area_Home))
                    {
                        return areas[i];
                    }
                }
            }
            return null;
        }
    }
}
