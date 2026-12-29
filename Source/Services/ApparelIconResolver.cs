using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.Services
{
    internal static class ApparelIconResolver
    {
        public static Texture2D? IconOf(string? defName)
        {
            return DefDatabase<ThingDef>.GetNamedSilentFail(defName)?.uiIcon;
        }
    }
}
