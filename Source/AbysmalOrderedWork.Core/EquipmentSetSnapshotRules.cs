using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure validation and planning for equipment-set configuration snapshots.
    /// No file access, no UI and no static caches; inputs are never mutated.
    /// </summary>
    public static class EquipmentSetSnapshotRules
    {
        public static SnapshotValidationResult Validate(SnapshotEnvelope? envelope)
        {
            return ValidateInternal(envelope, null);
        }

        public static SnapshotValidationResult Validate(
            SnapshotEnvelope? envelope,
            IReadOnlyCollection<string>? knownDefNames)
        {
            return ValidateInternal(envelope, KnownDefLookup(knownDefNames));
        }

        public static SnapshotValidationResult Validate(
            SnapshotEnvelope? envelope,
            Func<string, bool> isDefKnown)
        {
            return ValidateInternal(envelope, isDefKnown);
        }

        public static SnapshotPlan BuildImportPlan(
            SnapshotEnvelope? payload,
            IReadOnlyCollection<EquipmentSet>? targetSets = null,
            string? defaultName = null,
            Func<string>? guidFactory = null,
            bool confirmReplace = false,
            SnapshotAction action = SnapshotAction.Copy,
            EquipmentSet? replaceTarget = null,
            IReadOnlyCollection<string>? knownDefNames = null,
            Func<string, bool>? isDefKnown = null)
        {
            Func<string, bool>? predicate = isDefKnown ?? KnownDefLookup(knownDefNames);
            SnapshotValidationResult validation = ValidateInternal(payload, predicate);
            SnapshotPlan plan = new SnapshotPlan { IsValid = validation.IsValid };
            plan.Warnings.AddRange(validation.Warnings);
            plan.Errors.AddRange(validation.Errors);
            if (!validation.IsValid)
            {
                return plan;
            }

            switch (action)
            {
                case SnapshotAction.Skip:
                    return plan;
                case SnapshotAction.Copy:
                    return BuildCopyOperations(
                        plan, payload, validation.Sets, targetSets, defaultName, guidFactory);
                case SnapshotAction.ReplaceContent:
                    return BuildReplaceOperation(
                        plan, validation.Sets, replaceTarget, confirmReplace);
                default:
                    plan.IsValid = false;
                    plan.Errors.Add(new SnapshotWarning
                    {
                        Code = SnapshotCode.InvalidAction,
                        Message = "Unsupported snapshot import action."
                    });
                    return plan;
            }
        }

        /// <summary>
        /// Convenience overload: a selected target set selects ReplaceContent;
        /// without one it falls back to Copy.
        /// </summary>
        public static SnapshotPlan BuildImportPlan(
            SnapshotEnvelope? payload,
            EquipmentSet? replaceTarget,
            IReadOnlyCollection<EquipmentSet>? targetSets = null,
            string? defaultName = null,
            Func<string>? guidFactory = null,
            bool confirmReplace = false,
            IReadOnlyCollection<string>? knownDefNames = null)
        {
            return BuildImportPlan(
                payload,
                targetSets,
                defaultName,
                guidFactory,
                confirmReplace,
                replaceTarget != null ? SnapshotAction.ReplaceContent : SnapshotAction.Copy,
                replaceTarget,
                knownDefNames);
        }

        public static EquipmentSet? FindTargetById(
            IReadOnlyCollection<EquipmentSet>? targetSets,
            string? id)
        {
            if (targetSets == null || string.IsNullOrWhiteSpace(id))
            {
                return null;
            }
            string key = id.Trim();
            foreach (EquipmentSet set in targetSets)
            {
                if (set != null && string.Equals(set.Id, key, StringComparison.Ordinal))
                {
                    return set;
                }
            }
            return null;
        }

        public static EquipmentSet? FindTargetByName(
            IReadOnlyCollection<EquipmentSet>? targetSets,
            string? name)
        {
            if (targetSets == null || string.IsNullOrWhiteSpace(name))
            {
                return null;
            }
            string key = name.Trim();
            foreach (EquipmentSet set in targetSets)
            {
                if (set != null
                    && !string.IsNullOrWhiteSpace(set.Name)
                    && string.Equals(set.Name.Trim(), key, StringComparison.OrdinalIgnoreCase))
                {
                    return set;
                }
            }
            return null;
        }

        /// <summary>
        /// Finds a target by exact id first, then by case-insensitive name.
        /// Duplicate names are safe and resolve to the first match.
        /// </summary>
        public static EquipmentSet? FindTarget(
            IReadOnlyCollection<EquipmentSet>? targetSets,
            string? idOrName)
        {
            if (targetSets == null || string.IsNullOrWhiteSpace(idOrName))
            {
                return null;
            }
            EquipmentSet? byId = FindTargetById(targetSets, idOrName);
            return byId ?? FindTargetByName(targetSets, idOrName);
        }

        private static SnapshotValidationResult ValidateInternal(
            SnapshotEnvelope? envelope,
            Func<string, bool>? isDefKnown)
        {
            SnapshotValidationResult result = new SnapshotValidationResult();
            if (envelope == null)
            {
                result.Errors.Add(new SnapshotWarning
                {
                    Code = SnapshotCode.InvalidEnvelope,
                    Message = "Snapshot envelope is missing."
                });
                result.IsValid = false;
                return result;
            }
            if (!string.Equals(envelope.Format, SnapshotEnvelope.CurrentFormat, StringComparison.Ordinal))
            {
                result.Errors.Add(new SnapshotWarning
                {
                    Code = SnapshotCode.InvalidEnvelope,
                    Message = "Snapshot format '" + (envelope.Format ?? "") + "' is not supported."
                });
                result.IsValid = false;
                return result;
            }
            if (envelope.SchemaVersion != SnapshotEnvelope.CurrentSchemaVersion)
            {
                string code = envelope.SchemaVersion > SnapshotEnvelope.CurrentSchemaVersion
                    ? SnapshotCode.FutureSchema
                    : SnapshotCode.UnsupportedSchema;
                result.Errors.Add(new SnapshotWarning
                {
                    Code = code,
                    Message = "Snapshot schema version " + envelope.SchemaVersion
                        + " is not supported; expected " + SnapshotEnvelope.CurrentSchemaVersion + "."
                });
                result.IsValid = false;
                return result;
            }

            bool valid = true;
            foreach (SnapshotObject? item in envelope.Objects ?? new List<SnapshotObject>())
            {
                if (item == null)
                {
                    continue;
                }
                if (!string.Equals(item.Kind, SnapshotObject.EquipmentSetKind, StringComparison.Ordinal))
                {
                    result.Warnings.Add(new SnapshotWarning
                    {
                        Code = SnapshotCode.UnknownObjectKind,
                        Kind = item.Kind,
                        Message = "Unknown snapshot object kind '" + (item.Kind ?? "")
                            + "' was ignored."
                    });
                    continue;
                }
                if (item.SchemaVersion != EquipmentSet.CurrentSchemaVersion)
                {
                    valid = false;
                    result.Errors.Add(new SnapshotWarning
                    {
                        Code = SnapshotCode.UnsupportedEquipmentSetSchema,
                        Kind = item.Kind,
                        Message = "Equipment set schema version " + item.SchemaVersion
                            + " is not supported; expected " + EquipmentSet.CurrentSchemaVersion + "."
                    });
                    continue;
                }
                if (item.Data == null)
                {
                    valid = false;
                    result.Errors.Add(new SnapshotWarning
                    {
                        Code = SnapshotCode.MissingObjectData,
                        Kind = item.Kind,
                        Message = "Equipment set snapshot object is missing its data."
                    });
                    continue;
                }

                EquipmentSet normalized = NormalizeClone(item.Data, result.Warnings);
                if (isDefKnown != null)
                {
                    AddMissingDefWarnings(normalized, isDefKnown, result.Warnings);
                }
                result.Sets.Add(normalized);
            }

            result.IsValid = valid;
            return result;
        }

        private static SnapshotPlan BuildCopyOperations(
            SnapshotPlan plan,
            SnapshotEnvelope? payload,
            List<EquipmentSet> sets,
            IReadOnlyCollection<EquipmentSet>? targetSets,
            string? defaultName,
            Func<string>? guidFactory)
        {
            List<string?> rawNames = CollectRawEquipmentSetNames(payload);
            HashSet<string> usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (EquipmentSet target in targetSets ?? new List<EquipmentSet>())
            {
                if (target != null && !string.IsNullOrWhiteSpace(target.Name))
                {
                    usedNames.Add(target.Name.Trim());
                }
            }

            for (int index = 0; index < sets.Count; index++)
            {
                EquipmentSet source = sets[index];
                string? rawName = index < rawNames.Count ? rawNames[index] : source.Name;
                string root;
                if (!string.IsNullOrWhiteSpace(rawName))
                {
                    root = rawName.Trim();
                }
                else if (!string.IsNullOrWhiteSpace(defaultName))
                {
                    root = defaultName.Trim();
                }
                else
                {
                    root = "Equipment set";
                }

                string freshName = EquipmentSetNaming.ImportedCopyName(root, usedNames);
                usedNames.Add(freshName);
                string generated = guidFactory != null ? guidFactory() : Guid.NewGuid().ToString("N");
                string freshId = string.IsNullOrWhiteSpace(generated)
                    ? Guid.NewGuid().ToString("N")
                    : generated.Trim();
                EquipmentSet copy = source.Clone();
                copy.Id = freshId;
                copy.Name = freshName;
                plan.Operations.Add(new SnapshotOperation
                {
                    Action = SnapshotAction.Copy,
                    FreshId = freshId,
                    FreshName = freshName,
                    Set = copy,
                    RequiresConfirmation = false
                });
            }

            return plan;
        }

        private static SnapshotPlan BuildReplaceOperation(
            SnapshotPlan plan,
            List<EquipmentSet> sets,
            EquipmentSet? target,
            bool confirmReplace)
        {
            if (target == null)
            {
                plan.IsValid = false;
                plan.Errors.Add(new SnapshotWarning
                {
                    Code = SnapshotCode.ReplaceTargetRequired,
                    Message = "Replace content requires a selected target equipment set."
                });
                return plan;
            }
            if (sets.Count == 0)
            {
                return plan;
            }
            if (sets.Count > 1)
            {
                plan.Warnings.Add(new SnapshotWarning
                {
                    Code = SnapshotCode.MultipleReplaceIgnored,
                    Count = sets.Count - 1,
                    Message = "Only the first equipment set in the snapshot can replace the target."
                });
            }

            string targetId = target.Id ?? "";
            string targetName = target.Name ?? "";
            if (!confirmReplace)
            {
                plan.Operations.Add(new SnapshotOperation
                {
                    Action = SnapshotAction.ReplaceContent,
                    TargetId = targetId,
                    TargetName = targetName,
                    Set = null,
                    RequiresConfirmation = true
                });
                plan.Warnings.Add(new SnapshotWarning
                {
                    Code = SnapshotCode.ReplaceConfirmationRequired,
                    Message = "Replacing the content of '" + targetName + "' requires confirmation."
                });
                return plan;
            }

            EquipmentSet content = sets[0].Clone();
            content.Id = targetId;
            content.Name = targetName;
            plan.Operations.Add(new SnapshotOperation
            {
                Action = SnapshotAction.ReplaceContent,
                TargetId = targetId,
                TargetName = targetName,
                Set = content,
                RequiresConfirmation = false
            });
            return plan;
        }

        private static List<string?> CollectRawEquipmentSetNames(SnapshotEnvelope? payload)
        {
            List<string?> names = new List<string?>();
            foreach (SnapshotObject? item in payload?.Objects ?? new List<SnapshotObject>())
            {
                if (item == null
                    || !string.Equals(item.Kind, SnapshotObject.EquipmentSetKind, StringComparison.Ordinal)
                    || item.SchemaVersion != EquipmentSet.CurrentSchemaVersion
                    || item.Data == null)
                {
                    continue;
                }
                names.Add(item.Data.Name);
            }
            return names;
        }

        private static EquipmentSet NormalizeClone(
            EquipmentSet source,
            List<SnapshotWarning> warnings)
        {
            int rawCells = source.Cells?.Count ?? 0;
            int rawCellAlternatives = CountCellAlternatives(source.Cells);
            int rawGroups = source.Inventory?.Count ?? 0;
            int rawGroupAlternatives = CountInventoryAlternatives(source.Inventory);
            int rawExecution = source.ExecutionOrder?.Count ?? 0;

            EquipmentSet clone = source.Clone();
            clone.Normalize();
            clone.SchemaVersion = EquipmentSet.CurrentSchemaVersion;

            int dropped = Dropped(rawCells, clone.Cells.Count)
                + Dropped(rawCellAlternatives, CountCellAlternatives(clone.Cells))
                + Dropped(rawGroups, clone.Inventory.Count)
                + Dropped(rawGroupAlternatives, CountInventoryAlternatives(clone.Inventory))
                + Dropped(rawExecution, clone.ExecutionOrder.Count);
            if (dropped > 0)
            {
                warnings.Add(new SnapshotWarning
                {
                    Code = SnapshotCode.NormalizationDropped,
                    Count = dropped,
                    Message = "Normalization dropped " + dropped
                        + " invalid or duplicate equipment-set entries."
                });
            }
            return clone;
        }

        private static int CountCellAlternatives(List<CellRule>? cells)
        {
            int count = 0;
            foreach (CellRule? rule in cells ?? new List<CellRule>())
            {
                if (rule?.Alternatives != null)
                {
                    count += rule.Alternatives.Count;
                }
            }
            return count;
        }

        private static int CountInventoryAlternatives(List<InventoryGroup>? groups)
        {
            int count = 0;
            foreach (InventoryGroup? group in groups ?? new List<InventoryGroup>())
            {
                if (group?.Alternatives != null)
                {
                    count += group.Alternatives.Count;
                }
            }
            return count;
        }

        private static int Dropped(int before, int after)
        {
            return Math.Max(0, before - after);
        }

        private static void AddMissingDefWarnings(
            EquipmentSet set,
            Func<string, bool> isDefKnown,
            List<SnapshotWarning> warnings)
        {
            SortedSet<string> missing = new SortedSet<string>(StringComparer.Ordinal);
            if (!string.IsNullOrWhiteSpace(set.WorkTypeDefName))
            {
                string workType = set.WorkTypeDefName.Trim();
                if (!isDefKnown(workType))
                {
                    missing.Add(workType);
                }
            }
            foreach (CellRule? rule in set.Cells ?? new List<CellRule>())
            {
                foreach (CellAlternative? alternative in rule?.Alternatives ?? new List<CellAlternative>())
                {
                    string? defName = alternative?.DefName;
                    if (string.IsNullOrWhiteSpace(defName))
                    {
                        continue;
                    }
                    string trimmed = defName.Trim();
                    if (!isDefKnown(trimmed))
                    {
                        missing.Add(trimmed);
                    }
                }
            }
            foreach (InventoryGroup? group in set.Inventory ?? new List<InventoryGroup>())
            {
                foreach (InventoryAlternative? alternative in
                    group?.Alternatives ?? new List<InventoryAlternative>())
                {
                    string? defName = alternative?.DefName;
                    if (string.IsNullOrWhiteSpace(defName))
                    {
                        continue;
                    }
                    string trimmed = defName.Trim();
                    if (!isDefKnown(trimmed))
                    {
                        missing.Add(trimmed);
                    }
                }
            }
            foreach (string defName in missing)
            {
                warnings.Add(new SnapshotWarning
                {
                    Code = SnapshotCode.MissingDef,
                    DefName = defName,
                    Message = "Missing def '" + defName + "' was kept as text."
                });
            }
        }

        private static Func<string, bool>? KnownDefLookup(IReadOnlyCollection<string>? knownDefNames)
        {
            if (knownDefNames == null)
            {
                return null;
            }
            HashSet<string> known = new HashSet<string>(
                knownDefNames
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Select(name => name.Trim()),
                StringComparer.Ordinal);
            return defName => known.Contains(defName);
        }
    }
}
