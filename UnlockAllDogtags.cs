using System.Reflection;
using System.Text.Json;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace UnlockAllDogtags;

/// <summary>
/// Grants dogtag skins (the DogTags customisation category) to every profile,
/// filtered by the categories enabled in config.jsonc.
///
/// CustomizationController.GetCustomisationStorage returns
/// clone(templateTable.CustomisationStorage) + profile.CustomisationUnlocks, so
/// appending to the shared template list reaches new and existing profiles alike
/// without ever writing to a save. Uninstalling the mod re-locks them.
///
/// A dogtag left out here is still earnable wherever the game has a path for
/// it: prestige and achievement rewards go through
/// ProfileHelper.AddHideoutCustomisationUnlock into the profile's own
/// CustomisationUnlocks, which this mod never touches.
/// </summary>
[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class UnlockAllDogtags(
    TemplateTable templateTable,
    ModHelper modHelper,
    ISptLogger<UnlockAllDogtags> logger
) : IOnLoad
{
    private const string ConfigFileName = "config.jsonc";

    private static readonly JsonSerializerOptions ConfigJsonOptions = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
    };

    private enum DogtagCategory
    {
        Edition,
        StoryEndings,
        Prestige,
        Achievements,
        Other,
    }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var storage = templateTable.CustomisationStorage;
        if (storage is null)
        {
            logger.Warning("[UnlockAllDogtags] CustomisationStorage table is null - nothing unlocked.");
            return Task.CompletedTask;
        }

        var config = LoadConfig();
        var alwaysUnlock = config.AlwaysUnlock.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var neverUnlock = config.NeverUnlock.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var prestigeRewards = CollectPrestigeRewardTargets();
        var achievementRewards = CollectEarnableAchievementRewardTargets();

        var alreadyGranted = storage.Select(entry => entry.Id).ToHashSet();

        var dogtags = templateTable.Customization?
            .Values
            .Where(item =>
                item.Type == "Item"
                && item.Parent == CustomisationTypeId.DOG_TAGS)
            .ToList() ?? [];

        var added = 0;
        var leftLocked = 0;
        var examinedFixed = 0;
        foreach (var dogtag in dogtags)
        {
            var id = dogtag.Id.ToString();
            var name = dogtag.Name ?? id;
            var category = Categorise(name, id, prestigeRewards, achievementRewards);

            var wanted = IsEnabled(config, category);
            if (alwaysUnlock.Contains(name) || alwaysUnlock.Contains(id))
            {
                wanted = true;
            }
            if (neverUnlock.Contains(name) || neverUnlock.Contains(id))
            {
                wanted = false;
            }

            if (!wanted)
            {
                // Already in the shared list means vanilla grants it to everyone
                // (the default pair) - nothing for the config to take away.
                if (!alreadyGranted.Contains(dogtag.Id))
                {
                    leftLocked++;
                    logger.Debug($"[UnlockAllDogtags] Left locked ({category}): {name}");
                }
            }
            else if (alreadyGranted.Add(dogtag.Id))
            {
                storage.Add(new CustomisationStorage
                {
                    Id = dogtag.Id,
                    Source = CustomisationSource.DEFAULT,
                    Type = CustomisationType.DOG_TAG,
                });
                added++;

                logger.Debug($"[UnlockAllDogtags] Unlocked ({category}): {name}");
            }

            // A dogtag skin only renders (name + icon) once its backing item is
            // "known". Some entries -- e.g. WTT-ContentBackport's dogtags_twitch,
            // which points its Usec side at the vanilla in-raid loot item
            // 5b9b9020e7ef6f5716480215 instead of a purpose-made clone -- ship
            // pointing at an item with ExaminedByDefault=false, so an unlocked
            // slot still shows as "Unknown item" on a profile that never looted
            // one in a raid. Fixing the flag on the shared item template (not a
            // save) covers this and any future dogtag with the same problem.
            // Done for locked dogtags too, so one earned later renders as well.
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
            $"{leftLocked} left locked by config, {examinedFixed} backing item(s) marked known.");

        return Task.CompletedTask;
    }

    private UnlockAllDogtagsConfig LoadConfig()
    {
        var path = System.IO.Path.Combine(modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly()), ConfigFileName);
        if (!File.Exists(path))
        {
            logger.Info($"[UnlockAllDogtags] No {ConfigFileName} found - unlocking every category.");
            return new UnlockAllDogtagsConfig();
        }

        try
        {
            return JsonSerializer.Deserialize<UnlockAllDogtagsConfig>(File.ReadAllText(path), ConfigJsonOptions)
                ?? new UnlockAllDogtagsConfig();
        }
        catch (Exception ex)
        {
            logger.Error($"[UnlockAllDogtags] Could not read {ConfigFileName} ({ex.Message}) - unlocking every category.");
            return new UnlockAllDogtagsConfig();
        }
    }

    private static DogtagCategory Categorise(
        string name,
        string id,
        HashSet<string> prestigeRewards,
        HashSet<string> achievementRewards)
    {
        // Edition dogtags are granted in code (FullProfileExtensions, by game
        // edition), not by any data table, so they can only be told apart by name.
        if (name.EndsWith("_eod", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith("_tue", StringComparison.OrdinalIgnoreCase))
        {
            return DogtagCategory.Edition;
        }

        if (name.StartsWith("dogtag_story_", StringComparison.OrdinalIgnoreCase))
        {
            return DogtagCategory.StoryEndings;
        }

        if (prestigeRewards.Contains(id) || name.Contains("prestige", StringComparison.OrdinalIgnoreCase))
        {
            return DogtagCategory.Prestige;
        }

        if (achievementRewards.Contains(id))
        {
            return DogtagCategory.Achievements;
        }

        return DogtagCategory.Other;
    }

    private static bool IsEnabled(UnlockAllDogtagsConfig config, DogtagCategory category) => category switch
    {
        DogtagCategory.Edition => config.Edition,
        DogtagCategory.StoryEndings => config.StoryEndings,
        DogtagCategory.Prestige => config.Prestige,
        DogtagCategory.Achievements => config.Achievements,
        _ => config.Other,
    };

    private HashSet<string> CollectPrestigeRewardTargets()
    {
        return (templateTable.Prestige?.Elements ?? [])
            .SelectMany(level => level.Rewards ?? [])
            .Where(reward => reward.Type == RewardType.CustomizationDirect && reward.Target is not null)
            .Select(reward => reward.Target!)
            .ToHashSet();
    }

    /// <summary>
    /// Customisation rewards of achievements a player can actually finish.
    /// WTT-ContentBackport hands out several dogtags through achievements whose
    /// only condition is "Block" (claimable by commando code, never by playing),
    /// so those do not count as earnable.
    /// </summary>
    private HashSet<string> CollectEarnableAchievementRewardTargets()
    {
        return (templateTable.Achievements ?? [])
            .Where(achievement =>
            {
                var conditions = achievement.Conditions?.AvailableForFinish ?? [];
                return conditions.Count > 0 && conditions.Any(condition => condition.ConditionType != "Block");
            })
            .SelectMany(achievement => achievement.Rewards ?? [])
            .Where(reward => reward.Type == RewardType.CustomizationDirect && reward.Target is not null)
            .Select(reward => reward.Target!)
            .ToHashSet();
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
