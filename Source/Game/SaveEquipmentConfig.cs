using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using Verse;

namespace AbysmalOrderedWork.Data
{
    /// <summary>
    /// Scribe adapter for the additive per-save equipment configuration block
    /// (<c>saveEquipmentConfig</c>). The block carries the save-local equipment
    /// sets, the WorkType -> set assignment map, the one-time migration marker
    /// and the local schema version. Old saves load an unmarked empty block and
    /// are migrated once from the global library/profile by the game component.
    /// </summary>
    public sealed class SaveEquipmentConfigScribe : IExposable
    {
        public int schemaVersion = SaveEquipmentConfig.CurrentSchemaVersion;
        public bool initialized;
        public List<ScribedEquipmentSet> equipmentSets = new List<ScribedEquipmentSet>();
        public List<ScribedWorkTypeEquipmentSetEntry> workTypeEquipmentSetMap =
            new List<ScribedWorkTypeEquipmentSetEntry>();
        public List<ScribedWorkTypeClothingTagFallbackEntry> workTypeClothingTagFallbacks =
            new List<ScribedWorkTypeClothingTagFallbackEntry>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref schemaVersion, "schemaVersion",
                SaveEquipmentConfig.CurrentSchemaVersion);
            Scribe_Values.Look(ref initialized, "initialized", false);
            Scribe_Collections.Look(ref equipmentSets, "equipmentSets", LookMode.Deep);
            Scribe_Collections.Look(ref workTypeEquipmentSetMap, "workTypeEquipmentSetMap",
                LookMode.Deep);
            Scribe_Collections.Look(ref workTypeClothingTagFallbacks,
                "workTypeClothingTagFallbacks", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                EnsureCollections();
            }
        }

        public void EnsureCollections()
        {
            if (equipmentSets == null)
            {
                equipmentSets = new List<ScribedEquipmentSet>();
            }
            if (workTypeEquipmentSetMap == null)
            {
                workTypeEquipmentSetMap = new List<ScribedWorkTypeEquipmentSetEntry>();
            }
            if (workTypeClothingTagFallbacks == null)
            {
                workTypeClothingTagFallbacks =
                    new List<ScribedWorkTypeClothingTagFallbackEntry>();
            }
        }

        /// <summary>Populates the Scribe DTO from the pure local config.</summary>
        public void Apply(SaveEquipmentConfig? config)
        {
            SaveEquipmentConfig source = config ?? new SaveEquipmentConfig();
            SaveEquipmentConfigRules.Normalize(source);
            schemaVersion = source.SchemaVersion;
            initialized = source.Initialized;
            equipmentSets = (source.EquipmentSets ?? new List<EquipmentSet>())
                .Where(set => set != null)
                .Select(ScribedEquipmentSet.From)
                .ToList();
            workTypeEquipmentSetMap =
                (source.WorkTypeEquipmentSetMap ?? new Dictionary<string, string>())
                .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => new ScribedWorkTypeEquipmentSetEntry
                {
                    workTypeDefName = entry.Key,
                    equipmentSetId = entry.Value
                })
                .ToList();
            workTypeClothingTagFallbacks =
                (source.WorkTypeClothingTagFallbackMap ?? new Dictionary<string, string>())
                .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => new ScribedWorkTypeClothingTagFallbackEntry
                {
                    workTypeDefName = entry.Key,
                    tagName = entry.Value
                })
                .ToList();
        }

        /// <summary>Rebuilds and normalizes the pure local config from the DTO.</summary>
        public SaveEquipmentConfig ToConfig()
        {
            SaveEquipmentConfig config = new SaveEquipmentConfig
            {
                SchemaVersion = schemaVersion,
                Initialized = initialized,
                EquipmentSets = (equipmentSets ?? new List<ScribedEquipmentSet>())
                    .Where(set => set != null)
                    .Select(set => set.ToEquipmentSet())
                    .ToList(),
                WorkTypeEquipmentSetMap = new Dictionary<string, string>(StringComparer.Ordinal),
                WorkTypeClothingTagFallbackMap =
                    new Dictionary<string, string>(StringComparer.Ordinal)
            };
            foreach (ScribedWorkTypeEquipmentSetEntry entry in workTypeEquipmentSetMap
                ?? new List<ScribedWorkTypeEquipmentSetEntry>())
            {
                if (entry == null)
                {
                    continue;
                }
                string workType = (entry.workTypeDefName ?? "").Trim();
                string setId = (entry.equipmentSetId ?? "").Trim();
                if (workType.Length == 0 || setId.Length == 0)
                {
                    continue;
                }
                config.WorkTypeEquipmentSetMap[workType] = setId;
            }
            foreach (ScribedWorkTypeClothingTagFallbackEntry entry in
                workTypeClothingTagFallbacks
                ?? new List<ScribedWorkTypeClothingTagFallbackEntry>())
            {
                if (entry == null)
                {
                    continue;
                }
                string workType = (entry.workTypeDefName ?? "").Trim();
                string tagName = (entry.tagName ?? "").Trim();
                if (workType.Length == 0 || tagName.Length == 0)
                {
                    continue;
                }
                config.WorkTypeClothingTagFallbackMap[workType] = tagName;
            }
            SaveEquipmentConfigRules.Normalize(config);
            return config;
        }
    }

    public sealed class ScribedWorkTypeEquipmentSetEntry : IExposable
    {
        public string workTypeDefName = "";
        public string equipmentSetId = "";

        public void ExposeData()
        {
            Scribe_Values.Look(ref workTypeDefName, "workTypeDefName", "");
            Scribe_Values.Look(ref equipmentSetId, "equipmentSetId", "");
        }
    }

    public sealed class ScribedWorkTypeClothingTagFallbackEntry : IExposable
    {
        public string workTypeDefName = "";
        public string tagName = "";

        public void ExposeData()
        {
            Scribe_Values.Look(ref workTypeDefName, "workTypeDefName", "");
            Scribe_Values.Look(ref tagName, "tagName", "");
        }
    }

    public sealed class ScribedEquipmentSet : IExposable
    {
        public string id = "";
        public string name = "";
        public string modifiedUtc = "";
        public int schemaVersion = EquipmentSet.CurrentSchemaVersion;
        public EquipmentSetRole role = EquipmentSetRole.Mandatory;
        public int order;
        public string workTypeDefName = "";
        public List<ScribedCellRule> cells = new List<ScribedCellRule>();
        public List<ScribedInventoryGroup> inventory = new List<ScribedInventoryGroup>();
        public List<ScribedEquipmentEntry> executionOrder = new List<ScribedEquipmentEntry>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id", "");
            Scribe_Values.Look(ref name, "name", "");
            Scribe_Values.Look(ref modifiedUtc, "modifiedUtc", "");
            Scribe_Values.Look(ref schemaVersion, "schemaVersion",
                EquipmentSet.CurrentSchemaVersion);
            Scribe_Values.Look(ref role, "role", EquipmentSetRole.Mandatory);
            Scribe_Values.Look(ref order, "order", 0);
            Scribe_Values.Look(ref workTypeDefName, "workTypeDefName", "");
            Scribe_Collections.Look(ref cells, "cells", LookMode.Deep);
            Scribe_Collections.Look(ref inventory, "inventory", LookMode.Deep);
            Scribe_Collections.Look(ref executionOrder, "executionOrder", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (cells == null)
                {
                    cells = new List<ScribedCellRule>();
                }
                if (inventory == null)
                {
                    inventory = new List<ScribedInventoryGroup>();
                }
                if (executionOrder == null)
                {
                    executionOrder = new List<ScribedEquipmentEntry>();
                }
            }
        }

        public static ScribedEquipmentSet From(EquipmentSet? set)
        {
            ScribedEquipmentSet dto = new ScribedEquipmentSet();
            if (set == null)
            {
                return dto;
            }
            dto.id = set.Id ?? "";
            dto.name = set.Name ?? "";
            dto.modifiedUtc = set.ModifiedUtc ?? "";
            dto.schemaVersion = set.SchemaVersion;
            dto.role = set.Role;
            dto.order = set.Order;
            dto.workTypeDefName = set.WorkTypeDefName ?? "";
            dto.cells = (set.Cells ?? new List<CellRule>())
                .Where(rule => rule != null)
                .Select(ScribedCellRule.From)
                .ToList();
            dto.inventory = (set.Inventory ?? new List<InventoryGroup>())
                .Where(group => group != null)
                .Select(ScribedInventoryGroup.From)
                .ToList();
            dto.executionOrder = (set.ExecutionOrder ?? new List<EquipmentEntry>())
                .Where(entry => entry != null)
                .Select(ScribedEquipmentEntry.From)
                .ToList();
            return dto;
        }

        public EquipmentSet ToEquipmentSet()
        {
            return new EquipmentSet
            {
                Id = id ?? "",
                Name = name ?? "",
                ModifiedUtc = modifiedUtc ?? "",
                SchemaVersion = schemaVersion,
                Role = role,
                Order = order,
                WorkTypeDefName = string.IsNullOrWhiteSpace(workTypeDefName)
                    ? null
                    : workTypeDefName.Trim(),
                Cells = (cells ?? new List<ScribedCellRule>())
                    .Where(rule => rule != null)
                    .Select(rule => rule.ToCellRule())
                    .ToList(),
                Inventory = (inventory ?? new List<ScribedInventoryGroup>())
                    .Where(group => group != null)
                    .Select(group => group.ToInventoryGroup())
                    .ToList(),
                ExecutionOrder = (executionOrder ?? new List<ScribedEquipmentEntry>())
                    .Where(entry => entry != null)
                    .Select(entry => entry.ToEquipmentEntry())
                    .ToList()
            };
        }
    }

    public sealed class ScribedCellRule : IExposable
    {
        public string bodyDefName = "";
        public string bodyPartGroupDefName = "";
        public string apparelLayerDefName = "";
        public List<ScribedAlternative> alternatives = new List<ScribedAlternative>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref bodyDefName, "bodyDefName", "");
            Scribe_Values.Look(ref bodyPartGroupDefName, "bodyPartGroupDefName", "");
            Scribe_Values.Look(ref apparelLayerDefName, "apparelLayerDefName", "");
            Scribe_Collections.Look(ref alternatives, "alternatives", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars && alternatives == null)
            {
                alternatives = new List<ScribedAlternative>();
            }
        }

        public static ScribedCellRule From(CellRule rule)
        {
            return new ScribedCellRule
            {
                bodyDefName = rule.Cell.BodyDefName ?? "",
                bodyPartGroupDefName = rule.Cell.BodyPartGroupDefName ?? "",
                apparelLayerDefName = rule.Cell.ApparelLayerDefName ?? "",
                alternatives = (rule.Alternatives ?? new List<CellAlternative>())
                    .Where(alternative => alternative != null)
                    .Select(alternative => new ScribedAlternative
                    {
                        defName = alternative.DefName ?? "",
                        priority = alternative.Priority
                    })
                    .ToList()
            };
        }

        public CellRule ToCellRule()
        {
            return new CellRule
            {
                Cell = new ApparelSlotKey(
                    bodyDefName ?? "",
                    bodyPartGroupDefName ?? "",
                    apparelLayerDefName ?? ""),
                Alternatives = (alternatives ?? new List<ScribedAlternative>())
                    .Where(alternative => alternative != null)
                    .Select(alternative => new CellAlternative
                    {
                        DefName = alternative.defName ?? "",
                        Priority = alternative.priority
                    })
                    .ToList()
            };
        }
    }

    public sealed class ScribedAlternative : IExposable
    {
        public string defName = "";
        public int priority;

        public void ExposeData()
        {
            Scribe_Values.Look(ref defName, "defName", "");
            Scribe_Values.Look(ref priority, "priority", 0);
        }
    }

    public sealed class ScribedInventoryGroup : IExposable
    {
        public string id = "";
        public int count;
        public bool equipInHand;
        public List<ScribedAlternative> alternatives = new List<ScribedAlternative>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id", "");
            Scribe_Values.Look(ref count, "count", 0);
            Scribe_Values.Look(ref equipInHand, "equipInHand", false);
            Scribe_Collections.Look(ref alternatives, "alternatives", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars && alternatives == null)
            {
                alternatives = new List<ScribedAlternative>();
            }
        }

        public static ScribedInventoryGroup From(InventoryGroup group)
        {
            return new ScribedInventoryGroup
            {
                id = group.Id ?? "",
                count = group.Count,
                equipInHand = group.EquipInHand,
                alternatives = (group.Alternatives ?? new List<InventoryAlternative>())
                    .Where(alternative => alternative != null)
                    .Select(alternative => new ScribedAlternative
                    {
                        defName = alternative.DefName ?? "",
                        priority = alternative.Priority
                    })
                    .ToList()
            };
        }

        public InventoryGroup ToInventoryGroup()
        {
            return new InventoryGroup
            {
                Id = id ?? "",
                Count = count,
                EquipInHand = equipInHand,
                Alternatives = (alternatives ?? new List<ScribedAlternative>())
                    .Where(alternative => alternative != null)
                    .Select(alternative => new InventoryAlternative
                    {
                        DefName = alternative.defName ?? "",
                        Priority = alternative.priority
                    })
                    .ToList()
            };
        }
    }

    public sealed class ScribedEquipmentEntry : IExposable
    {
        public EquipmentEntryKind kind = EquipmentEntryKind.ApparelCell;
        public string bodyDefName = "";
        public string bodyPartGroupDefName = "";
        public string apparelLayerDefName = "";
        public string groupId = "";

        public void ExposeData()
        {
            Scribe_Values.Look(ref kind, "kind", EquipmentEntryKind.ApparelCell);
            Scribe_Values.Look(ref bodyDefName, "bodyDefName", "");
            Scribe_Values.Look(ref bodyPartGroupDefName, "bodyPartGroupDefName", "");
            Scribe_Values.Look(ref apparelLayerDefName, "apparelLayerDefName", "");
            Scribe_Values.Look(ref groupId, "groupId", "");
        }

        public static ScribedEquipmentEntry From(EquipmentEntry entry)
        {
            return new ScribedEquipmentEntry
            {
                kind = entry.Kind,
                bodyDefName = entry.Cell.BodyDefName ?? "",
                bodyPartGroupDefName = entry.Cell.BodyPartGroupDefName ?? "",
                apparelLayerDefName = entry.Cell.ApparelLayerDefName ?? "",
                groupId = entry.GroupId ?? ""
            };
        }

        public EquipmentEntry ToEquipmentEntry()
        {
            return new EquipmentEntry
            {
                Kind = kind,
                Cell = new ApparelSlotKey(
                    bodyDefName ?? "",
                    bodyPartGroupDefName ?? "",
                    apparelLayerDefName ?? ""),
                GroupId = groupId ?? ""
            };
        }
    }
}
