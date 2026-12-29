using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Editor-facing adapter over the single Core planner. The same resolver that
    /// drives the real equip produces the items, direct coverage, interference and
    /// conflicts shown by the summary and the persistent cell colors.
    /// </summary>
    internal sealed class EquipmentEffectivePlan
    {
        internal sealed class Item
        {
            public string DefName = "";
            public ThingDef Def = null!;
            public ThingDef? Stuff;
            public Thing? ActualThing;
            public List<ApparelSlotKey> Cells = new List<ApparelSlotKey>();
        }

        internal sealed class MannequinPiece
        {
            public Graphic? Graphic;
            public bool HasWornGraphicData;
            public Vector2 WornOffset;
            public Vector2 WornScale = Vector2.one;
        }

        internal sealed class MannequinLayer
        {
            public Item Item = null!;
            public Graphic? Graphic;
            public bool IsHead;
            public bool CoversHead;
            public bool IsBack;
            public bool BodyVisible;
            public int LayerOrder;
            public int BodyPartOrder;
            public bool HasWornGraphicData;
            public Vector2 WornOffset;
            public Vector2 WornScale = Vector2.one;
        }

        public List<Item> Items { get; } = new List<Item>();

        public Dictionary<ApparelSlotKey, EquipmentCellState> Cells { get; } =
            new Dictionary<ApparelSlotKey, EquipmentCellState>();

        public Dictionary<ApparelSlotKey, EquipmentSelection> ByCell { get; } =
            new Dictionary<ApparelSlotKey, EquipmentSelection>();

        public EquipmentPlanAnalysisResult Analysis { get; private set; } = new EquipmentPlanAnalysisResult();
        public string? PrimaryEquipmentDefName { get; private set; }
        public Dictionary<string, int> Inventory { get; } =
            new Dictionary<string, int>(StringComparer.Ordinal);
        public List<InventoryPlanEntry> InventoryEntries { get; } =
            new List<InventoryPlanEntry>();
        public List<EquipmentTagState> TagStates { get; } = new List<EquipmentTagState>();
        public List<EquipmentSet> ActiveSets { get; } = new List<EquipmentSet>();
        public EquipmentPlan? ResolvedPlan => resolvedPlan;

        private EquipmentSet? previewSet;
        private EquipmentPlan? resolvedPlan;
        private EquipmentCatalogSnapshot? sourceCatalog;
        private readonly Dictionary<string, EquipmentCandidateEvaluation> candidateStates =
            new Dictionary<string, EquipmentCandidateEvaluation>(StringComparer.Ordinal);
        private readonly Dictionary<string, MannequinPiece> mannequinPieces =
            new Dictionary<string, MannequinPiece>(StringComparer.Ordinal);
        private readonly List<MannequinLayer> mannequinLayers = new List<MannequinLayer>();
        private bool mannequinLayersBuilt;

        public IReadOnlyList<MannequinLayer> GetMannequinLayers()
        {
            EnsureMannequinLayers();
            return mannequinLayers;
        }

        private void EnsureMannequinLayers()
        {
            if (mannequinLayersBuilt)
            {
                return;
            }

            mannequinLayersBuilt = true;
            BodyTypeDef bodyType = BodyTypeDefOf.Male;
            foreach (Item item in Items)
            {
                bool utilityOnly = IsUtilityOnly(item);
                bool back = !utilityOnly && RenderAsPack(item);
                bool head = !back && UsesHeadAnchor(item);
                bool coversHead = !back && !head && HasHeadCoveringGroup(item);
                bool bodyVisible = !utilityOnly && (back || HasVisibleBodyGroups(item));
                MannequinPiece piece = GetMannequinPiece(item, bodyType);
                MannequinLayer layer = new MannequinLayer
                {
                    Item = item,
                    Graphic = piece.Graphic,
                    IsHead = head,
                    CoversHead = coversHead,
                    IsBack = back,
                    BodyVisible = bodyVisible,
                    LayerOrder = LayerOrder(item),
                    BodyPartOrder = BodyPartOrder(item),
                    HasWornGraphicData = piece.HasWornGraphicData,
                    WornOffset = piece.WornOffset,
                    WornScale = piece.WornScale
                };
                mannequinLayers.Add(layer);
            }

            mannequinLayers.Sort((left, right) =>
            {
                int result = left.LayerOrder.CompareTo(right.LayerOrder);
                if (result != 0)
                {
                    return result;
                }

                result = left.BodyPartOrder.CompareTo(right.BodyPartOrder);
                return result != 0
                    ? result
                    : string.CompareOrdinal(left.Item.DefName, right.Item.DefName);
            });
        }

        private MannequinPiece GetMannequinPiece(Item item, BodyTypeDef bodyType)
        {
            string key = item.DefName + "|" + (item.Stuff?.defName ?? "") + "|" + bodyType.defName;
            if (mannequinPieces.TryGetValue(key, out MannequinPiece? cached) && cached != null)
            {
                return cached;
            }

            MannequinPiece piece = new MannequinPiece();
            mannequinPieces[key] = piece;
            ApparelProperties? apparel = item.Def.apparel;
            if (apparel == null)
            {
                return piece;
            }

            try
            {
                WornGraphicData? worn = apparel.wornGraphicData;
                if (worn != null)
                {
                    piece.HasWornGraphicData = true;
                    piece.WornOffset = worn.BeltOffsetAt(Rot4.South, bodyType);
                    piece.WornScale = worn.BeltScaleAt(Rot4.South, bodyType);
                }

                string? path = ResolveWornGraphicPath(item, bodyType);
                if (string.IsNullOrWhiteSpace(path))
                {
                    return piece;
                }

                GraphicData? data = item.Def.graphicData;
                Vector2 drawSize = data?.drawSize ?? Vector2.one;
                Color color = item.Def.MadeFromStuff && item.Stuff != null
                    ? item.Def.GetColorForStuff(item.Stuff)
                    : (data?.color ?? Color.white);
                Shader shader = apparel.useWornGraphicMask
                    ? ShaderDatabase.CutoutComplex
                    : ShaderDatabase.Cutout;
                piece.Graphic = GraphicDatabase.Get<Graphic_Multi>(path, shader, drawSize, color);
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[Abysmal Ordered Work] Mannequin apparel graphic failed for " + item.DefName + ": "
                    + ex.Message, item.Def.shortHash + 77231);
            }

            return piece;
        }

        private static string? ResolveWornGraphicPath(Item item, BodyTypeDef bodyType)
        {
            ApparelProperties? apparel = item.Def.apparel;
            if (apparel == null)
            {
                return null;
            }

            string? path = null;
            if (apparel.wornGraphicPaths != null && apparel.wornGraphicPaths.Count > 0)
            {
                path = apparel.wornGraphicPaths[0];
            }
            if (string.IsNullOrEmpty(path))
            {
                path = apparel.wornGraphicPath;
            }
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            ApparelLayerDef? lastLayer = apparel.LastLayer;
            bool headLayer = lastLayer == ApparelLayerDefOf.Overhead
                || lastLayer == ApparelLayerDefOf.EyeCover;
            bool placeholder = path == BaseContent.PlaceholderImagePath
                || path == BaseContent.PlaceholderGearImagePath;
            if (!headLayer && !RenderAsPack(item) && !placeholder)
            {
                path = path + "_" + bodyType.defName;
            }
            return path;
        }

        public EquipmentCandidateEvaluation EvaluateCandidate(string defName)
        {
            if (string.IsNullOrWhiteSpace(defName))
            {
                return new EquipmentCandidateEvaluation { Color = EquipmentCandidateColor.Gray };
            }

            if (candidateStates.TryGetValue(defName, out EquipmentCandidateEvaluation? cached) && cached != null)
            {
                return cached;
            }

            EquipmentCandidateEvaluation evaluation = new EquipmentCandidateEvaluation
            {
                Color = EquipmentCandidateColor.Gray
            };
            if (sourceCatalog != null &&
                sourceCatalog.Footprints.TryGetValue(defName, out ApparelFootprint? footprint))
            {
                evaluation = EquipmentPlanAnalysis.EvaluateCandidate(
                    previewSet,
                    resolvedPlan,
                    footprint,
                    (left, right) => CanWearTogether(left, right, sourceCatalog.Body));
            }

            candidateStates[defName] = evaluation;
            return evaluation;
        }

        public static EquipmentEffectivePlan Build(EquipmentSet? set, EquipmentCatalogSnapshot? catalog)
        {
            EquipmentEffectivePlan plan = new EquipmentEffectivePlan();
            if (set == null || catalog == null)
            {
                return plan;
            }

            EquipmentSet preview = new EquipmentSet
            {
                Id = set.Id,
                Name = set.Name,
                ModifiedUtc = set.ModifiedUtc,
                SchemaVersion = set.SchemaVersion,
                Role = EquipmentSetRole.Principal,
                Order = set.Order,
                Cells = set.Cells,
                ExecutionOrder = set.ExecutionOrder,
                Inventory = set.Inventory
            };

            EquipmentResolutionContext context = new EquipmentResolutionContext(
                catalog.Footprints,
                catalog.AllowedApparel,
                new[] { preview },
                null,
                false,
                new EquipmentOverrides(),
                null,
                (left, right) => CanWearTogether(left, right, catalog.Body));
            EquipmentPlan resolved = EquipmentResolver.Resolve(context);

            plan.PopulateFromPlan(resolved, catalog);
            plan.Analysis = EquipmentPlanAnalysis.Analyze(preview, resolved, catalog.Footprints);
            plan.TagStates.AddRange(EquipmentTagAnalysis.Analyze(new[] { preview }, resolved));
            plan.previewSet = preview;
            plan.resolvedPlan = resolved;
            plan.ActiveSets.Add(preview);
            plan.sourceCatalog = catalog;
            return plan;
        }

        public static EquipmentEffectivePlan FromResolvedPlan(
            EquipmentPlan resolved,
            IEnumerable<EquipmentSet>? activeSets,
            EquipmentCatalogSnapshot catalog,
            IEnumerable<EquipmentTagState>? tagStates = null)
        {
            EquipmentEffectivePlan plan = new EquipmentEffectivePlan();
            if (resolved == null || catalog == null)
            {
                return plan;
            }

            plan.PopulateFromPlan(resolved, catalog);
            plan.Analysis = EquipmentPlanAnalysis.Analyze(activeSets, resolved, catalog.Footprints);
            plan.TagStates.AddRange(tagStates ?? EquipmentTagAnalysis.Analyze(activeSets, resolved));
            plan.previewSet = null;
            plan.resolvedPlan = resolved;
            plan.ActiveSets.AddRange(activeSets ?? new List<EquipmentSet>());
            plan.sourceCatalog = catalog;
            return plan;
        }

        private void PopulateFromPlan(EquipmentPlan resolved, EquipmentCatalogSnapshot catalog)
        {
            foreach (EquipmentSelection selection in resolved.Selections)
            {
                ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(selection.DefName);
                if (def?.apparel == null)
                {
                    continue;
                }

                Item item = new Item
                {
                    DefName = selection.DefName,
                    Def = def,
                    Stuff = def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null
                };
                item.Cells.AddRange(selection.Cells);
                Items.Add(item);
            }

            foreach (KeyValuePair<ApparelSlotKey, EquipmentCellState> pair in resolved.CellStates)
            {
                Cells[pair.Key] = pair.Value;
            }

            foreach (KeyValuePair<ApparelSlotKey, EquipmentSelection> pair in resolved.ByCell)
            {
                ByCell[pair.Key] = pair.Value;
            }

            PrimaryEquipmentDefName = resolved.PrimaryEquipmentDefName;
            Inventory.Clear();
            InventoryEntries.Clear();
            foreach (InventoryPlanEntry entry in resolved.InventoryEntries)
            {
                if (entry == null)
                {
                    continue;
                }
                InventoryEntries.Add(new InventoryPlanEntry
                {
                    GroupId = entry.GroupId,
                    DefName = entry.DefName,
                    Count = entry.Count,
                    FromSets = entry.FromSets,
                    Delta = entry.Delta,
                    Target = entry.Target,
                    Carried = entry.Carried,
                    Equipped = entry.Equipped,
                    EquipInHand = entry.EquipInHand,
                    Deactivated = entry.Deactivated,
                    Forbidden = entry.Forbidden,
                    SourceSetIds = new List<string>(entry.SourceSetIds ?? new List<string>()),
                    Alternatives = (entry.Alternatives ?? new List<InventoryAlternativeState>())
                        .Where(alternative => alternative != null)
                        .Select(alternative => new InventoryAlternativeState
                        {
                            DefName = alternative.DefName,
                            Priority = alternative.Priority,
                            Active = alternative.Active,
                            Carried = alternative.Carried,
                            Equipped = alternative.Equipped
                        })
                        .ToList()
                });
                if (!string.IsNullOrWhiteSpace(entry.DefName) && entry.Target > 0
                    && !entry.Deactivated)
                {
                    Inventory[entry.DefName] = entry.Target;
                }
            }
        }

        private static bool CanWearTogether(string left, string right, BodyDef body)
        {
            ThingDef? leftDef = DefDatabase<ThingDef>.GetNamedSilentFail(left);
            ThingDef? rightDef = DefDatabase<ThingDef>.GetNamedSilentFail(right);
            if (leftDef?.apparel == null || rightDef?.apparel == null)
            {
                return true;
            }

            return ApparelUtility.CanWearTogether(leftDef, rightDef, body);
        }

        private static readonly HashSet<string> VisibleBodyGroups =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Head", "FullHead", "UpperHead", "Neck", "Torso", "Shoulders", "Arms", "Legs"
            };

        private static bool HasVisibleBodyGroups(Item item)
        {
            List<BodyPartGroupDef>? groups = item.Def.apparel?.bodyPartGroups;
            if (groups == null)
            {
                return false;
            }

            foreach (BodyPartGroupDef group in groups)
            {
                if (group != null && VisibleBodyGroups.Contains(group.defName))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool UsesHeadAnchor(Item item)
        {
            ApparelProperties? apparel = item.Def.apparel;
            if (apparel == null)
            {
                return false;
            }

            PawnRenderNodeTagDef? parentTag = apparel.parentTagDef;
            if (parentTag != null)
            {
                string tagName = parentTag.defName ?? "";
                if (tagName == "ApparelHead" || tagName == "Head")
                {
                    return true;
                }
                if (tagName == "ApparelBody" || tagName == "Body")
                {
                    return false;
                }
            }

            ApparelLayerDef? layer = apparel.LastLayer;
            if (layer != null && IsHeadLayer(layer) && !HasBodyAreaGroup(apparel))
            {
                return true;
            }

            List<BodyPartGroupDef>? groups = apparel.bodyPartGroups;
            if (groups == null || groups.Count == 0)
            {
                return false;
            }
            bool anyHeadGroup = false;
            foreach (BodyPartGroupDef group in groups)
            {
                if (group == null)
                {
                    continue;
                }
                string name = group.defName ?? "";
                if (name == "Head" || name == "FullHead" || name == "UpperHead"
                    || name == "Eyes" || name == "Mouth" || name == "Teeth")
                {
                    anyHeadGroup = true;
                    continue;
                }
                return false;
            }
            return anyHeadGroup;
        }

        private static bool IsHeadLayer(ApparelLayerDef layer)
        {
            if (layer == ApparelLayerDefOf.Overhead || layer == ApparelLayerDefOf.EyeCover)
            {
                return true;
            }
            string layerName = layer.defName ?? "";
            return layerName.IndexOf("Head", StringComparison.OrdinalIgnoreCase) >= 0
                || layerName.IndexOf("EyeCover", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool HasHeadCoveringGroup(Item item)
        {
            List<BodyPartGroupDef>? groups = item.Def.apparel?.bodyPartGroups;
            if (groups == null)
            {
                return false;
            }
            foreach (BodyPartGroupDef group in groups)
            {
                string name = group?.defName ?? "";
                if (name == "Head" || name == "FullHead" || name == "UpperHead"
                    || name == "Eyes" || name == "Mouth" || name == "Teeth")
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasBodyAreaGroup(ApparelProperties apparel)
        {
            List<BodyPartGroupDef>? groups = apparel.bodyPartGroups;
            if (groups == null)
            {
                return false;
            }
            foreach (BodyPartGroupDef group in groups)
            {
                string name = group?.defName ?? "";
                if (name == "Torso" || name == "Shoulders" || name == "Arms" || name == "Hands"
                    || name == "LeftHand" || name == "RightHand" || name == "Waist"
                    || name == "Legs" || name == "Feet")
                {
                    return true;
                }
            }
            return false;
        }

        private static bool RenderAsPack(Item item)
        {
            ApparelProperties? apparel = item.Def.apparel;
            ApparelLayerDef? lastLayer = apparel?.LastLayer;
            if (apparel == null || lastLayer == null || !lastLayer.IsUtilityLayer)
            {
                return false;
            }
            WornGraphicData? data = apparel.wornGraphicData;
            return data == null || data.renderUtilityAsPack;
        }

        private static bool IsUtilityOnly(Item item)
        {
            if (item.Def.defName.IndexOf("Shield", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (item.Def.comps != null)
            {
                foreach (CompProperties comp in item.Def.comps)
                {
                    if (comp != null &&
                        comp.GetType().Name.IndexOf("Shield", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static int LayerOrder(Item item)
        {
            List<ApparelLayerDef>? layers = item.Def.apparel?.layers;
            float baseLayer = layers != null && layers.Count > 0
                ? layers.Max(layer => layer.drawOrder)
                : 0f;
            Verse.DrawData? data = item.Def.apparel?.drawData;
            return data != null ? (int)data.LayerForRot(Rot4.South, baseLayer) : (int)baseLayer;
        }

        private static int BodyPartOrder(Item item)
        {
            return (int)(BodyPartY(item) * 100f);
        }

        private static float BodyPartY(Item item)
        {
            BodyPartGroupDef? first = item.Def.apparel?.bodyPartGroups?.FirstOrDefault();
            string name = first?.defName ?? "";
            if (name.IndexOf("Head", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return EquipmentMannequinMetrics.HeadAnchorY;
            }
            if (name.IndexOf("Neck", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return EquipmentMannequinMetrics.NeckAnchorY;
            }
            if (name.IndexOf("Shoulder", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return EquipmentMannequinMetrics.ShoulderAnchorY;
            }
            if (name.IndexOf("Arm", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return EquipmentMannequinMetrics.ArmAnchorY;
            }
            if (name.IndexOf("Torso", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return EquipmentMannequinMetrics.TorsoAnchorY;
            }
            if (name.IndexOf("Leg", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return EquipmentMannequinMetrics.LegsAnchorY;
            }
            if (name.IndexOf("Foot", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return EquipmentMannequinMetrics.FeetAnchorY;
            }
            return EquipmentMannequinMetrics.DefaultAnchorY;
        }
    }
}
