using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private void OpenZoneClipboardMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(T("AbysmalOrderedWork.Zone.CopyConfig",
                    "Copy zone config"), delegate { CopyZoneConfig(); })
            };
            if (PawnZoneClipboard.HasValue)
            {
                options.Add(new FloatMenuOption(T("AbysmalOrderedWork.Zone.PasteConfig",
                    "Replace zone config"), delegate { PasteZoneConfig(); }));
            }
            else
            {
                options.Add(new FloatMenuOption(T("AbysmalOrderedWork.Zone.PasteConfig",
                    "Replace zone config"), null));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void CopyZoneConfig()
        {
            if (pawn == null)
            {
                return;
            }
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            List<ZoneBinding> bindings = new List<ZoneBinding>();
            if (entry?.zones != null)
            {
                foreach (PawnZoneBinding binding in entry.zones)
                {
                    if (binding == null)
                    {
                        continue;
                    }
                    bindings.Add(new ZoneBinding
                    {
                        MapUniqueId = binding.mapUniqueId,
                        AreaId = binding.areaId,
                        AreaUniqueId = binding.areaUniqueId ?? "",
                        AreaLabel = binding.areaLabel ?? "",
                        Unrestricted = binding.unrestricted,
                        ZoneKey = binding.zoneKey ?? ""
                    });
                }
            }
            List<SafeZoneClipboardList> safeLists = new List<SafeZoneClipboardList>();
            if (entry?.safeZoneMapLists != null)
            {
                foreach (PawnSafeZoneList list in entry.safeZoneMapLists)
                {
                    if (list == null)
                    {
                        continue;
                    }
                    safeLists.Add(new SafeZoneClipboardList
                    {
                        MapUniqueId = list.mapUniqueId,
                        Names = list.names != null
                            ? new List<string>(list.names)
                            : new List<string>(),
                        EnabledOverride = list.enabledOverride
                    });
                }
            }
            PawnZoneClipboard.Store(SafeZoneRules.CopyClipboardSnapshot(
                pawn.LabelShort,
                entry != null && entry.hasSharedNormalZone,
                entry != null && entry.sharedNormalZoneUnrestricted,
                entry != null ? entry.sharedNormalZoneArea : "",
                bindings, safeLists));
            Messages.Message(string.Format(T("AbysmalOrderedWork.Zone.CopyDone",
                "Zone configuration copied from {0}."), pawn.LabelShort),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void PasteZoneConfig()
        {
            if (pawn == null)
            {
                return;
            }
            PawnZoneClipboardSnapshot? snapshot = PawnZoneClipboard.Snapshot;
            if (snapshot == null)
            {
                Messages.Message(T("AbysmalOrderedWork.Zone.ClipboardEmpty",
                    "No copied zone configuration."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return;
            }
            pawnSafeZoneDrag.Cancel();
            ZoneAssignmentService.ApplyPawnZoneClipboard(pawn, snapshot);
            RefreshZoneAssignmentForMap();
            NotifyPawnSafeZoneChanged();
            Messages.Message(string.Format(T("AbysmalOrderedWork.Zone.PasteDone",
                "Zone configuration replaced on {0}."), pawn.LabelShort),
                MessageTypeDefOf.TaskCompletion, false);
        }
    }

    /// <summary>Session-only clipboard for a pawn's full zone configuration.</summary>
    internal static class PawnZoneClipboard
    {
        private static PawnZoneClipboardSnapshot? snapshot;

        internal static bool HasValue => snapshot != null;

        internal static PawnZoneClipboardSnapshot? Snapshot => snapshot;

        internal static void Store(PawnZoneClipboardSnapshot value)
        {
            snapshot = value;
        }
    }
}
