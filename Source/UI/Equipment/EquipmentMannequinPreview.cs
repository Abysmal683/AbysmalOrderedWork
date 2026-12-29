using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Static mannequin preview for the Detail pane. Apparel graphics are built
    /// directly from the worn graphic path (no Pawn and no Thing); per-garment
    /// anchors and wornGraphicData offsets/scales mirror the vanilla render tree,
    /// while body/head graphics stay cached per Game instance.
    /// </summary>
    [StaticConstructorOnStartup]
    internal static class EquipmentMannequinPreview
    {
        private sealed class GameGraphics
        {
            public bool BodyResolved;
            public BodyTypeDef? BodyType;
            public Graphic? Body;
            public bool HeadResolved;
            public Graphic? Head;
        }

        // Graphics are resolved once per Game instance (weak key): a new or loaded
        // game re-resolves them instead of holding a stale static Graphic.
        private static readonly ConditionalWeakTable<Game, GameGraphics> graphicsByGame =
            new ConditionalWeakTable<Game, GameGraphics>();

        private static Vector2 listScroll;
        private static readonly object listScrollOwner = new object();

        private static GameGraphics? CurrentGraphics()
        {
            Game? game = Current.Game;
            if (game == null)
            {
                return null;
            }
            if (graphicsByGame.TryGetValue(game, out GameGraphics? cached) && cached != null)
            {
                return cached;
            }
            cached = new GameGraphics();
            graphicsByGame.Add(game, cached);
            return cached;
        }

        public static void Draw(Rect area, EquipmentEffectivePlan? plan,
            Action<string>? onSelect = null, string? selectedDefName = null)
        {
            Widgets.Label(new Rect(area.x, area.y, area.width, EquipmentMannequinMetrics.TitleHeight),
                T("AbysmalOrderedWork.Equipment.Metadata.MannequinPreview", "Preview · Human body · no stock"));
            Rect content = new Rect(area.x, area.y + EquipmentMannequinMetrics.ContentTop, area.width,
                Mathf.Max(0f, area.height - EquipmentMannequinMetrics.ContentTop));
            Rect[] cols = UiFlex.Columns(content, EquipmentMannequinMetrics.SectionGap,
                EquipmentMannequinMetrics.BodyColumnWeight, EquipmentMannequinMetrics.ListColumnWeight);
            DrawBody(cols[0], plan);
            DrawList(cols[1], plan, onSelect, selectedDefName);
        }

        private static void DrawBody(Rect area, EquipmentEffectivePlan? plan)
        {
            Graphic? body = BodyGraphic();
            BodyTypeDef bodyType = CurrentBodyType();
            Vector2 bodyDraw = body?.drawSize ?? new Vector2(
                EquipmentMannequinMetrics.BodyFallbackDrawSize,
                EquipmentMannequinMetrics.BodyFallbackDrawSize);
            float pixelsPerCell = Mathf.Min(
                area.width / Mathf.Max(0.1f, bodyDraw.x),
                area.height / Mathf.Max(0.1f, bodyDraw.y)) * EquipmentMannequinMetrics.BodyScale;
            Vector2 center = new Vector2(area.center.x, area.y + area.height * 0.5f);
            Vector3 bodyOffset = body?.DrawOffset(Rot4.South) ?? Vector3.zero;
            Vector2 bodyCenter = new Vector2(
                center.x + bodyOffset.x * pixelsPerCell,
                center.y - bodyOffset.y * pixelsPerCell);
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            IReadOnlyList<EquipmentEffectivePlan.MannequinLayer> layers =
                plan?.GetMannequinLayers() ?? Array.Empty<EquipmentEffectivePlan.MannequinLayer>();
            for (int i = 0; i < layers.Count; i++)
            {
                EquipmentEffectivePlan.MannequinLayer layer = layers[i];
                if (layer.BodyVisible && layer.IsBack && layer.Graphic != null)
                {
                    DrawGraphic(RectForLayer(layer, bodyCenter, pixelsPerCell), layer.Graphic);
                }
            }

            if (body != null)
            {
                DrawGraphic(RectForGraphic(body, bodyCenter, pixelsPerCell), body);
            }
            else
            {
                DrawFallbackBody(new Rect(
                    bodyCenter.x - bodyDraw.x * pixelsPerCell * 0.5f,
                    bodyCenter.y - bodyDraw.y * pixelsPerCell * 0.5f,
                    bodyDraw.x * pixelsPerCell,
                    bodyDraw.y * pixelsPerCell));
            }

            for (int i = 0; i < layers.Count; i++)
            {
                EquipmentEffectivePlan.MannequinLayer layer = layers[i];
                if (layer.BodyVisible && !layer.IsBack && !layer.IsHead && !layer.CoversHead
                    && layer.Graphic != null)
                {
                    DrawGraphic(RectForLayer(layer, bodyCenter, pixelsPerCell), layer.Graphic);
                }
            }

            Graphic? head = HeadGraphic();
            if (head == null)
            {
                return;
            }

            Vector2 headOffset = bodyType.headOffset;
            Vector2 headCenter = new Vector2(
                bodyCenter.x,
                bodyCenter.y - headOffset.y * pixelsPerCell
                    + bodyDraw.y * pixelsPerCell * EquipmentMannequinMetrics.HeadDown);
            DrawGraphic(RectForGraphic(head, headCenter, pixelsPerCell), head);

            for (int i = 0; i < layers.Count; i++)
            {
                EquipmentEffectivePlan.MannequinLayer layer = layers[i];
                if (layer.BodyVisible && (layer.IsHead || layer.CoversHead) && layer.Graphic != null)
                {
                    Vector2 anchor = layer.IsHead ? headCenter : bodyCenter;
                    DrawGraphic(RectForLayer(layer, anchor, pixelsPerCell), layer.Graphic);
                }
            }
        }

        private static BodyTypeDef CurrentBodyType()
        {
            GameGraphics? cache = CurrentGraphics();
            return cache?.BodyType ?? BodyTypeDefOf.Male;
        }

        private static Rect RectForGraphic(Graphic graphic, Vector2 center, float pixelsPerCell)
        {
            Vector2 size = graphic.drawSize * pixelsPerCell;
            Vector3 offset = graphic.DrawOffset(Rot4.South);
            return new Rect(
                center.x - size.x * 0.5f + offset.x * pixelsPerCell,
                center.y - size.y * 0.5f - offset.y * pixelsPerCell,
                size.x,
                size.y);
        }

        private static Rect RectForLayer(EquipmentEffectivePlan.MannequinLayer layer, Vector2 center,
            float pixelsPerCell)
        {
            Graphic? graphic = layer.Graphic;
            if (graphic == null)
            {
                return default;
            }
            if (!layer.HasWornGraphicData)
            {
                return RectForGraphic(graphic, center, pixelsPerCell);
            }

            Vector2 size = graphic.drawSize * pixelsPerCell * layer.WornScale;
            Vector2 offset = layer.WornOffset;
            return new Rect(
                center.x - size.x * 0.5f + offset.x * pixelsPerCell,
                center.y - size.y * 0.5f - offset.y * pixelsPerCell,
                size.x,
                size.y);
        }

        private static Graphic? HeadGraphic()
        {
            GameGraphics? cache = CurrentGraphics();
            if (cache == null)
            {
                return null;
            }
            if (cache.HeadResolved)
            {
                return cache.Head;
            }
            cache.HeadResolved = true;

            try
            {
                HeadTypeDef? head = DefDatabase<HeadTypeDef>.GetNamedSilentFail("Male_AverageNormal")
                    ?? DefDatabase<HeadTypeDef>.AllDefsListForReading
                        .Where(value => value != null &&
                            !string.IsNullOrWhiteSpace(value.graphicPath) &&
                            value.gender == Gender.Male)
                        .OrderBy(value => value.defName, StringComparer.Ordinal)
                        .FirstOrDefault();
                if (head != null)
                {
                    cache.Head = GraphicDatabase.Get<Graphic_Multi>(head.graphicPath,
                        ShaderDatabase.CutoutComplexUI, Vector2.one, EquipmentMannequinMetrics.HeadTint);
                }
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[Abysmal Ordered Work] Mannequin head graphic failed: " + ex.Message, 77234);
                cache.Head = null;
            }
            return cache.Head;
        }

        private static void DrawFallbackBody(Rect bodyRect)
        {
            Color previous = GUI.color;
            GUI.color = EquipmentMannequinMetrics.BodyTint;
            float width = bodyRect.width;
            Widgets.DrawBoxSolid(new Rect(bodyRect.center.x - width * 0.28f,
                bodyRect.y + bodyRect.height * 0.2f, width * 0.56f, bodyRect.height * 0.45f), GUI.color);
            Widgets.DrawBoxSolid(new Rect(bodyRect.center.x - width * 0.36f,
                bodyRect.y + bodyRect.height * 0.22f, width * 0.10f, bodyRect.height * 0.34f), GUI.color);
            Widgets.DrawBoxSolid(new Rect(bodyRect.center.x + width * 0.26f,
                bodyRect.y + bodyRect.height * 0.22f, width * 0.10f, bodyRect.height * 0.34f), GUI.color);
            Widgets.DrawBoxSolid(new Rect(bodyRect.center.x - width * 0.24f,
                bodyRect.y + bodyRect.height * 0.65f, width * 0.16f, bodyRect.height * 0.32f), GUI.color);
            Widgets.DrawBoxSolid(new Rect(bodyRect.center.x + width * 0.08f,
                bodyRect.y + bodyRect.height * 0.65f, width * 0.16f, bodyRect.height * 0.32f), GUI.color);
            GUI.color = previous;
        }

        private static Graphic? BodyGraphic()
        {
            GameGraphics? cache = CurrentGraphics();
            if (cache == null)
            {
                return null;
            }
            if (cache.BodyResolved)
            {
                return cache.Body;
            }
            cache.BodyResolved = true;

            try
            {
                BodyTypeDef body = BodyTypeDefOf.Male;
                cache.BodyType = body;
                cache.Body = GraphicDatabase.Get<Graphic_Multi>(body.bodyNakedGraphicPath,
                    ShaderDatabase.CutoutComplexUI, body.bodyGraphicScale, EquipmentMannequinMetrics.BodyTint);
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[Abysmal Ordered Work] Mannequin body graphic failed: " + ex.Message, 77233);
                cache.Body = null;
            }
            return cache.Body;
        }

        private static void DrawGraphic(Rect rect, Graphic graphic)
        {
            Material? material = graphic.MatSouth ?? graphic.MatSingle;
            if (material?.mainTexture == null)
            {
                return;
            }

            Rect source = new Rect(
                material.mainTextureOffset.x,
                material.mainTextureOffset.y,
                material.mainTextureScale.x,
                material.mainTextureScale.y);
            Graphics.DrawTexture(rect, material.mainTexture, source, 0, 0, 0, 0, Color.white, material);
        }

        private static void DrawList(Rect area, EquipmentEffectivePlan? plan,
            Action<string>? onSelect, string? selectedDefName)
        {
            Widgets.Label(new Rect(area.x, area.y, area.width, EquipmentMannequinMetrics.ListHeaderHeight),
                T("AbysmalOrderedWork.Equipment.Metadata.MannequinItems", "Dressed as"));
            if (plan == null || plan.Items.Count == 0)
            {
                Widgets.Label(new Rect(area.x, area.y + EquipmentMannequinMetrics.EmptyTop, area.width, EquipmentMannequinMetrics.ListHeaderHeight),
                    T("AbysmalOrderedWork.Equipment.Metadata.MannequinEmpty", "No selected apparel."));
                return;
            }

            bool hasHoles = plan.Analysis.Holes.Count > 0;
            float footer = hasHoles ? EquipmentMannequinMetrics.ListFooterHeight : 0f;
            Rect listRect = new Rect(area.x, area.y + EquipmentMannequinMetrics.ListTop, area.width,
                Mathf.Max(0f, area.height - EquipmentMannequinMetrics.ListTop - footer));
            IReadOnlyList<EquipmentEffectivePlan.MannequinLayer> layers = plan.GetMannequinLayers();
            float rowHeight = EquipmentMannequinMetrics.RowHeight;
            float contentHeight = Mathf.Max(listRect.height, layers.Count * (rowHeight + EquipmentMannequinMetrics.RowGap) + EquipmentMannequinMetrics.RowGap);
            UiScrollPane.Draw(listRect, ref listScroll, contentHeight, listScrollOwner, delegate(Rect view)
            {
                UiRows rows = new UiRows(view, rowHeight, EquipmentMannequinMetrics.RowGap);
                for (int i = 0; i < layers.Count; i++)
                {
                    DrawListRow(rows.Next(), layers[i], plan, onSelect, selectedDefName);
                }
            }, true, Mathf.Max(listRect.width, EquipmentMannequinMetrics.ListMinWidth));

            if (hasHoles)
            {
                Widgets.Label(new Rect(area.x, area.yMax - EquipmentMannequinMetrics.FooterLabelHeight, area.width, EquipmentMannequinMetrics.FooterLabelHeight),
                    T("AbysmalOrderedWork.Equipment.Editor.SetHoles", "Holes") + ": " + plan.Analysis.Holes.Count);
            }
        }

        private static void DrawListRow(Rect row, EquipmentEffectivePlan.MannequinLayer layer,
            EquipmentEffectivePlan plan, Action<string>? onSelect, string? selectedDefName)
        {
            EquipmentEffectivePlan.Item item = layer.Item;
            EquipmentPieceColor color = EquipmentPieceColor.Gray;
            if (plan.Analysis.PieceStates.TryGetValue(item.DefName, out EquipmentPieceState? state) && state != null)
            {
                color = state.Color;
            }

            Color fill = color == EquipmentPieceColor.Green
                ? UiColors.PreviewFill
                : color == EquipmentPieceColor.Blue
                    ? UiColors.CompareBlueFill
                    : UiColors.Card;
            bool selected = !string.IsNullOrWhiteSpace(selectedDefName)
                && string.Equals(item.DefName, selectedDefName, StringComparison.Ordinal);
            bool selectable = onSelect != null;
            bool hovered = selectable && Mouse.IsOver(row);
            Widgets.DrawBoxSolid(row, fill);
            UiBorder.Draw(row, UiBorderStyle.Standard, selected, hovered);
            if (item.Def.uiIcon != null)
            {
                GUI.DrawTexture(new Rect(row.x + EquipmentMannequinMetrics.RowIconX, row.y + EquipmentMannequinMetrics.RowIconY, EquipmentMannequinMetrics.RowIconSize, EquipmentMannequinMetrics.RowIconSize), item.Def.uiIcon,
                    ScaleMode.ScaleToFit, true);
            }

            GameFont previousFont = Text.Font;
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(row.x + EquipmentMannequinMetrics.RowLabelX, row.y + 1f, Mathf.Max(0f, row.width - EquipmentMannequinMetrics.RowTextInset), EquipmentMannequinMetrics.RowLabelHeight),
                item.Def.LabelCap.ToString());
            if (item.Def.apparel?.layers != null)
            {
                Text.Font = GameFont.Tiny;
                string layers = string.Join("/", item.Def.apparel.layers
                    .Select(layer => layer.LabelCap.ToString()));
                if (!layer.BodyVisible)
                {
                    layers += " · " + T("AbysmalOrderedWork.Equipment.Metadata.MannequinIconOnly", "icon only");
                }
                Widgets.Label(new Rect(row.x + EquipmentMannequinMetrics.RowLabelX, row.y + EquipmentMannequinMetrics.RowLayerY, Mathf.Max(0f, row.width - EquipmentMannequinMetrics.RowTextInset), EquipmentMannequinMetrics.RowLayerHeight), layers);
            }
            Text.Font = previousFont;
            if (!selectable)
            {
                return;
            }
            if (hovered)
            {
                TooltipHandler.TipRegion(row, T("AbysmalOrderedWork.Equipment.Metadata.MannequinSelectTip",
                    "Click to select this garment cell in the editor."));
            }
            if (Widgets.ButtonInvisible(row))
            {
                onSelect!(item.DefName);
                Event.current.Use();
            }
        }

        private static string T(string key, string fallback)
        {
            return AbysmalOrderedWorkText.T(key, fallback);
        }
    }
}
