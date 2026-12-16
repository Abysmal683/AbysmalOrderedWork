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
        internal static int MaxSkillLevel
        {
            get
            {
                int max = SkillRecord.MaxLevel;
                return max > 0 ? max : WorkTypeTint.DefaultMaxLevel;
            }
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
            TintColor tint = WorkTypeTint.Evaluate(
                level,
                MaxSkillLevel,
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
