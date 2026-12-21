using System;
using System.Collections.Generic;

namespace OrderedWork.Core
{
    /// <summary>
    /// Global zone definition stored outside any map: a stable logical key, the
    /// player-facing label and the zone color. Maps resolve the key to an allowed
    /// area by matching the definition label.
    /// </summary>
    public sealed class ZoneDefinition
    {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public string Key { get; set; } = "";
        public string Label { get; set; } = "";
        public string ColorHex { get; set; } = ZonePolicyRules.DefaultZoneColorHex;
        public string ModifiedUtc { get; set; } = "";

        public void Normalize()
        {
            SchemaVersion = CurrentSchemaVersion;
            Label = (Label ?? "").Trim();
            Key = ZonePolicyRules.NormalizeKey(string.IsNullOrWhiteSpace(Key) ? Label : Key);
            if (Label.Length == 0)
            {
                Label = Key;
            }
            ColorHex = ZonePolicyRules.NormalizeColorHex(ColorHex);
        }
    }

    /// <summary>Kind of map area shown by the zone manager list.</summary>
    public enum ZoneAreaKind
    {
        Allowed = 0,
        Home = 1,
        Technical = 2
    }

    /// <summary>Pure description of one area of a map for the zone manager list.</summary>
    public sealed class ZoneAreaInfo
    {
        public int AreaId { get; init; }
        public string AreaUniqueId { get; init; } = "";
        public string Label { get; init; } = "";
        public string ColorHex { get; init; } = ZonePolicyRules.DefaultZoneColorHex;
        public int CellCount { get; init; }
        public bool AreaIsAllowed { get; init; }
        public ZoneAreaKind Kind { get; init; } = ZoneAreaKind.Allowed;
    }

    /// <summary>
    /// One row of the zone manager list: a global definition and/or the map area that
    /// matches it by label. Area-only rows represent every other map area.
    /// </summary>
    public sealed class ZoneListEntry
    {
        public string Key { get; init; } = "";
        public string Label { get; init; } = "";
        public string ColorHex { get; init; } = ZonePolicyRules.DefaultZoneColorHex;
        public bool HasDefinition { get; init; }
        public bool HasArea { get; init; }
        public bool AreaIsAllowed { get; init; }
        public int AreaId { get; init; }
        public string AreaUniqueId { get; init; } = "";
        public int CellCount { get; init; }
        public ZoneAreaKind Kind { get; init; } = ZoneAreaKind.Allowed;
        public bool IsAreaOnly => !HasDefinition && HasArea;
    }

