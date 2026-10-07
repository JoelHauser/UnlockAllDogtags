namespace UnlockAllDogtags;

/// <summary>
/// config.jsonc next to the DLL. Every category defaults to true, which is the
/// 1.0.0 behaviour (everything unlocked). Turning a category off leaves those
/// dogtags to the game's own unlock path, where one exists - see the README.
/// </summary>
public record UnlockAllDogtagsConfig
{
    /// <summary>EOD and Unheard dogtags, normally tied to the game edition.</summary>
    public bool Edition { get; set; } = true;

    /// <summary>The four story-ending dogtags (dogtag_story_*).</summary>
    public bool StoryEndings { get; set; } = true;

    /// <summary>Prestige dogtags (prestige table rewards, or "prestige" in the name).</summary>
    public bool Prestige { get; set; } = true;

    /// <summary>Dogtags an achievement you can actually complete awards.</summary>
    public bool Achievements { get; set; } = true;

    /// <summary>Everything else: Twitch, preorder, event and other mods' dogtags.</summary>
    public bool Other { get; set; } = true;

    /// <summary>Dogtag names or IDs to always unlock, whatever their category says.</summary>
    public List<string> AlwaysUnlock { get; set; } = [];

    /// <summary>Dogtag names or IDs to never unlock. Wins over AlwaysUnlock.</summary>
    public List<string> NeverUnlock { get; set; } = [];
}
