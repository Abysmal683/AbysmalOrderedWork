using System.Collections.Generic;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork
{
    public partial class AbysmalOrderedWorkMod : Mod
    {
        internal WorkTypeTabCacheKey BuildWorkTypeTabCacheKey(string profileName)
        {
            WorkTypeTabFingerprintBuilder builder = default;
            builder.Reset();
            AbysmalOrderedWorkSettings? settings = Settings;
            builder.Add(AutoImportRules.ShowWorkTypeTagButtons(
                settings != null ? settings.autoImportTagsMode : AutoImportRules.DefaultMode,
                settings != null && settings.autoImportTagsIncludeWorkTypes));
            builder.AddStrings(settings?.recommendationPins);

            List<WorkTypeClothingTagEntry>? tags = settings?.workTypeClothingTags;
            builder.Add(tags != null);
            if (tags != null)
            {
                builder.Add(tags.Count);
                for (int i = 0; i < tags.Count; i++)
                {
                    WorkTypeClothingTagEntry? entry = tags[i];
                    builder.Add(entry != null);
                    if (entry != null)
                    {
                        builder.Add(entry.workTypeDefName);
                        builder.Add(entry.tagName);
                    }
                }
            }

            List<WorkTypeColorEntry>? colors = settings?.workTypeColors;
            builder.Add(colors != null);
            if (colors != null)
            {
                builder.Add(colors.Count);
                for (int i = 0; i < colors.Count; i++)
                {
                    WorkTypeColorEntry? entry = colors[i];
                    builder.Add(entry != null);
                    if (entry != null)
                    {
                        builder.AddColor(entry.defName, entry.r, entry.g, entry.b);
                    }
                }
            }

            string language = LanguageDatabase.activeLanguage != null
                ? LanguageDatabase.activeLanguage.folderName
                : "";
            return new WorkTypeTabCacheKey(profileName, WorkConfigStore.Revision,
                builder.Value, globalTagNamesRevision, language);
        }
    }
}
