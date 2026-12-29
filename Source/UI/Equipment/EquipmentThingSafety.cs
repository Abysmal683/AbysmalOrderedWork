using Verse;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Guards preview/tooltip Thing creation. ThingMaker.MakeThing reaches
    /// ThingIDMaker.GiveIDTo, which needs an active game and current map; outside
    /// a loaded game (for example the Config Mod from the main menu) callers use
    /// their safe fallback instead of creating a Thing.
    /// </summary>
    public static class EquipmentThingSafety
    {
        public static bool CanCreateThing(bool hasActiveGame, bool hasCurrentMap)
        {
            return hasActiveGame && hasCurrentMap;
        }

        public static bool CanCreateThingNow()
        {
            return CanCreateThing(Current.Game != null, Find.CurrentMap != null);
        }

        public static Thing? TryMakeThing(ThingDef? def, ThingDef? stuff)
        {
            if (def == null || !CanCreateThingNow())
            {
                return null;
            }
            return ThingMaker.MakeThing(def, stuff);
        }
    }
}
