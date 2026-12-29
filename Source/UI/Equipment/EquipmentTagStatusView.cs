using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>Presentation-only mapping for the tag status used by set rows.</summary>
    public static class EquipmentTagStatusView
    {
        public static EquipmentTagStatus Aggregate(EquipmentTagState? state)
        {
            if (state == null)
            {
                return EquipmentTagStatus.Inactive;
            }
            EquipmentTagStatus apparel = LampStatus(state.Coverage, state.FunctionActive);
            EquipmentTagStatus primary = LampStatus(state.PrimaryCoverage, state.FunctionActive);
            EquipmentTagStatus inventory = LampStatus(state.InventoryCoverage, state.FunctionActive);
            return Combine(apparel, Combine(primary, inventory));
        }

        public static string Label(EquipmentTagState? state)
        {
            if (state == null)
            {
                return "";
            }
            switch (Aggregate(state))
            {
                case EquipmentTagStatus.Complete:
                    return " · " + AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.TagStatus.Complete", "Complete");
                case EquipmentTagStatus.Contributing:
                    return " · " + AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.TagStatus.Contributing", "Contributing");
                case EquipmentTagStatus.Pending:
                    return " · " + AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.TagStatus.Pending", "Pending");
                case EquipmentTagStatus.Paused:
                    return " · " + AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.TagStatus.Paused", "Paused");
                default:
                    return " · " + AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.TagStatus.Inactive", "Inactive");
            }
        }

        public static Color? RowColor(EquipmentTagState? state)
        {
            if (state == null)
            {
                return null;
            }
            return Aggregate(state) switch
            {
                EquipmentTagStatus.Complete => UiColors.SelectionGreen,
                EquipmentTagStatus.Contributing => UiColors.WarningText,
                EquipmentTagStatus.Pending => UiColors.CompareBlue,
                EquipmentTagStatus.Paused => UiColors.CompareBlue,
                _ => null
            };
        }

        public static void DrawLamps(Rect row, EquipmentTagState? state)
        {
            if (state == null)
            {
                return;
            }

            EquipmentTagStatus apparel = LampStatus(state.Coverage, state.FunctionActive);
            EquipmentTagStatus primary = LampStatus(state.PrimaryCoverage, state.FunctionActive);
            EquipmentTagStatus inventory = LampStatus(state.InventoryCoverage, state.FunctionActive);
            EquipmentTagStatus supplies = Combine(primary, inventory);
            float size = UiSpacing.MediumLarge;
            float gap = UiSpacing.Pad;
            float x = row.xMax - (size * UiSpacing.Micro + gap + UiSpacing.Pad);
            float y = row.y + (row.height - size) * 0.5f;
            DrawLamp(new Rect(x, y, size, size), apparel,
                T("AbysmalOrderedWork.Equipment.Lamp.ApparelShort", "A"));
            DrawLamp(new Rect(x + size + gap, y, size, size), supplies,
                T("AbysmalOrderedWork.Equipment.Lamp.PrimaryInventoryShort", "P"));

            TooltipHandler.TipRegion(row, BuildTooltip(state, apparel, supplies));
        }

        private static string BuildTooltip(EquipmentTagState state,
            EquipmentTagStatus apparel, EquipmentTagStatus supplies)
        {
            string result = T("AbysmalOrderedWork.Equipment.TagTooltip.Overall", "Overall") + ": "
                + StatusText(Aggregate(state));
            result += "\n" + T("AbysmalOrderedWork.Equipment.Lamp.Apparel", "Apparel") + ": "
                + StatusText(apparel);
            if (state.DesiredCells > 0)
            {
                result += " (" + T("AbysmalOrderedWork.Equipment.TagTooltip.Cells", "cells") + " "
                    + (state.WornCells + state.ForcedCells) + "/" + state.DesiredCells + ")";
            }
            result += "\n" + T("AbysmalOrderedWork.Equipment.Lamp.PrimaryInventory",
                "Primary + inventory") + ": " + StatusText(supplies);
            if (state.ForcedCells > 0)
            {
                result += "\n" + T("AbysmalOrderedWork.Equipment.TagTooltip.Forced",
                    "Forced cells") + ": " + state.ForcedCells;
            }
            if (state.PendingCells > 0)
            {
                result += "\n" + T("AbysmalOrderedWork.Equipment.TagTooltip.Pending",
                    "Pending cells") + ": " + state.PendingCells;
            }
            if (state.BlockedCells > 0)
            {
                result += "\n" + T("AbysmalOrderedWork.Equipment.TagTooltip.Blocked",
                    "Blocked cells") + ": " + state.BlockedCells;
            }
            return result;
        }

        private static void DrawLamp(Rect rect, EquipmentTagStatus status, string label)
        {
            Color color = status switch
            {
                EquipmentTagStatus.Complete => UiColors.SelectionGreen,
                EquipmentTagStatus.Contributing => UiColors.WarningText,
                EquipmentTagStatus.Pending => UiColors.CompareBlue,
                EquipmentTagStatus.Paused => UiColors.CompareBlue,
                _ => UiColors.DisabledText
            };
            Color old = GUI.color;
            GUI.color = color;
            Widgets.DrawBoxSolid(rect, color);
            GUI.color = Color.white;
            UiBorder.Draw(rect);
            TextAnchor oldAnchor = Text.Anchor;
            GameFont oldFont = Text.Font;
            Text.Anchor = TextAnchor.MiddleCenter;
            Text.Font = GameFont.Tiny;
            GUI.color = Color.black;
            Widgets.Label(rect, label);
            GUI.color = old;
            Text.Anchor = oldAnchor;
            Text.Font = oldFont;
        }

        private static string StatusText(EquipmentTagStatus status)
        {
            return T("AbysmalOrderedWork.Equipment.TagStatus." + status, status.ToString());
        }

        private static EquipmentTagStatus LampStatus(EquipmentTagCoverage coverage,
            bool functionActive)
        {
            return coverage switch
            {
                EquipmentTagCoverage.Complete => EquipmentTagStatus.Complete,
                EquipmentTagCoverage.Contributing => EquipmentTagStatus.Contributing,
                EquipmentTagCoverage.Pending => functionActive
                    ? EquipmentTagStatus.Pending : EquipmentTagStatus.Paused,
                _ => EquipmentTagStatus.Inactive
            };
        }

        private static EquipmentTagStatus Combine(EquipmentTagStatus left,
            EquipmentTagStatus right)
        {
            if (left == EquipmentTagStatus.Paused || right == EquipmentTagStatus.Paused)
            {
                return EquipmentTagStatus.Paused;
            }
            if (left == EquipmentTagStatus.Pending || right == EquipmentTagStatus.Pending)
            {
                return EquipmentTagStatus.Pending;
            }
            if (left == EquipmentTagStatus.Complete && right == EquipmentTagStatus.Complete)
            {
                return EquipmentTagStatus.Complete;
            }
            if (left == EquipmentTagStatus.Inactive && right == EquipmentTagStatus.Inactive)
            {
                return EquipmentTagStatus.Inactive;
            }
            return EquipmentTagStatus.Contributing;
        }

        private static string T(string key, string fallback)
        {
            return AbysmalOrderedWorkText.T(key, fallback);
        }
    }
}
