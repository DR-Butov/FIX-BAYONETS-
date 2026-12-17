using SemanticVersioning;
using SPTarkov.Server.Core.Models.Spt.Mod;

namespace FixBayonetsServer;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "fixbayonets.server";
    public string Name { get; init; } = "Fix Bayonets Server";
    public string Author { get; init; } = "D-R Butov";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("0.4.3");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.0");
    public bool HasPrepatcher { get; init; }
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
}
