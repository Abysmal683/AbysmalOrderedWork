using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using RimWorld;
using AbysmalOrderedWork.UI.Layout;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Three-row WorkType palette, drag ghost and drop application. The main tab owns the
    /// drag state; this helper draws the chips/ghost and applies a drop to the target pawns.
    /// VSE/Alpha Skills integration is read-only reflection over their public PassionDef
    /// contract; no third-party source or assets are copied or redistributed. See CREDITS.md.
    /// </summary>
    [StaticConstructorOnStartup]
    internal static partial class WorkTypePaletteView
    {
        internal const float ChipWidth = 170f;
        internal const float ChipHeight = 22f;
        internal const float ChipGap = 3f;
        internal const int Rows = 3;
        internal const float ContentHeight = Rows * ChipHeight + (Rows - 1) * ChipGap;
        internal const float PaletteHeight = ContentHeight + WorkGridScrollView.Thickness
            + WorkGridScrollView.TrackGap;

        // Shared by lane cards, the drag card and Details; change once here.
        internal const float PassionIconSize = 14f;

        // Shared by the vanilla fallback and the VSE/Alpha gray-icon fallback.
        private static readonly Color MinorPassionTint = new Color(1f, 0.86f, 0.30f, 1f);
        private static readonly Color MajorPassionTint = new Color(1f, 0.55f, 0.12f, 1f);
        private static readonly Color DisabledPassionTint = new Color(0.55f, 0.55f, 0.55f, 1f);

        /// <summary>Texture + tint for a passion icon; Texture is null when no icon should be drawn.</summary>
        internal struct PassionVisual
        {
            public Texture2D Texture;
            public Color Tint;
        }

        internal static string DisplayName(WorkTypeDef type)
        {
            if (type == null)
            {
                return "";
            }
            string name = !string.IsNullOrEmpty(type.labelShort) ? type.labelShort : type.label;
            if (string.IsNullOrEmpty(name))
            {
                return type.defName;
            }
            return char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        internal static void DrawPalette(
            Rect rect,
            ref Vector2 scroll,
            List<WorkTypeDef> types,
            WorkTypeDef? draggingType,
            bool suppressTooltips,
            ref int suppressTooltipUntilFrame,
            Action<WorkTypeDef> beginDrag,
            IReadOnlyList<Pawn>? selectedPawns)
        {
            if (types == null || types.Count == 0)
            {
                return;
            }

            Pawn? selectedPawn = selectedPawns != null && selectedPawns.Count == 1
                ? selectedPawns[0] : null;
            List<string> selectedOrder = selectedPawn != null
                ? WorkOrderService.GetOrder(selectedPawn) ?? new List<string>()
                : new List<string>();
            int perColumn = Mathf.Max(1, Mathf.CeilToInt(types.Count / (float)Rows));
            float contentWidth = Mathf.Max(rect.width, perColumn * (ChipWidth + ChipGap) + ChipGap);

            // Horizontal-only: plain wheel falls back to horizontal, Shift+wheel stays horizontal.
            Vector2 scrollCopy = scroll;
            int suppressUntil = suppressTooltipUntilFrame;
            UiScrollPane.DrawCustom(rect, ref scrollCopy, ContentHeight, contentWidth,
                typeof(WorkTypePaletteView), delegate(Rect viewport, Rect content)
                {
                    UiScrollPane.BeginContentGroup(viewport, content, scrollCopy);
                    try
                    {
                        for (int i = 0; i < types.Count; i++)
                        {
                            WorkTypeDef type = types[i];
                            if (type == null)
                            {
                                continue;
                            }

                            // Top-to-bottom inside a column, then left-to-right.
                            int row = i % Rows;
                            int column = i / Rows;
                            Rect chip = new Rect(
                                ChipGap + column * (ChipWidth + ChipGap),
                                row * (ChipHeight + ChipGap),
                                ChipWidth,
                                ChipHeight);

                            Widgets.DrawBoxSolid(chip, WorkTypeColorRules.CardFill(type, type == draggingType));
                            UiBorder.Draw(chip, WorkTypeColorRules.CardStyle(selectedPawn, type),
                                false, Mouse.IsOver(chip));

                            EquipmentSet? assignedSet = GetWorkTypeSet(type);
                            Texture2D? clothingIcon = assignedSet != null ? EquipmentIcon() : null;
                            bool hasPawnInfo = selectedPawn != null;
                            float infoWidth = hasPawnInfo ? 76f : 0f;
                            float textWidth = chip.width - 9f - infoWidth
                                - (clothingIcon != null ? 20f : 0f);
                            bool previousWrap = Text.WordWrap;
                            Text.WordWrap = false;
                            Widgets.LabelEllipses(new Rect(chip.x + 5f, chip.y, Mathf.Max(10f, textWidth),
                                chip.height), DisplayName(type));
                            Text.WordWrap = previousWrap;
                            if (clothingIcon != null)
                            {
                                GUI.DrawTexture(new Rect(chip.xMax - infoWidth - 18f, chip.y + 3f, 15f, 15f),
                                    clothingIcon, ScaleMode.ScaleToFit, true);
                            }
                            if (hasPawnInfo)
                            {
                                DrawSelectedPawnInfo(chip, selectedPawn!, type,
                                    selectedOrder.IndexOf(type.defName) + 1);
                            }

                            bool rightClick = draggingType == null
                                && Event.current.type == EventType.MouseDown
                                && Event.current.button == 1
                                && chip.Contains(Event.current.mousePosition);
                            bool floatMenuOpen = Find.WindowStack != null
                                && Find.WindowStack.Windows.Any(window => window is FloatMenu);
                            bool tooltipSuppressed = floatMenuOpen || Time.frameCount <= suppressUntil;

                            if (!suppressTooltips && !tooltipSuppressed && draggingType == null && Mouse.IsOver(chip) && !rightClick)
                            {
                                TooltipHandler.TipRegion(chip, new TipSignal(PaletteTooltip(type), type.shortHash) { delay = 0.65f });
                            }

                            if (rightClick)
                            {
                                suppressUntil = Time.frameCount + 5;
                                TooltipHandler.ClearTooltipsFrom(new Rect(0f, 0f, Screen.width, Screen.height));
                                OpenWorkTypeEquipmentMenu(type);
                                Event.current.Use();
                            }

                            if (Event.current.type == EventType.MouseDown
                                && Event.current.button == 0
                                && chip.Contains(Event.current.mousePosition))
                            {
                                beginDrag(type);
                                Event.current.Use();
                            }
                        }
                    }
                    finally
                    {
                        UiScrollPane.EndContentGroup();
                    }
                },
                handleWheel: true, allowVertical: false, allowHorizontal: true);
            scroll = scrollCopy;
            suppressTooltipUntilFrame = suppressUntil;
        }

        private static void DrawSelectedPawnInfo(Rect chip, Pawn pawn, WorkTypeDef type,
            int position)
        {
            if (pawn == null || type == null)
            {
                return;
            }
            float previousX = chip.xMax - 74f;
            SkillRecord? skill = SafeBestSkill(pawn, type, out Passion passion);
            int level = skill != null ? skill.Level : -1;
            PassionVisual visual = ResolvePassionVisual(passion);
            Text.Font = GameFont.Tiny;
            bool previousWrap = Text.WordWrap;
            Text.WordWrap = false;
            Color previousColor = GUI.color;
            if (visual.Texture != null)
            {
                DrawPassionIcon(new Rect(previousX, chip.y + 4f, 14f, 14f), visual);
            }
            GUI.color = level >= 0 ? Color.white : new Color(0.65f, 0.65f, 0.65f);
            Widgets.Label(new Rect(previousX + 15f, chip.y, 17f, chip.height),
                level >= 0 ? level.ToString() : "—");
            GUI.color = position > 0 ? Color.white : new Color(0.65f, 0.65f, 0.65f);
            Widgets.Label(new Rect(chip.xMax - 41f, chip.y, 18f, chip.height),
                position > 0 ? "#" + position : "—");
            bool incapable = WorkOrderService.IsIncapable(pawn, type);
            GUI.color = incapable ? new Color(1f, 0.38f, 0.32f) : new Color(0.55f, 0.9f, 0.5f);
            Widgets.Label(new Rect(chip.xMax - 20f, chip.y, 16f, chip.height),
                incapable ? "×" : "✓");
            GUI.color = previousColor;
            Text.WordWrap = previousWrap;
            Text.Font = GameFont.Small;
        }

        /// <summary>
        /// Floating Work Control/Palette drag card. The label carries a second line
        /// with the hovered pawn (or incapable state) when available; a lane-sized
        /// card is used while a lane card is being previewed, otherwise the card is
        /// shaped to the label.
        /// </summary>
        internal static void DrawDragCard(Vector2 mouse, WorkTypeDef type, Pawn? hoveredPawn,
            bool incapable, bool laneSized)
        {
            if (type == null)
            {
                return;
            }

            string label = DisplayName(type);
            string info = "";
            if (incapable)
            {
                info = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Incapable", "Incapable");
            }
            else if (hoveredPawn != null)
            {
                info = hoveredPawn.LabelShort ?? "";
                SkillRecord? bestSkill = SafeBestSkill(hoveredPawn, type, out _);
                if (bestSkill != null)
                {
                    info += " [" + bestSkill.Level + "]";
                }
            }
            if (!string.IsNullOrEmpty(info))
            {
                label += "\n" + info;
            }

            EquipmentSet? assignedSet = GetWorkTypeSet(type);
            Texture2D? clothingIcon = assignedSet != null ? EquipmentIcon() : null;
            Vector2 preferred = laneSized
                ? new Vector2(WorkControlMetrics.CardWidth, WorkControlMetrics.CardHeight)
                : default(Vector2);
            UiDragGhost.DrawFloating(clothingIcon, label, mouse, preferred,
                delegate(Rect card)
                {
                    WorkControlRows.DrawCardSurface(card, hoveredPawn, type, incapable,
                        hoveredPawn != null && ActiveWorkService.IsActive(hoveredPawn, type),
                        false);
                });
        }

        internal static void DrawGhostSlot(Rect rect)
        {
            UiDragGhost.DrawSlot(rect);
        }

        internal static void ApplyDrop(WorkTypeDef type, Pawn hoveredPawn, int dropIndex, List<Pawn> selected)
        {
            if (type == null)
            {
                return;
            }

            List<Pawn> targets = selected != null && selected.Count > 0
                ? selected
                : (hoveredPawn != null ? new List<Pawn> { hoveredPawn } : new List<Pawn>());
            if (targets.Count == 0)
            {
                return;
            }

            int skipped = 0;
            foreach (Pawn pawn in targets)
            {
                if (pawn == null || pawn.Destroyed || !pawn.IsFreeColonist)
                {
                    skipped++;
                    continue;
                }
                if (WorkOrderService.IsIncapable(pawn, type))
                {
                    skipped++;
                    continue;
                }

                List<string> ids = WorkOrderService.GetOrder(pawn);
                int index = ids.IndexOf(type.defName);
                int target = Mathf.Clamp(dropIndex, 0, ids.Count);

                if (index >= 0)
                {
                    if (target == index || target == index + 1)
                    {
                        continue;
                    }
                    ids.RemoveAt(index);
                    if (target > index)
                    {
                        target--;
                    }
                    ids.Insert(Mathf.Clamp(target, 0, ids.Count), type.defName);
                }
                else
                {
                    ids.Insert(target, type.defName);
                }

                WorkOrderService.SaveAndApply(pawn, ids);
            }

            if (skipped > 0)
            {
                Messages.Message(
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Palette.CannotDo", "Abysmal Ordered Work: ") + skipped + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Palette.CannotDoSuffix", " selected pawn(s) cannot do ") + DisplayName(type) + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Palette.IncapableSuffix", " (Incapable)."),
                    MessageTypeDefOf.RejectInput,
                    false);
            }
        }

    }
}
