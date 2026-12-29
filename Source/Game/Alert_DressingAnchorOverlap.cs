using System.Collections.Generic;
using System.Text;
using AbysmalOrderedWork.Localization;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.Services
{
    public class Alert_DressingAnchorOverlap : Alert
    {
        private const string LabelKey = "AbysmalOrderedWork.Alert.DressingAnchorOverlap.Label";
        private const string ExplanationKey = "AbysmalOrderedWork.Alert.DressingAnchorOverlap.Explanation";
        private const string LineKey = "AbysmalOrderedWork.Alert.DressingAnchorOverlap.Line";

        public override string GetLabel()
        {
            return AbysmalOrderedWorkText.T(LabelKey, "Overlapping dressing anchors");
        }

        public override AlertReport GetReport()
        {
            if (AbysmalOrderedWorkMod.Settings?.equipmentEnabled != true
                || !AbysmalOrderedWorkMod.Settings.equipmentAnchorOverlapWarning)
            {
                return AlertReport.Inactive;
            }

            List<Thing> anchors = DressingAnchorService.FindOverlappingAnchors();
            if (anchors.Count == 0)
            {
                return AlertReport.Inactive;
            }
            return new AlertReport
            {
                active = true,
                culpritsThings = anchors
            };
        }

        public override TaggedString GetExplanation()
        {
            List<Thing> anchors = DressingAnchorService.FindOverlappingAnchors();
            if (anchors.Count == 0)
            {
                return new TaggedString("");
            }

            StringBuilder lines = new StringBuilder();
            foreach (Thing anchor in anchors)
            {
                if (lines.Length > 0)
                {
                    lines.AppendLine();
                }
                lines.Append(string.Format(
                    AbysmalOrderedWorkText.T(LineKey, "{0} at {1} — {2}"),
                    anchor.LabelCap,
                    anchor.Position.x + ", " + anchor.Position.z,
                    WorkTypeSummary(anchor)));
            }

            return new TaggedString(string.Format(
                AbysmalOrderedWorkText.T(ExplanationKey,
                    "These anchors share a WorkType and are close enough to compete:\n{0}\n\nOnly one anchor is used for a search. Move one, remove it, or change its WorkTypes."),
                lines));
        }

        private static string WorkTypeSummary(Thing anchor)
        {
            return DressingAnchorService.WorkTypeSummary(anchor);
        }
    }
}
