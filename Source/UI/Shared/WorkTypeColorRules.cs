using OrderedWork.Core;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Maps a pawn + WorkType to the shared card border color. The pure
    /// normalization lives in <see cref="WorkTypeTint"/>; this adapter resolves
    /// the live game skill cap and passion range, then converts to Unity Color.
    /// </summary>
    internal static class WorkTypeColorRules
    {
        /// <summary>R22 S13: shared translucent WorkType fill alpha for cards and rows.</summary>
        internal const float CardFillAlpha = 0.28f;
        internal const float LiftedFillAlpha = 0.55f;

        /// <summary>
        /// R22 S13: translucent WorkType color fill painted across the whole card or
        /// row (over the panel/card background) instead of a left accent strip.
        /// </summary>
        internal static Color CardFill(WorkTypeDef? workType, bool lifted = false)
        {
            if (workType == null)
            {
                return UiColors.Card;
            }
            Color color = WorkTypeColorRegistry.GetColor(workType);
            return new Color(color.r, color.g, color.b, lifted ? LiftedFillAlpha : CardFillAlpha);
        }

        internal static Color CardFill(string? defName, bool lifted = false)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return UiColors.Card;
            }
            WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
            Color color = type != null
                ? WorkTypeColorRegistry.GetColor(type)
                : WorkTypeColorRegistry.HashColor(defName!);
            return new Color(color.r, color.g, color.b, lifted ? LiftedFillAlpha : CardFillAlpha);
        }

        /// <summary>
        /// R16: gradient reference cap = min(20, SkillRecord.MaxLevel). Lower when a
        /// mod lowers the max level; raised or unlimited mod caps still top out at 20
        /// and levels above it use <see cref="UiColors.Overcap"/>.
        /// </summary>
        internal static int MaxSkillLevel
        {
            get { return WorkTypeTint.ReferenceCap(SkillRecord.MaxLevel); }
        }

        internal static int MaxPassionLevel
        {
            get
            {
                int max = (int)Passion.Major;
                return max > 0 ? max : WorkTypeTint.DefaultMaxPassion;
            }
        }

        /// <summary>
        /// Neutral visible border when no pawn is shown; otherwise the worktype's
        /// skill/passion tint for that pawn. Never returns an invisible alpha.
        /// </summary>
        internal static Color ForPawn(Pawn? pawn, WorkTypeDef? workType)
        {
            if (pawn == null || workType == null)
            {
                return UiColors.BorderDefault;
            }
            Passion passion;
            SkillRecord? skill = WorkTypePaletteView.SafeBestSkill(pawn, workType, out passion);
            int level = skill != null ? skill.Level : 0;
            return ForValues(level, passion);
        }

        internal static Color ForValues(int level, Passion passion)
        {
            int referenceCap = MaxSkillLevel;
            if (WorkTypeTint.IsOvercap(level, referenceCap))
            {
                return UiColors.Overcap;
            }
            TintColor tint = WorkTypeTint.Evaluate(
                level,
                referenceCap,
                (int)passion,
                WorkTypeTint.DefaultMinLevel,
                MaxPassionLevel);
            return new Color(tint.R, tint.G, tint.B, tint.A);
        }

        internal static UiBorderStyle CardStyle(Pawn? pawn, WorkTypeDef? workType)
        {
            return new UiBorderStyle
            {
                Default = ForPawn(pawn, workType),
                Hover = UiColors.AvailableHighlight,
                Selected = UiColors.SelectionGreen
            };
        }
    }
}
