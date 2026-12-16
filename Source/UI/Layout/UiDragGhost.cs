using UnityEngine;
using Verse;

namespace OrderedWork.UI.Layout
{
    /// <summary>
    /// Orientation of the insertion LINE, not of the flow: <see cref="Horizontal"/>
    /// is a horizontal line drawn between rows, so the items themselves are
    /// stacked vertically; <see cref="Vertical"/>
    /// is a vertical line drawn between cards, so the items themselves sit in a
    /// horizontal flow. Same convention as <see cref="UiDragGhost.IsBefore(Rect, UiDragAxis, Vector2)"/>:
    /// the horizontal line splits on the cursor's vertical (y) position and the
    /// vertical line splits on the cursor's horizontal (x) position.
    /// </summary>
    public enum UiDragAxis
    {
        /// <summary>Horizontal insertion line: splits a vertical stack of rows on cursor.y.</summary>
        Horizontal,

        /// <summary>Vertical insertion line: splits a horizontal flow of cards on cursor.x.</summary>
        Vertical
    }

    /// <summary>
    /// Pure midpoint rule kept free of engine types so tests can exercise both
    /// axes without loading UnityEngine.
    /// </summary>
    public static class UiDragMidpoint
    {
        public static bool IsBefore(float cursor, float start, float length)
        {
            return cursor < start + length * 0.5f;
        }
    }

    /// <summary>
    /// Pure gap layout kept free of engine types: the reserved empty slot sits at
    /// the midpoint insertion point and pushes every following item one slot
    /// along the drag axis (a row down for vertical lists, a cell across for
    /// horizontal card flows).
    /// </summary>
    public static class UiDragGap
    {
        public const int NoGap = -1;

        /// <summary>Gap index in the visible sequence; -1 when there is no target.</summary>
        public static int InsertIndex(int targetIndex, bool before)
        {
            return targetIndex < 0 ? NoGap : targetIndex + (before ? 0 : 1);
        }

        /// <summary>
        /// Flat item index once the gap claims one slot: items at or after the
        /// gap move one slot along the drag axis.
        /// </summary>
        public static int ShiftedIndex(int itemIndex, int gapIndex)
        {
            return itemIndex + (gapIndex != NoGap && itemIndex >= gapIndex ? 1 : 0);
        }
    }

    /// <summary>
    /// Shared drag visuals: floating card under the cursor, midpoint insertion
    /// rule, and the axis-agnostic destination preview that draws either an
    /// insertion line or a phantom destination slot.
    /// </summary>
    public static class UiDragGhost
    {
        private const float BodyRowRatio = 1.6f;

        /// <summary>
        /// Current player choice for destination previews: phantom slot body when
        /// the apparel drag gap setting is on, insertion line only when off.
        /// </summary>
        public static bool DestinationBodyEnabled =>
            OrderedWorkMod.Settings?.equipmentApparelDragGap ?? true;

        /// <summary>
        /// Gap index the list has to reserve for the current drag, or -1 when the
        /// destination stays a line (setting off) or no target is hovered.
        /// </summary>
        public static int GapIndex(UiDragState? drag, bool bodyMode)
        {
            if (!bodyMode || drag == null || !drag.Active || drag.TargetIndex < 0)
            {
                return UiDragGap.NoGap;
            }
            return UiDragGap.InsertIndex(drag.TargetIndex, drag.TargetBefore);
        }

        /// <summary>
        /// Midpoint insertion rule on a single axis: the first half of the anchor
        /// inserts before it, the second half (including the exact midpoint) after.
        /// </summary>
        public static bool IsBefore(float cursor, float start, float length)
        {
            return UiDragMidpoint.IsBefore(cursor, start, length);
        }

        /// <summary>
        /// Midpoint insertion rule on an anchor rect. The axis is the insertion
        /// LINE orientation: a <see cref="UiDragAxis.Vertical"/> line sits beside the
        /// card, so it splits the horizontal flow on cursor.x; a
        /// <see cref="UiDragAxis.Horizontal"/> line sits above/below the row, so it
        /// splits the vertical stack on cursor.y.
        /// </summary>
        public static bool IsBefore(Rect anchor, UiDragAxis axis, Vector2 cursor)
        {
            return axis == UiDragAxis.Vertical
                ? IsBefore(cursor.x, anchor.x, anchor.width)
                : IsBefore(cursor.y, anchor.y, anchor.height);
        }

