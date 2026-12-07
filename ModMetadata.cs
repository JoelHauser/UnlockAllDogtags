using SPTarkov.Server.Core.Models.Spt.Mod;
using Range = SemanticVersioning.Range;
using Version = SemanticVersioning.Version;

namespace UnlockAllDogtags;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.mybutthasarash.unlockalldogtags";
    public string Name { get; init; } = "Unlock All Dogtags";
    public string Author { get; init; } = "Joel";
    public List<string>? Contributors { get; init; }
    public Version Version { get; init; } = new(2, 0, 0);
    public Range SptVersion { get; init; } = new("~5.0");
    public bool HasPrepatcher { get; init; }
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
}
