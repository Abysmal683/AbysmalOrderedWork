using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Data;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.Services
{
    /// <summary>
    /// RimWorld adapter for zone policy: map area APIs, saved PawnZoneBinding updates
    /// and live pawn restrictions. No per-tick or per-frame work; called from UI actions
    /// and draw-time read helpers only.
    /// </summary>
    public enum ZoneCreateFailure
    {
        None,
        NoMap,
        InvalidLabel,
        DuplicateLabel,
        MaxZones
    }

    public enum ZoneRenameFailure
    {
        None,
        NotFound,
        InvalidLabel,
        DuplicateLabel
    }

    public static class ZoneAssignmentService
    {
        private const string AreaDefaultLabelKey = "AreaDefaultLabel";
        public static bool IsAssignableArea(Area? area)
        {
            return area is Area_Allowed || area is Area_Home;
        }

        public static ZoneAreaKind KindOf(Area? area)
        {
            if (area is Area_Home)
            {
                return ZoneAreaKind.Home;
            }
            return area is Area_Allowed ? ZoneAreaKind.Allowed : ZoneAreaKind.Technical;
        }

        public static List<Area> AssignableAreas(Map? map)
        {
            List<Area> result = new List<Area>();
            foreach (Area area in CollectMapAreas(map))
            {
                if (area != null && IsAssignableArea(area))
                {
                    result.Add(area);
                }
            }
            result.Sort((a, b) => string.Compare(a.Label ?? "", b.Label ?? "",
                StringComparison.OrdinalIgnoreCase));
            return result;
        }

        /// <summary>
        /// Describes every area of a map for the zone manager list: allowed areas,
        /// Home and the default map zones, with label, color and current cell count.
        /// </summary>
        public static List<ZoneAreaInfo> DescribeMapAreas(Map? map)
        {
            List<ZoneAreaInfo> result = new List<ZoneAreaInfo>();
            foreach (Area area in CollectMapAreas(map))
            {
                ZoneAreaInfo? info = DescribeArea(area);
                if (info != null)
                {
                    result.Add(info);
                }
            }
            return result;
        }

        /// <summary>Describes one map area with its label, color and cell count.</summary>
        public static ZoneAreaInfo? DescribeArea(Area? area)
        {
            if (area == null)
            {
                return null;
            }
            return new ZoneAreaInfo
            {
                AreaId = area.ID,
                AreaUniqueId = area.GetUniqueLoadID() ?? "",
                Label = area.Label ?? area.InspectLabel ?? "",
                ColorHex = ToColorHex(area.Color),
                CellCount = area.TrueCount,
                AreaIsAllowed = area is Area_Allowed,
                Kind = KindOf(area)
            };
        }

        public static List<Area> CollectMapAreas(Map? map)
        {
            List<Area> result = new List<Area>();
            AreaManager? manager = map?.areaManager;
            if (manager == null)
            {
                return result;
            }
            HashSet<Area> seen = new HashSet<Area>();
            if (manager.AllAreas != null)
            {
                foreach (Area area in manager.AllAreas)
                {
                    if (IsAssignableArea(area))
                    {
                        AddArea(result, seen, area);
                    }
                }
            }
            if (manager.Home is Area_Home)
            {
                AddArea(result, seen, manager.Home);
            }
            return result;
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

        private static void AddArea(List<Area> areas, HashSet<Area> seen, Area? area)
        {
            if (area != null && seen.Add(area))
            {
                areas.Add(area);
            }
        }

        public static bool TryCreateAllowedArea(Map? map, string? label, out Area_Allowed? created)
        {
            created = null;
            if (map?.areaManager == null)
            {
                return false;
            }
            if (!map.areaManager.TryMakeNewAllowed(out Area_Allowed allowed) || allowed == null)
            {
                return false;
            }
            string trimmed = (label ?? "").Trim();
            if (trimmed.Length > 0)
            {
                allowed.SetLabel(trimmed);
            }
            created = allowed;
            return true;
        }

        /// <summary>
        /// S26: renames the actual Area_Allowed on its map, checking duplicate names
        /// only within that map (same names on other maps stay allowed) and updating
        /// bindings and safe-zone names that referenced it.
        /// </summary>
        public static bool RenameArea(Map? map, Area? area, string? label,
            out ZoneRenameFailure failure)
        {
            failure = ZoneRenameFailure.None;
            if (!(area is Area_Allowed allowed))
            {
                failure = ZoneRenameFailure.NotFound;
                return false;
            }
            Map? ownerMap = map ?? allowed.Map;
            if (ownerMap == null)
            {
                failure = ZoneRenameFailure.NotFound;
                return false;
            }
            string trimmed = (label ?? "").Trim();
            if (!ZonePolicyRules.IsValidAreaLabel(trimmed))
            {
                failure = ZoneRenameFailure.InvalidLabel;
                return false;
            }
            string oldLabel = allowed.Label ?? "";
            if (string.Equals(oldLabel, trimmed, StringComparison.Ordinal))
            {
                return true;
            }
            if (!IsAreaLabelAvailable(ownerMap, trimmed, allowed))
            {
                failure = ZoneRenameFailure.DuplicateLabel;
                return false;
            }
            allowed.SetLabel(trimmed);
            UpdateBindingLabelsForArea(allowed, oldLabel, trimmed);
            return true;
        }

        /// <summary>
        /// S31/S85: next free vanilla-style default allowed-area name using
        /// RimWorld's localized AreaDefaultLabel base (for example Area 1 or
        /// Área 1), scanning the current map's listed area labels.
        /// </summary>
        public static string DefaultAreaName(Map? map)
        {
            List<string> labels = new List<string>();
            foreach (ZoneAreaInfo info in DescribeMapAreas(map))
            {
                labels.Add(info.Label);
            }
            return ZonePolicyRules.NextDefaultAreaName(labels, DefaultAreaLabelFormat());
        }

        private static string DefaultAreaLabelFormat()
        {
            string localized = AreaDefaultLabelKey.Translate("{0}");
            return ZonePolicyRules.NormalizeAreaLabelFormat(localized);
        }

        /// <summary>
        /// S26/S31/S85: creates only the map's Area_Allowed through vanilla
        /// AreaManager.TryMakeNewAllowed, checking duplicate names only within that
        /// map. Empty text uses the next free localized default name. No global
        /// definition store is written.
        /// </summary>
        public static bool TryCreateZoneArea(Map? map, string? label,
            out Area_Allowed? created, out ZoneCreateFailure failure)
        {
            created = null;
            failure = ZoneCreateFailure.None;
            if (map?.areaManager == null)
            {
                failure = ZoneCreateFailure.NoMap;
                return false;
            }
            string trimmed = (label ?? "").Trim();
            if (trimmed.Length == 0)
            {
                trimmed = DefaultAreaName(map);
            }
            if (!ZonePolicyRules.IsValidAreaLabel(trimmed))
            {
                failure = ZoneCreateFailure.InvalidLabel;
                return false;
            }
            if (!IsAreaLabelAvailable(map, trimmed, null))
            {
                failure = ZoneCreateFailure.DuplicateLabel;
                return false;
            }
            if (!map.areaManager.CanMakeNewAllowed())
            {
                failure = ZoneCreateFailure.MaxZones;
                return false;
            }
            int paletteIndex = CollectMapAreas(map).Count;
            if (!TryCreateAllowedArea(map, trimmed, out Area_Allowed? area) || area == null)
            {
                failure = ZoneCreateFailure.MaxZones;
                return false;
            }
            string color = ZonePolicyRules.ColorPalette[
                paletteIndex % ZonePolicyRules.ColorPalette.Length];
            SetAreaColor(area, color);
            created = area;
            return true;
        }

        public static bool SetAreaColor(Area? area, string? colorHex)
        {
            if (!(area is Area_Allowed allowed)
                || !ZonePolicyRules.TryParseZoneColor(colorHex, out int red,
                    out int green, out int blue))
            {
                return false;
            }
            allowed.SetColor(new Color(red / 255f, green / 255f, blue / 255f, 1f));
            allowed.MarkForDraw();
            return true;
        }

        public static string ToColorHex(Color color)
        {
            return ZonePolicyRules.FormatColorHex(
                Mathf.RoundToInt(Mathf.Clamp01(color.r) * 255f),
                Mathf.RoundToInt(Mathf.Clamp01(color.g) * 255f),
                Mathf.RoundToInt(Mathf.Clamp01(color.b) * 255f));
        }

        /// <summary>
        /// Starts the vanilla allowed-area expand/shrink designator for one area.
        /// Vanilla keeps the active area in the private static Designator_AreaAllowed.selectedArea
        /// field; there is no public setter, so it is set through cached reflection.
        /// </summary>
        public static bool TryActivateAreaDesignator(Area? area, bool expand)
        {
            return TryActivateAreaDesignator(area, expand, out _);
        }

        /// <summary>
        /// True when the area can use the vanilla expand/reduce/invert actions: an
        /// allowed or Home area of the map the player is currently viewing.
        /// </summary>
        public static bool CanUseAreaActions(Area? area)
        {
            if (area == null || !ZonePolicyRules.CanUseAreaActions(KindOf(area))
                || area.Map == null || Find.CurrentMap == null)
            {
                return false;
            }
            return area.Map == Find.CurrentMap
                || area.Map.uniqueID == Find.CurrentMap.uniqueID;
        }

        public static bool TryActivateAreaDesignator(Area? area, bool expand,
            out Designator? designator)
        {
            designator = null;
            if (!CanUseAreaActions(area) || Find.DesignatorManager == null)
            {
                return false;
            }
            Area target = area!;
            try
            {
                Designator created;
                if (target is Area_Home)
                {
                    Designator_AreaAllowed.selectedArea = null;
                    created = expand
                        ? (Designator)new Designator_AreaHomeExpand()
                        : new Designator_AreaHomeClear();
                }
                else
                {
                    // Vanilla keeps the active allowed area in the public static field;
                    // assign it before constructing and selecting the designator so the
                    // Gizmo reads it.
                    Designator_AreaAllowed.selectedArea = target;
                    created = expand
                        ? (Designator)new Designator_AreaAllowedExpand()
                        : new Designator_AreaAllowedClear();
                }
                Find.DesignatorManager.Select(created);
                if (!object.ReferenceEquals(Find.DesignatorManager.SelectedDesignator, created))
                {
                    designator = null;
                    return false;
                }
                designator = created;
                return true;
            }
            catch (Exception)
            {
                Designator_AreaAllowed.selectedArea = null;
                designator = null;
                return false;
            }
        }

        /// <summary>
        /// Vanilla has no invert area designator; the closest vanilla API is
        /// Area.Invert(), applied directly to the selected allowed or Home area.
        /// </summary>
        public static bool TryInvertArea(Area? area)
        {
            if (area == null
                || !ZonePolicyRules.CanUseAreaActions(KindOf(area))
                || area.Map == null || Find.CurrentMap == null
                || area.Map.uniqueID != Find.CurrentMap.uniqueID)
            {
                return false;
            }
            area.Invert();
            area.MarkForDraw();
            return true;
        }

        private static void UpdateBindingLabelsForArea(Area area, string oldLabel, string newLabel)
        {
            Map? map = area.Map;
            if (map == null)
            {
                return;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    if (entry == null)
                    {
                        continue;
                    }
                    if (entry.zones == null)
                    {
                        continue;
                    }
                    foreach (PawnZoneBinding binding in entry.zones)
                    {
                        if (binding == null || binding.mapUniqueId != map.uniqueID
                            || binding.unrestricted)
                        {
                            continue;
                        }
                        bool matches = binding.areaId == area.ID
                            || (!string.IsNullOrEmpty(binding.areaUniqueId)
                                && string.Equals(binding.areaUniqueId, area.GetUniqueLoadID(),
                                    StringComparison.Ordinal))
                            || (!string.IsNullOrEmpty(oldLabel)
                                && string.Equals(binding.areaLabel ?? "", oldLabel,
                                    StringComparison.OrdinalIgnoreCase));
                        if (!matches)
                        {
                            continue;
                        }
                        binding.areaLabel = newLabel;
                        binding.zoneKey = newLabel;
                    }
                    if (entry.hasSharedNormalZone && !entry.sharedNormalZoneUnrestricted
                        && SafeZoneRules.NameEquals(entry.sharedNormalZoneArea, oldLabel))
                    {
                        entry.sharedNormalZoneArea =
                            SafeZoneRules.NormalizeSharedAreaName(newLabel);
                    }
                }
            }
            SafeZoneStore.RenameName(oldLabel, newLabel);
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
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            return ResolveEffectiveNormalArea(map, entry, out hasResolution);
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
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            if (!force && HasSafeZoneMemory(entry, map.uniqueID))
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
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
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
        /// R47 S76: assigns the pawn's shared normal-zone assignment (area name,
        /// or explicit Unrestricted when area is null) inherited by every linked map.
        /// </summary>
        public static bool AssignSharedNormalZone(Pawn? pawn, Area? area)
        {
            if (pawn == null)
            {
                return false;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return false;
            }
            SetSharedNormalZone(entry, area);
            if (pawn.Map != null)
            {
                ApplyEffectiveNormalZone(pawn, true);
            }
            return true;
        }

        /// <summary>
        /// R47 S76: assigns an explicit per-map normal-zone override (unlinks the map
        /// for this pawn); area null stores explicit Unrestricted (none).
        /// </summary>
        public static bool AssignNormalZoneOverride(Pawn? pawn, int mapUniqueId,
            Area? area)
        {
            if (pawn == null || mapUniqueId < 0)
            {
                return false;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return false;
            }
            SetNormalZoneOverride(entry, mapUniqueId, area);
            if (pawn.Map != null)
            {
                ApplyEffectiveNormalZone(pawn, true);
            }
            return true;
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
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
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
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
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
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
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
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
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

        private static bool HasSafeZoneMemory(PawnWorkOrder? entry, int mapUniqueId)
        {
            if (entry?.safeZoneRestore == null)
            {
                return false;
            }
            for (int i = 0; i < entry.safeZoneRestore.Count; i++)
            {
                PawnSafeZoneMemory memory = entry.safeZoneRestore[i];
                if (memory != null && memory.mapUniqueId == mapUniqueId)
                {
                    return true;
                }
            }
            return false;
        }

        private static PawnZoneBinding ToPawnBinding(ZoneBinding binding)
        {
            return new PawnZoneBinding
            {
                mapUniqueId = binding.MapUniqueId,
                areaId = binding.AreaId,
                areaUniqueId = binding.AreaUniqueId ?? "",
                areaLabel = binding.AreaLabel ?? "",
                unrestricted = binding.Unrestricted,
                zoneKey = binding.ZoneKey ?? ""
            };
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
            if (left.ID != 0 && left.ID == right.ID)
            {
                return true;
            }
            return string.Equals(left.GetUniqueLoadID(), right.GetUniqueLoadID(),
                StringComparison.Ordinal);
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
            if (area == null)
            {
                return false;
            }
            if (memory.areaId != 0 && area.ID == memory.areaId)
            {
                return true;
            }
            return !string.IsNullOrEmpty(memory.areaUniqueId)
                && string.Equals(area.GetUniqueLoadID(), memory.areaUniqueId,
                    StringComparison.Ordinal);
        }

        /// <summary>
        /// Resolves a saved binding on a map by area ID, unique load ID, old zoneKey
        /// (legacy definition key or zone name) and finally the saved label (S4).
        /// </summary>
        public static Area? ResolveArea(Map? map, PawnZoneBinding? binding)
        {
            return ResolveArea(map, binding, ZoneDefinitionStore.LoadCached());
        }

        /// <summary>
        /// Resolves a saved binding on a map: live area ID/unique load ID first, then
        /// a backward-compatible zoneKey (legacy definition key resolves to its label,
        /// or the key itself matches a label), then the saved area label.
        /// </summary>
        public static Area? ResolveArea(Map? map, PawnZoneBinding? binding,
            IReadOnlyList<ZoneDefinition>? definitions)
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
                if ((binding.areaId != 0 && area.ID == binding.areaId)
                    || (!string.IsNullOrEmpty(binding.areaUniqueId)
                        && string.Equals(area.GetUniqueLoadID(), binding.areaUniqueId,
                            StringComparison.Ordinal)))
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
                string legacyLabel = ZonePolicyRules.ResolveBindingZoneLabel(
                    definitions, zoneName, null);
                if (legacyLabel.Length > 0
                    && !string.Equals(legacyLabel, zoneName, StringComparison.OrdinalIgnoreCase))
                {
                    for (int i = 0; i < areas.Count; i++)
                    {
                        if (SafeZoneRules.MatchesAreaName(legacyLabel, areas[i].Label,
                            areas[i] is Area_Home))
                        {
                            return areas[i];
                        }
                    }
                }
            }
            if (!string.IsNullOrWhiteSpace(binding.areaLabel))
            {
                for (int i = 0; i < areas.Count; i++)
                {
                    if (SafeZoneRules.MatchesAreaName(binding.areaLabel, areas[i].Label,
                        areas[i] is Area_Home))
                    {
                        return areas[i];
                    }
                }
            }
            return null;
        }

        public static void AssignPawn(Pawn? pawn, Map? map, Area? area, PolicySource source = PolicySource.Manual)
        {
            if (pawn == null || map == null)
            {
                return;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return;
            }
            // R47 S76 linked maps: an unlinked map (existing override) edits its
            // isolated override; a linked map edits the pawn's shared assignment so
            // every linked map follows.
            if (SafeZoneRules.HasNormalZoneOverrideForMap(ToCoreBindings(entry.zones),
                map.uniqueID))
            {
                SetNormalZoneOverride(entry, map.uniqueID, area);
            }
            else
            {
                SetSharedNormalZone(entry, area);
            }
            if (pawn.Map != null && pawn.playerSettings != null)
            {
                ApplyEffectiveNormalZone(pawn, true);
            }
        }

        /// <summary>
        /// One-shot bulk assignment to every pawn assigned on the map (free colonists
        /// plus any pawn with an existing order on that map). Returns the pawn count.
        /// </summary>
        public static int ApplyToAllPawnsInMap(Map? map, Area? area)
        {
            if (map == null)
            {
                return 0;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return 0;
            }
            List<Pawn> pawns = CollectAssignablePawns(map, component);
            int count = 0;
            foreach (Pawn pawn in pawns)
            {
                AssignPawn(pawn, map, area);
                count++;
            }
            return count;
        }

        private static List<Pawn> CollectAssignablePawns(Map map,
            OrderedWorkGameComponent component)
        {
            List<Pawn> pawns = new List<Pawn>();
            Dictionary<string, Pawn> pawnById = new Dictionary<string, Pawn>(StringComparer.Ordinal);
            if (map.mapPawns != null)
            {
                foreach (Pawn pawn in map.mapPawns.FreeColonists)
                {
                    AddPawn(pawns, pawnById, pawn);
                }
            }
            if (component.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    if (entry?.pawn == null || entry.pawn.Dead || entry.pawn.Map != map
                        || entry.pawn.playerSettings == null)
                    {
                        continue;
                    }
                    AddPawn(pawns, pawnById, entry.pawn);
                }
            }
            return pawns;
        }

        /// <summary>
        /// R48 S80: global apply-to-all normal-zone assignment by zone name (blank
        /// or null = none/unrestricted) to every pawn on the map. A linked map (no
        /// map override) edits each pawn's shared assignment so every linked map
        /// follows; an unlinked map (map override present) edits only that map's
        /// per-pawn overrides. Returns the number of pawns updated; an unknown area
        /// name changes nothing and returns 0.
        /// </summary>
        public static int ApplyNormalZoneToAllPawns(Map? map, string? areaName)
        {
            return ApplyNormalZoneToAllPawns(map, areaName, false);
        }

        /// <summary>
        /// R48 S80: explicit "unlink/override this map and assign zone" action:
        /// creates or replaces a per-pawn per-map normal-zone override for every
        /// pawn on the map and assigns the zone there, leaving the shared normal
        /// zone of linked maps unchanged.
        /// </summary>
        public static int UnlinkMapAndApplyNormalZoneToAllPawns(Map? map,
            string? areaName)
        {
            return ApplyNormalZoneToAllPawns(map, areaName, true);
        }

        private static int ApplyNormalZoneToAllPawns(Map? map, string? areaName,
            bool forceMapOverride)
        {
            if (map == null || map.Disposed)
            {
                return 0;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return 0;
            }
            NormalZoneApplyAllPlan plan = SafeZoneRules.ResolveNormalZoneApplyAll(
                SafeZoneStore.HasMapOverride(map.uniqueID), forceMapOverride, areaName);
            Area? area = null;
            if (!plan.Unrestricted)
            {
                area = ResolveSafeZoneArea(map, plan.AreaName);
                if (area == null)
                {
                    return 0;
                }
            }
            List<Pawn> pawns = CollectAssignablePawns(map, component);
            int count = 0;
            foreach (Pawn pawn in pawns)
            {
                PawnWorkOrder? entry = component.GetOrCreateEntry(pawn);
                if (entry == null)
                {
                    continue;
                }
                if (plan.TouchesSharedConfig)
                {
                    SetSharedNormalZone(entry, area);
                }
                else
                {
                    SetNormalZoneOverride(entry, map.uniqueID, area);
                }
                ApplyEffectiveNormalZone(pawn, true);
                count++;
            }
            return count;
        }

        /// <summary>
        /// Snapshot of pawn bindings and live map restrictions for the map, used by
        /// used-by counts and safe-delete affected pawn collection.
        /// </summary>
        public static List<ZonePawnUsage> BuildUsages(Map? map)
        {
            List<ZonePawnUsage> result = new List<ZonePawnUsage>();
            if (map == null)
            {
                return result;
            }
            Dictionary<string, ZonePawnUsage> byId = new Dictionary<string, ZonePawnUsage>(StringComparer.Ordinal);
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    if (entry == null)
                    {
                        continue;
                    }
                    string id = entry.pawn != null ? entry.pawn.GetUniqueLoadID() : (entry.pawnId ?? "");
                    if (string.IsNullOrEmpty(id))
                    {
                        continue;
                    }
                    if (!byId.TryGetValue(id, out ZonePawnUsage? usage))
                    {
                        usage = new ZonePawnUsage { PawnId = id };
                        byId[id] = usage;
                        result.Add(usage);
                    }
                    if (entry.zones != null)
                    {
                        foreach (PawnZoneBinding binding in entry.zones)
                        {
                            if (binding != null)
                            {
                                usage.Bindings.Add(ToCore(binding));
                            }
                        }
                    }
                    NormalZoneResolution sharedResolution = ResolveEffectiveNormalZone(
                        entry, map.uniqueID);
                    if (sharedResolution.Kind == NormalZoneResolutionKind.Shared
                        && sharedResolution.Binding != null
                        && ZonePolicyRules.FindBinding(usage.Bindings, map.uniqueID) == null)
                    {
                        usage.Bindings.Add(sharedResolution.Binding);
                    }
                    if (entry.pawn != null && entry.pawn.Map == map && entry.pawn.playerSettings != null)
                    {
                        FillLive(usage, entry.pawn);
                    }
                }
            }
            if (map.mapPawns?.AllPawnsSpawned != null)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                {
                    if (pawn == null || pawn.Dead || pawn.playerSettings == null)
                    {
                        continue;
                    }
                    string id = pawn.GetUniqueLoadID();
                    if (!byId.TryGetValue(id, out ZonePawnUsage? usage))
                    {
                        usage = new ZonePawnUsage { PawnId = id };
                        byId[id] = usage;
                        result.Add(usage);
                    }
                    FillLive(usage, pawn);
                }
            }
            return result;
        }

        public static List<string> AffectedPawnLabels(Map? map, Area? area)
        {
            List<string> labels = new List<string>();
            if (map == null || area == null)
            {
                return labels;
            }
            List<ZonePawnUsage> usages = BuildUsages(map);
            List<string> ids = ZonePolicyRules.AffectedPawnIds(usages, map.uniqueID, ToTarget(area));
            if (ids.Count == 0)
            {
                return labels;
            }
            Dictionary<string, Pawn> pawnById = new Dictionary<string, Pawn>(StringComparer.Ordinal);
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    if (entry?.pawn != null)
                    {
                        pawnById[entry.pawn.GetUniqueLoadID()] = entry.pawn;
                    }
                }
            }
            if (map.mapPawns?.AllPawnsSpawned != null)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                {
                    if (pawn != null)
                    {
                        pawnById[pawn.GetUniqueLoadID()] = pawn;
                    }
                }
            }
            foreach (string id in ids)
            {
                if (pawnById.TryGetValue(id, out Pawn? pawn) && pawn != null)
                {
                    string label = pawn.LabelShort;
                    labels.Add(string.IsNullOrEmpty(label) ? id : label);
                }
                else
                {
                    labels.Add(id);
                }
            }
            return labels;
        }

        /// <summary>
        /// Safe delete: reassigns every affected binding and live restriction to the
        /// replacement (null = Unrestricted), removes the area from map.areaManager and
        /// leaves no saved binding pointing at the deleted area.
        /// </summary>
        public static int DeleteAreaSafe(Map? map, Area? area, Area? replacementArea)
        {
            if (map?.areaManager == null || !(area is Area_Allowed))
            {
                return 0;
            }
            if (replacementArea == area)
            {
                replacementArea = null;
            }
            ZoneTarget deleted = ToTarget(area);
            ZoneTarget replacement = ToTarget(replacementArea);
            List<ZonePawnUsage> usages = BuildUsages(map);
            List<string> affectedIds = ZonePolicyRules.AffectedPawnIds(usages, map.uniqueID, deleted);
            HashSet<string> affected = new HashSet<string>(affectedIds, StringComparer.Ordinal);
            HashSet<string> processedEntries = new HashSet<string>(StringComparer.Ordinal);
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    if (entry == null)
                    {
                        continue;
                    }
                    string key = EntryKey(entry);
                    processedEntries.Add(key);
                    List<ZoneBinding> core = ToCoreBindings(entry.zones);
                    ZoneBinding? mapOverride = ZonePolicyRules.FindBinding(core, map.uniqueID);
                    bool overrideMatched = mapOverride != null
                        && mapOverride.MatchesArea(deleted);
                    List<ZoneBinding> updated = ZonePolicyRules.ReassignForDelete(
                        core, map.uniqueID, deleted, replacement);
                    bool sharedMatched = entry.hasSharedNormalZone
                        && !entry.sharedNormalZoneUnrestricted
                        && SafeZoneRules.MatchesAreaName(entry.sharedNormalZoneArea,
                            area.Label, area is Area_Home);
                    bool sharedReassigned = false;
                    if (sharedMatched && mapOverride == null)
                    {
                        if (replacementArea == null)
                        {
                            entry.hasSharedNormalZone = true;
                            entry.sharedNormalZoneUnrestricted = true;
                            entry.sharedNormalZoneArea = "";
                        }
                        else
                        {
                            entry.hasSharedNormalZone = true;
                            entry.sharedNormalZoneUnrestricted = false;
                            entry.sharedNormalZoneArea =
                                SafeZoneRules.NormalizeSharedAreaName(replacementArea.Label);
                        }
                        sharedReassigned = true;
                    }
                    if (affected.Contains(key))
                    {
                        if (!overrideMatched && !sharedReassigned)
                        {
                            updated = ZonePolicyRules.UpsertBinding(updated,
                                map.uniqueID, replacement);
                        }
                        if (entry.pawn != null && entry.pawn.Map == map
                            && entry.pawn.playerSettings != null)
                        {
                            entry.pawn.playerSettings.AreaRestrictionInPawnCurrentMap =
                                replacementArea;
                        }
                    }
                    ApplyBindings(entry, updated, PolicySource.Manual);
                }
            }
            if (map.mapPawns?.AllPawnsSpawned != null)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                {
                    if (pawn == null || pawn.Dead)
                    {
                        continue;
                    }
                    string id = pawn.GetUniqueLoadID();
                    if (!affected.Contains(id))
                    {
                        continue;
                    }
                    if (pawn.playerSettings != null)
                    {
                        pawn.playerSettings.AreaRestrictionInPawnCurrentMap = replacementArea;
                    }
                    if (component == null || processedEntries.Contains(id))
                    {
                        continue;
                    }
                    PawnWorkOrder? entry = component.GetOrCreateEntry(pawn);
                    if (entry == null)
                    {
                        continue;
                    }
                    List<ZoneBinding> core = ToCoreBindings(entry.zones);
                    List<ZoneBinding> updated = ZonePolicyRules.UpsertBinding(
                        core, map.uniqueID, replacement);
                    ApplyBindings(entry, updated, PolicySource.Manual);
                }
            }
            // Vanilla Notify_AreaRemoved clears pawns restricted to the deleted area.
            // A remembered previous area that is deleted becomes unrestricted too,
            // so a calm restore never points at a dead area.
            if (component?.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    ClearSafeZoneMemoryForArea(entry, map, area);
                }
            }
            area.Delete();
            RefreshEffectiveNormalZones(null, false);
            return affectedIds.Count;
        }

        private static void ClearSafeZoneMemoryForArea(PawnWorkOrder entry, Map map,
            Area area)
        {
            if (entry?.safeZoneRestore == null || area == null)
            {
                return;
            }
            string uniqueId = area.GetUniqueLoadID() ?? "";
            foreach (PawnSafeZoneMemory memory in entry.safeZoneRestore)
            {
                if (memory == null || memory.mapUniqueId != map.uniqueID || !memory.hadArea)
                {
                    continue;
                }
                bool matches = (memory.areaId != 0 && memory.areaId == area.ID)
                    || (!string.IsNullOrEmpty(memory.areaUniqueId)
                        && string.Equals(memory.areaUniqueId, uniqueId,
                            StringComparison.Ordinal));
                if (!matches)
                {
                    continue;
                }
                memory.hadArea = false;
                memory.areaId = 0;
                memory.areaUniqueId = "";
                memory.areaLabel = "";
            }
        }

        private static string EntryKey(PawnWorkOrder entry)
        {
            return entry.pawn != null ? entry.pawn.GetUniqueLoadID() : (entry.pawnId ?? "");
        }

        private static void AddPawn(List<Pawn> pawns, Dictionary<string, Pawn> pawnById, Pawn? pawn)
        {
            if (pawn == null || pawn.Dead || pawn.playerSettings == null)
            {
                return;
            }
            string id = pawn.GetUniqueLoadID();
            if (string.IsNullOrEmpty(id) || pawnById.ContainsKey(id))
            {
                return;
            }
            pawnById[id] = pawn;
            pawns.Add(pawn);
        }

        private static void FillLive(ZonePawnUsage usage, Pawn pawn)
        {
            Area? live = pawn.playerSettings != null
                ? pawn.playerSettings.AreaRestrictionInPawnCurrentMap
                : null;
            if (live == null)
            {
                usage.LiveHasArea = false;
                usage.LiveAreaId = 0;
                usage.LiveAreaUniqueId = "";
                return;
            }
            usage.LiveHasArea = true;
            usage.LiveAreaId = live.ID;
            usage.LiveAreaUniqueId = live.GetUniqueLoadID();
        }

        private static ZoneTarget ToTarget(Area? area)
        {
            if (area == null)
            {
                return ZoneTarget.UnrestrictedTarget;
            }
            string name = (area.Label ?? "").Trim();
            return ZoneTarget.ForArea(area.ID, area.GetUniqueLoadID(), name, name);
        }

        private static ZoneBinding ToCore(PawnZoneBinding binding)
        {
            return new ZoneBinding
            {
                MapUniqueId = binding.mapUniqueId,
                AreaId = binding.areaId,
                AreaUniqueId = binding.areaUniqueId ?? "",
                AreaLabel = binding.areaLabel ?? "",
                Unrestricted = binding.unrestricted,
                ZoneKey = binding.zoneKey ?? ""
            };
        }

        private static List<ZoneBinding> ToCoreBindings(List<PawnZoneBinding>? zones)
        {
            List<ZoneBinding> result = new List<ZoneBinding>();
            if (zones == null)
            {
                return result;
            }
            foreach (PawnZoneBinding binding in zones)
            {
                if (binding != null)
                {
                    result.Add(ToCore(binding));
                }
            }
            return result;
        }

        private static void ApplyBindings(PawnWorkOrder entry, List<ZoneBinding> bindings, PolicySource source)
        {
            if (entry.zones == null)
            {
                entry.zones = new List<PawnZoneBinding>();
            }
            List<PawnZoneBinding> existing = entry.zones.Where(b => b != null).ToList();
            List<PawnZoneBinding> result = new List<PawnZoneBinding>(bindings.Count);
            foreach (ZoneBinding binding in bindings)
            {
                PawnZoneBinding? prior = existing.FirstOrDefault(b => b.mapUniqueId == binding.MapUniqueId);
                if (prior != null && SameBindingTarget(prior, binding))
                {
                    prior.areaLabel = binding.AreaLabel ?? "";
                    prior.zoneKey = binding.ZoneKey ?? "";
                    result.Add(prior);
                    continue;
                }
                result.Add(new PawnZoneBinding
                {
                    mapUniqueId = binding.MapUniqueId,
                    areaId = binding.AreaId,
                    areaUniqueId = binding.AreaUniqueId ?? "",
                    areaLabel = binding.AreaLabel ?? "",
                    unrestricted = binding.Unrestricted,
                    source = source,
                    zoneKey = binding.ZoneKey ?? ""
                });
            }
            entry.zones.Clear();
            entry.zones.AddRange(result);
        }

        private static bool SameBindingTarget(PawnZoneBinding prior, ZoneBinding binding)
        {
            if (prior.unrestricted != binding.Unrestricted)
            {
                return false;
            }
            if (binding.Unrestricted)
            {
                return true;
            }
            if (prior.areaId != binding.AreaId)
            {
                return false;
            }
            if (!string.Equals(prior.zoneKey ?? "", binding.ZoneKey ?? "",
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return string.Equals(prior.areaUniqueId ?? "", binding.AreaUniqueId ?? "",
                StringComparison.Ordinal);
        }
    }
}