        public static void DrawFloating(Texture2D? icon, string label, Vector2 mouse)
        {
            Rect card = new Rect(mouse.x + 14f, mouse.y + 14f, 54f, 54f);
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.82f);
            Widgets.DrawBoxSolid(card, new Color(0.08f, 0.08f, 0.08f, 0.9f));
            UiBorder.Draw(card, true);
            if (icon != null)
            {
                GUI.DrawTexture(card.ContractedBy(5f), icon, ScaleMode.ScaleToFit, true);
            }
            GUI.color = previous;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperCenter;
            Widgets.Label(new Rect(card.x, card.yMax + 2f, card.width, 16f), label);
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
        }

        private static void DrawInsertion(Rect anchor, UiDragAxis axis, bool before)
        {
            Rect slot = axis == UiDragAxis.Vertical
                ? new Rect((before ? anchor.x : anchor.xMax) - 3f,
                    anchor.y + 4f, 6f, Mathf.Max(0f, anchor.height - 8f))
                : new Rect(anchor.x + 4f,
                    (before ? anchor.y : anchor.yMax) - 3f,
                    Mathf.Max(0f, anchor.width - 8f), 6f);
            Color previous = GUI.color;
            GUI.color = new Color(0.35f, 0.85f, 0.45f, 0.95f);
            Widgets.DrawBoxSolid(slot, GUI.color);
            UiBorder.Draw(slot);
            GUI.color = previous;
        }

        /// <summary>
        /// Empty placeholder card for any drag destination slot. Uses the shared
        /// preview fill and state border so every list and slot shows the same
        /// phantom body.
        /// </summary>
        public static void DrawSlot(Rect rect, Color? fill = null, Color? state = null)
        {
            Widgets.DrawBoxSolid(rect, fill ?? UiColors.PreviewFill);
            UiBorder.Draw(rect, UiBorderStyle.Standard, false, false,
                state ?? UiColors.AvailableHighlight);
        }

        /// <summary>
        /// Axis-agnostic destination preview. Line mode draws the insertion line
        /// on the hovered element. Body mode draws the dragged item's body
        /// (translucent preview fill, clean border, icon and label) inside the gap
        /// slot the list reserved for it; the following items have already been
        /// shifted along the axis by the list layout, so axis and before are
        /// ignored and rect already sits at the insertion point.
        /// </summary>
        public static void DrawDestination(Rect rect, UiDragAxis axis, bool before,
            bool bodyMode, Texture2D? icon = null, string? label = null)
        {
            if (!bodyMode)
            {
                DrawInsertion(rect, axis, before);
                return;
            }

            DrawSlot(rect);
            DrawBodyContent(rect, icon, label);
        }

        private static void DrawBodyContent(Rect slot, Texture2D? icon, string? label)
        {
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            if (slot.width > slot.height * BodyRowRatio)
            {
                float iconSize = Mathf.Min(slot.height - 6f, UiSpacing.IconLarge);
                Rect iconRect = new Rect(slot.x + 5f,
                    slot.y + Mathf.Max(0f, (slot.height - iconSize) * 0.5f),
                    iconSize, iconSize);
                if (icon != null)
                {
                    GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
                }
                if (!string.IsNullOrEmpty(label))
                {
                    TextAnchor previousAnchor = Text.Anchor;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    Widgets.LabelEllipses(new Rect(iconRect.xMax + 6f, slot.y,
                        Mathf.Max(0f, slot.xMax - iconRect.xMax - 10f), slot.height), label!);
                    Text.Anchor = previousAnchor;
                }
            }
            else
            {
                if (icon != null)
                {
                    GUI.DrawTexture(slot.ContractedBy(6f), icon, ScaleMode.ScaleToFit, true);
                }
                if (!string.IsNullOrEmpty(label))
                {
                    GameFont previousFont = Text.Font;
                    TextAnchor previousAnchor = Text.Anchor;
                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.LowerCenter;
                    Widgets.LabelEllipses(new Rect(slot.x + 2f, slot.yMax - 17f,
                        Mathf.Max(0f, slot.width - 4f), 16f), label!);
                    Text.Anchor = previousAnchor;
                    Text.Font = previousFont;
                }
            }
            GUI.color = previous;
        }
    }
}
