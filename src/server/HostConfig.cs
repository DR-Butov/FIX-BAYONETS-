using System.Text.Json;

namespace FixBayonetsServer;

/// <summary>
/// One item that carries a bayonet lug in reality, and the bayonet that fixes to it. SuppressorsAllowed: the bayonet's
/// mount clears suppressors (the SKS needle bayonet), so it gets no conflict with them; off when missing.
/// Optional: the host comes from another mod (WTT-Content Backport's AK-308); without it the entry is skipped with a
/// note, not a warning.
/// </summary>
public record HostEntry(string Host, string Bayonet, string Comment, bool SuppressorsAllowed = false, bool Optional = false);

/// <summary>config/hosts.json: which items get the bayonet slot.</summary>
public record HostConfig(List<HostEntry> Hosts)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static HostConfig Load(string path) =>
        JsonSerializer.Deserialize<HostConfig>(File.ReadAllText(path), Options)
        ?? throw new InvalidDataException($"{path} is empty");
}
