using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace UnlockAllDogtags;

/// <summary>
/// Grants every dogtag skin (the DogTags customisation category) to every
/// profile.
///
/// CustomizationController.GetCustomisationStorage returns
/// clone(templateTable.CustomisationStorage) + profile.CustomisationUnlocks, so
/// appending to the shared template list reaches new and existing profiles alike
/// without ever writing to a save. Uninstalling the mod re-locks them.
/// </summary>
[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class UnlockAllDogtags(
    TemplateTable templateTable,
    ISptLogger<UnlockAllDogtags> logger
) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var storage = templateTable.CustomisationStorage;
        if (storage is null)
        {
            logger.Warning("[UnlockAllDogtags] CustomisationStorage table is null - nothing unlocked.");
            return Task.CompletedTask;
        }

        var alreadyGranted = storage.Select(entry => entry.Id).ToHashSet();

        var dogtags = templateTable.Customization?
            .Values
            .Where(item =>
                item.Type == "Item"
                && item.Parent == CustomisationTypeId.DOG_TAGS)
            .ToList() ?? [];

        var added = 0;
        var examinedFixed = 0;
        foreach (var dogtag in dogtags)
        {
            if (alreadyGranted.Add(dogtag.Id))
            {
                storage.Add(new CustomisationStorage
                {
                    Id = dogtag.Id,
                    Source = CustomisationSource.DEFAULT,
                    Type = CustomisationType.DOG_TAG,
                });
                added++;

                logger.Debug($"[UnlockAllDogtags] Unlocked {dogtag.Properties?.Name ?? dogtag.Name}");
            }

            // A dogtag skin only renders (name + icon) once its backing item is
            // "known". Some entries -- e.g. WTT-ContentBackport's dogtags_twitch,
            // which points its Usec side at the vanilla in-raid loot item
            // 5b9b9020e7ef6f5716480215 instead of a purpose-made clone -- ship
            // pointing at an item with ExaminedByDefault=false, so an unlocked
            // slot still shows as "Unknown item" on a profile that never looted
            // one in a raid. Fixing the flag on the shared item template (not a
            // save) covers this and any future dogtag with the same problem.
            if (TryFixExaminedByDefault(dogtag.Properties?.UsecTemplateId))
            {
                examinedFixed++;
            }
            if (TryFixExaminedByDefault(dogtag.Properties?.BearTemplateId))
            {
                examinedFixed++;
            }
        }

        logger.Success(
            $"[UnlockAllDogtags] {dogtags.Count} dogtag(s) available, {added} newly unlocked, " +
            $"{examinedFixed} backing item(s) marked known.");

        return Task.CompletedTask;
    }

    private bool TryFixExaminedByDefault(MongoId? templateId)
    {
        if (templateId is null)
        {
            return false;
        }

        if (!templateTable.Items.TryGetValue(templateId.Value, out var item) || item.Properties is null)
        {
            return false;
        }

        if (item.Properties.ExaminedByDefault == true)
        {
            return false;
        }

        item.Properties.ExaminedByDefault = true;
        logger.Debug($"[UnlockAllDogtags] Marked {item.Name ?? templateId.Value.ToString()} as known by default.");
        return true;
    }
}