    /// <summary>
    /// Pure target of a per-map zone assignment: either Unrestricted or one map area.
    /// Areas match by numeric id or by unique load id so a reloaded/rebuilt area still
    /// resolves through its stable identifier. An optional logical zone key lets a
    /// rebuilt/renamed area still resolve through the global ZoneDefinition.
    /// </summary>
    public readonly struct ZoneTarget
    {
        private readonly int _areaId;
        private readonly string _areaUniqueId;
        private readonly string _areaLabel;
        private readonly string _zoneKey;
        private readonly bool _unrestricted;

        public int AreaId => _areaId;
        public string AreaUniqueId => _areaUniqueId;
        public string AreaLabel => _areaLabel;
        public string ZoneKey => _zoneKey;
        public bool Unrestricted => _unrestricted;

        private ZoneTarget(bool unrestricted, int areaId, string areaUniqueId, string areaLabel,
            string zoneKey)
        {
            _unrestricted = unrestricted;
            _areaId = areaId;
            _areaUniqueId = areaUniqueId ?? "";
            _areaLabel = areaLabel ?? "";
            _zoneKey = zoneKey ?? "";
        }

        public static ZoneTarget UnrestrictedTarget => new ZoneTarget(true, 0, "", "", "");

        public static ZoneTarget ForArea(int areaId, string? areaUniqueId, string? areaLabel,
            string? zoneKey = null)
        {
            return new ZoneTarget(false, areaId, areaUniqueId ?? "", areaLabel ?? "",
                zoneKey ?? "");
        }

        public bool MatchesArea(int areaId, string? areaUniqueId)
        {
            if (Unrestricted)
            {
                return false;
            }
            if (AreaId != 0 && AreaId == areaId)
            {
                return true;
            }
            return !string.IsNullOrEmpty(AreaUniqueId)
                && string.Equals(AreaUniqueId, areaUniqueId ?? "", StringComparison.Ordinal);
        }

        public bool MatchesKey(string? zoneKey)
        {
            if (Unrestricted || string.IsNullOrEmpty(ZoneKey) || string.IsNullOrEmpty(zoneKey))
            {
                return false;
            }
            return string.Equals(ZoneKey, zoneKey, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Core zone binding data (no RimWorld types).</summary>
    public sealed class ZoneBinding
    {
        public int MapUniqueId { get; init; }
        public int AreaId { get; init; }
        public string AreaUniqueId { get; init; } = "";
        public string AreaLabel { get; init; } = "";
        public bool Unrestricted { get; init; }
        public string ZoneKey { get; init; } = "";

        public ZoneTarget Target => Unrestricted
            ? ZoneTarget.UnrestrictedTarget
            : ZoneTarget.ForArea(AreaId, AreaUniqueId, AreaLabel, ZoneKey);

        public bool MatchesKey(string? zoneKey)
        {
            if (string.IsNullOrEmpty(ZoneKey) || string.IsNullOrEmpty(zoneKey))
            {
                return false;
            }
            return string.Equals(ZoneKey, zoneKey, StringComparison.OrdinalIgnoreCase);
        }

        public bool MatchesArea(ZoneTarget target)
        {
            if (Unrestricted || target.Unrestricted)
            {
                return false;
            }
            if (MatchesKey(target.ZoneKey))
            {
                return true;
            }
            if (target.MatchesArea(AreaId, AreaUniqueId))
            {
                return true;
            }
            // Legacy/label-only bindings fall back to the saved label as in S4.
            return AreaId == 0 && string.IsNullOrEmpty(AreaUniqueId)
                && !string.IsNullOrEmpty(AreaLabel) && !string.IsNullOrEmpty(target.AreaLabel)
                && string.Equals(AreaLabel, target.AreaLabel, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>All saved zone bindings of one pawn, used by the bulk assignment rule.</summary>
    public sealed class ZonePawnBindings
    {
        public string PawnId { get; init; } = "";
        public List<ZoneBinding> Bindings { get; init; } = new List<ZoneBinding>();
    }

    /// <summary>
    /// Saved bindings plus the live map restriction of one pawn, used for used-by
    /// counts and safe-delete affected pawn collection.
    /// </summary>
    public sealed class ZonePawnUsage
    {
        public string PawnId { get; init; } = "";
        public List<ZoneBinding> Bindings { get; init; } = new List<ZoneBinding>();
        public bool LiveHasArea { get; set; }
        public int LiveAreaId { get; set; }
        public string LiveAreaUniqueId { get; set; } = "";
    }

    /// <summary>
    /// Pure zone policy rules: one binding per map, target resolution, bulk assignment,
    /// used-by counts and safe-delete reassignment/cleanup. No RimWorld or Unity types.
    /// </summary>
    /// <summary>
    /// Display target of one Work Control quick zone column cell (R30 S10-S12): the
    /// pawn's current zone on the map, or Unrestricted when none.
    /// </summary>
    public readonly struct ZoneColumnCell
    {
        public bool Unrestricted { get; }
        public string Label { get; }
        public string ColorHex { get; }
        public string ZoneKey { get; }
        public int AreaId { get; }
        public string AreaUniqueId { get; }

        public ZoneColumnCell(bool unrestricted, string? label, string? colorHex,
            string? zoneKey, int areaId, string? areaUniqueId)
        {
            Unrestricted = unrestricted;
            Label = label ?? "";
            ColorHex = colorHex ?? "";
            ZoneKey = zoneKey ?? "";
            AreaId = areaId;
            AreaUniqueId = areaUniqueId ?? "";
        }
    }

    public static class ZonePolicyRules
    {
        public const string DefaultZoneColorHex = "#4FA3FF";
        public const bool DefaultWorkControlZoneColumn = true;
        public const int WorkControlZoneColumnSettingsVersion = 1;

        /// <summary>True for Home and player-created allowed areas only.</summary>
        public static bool IsImportantArea(ZoneAreaKind kind)
        {
            return kind == ZoneAreaKind.Allowed || kind == ZoneAreaKind.Home;
        }

        /// <summary>R17: only player allowed-area zones can be renamed.</summary>
        public static bool CanRenameZone(ZoneAreaKind kind)
        {
            return kind == ZoneAreaKind.Allowed;
        }

        /// <summary>R17: only player allowed-area zones can be deleted (never Home).</summary>
        public static bool CanDeleteZone(ZoneAreaKind kind)
        {
            return kind == ZoneAreaKind.Allowed;
        }

        /// <summary>R17: only player allowed-area zones can be colored; Home keeps vanilla color.</summary>
        public static bool CanColorZone(ZoneAreaKind kind)
        {
            return kind == ZoneAreaKind.Allowed;
        }

        /// <summary>R17: Home and allowed areas support expand/reduce/invert.</summary>
        public static bool CanUseAreaActions(ZoneAreaKind kind)
        {
            return kind == ZoneAreaKind.Allowed || kind == ZoneAreaKind.Home;
        }

        /// <summary>
        /// R22: red in the zone list means the area exists on this map but has
        /// zero cells; zones missing a map area are filtered out instead.
        /// </summary>
        public static bool IsZoneEmpty(ZoneListEntry? entry)
        {
            return entry != null && entry.HasArea && entry.CellCount <= 0;
        }

        /// <summary>
        /// Resolves the Work Control zone column toggle, migrating older configs
        /// that predate the version stamp to the new default.
        /// </summary>
        public static bool ResolveWorkControlZoneColumn(bool storedValue, ref int version)
        {
            if (version < WorkControlZoneColumnSettingsVersion)
            {
                version = WorkControlZoneColumnSettingsVersion;
                return DefaultWorkControlZoneColumn;
            }
            return storedValue;
        }

        public static readonly string[] ColorPalette =
        {
            "#4FA3FF",
            "#5FD068",
            "#F2C14E",
            "#E4572E",
            "#A06CD5",
            "#2EC4B6",
            "#FF8C42",
            "#9AA5B1"
        };

        /// <summary>Stable logical key derived from a zone label.</summary>
        public static string NormalizeKey(string? value)
        {
            string text = (value ?? "").Trim().ToLowerInvariant();
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            bool lastDash = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsLetterOrDigit(c))
                {
                    builder.Append(c);
                    lastDash = false;
                }
                else if (!lastDash && builder.Length > 0)
                {
                    builder.Append('-');
                    lastDash = true;
                }
            }
            string key = builder.ToString().Trim('-');
            return key.Length == 0 ? "zone" : key;
        }

        /// <summary>Returns a key derived from the label that does not collide with existing keys.</summary>
        public static string UniqueKey(string? label, IEnumerable<string>? existingKeys)
        {
            string baseKey = NormalizeKey(label);
            HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (existingKeys != null)
            {
                foreach (string? key in existingKeys)
                {
                    if (!string.IsNullOrWhiteSpace(key))
                    {
                        taken.Add(key.Trim());
                    }
                }
            }
            if (!taken.Contains(baseKey))
            {
                return baseKey;
            }
            for (int suffix = 2; suffix < 10000; suffix++)
            {
                string candidate = baseKey + "-" + suffix;
                if (!taken.Contains(candidate))
                {
                    return candidate;
                }
            }
            return baseKey + "-9999";
        }

        public static string NormalizeColorHex(string? value)
        {
            return TryCanonicalHex(value, out string canonical)
                ? canonical
                : DefaultZoneColorHex;
        }

        public static string FormatColorHex(int red, int green, int blue)
        {
            return "#" + ClampColor(red).ToString("X2",
                System.Globalization.CultureInfo.InvariantCulture)
                + ClampColor(green).ToString("X2",
                    System.Globalization.CultureInfo.InvariantCulture)
                + ClampColor(blue).ToString("X2",
                    System.Globalization.CultureInfo.InvariantCulture);
        }

        private static int ClampColor(int value)
        {
            if (value < 0)
            {
                return 0;
            }
            return value > 255 ? 255 : value;
        }

        /// <summary>
        /// Merges global definitions with every area of a map without duplicating the
        /// area that matches a definition label. Definitions keep their store order;
        /// unmatched map areas are appended sorted by label, unique id and area id.
        /// </summary>
        public static List<ZoneListEntry> MergeZoneList(
            IEnumerable<ZoneDefinition>? definitions, IEnumerable<ZoneAreaInfo>? areas)
        {
            List<ZoneAreaInfo> areaList = new List<ZoneAreaInfo>();
            if (areas != null)
            {
                foreach (ZoneAreaInfo? area in areas)
                {
                    if (area != null && IsImportantArea(area.Kind))
                    {
                        areaList.Add(area);
                    }
                }
            }
            bool[] usedAreas = new bool[areaList.Count];
            List<ZoneListEntry> result = new List<ZoneListEntry>();
            HashSet<string> takenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (definitions != null)
            {
                foreach (ZoneDefinition? definition in definitions)
                {
                    if (definition == null)
                    {
                        continue;
                    }
                    string label = (definition.Label ?? "").Trim();
                    int matchIndex = FindMatchingArea(areaList, usedAreas, label);
                    if (matchIndex < 0)
                    {
                        // R22: definitions without an area on this map are hidden
                        // instead of shown as red missing rows when switching maps.
                        continue;
                    }
                    ZoneAreaInfo area = areaList[matchIndex];
                    ZoneAreaKind kind = NormalizeAreaKind(area);
                    usedAreas[matchIndex] = true;
                    string key = string.IsNullOrWhiteSpace(definition.Key)
                        ? NormalizeKey(label)
                        : definition.Key!.Trim();
                    takenKeys.Add(key);
                    result.Add(new ZoneListEntry
                    {
                        Key = key,
                        Label = definition.Label ?? "",
                        ColorHex = NormalizeColorHex(definition.ColorHex),
                        HasDefinition = true,
                        HasArea = true,
                        AreaIsAllowed = area.AreaIsAllowed,
                        AreaId = area.AreaId,
                        AreaUniqueId = area.AreaUniqueId,
                        CellCount = Math.Max(0, area.CellCount),
                        Kind = kind
                    });
                }
            }

            List<ZoneAreaInfo> unmatched = new List<ZoneAreaInfo>();
            for (int i = 0; i < areaList.Count; i++)
            {
                if (!usedAreas[i])
                {
                    unmatched.Add(areaList[i]);
                }
            }
            unmatched.Sort(delegate(ZoneAreaInfo left, ZoneAreaInfo right)
            {
                int byLabel = string.Compare(left.Label ?? "", right.Label ?? "",
                    StringComparison.OrdinalIgnoreCase);
                if (byLabel != 0)
                {
                    return byLabel;
                }
                int byId = string.Compare(left.AreaUniqueId ?? "", right.AreaUniqueId ?? "",
                    StringComparison.Ordinal);
                return byId != 0 ? byId : left.AreaId.CompareTo(right.AreaId);
            });
            foreach (ZoneAreaInfo area in unmatched)
            {
                string key = AreaEntryKey(area);
                while (!takenKeys.Add(key))
                {
                    key += "#";
                }
                result.Add(new ZoneListEntry
                {
                    Key = key,
                    Label = (area.Label ?? "").Trim(),
                    ColorHex = NormalizeColorHex(area.ColorHex),
                    HasDefinition = false,
                    HasArea = true,
                    AreaIsAllowed = area.AreaIsAllowed,
                    AreaId = area.AreaId,
                    AreaUniqueId = area.AreaUniqueId ?? "",
                    CellCount = Math.Max(0, area.CellCount),
                    Kind = NormalizeAreaKind(area)
                });
            }
            return result;
        }

        private static ZoneAreaKind NormalizeAreaKind(ZoneAreaInfo area)
        {
            if (area.Kind == ZoneAreaKind.Allowed && !area.AreaIsAllowed)
            {
                return ZoneAreaKind.Home;
            }
            return area.Kind;
        }

        private static int FindMatchingArea(List<ZoneAreaInfo> areas, bool[] used,
            string definitionLabel)
        {
            if (definitionLabel.Length == 0)
            {
                return -1;
            }
            for (int i = 0; i < areas.Count; i++)
            {
                if (!used[i]
                    && string.Equals((areas[i].Label ?? "").Trim(), definitionLabel,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        public static string AreaEntryKey(ZoneAreaInfo? area)
        {
            if (area == null)
            {
                return "area:";
            }
            string id = !string.IsNullOrEmpty(area.AreaUniqueId)
                ? area.AreaUniqueId
                : area.AreaId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return "area:" + id;
        }

        public static ZoneListEntry? FindListEntry(IEnumerable<ZoneListEntry>? entries,
            string? key)
        {
            if (entries == null || string.IsNullOrWhiteSpace(key))
            {
                return null;
            }
            string trimmed = key!.Trim();
            foreach (ZoneListEntry? entry in entries)
            {
                if (entry != null && string.Equals(entry.Key ?? "", trimmed,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return entry;
                }
            }
            return null;
        }

        public static bool TryParseZoneColor(string? value, out int red, out int green, out int blue)
        {
            red = 0;
            green = 0;
            blue = 0;
            if (!TryCanonicalHex(value, out string canonical))
            {
                return false;
            }
            red = System.Convert.ToInt32(canonical.Substring(1, 2), 16);
            green = System.Convert.ToInt32(canonical.Substring(3, 2), 16);
            blue = System.Convert.ToInt32(canonical.Substring(5, 2), 16);
            return true;
        }

        public static ZoneDefinition? FindDefinition(IEnumerable<ZoneDefinition>? definitions,
            string? key)
        {
            if (definitions == null || string.IsNullOrWhiteSpace(key))
            {
                return null;
            }
            string trimmed = key.Trim();
            foreach (ZoneDefinition? definition in definitions)
            {
                if (definition != null && string.Equals(definition.Key ?? "", trimmed,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return definition;
                }
            }
            return null;
        }

        public static ZoneDefinition? FindDefinitionByLabel(IEnumerable<ZoneDefinition>? definitions,
            string? label, string? ignoreKey = null)
        {
            if (definitions == null || string.IsNullOrWhiteSpace(label))
            {
                return null;
            }
            string trimmed = label.Trim();
            foreach (ZoneDefinition? definition in definitions)
            {
                if (definition == null)
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(ignoreKey)
                    && string.Equals(definition.Key ?? "", ignoreKey, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (string.Equals((definition.Label ?? "").Trim(), trimmed,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return definition;
                }
            }
            return null;
        }

        public static bool IsDefinitionLabelAvailable(IEnumerable<ZoneDefinition>? definitions,
            string? label, string? ignoreKey)
        {
            if (string.IsNullOrWhiteSpace(label))
            {
                return false;
            }
            return FindDefinitionByLabel(definitions, label, ignoreKey) == null;
        }

        public static string KeyForAreaLabel(IEnumerable<ZoneDefinition>? definitions,
            string? areaLabel)
        {
            ZoneDefinition? definition = FindDefinitionByLabel(definitions, areaLabel);
            return definition?.Key ?? "";
        }

        public static string ResolveBindingZoneKey(IEnumerable<ZoneDefinition>? definitions,
            string? zoneKey, string? areaLabel)
        {
            string trimmed = (zoneKey ?? "").Trim();
            ZoneDefinition? byKey = FindDefinition(definitions, trimmed);
            if (byKey != null)
            {
                return byKey.Key ?? trimmed;
            }
            ZoneDefinition? byLabel = FindDefinitionByLabel(definitions, areaLabel);
            if (byLabel != null)
            {
                return byLabel.Key ?? trimmed;
            }
            return trimmed;
        }

        private static bool TryCanonicalHex(string? value, out string canonical)
        {
            canonical = "";
            string raw = (value ?? "").Trim();
            if (raw.Length > 0 && raw[0] == '#')
            {
                raw = raw.Substring(1);
            }
            if (raw.Length == 3)
            {
                raw = raw.Substring(0, 1) + raw.Substring(0, 1)
                    + raw.Substring(1, 1) + raw.Substring(1, 1)
                    + raw.Substring(2, 1) + raw.Substring(2, 1);
            }
            if (raw.Length != 6)
            {
                return false;
            }
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')
                    || (c >= 'A' && c <= 'F');
                if (!hex)
                {
                    return false;
                }
            }
            canonical = "#" + raw.ToUpperInvariant();
            return true;
        }

        public static ZoneBinding? FindBinding(IReadOnlyList<ZoneBinding>? bindings, int mapUniqueId)
        {
            if (bindings == null)
            {
                return null;
            }
            for (int i = 0; i < bindings.Count; i++)
            {
                ZoneBinding? binding = bindings[i];
                if (binding != null && binding.MapUniqueId == mapUniqueId)
                {
                    return binding;
                }
            }
            return null;
        }

        /// <summary>
        /// Target currently in force for a pawn on one map: the saved binding wins;
        /// without a binding the live map restriction is used; otherwise Unrestricted.
        /// </summary>
        public static ZoneTarget EffectiveTarget(IReadOnlyList<ZoneBinding>? bindings, int mapUniqueId,
            bool liveHasArea, int liveAreaId, string? liveAreaUniqueId)
        {
            ZoneBinding? binding = FindBinding(bindings, mapUniqueId);
            if (binding != null)
            {
                return binding.Target;
            }
            if (liveHasArea)
            {
                return ZoneTarget.ForArea(liveAreaId, liveAreaUniqueId ?? "", "");
            }
            return ZoneTarget.UnrestrictedTarget;
        }

        /// <summary>
        /// Replaces every binding for the map with one binding for the target, keeping
        /// unrelated maps intact and never mutating the input list.
        /// </summary>
        public static List<ZoneBinding> UpsertBinding(IEnumerable<ZoneBinding>? bindings, int mapUniqueId,
            ZoneTarget target)
        {
            List<ZoneBinding> result = new List<ZoneBinding>();
            if (bindings != null)
            {
                foreach (ZoneBinding? binding in bindings)
                {
                    if (binding == null)
                    {
                        continue;
                    }
                    if (mapUniqueId != 0 && binding.MapUniqueId == mapUniqueId)
                    {
                        continue;
                    }
                    result.Add(Copy(binding));
                }
            }
            if (mapUniqueId != 0)
            {
                result.Add(Create(mapUniqueId, target));
            }
            return result;
        }

        /// <summary>
        /// One-shot bulk rule: every pawn (deduplicated by non-empty pawn id) receives
        /// the target on the map while keeping its bindings for other maps.
        /// </summary>
        public static List<ZonePawnBindings> AssignBulk(IEnumerable<ZonePawnBindings>? pawns,
            int mapUniqueId, ZoneTarget target)
        {
            List<ZonePawnBindings> result = new List<ZonePawnBindings>();
            if (pawns == null)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ZonePawnBindings? pawn in pawns)
            {
                if (pawn == null)
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(pawn.PawnId) && !seen.Add(pawn.PawnId))
                {
                    continue;
                }
                result.Add(new ZonePawnBindings
                {
                    PawnId = pawn.PawnId ?? "",
                    Bindings = UpsertBinding(pawn.Bindings, mapUniqueId, target)
                });
            }
            return result;
        }

        /// <summary>
        /// Counts distinct pawns using the target on the map. A pawn counts when its
        /// saved binding matches or when its live map restriction uses that area.
        /// </summary>
        public static int UsedByCount(IEnumerable<ZonePawnUsage>? usages, int mapUniqueId, ZoneTarget target)
        {
            if (usages == null)
            {
                return 0;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int count = 0;
            foreach (ZonePawnUsage? usage in usages)
            {
                if (usage == null || !UsageMatchesTarget(usage, mapUniqueId, target))
                {
                    continue;
                }
                string id = usage.PawnId ?? "";
                if (id.Length == 0 || seen.Add(id))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Distinct pawn ids affected by deleting an area: saved bindings for that map
        /// plus live pawns whose current map restriction is the area, in input order.
        /// </summary>
        public static List<string> AffectedPawnIds(IEnumerable<ZonePawnUsage>? usages, int mapUniqueId,
            ZoneTarget deletedArea)
        {
            List<string> result = new List<string>();
            if (usages == null || deletedArea.Unrestricted)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ZonePawnUsage? usage in usages)
            {
                if (usage == null || !UsageUsesArea(usage, mapUniqueId, deletedArea))
                {
                    continue;
                }
                string id = usage.PawnId ?? "";
                if (seen.Add(id))
                {
                    result.Add(id);
                }
            }
            return result;
        }

        /// <summary>
        /// True when a zone picker option matches the trimmed search text by label
        /// or logical key (case-insensitive). An empty query matches every option.
        /// </summary>
        public static bool ZonePickerMatches(string? label, string? key, string? query)
        {
            string term = (query ?? "").Trim();
            if (term.Length == 0)
            {
                return true;
            }
            return (label ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                || (key ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Unrestricted cell for a pawn with no zone on the map.</summary>
        public static ZoneColumnCell UnrestrictedCell()
        {
            return new ZoneColumnCell(true, "", "", "", 0, "");
        }

        /// <summary>
        /// Quick zone column cell for one map area: no area is Unrestricted; a matching
        /// global definition supplies the label and color (like the Zone Manager list),
        /// otherwise the area label and normalized area color are used.
        /// </summary>
        public static ZoneColumnCell ColumnCell(ZoneAreaInfo? area,
            IEnumerable<ZoneDefinition>? definitions)
        {
            return area == null
                ? UnrestrictedCell()
                : ColumnCellForArea(area.Label, area.ColorHex, area.AreaId,
                    area.AreaUniqueId, definitions);
        }

        /// <summary>
        /// Quick zone column cell from raw area fields, so the draw path needs no
        /// intermediate area snapshot.
        /// </summary>
        public static ZoneColumnCell ColumnCellForArea(string? areaLabel,
            string? areaColorHex, int areaId, string? areaUniqueId,
            IEnumerable<ZoneDefinition>? definitions)
        {
            string label = (areaLabel ?? "").Trim();
            string zoneKey = KeyForAreaLabel(definitions, label);
            ZoneDefinition? definition = FindDefinition(definitions, zoneKey);
            string displayLabel = definition != null && !string.IsNullOrWhiteSpace(definition.Label)
                ? definition.Label!.Trim()
                : label;
            return new ZoneColumnCell(false, displayLabel,
                definition != null
                    ? NormalizeColorHex(definition.ColorHex)
                    : NormalizeColorHex(areaColorHex),
                zoneKey, areaId, areaUniqueId);
        }

        /// <summary>
        /// Safe-delete cleanup: every binding for the map that points at the deleted
        /// area becomes one binding for the replacement target. Other bindings and maps
        /// are preserved; the input is never mutated.
        /// </summary>
        public static List<ZoneBinding> ReassignForDelete(IEnumerable<ZoneBinding>? bindings,
            int mapUniqueId, ZoneTarget deletedArea, ZoneTarget replacement)
        {
            List<ZoneBinding> result = new List<ZoneBinding>();
            if (bindings == null)
            {
                return result;
            }
            bool replaced = false;
            foreach (ZoneBinding? binding in bindings)
            {
                if (binding == null)
                {
                    continue;
                }
                if (!deletedArea.Unrestricted
                    && binding.MapUniqueId == mapUniqueId
                    && binding.MatchesArea(deletedArea))
                {
                    if (!replaced)
                    {
                        result.Add(Create(mapUniqueId, replacement));
                        replaced = true;
                    }
                    continue;
                }
                result.Add(Copy(binding));
            }
            return result;
        }

        private static bool UsageMatchesTarget(ZonePawnUsage usage, int mapUniqueId, ZoneTarget target)
        {
            if (target.Unrestricted)
            {
                ZoneBinding? binding = FindBinding(usage.Bindings, mapUniqueId);
                if (binding != null)
                {
                    return binding.Unrestricted;
                }
                return !usage.LiveHasArea;
            }
            return UsageUsesArea(usage, mapUniqueId, target);
        }

        private static bool UsageUsesArea(ZonePawnUsage usage, int mapUniqueId, ZoneTarget area)
        {
            if (area.Unrestricted)
            {
                return false;
            }
            ZoneBinding? binding = FindBinding(usage.Bindings, mapUniqueId);
            if (binding != null && binding.MatchesArea(area))
            {
                return true;
            }
            return usage.LiveHasArea && area.MatchesArea(usage.LiveAreaId, usage.LiveAreaUniqueId);
        }

        private static ZoneBinding Copy(ZoneBinding binding)
        {
            return new ZoneBinding
            {
                MapUniqueId = binding.MapUniqueId,
                AreaId = binding.AreaId,
                AreaUniqueId = binding.AreaUniqueId ?? "",
                AreaLabel = binding.AreaLabel ?? "",
                Unrestricted = binding.Unrestricted,
                ZoneKey = binding.ZoneKey ?? ""
            };
        }

        private static ZoneBinding Create(int mapUniqueId, ZoneTarget target)
        {
            if (target.Unrestricted)
            {
                return new ZoneBinding
                {
                    MapUniqueId = mapUniqueId,
                    AreaId = 0,
                    AreaUniqueId = "",
                    AreaLabel = "",
                    Unrestricted = true,
                    ZoneKey = ""
                };
            }
            return new ZoneBinding
            {
                MapUniqueId = mapUniqueId,
                AreaId = target.AreaId,
                AreaUniqueId = target.AreaUniqueId ?? "",
                AreaLabel = target.AreaLabel ?? "",
                Unrestricted = false,
                ZoneKey = target.ZoneKey ?? ""
            };
        }
    }
}
