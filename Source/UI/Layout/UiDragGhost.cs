using UnityEngine;
using Verse;

namespace OrderedWork.UI.Layout
{
    public enum UiDragAxis
    {
        Horizontal,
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

    /// <summary>Shared drag visuals: floating card, insertion line and destination slot.</summary>
    public static class UiDragGhost
    {
        /// <summary>
        /// Current player choice for destination previews: phantom slot body when
        /// the apparel drag gap setting is on, insertion line only when off.
        /// </summary>
        public static bool DestinationBodyEnabled =>
            OrderedWorkMod.Settings?.equipmentApparelDragGap ?? true;

        /// <summary>
        /// Midpoint insertion rule on a single axis: the first half of the anchor
        /// inserts before it, the second half (including the exact midpoint) after.
        /// </summary>
        public static bool IsBefore(float cursor, float start, float length)
        {
            return UiDragMidpoint.IsBefore(cursor, start, length);
        }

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

        public static void DrawInsertion(Rect anchor, UiDragAxis axis, bool before)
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
        /// Empty placeholder card for a drag destination slot, for example a
        /// horizontal card list. Uses the shared preview fill and state border
        /// so every list shows the same phantom body.
        /// </summary>
        public static void DrawSlot(Rect rect, Color? fill = null, Color? state = null)
        {
            Widgets.DrawBoxSolid(rect, fill ?? UiColors.PreviewFill);
            UiBorder.Draw(rect, UiBorderStyle.Standard, false, false,
                state ?? UiColors.AvailableHighlight);
        }

        /// <summary>
        /// Axis-agnostic destination preview. Line mode draws the insertion line;
        /// body mode reserves a phantom slot card sized to the anchor, placed
        /// before or after it along the drag axis, optionally showing the dragged
        /// item's icon.
        /// </summary>
        public static void DrawDestination(Rect anchor, UiDragAxis axis, bool before,
            bool bodyMode, Texture2D? icon = null)
        {
            if (!bodyMode)
            {
                DrawInsertion(anchor, axis, before);
                return;
            }

            const float gap = UiSpacing.Pad;
            Rect slot = axis == UiDragAxis.Vertical
                ? new Rect(before ? anchor.x - anchor.width - gap : anchor.xMax + gap,
                    anchor.y, anchor.width, anchor.height)
                : new Rect(anchor.x,
                    before ? anchor.y - anchor.height - gap : anchor.yMax + gap,
                    anchor.width, anchor.height);
            DrawSlot(slot);
            if (icon != null)
            {
                Color previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.85f);
                GUI.DrawTexture(slot.ContractedBy(5f), icon, ScaleMode.ScaleToFit, true);
                GUI.color = previous;
            }
        }
    }
}
