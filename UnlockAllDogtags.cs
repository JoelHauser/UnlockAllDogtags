using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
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
        foreach (var dogtag in dogtags)
        {
            if (!alreadyGranted.Add(dogtag.Id))
            {
                continue;
            }

            storage.Add(new CustomisationStorage
            {
                Id = dogtag.Id,
                Source = CustomisationSource.DEFAULT,
                Type = CustomisationType.DOG_TAG,
            });
            added++;

            logger.Debug($"[UnlockAllDogtags] Unlocked {dogtag.Properties?.Name ?? dogtag.Name}");
        }

        logger.Success(
            $"[UnlockAllDogtags] {dogtags.Count} dogtag(s) available, {added} newly unlocked.");

        return Task.CompletedTask;
    }
}
