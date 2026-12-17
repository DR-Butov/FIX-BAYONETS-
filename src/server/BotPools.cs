using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;

namespace FixBayonetsServer;

/// <summary>config/bots.json: how often a bot's rifle gets its bayonet.</summary>
public record BotConfig(double BayonetChancePercent)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static BotConfig Load(string path) =>
        JsonSerializer.Deserialize<BotConfig>(File.ReadAllText(path), Options)
        ?? throw new InvalidDataException($"{path} is empty");
}

/// <summary>Adds the bayonet slot to bots' weapon mod pools (vanilla bot types and Progressive Bot System's tiers). No server services: tested alone.</summary>
public static class BotPools
{
    /// <summary>
    /// For each host the pool already holds (a rifle or part some bot builds), offers its bayonet in the bayonet slot.
    /// Returns how many host and bayonet pairs were new.
    /// </summary>
    public static int AddBayonets(Dictionary<MongoId, Dictionary<string, HashSet<MongoId>>> pool, HostConfig config)
    {
        int added = 0;
        foreach (HostEntry entry in config.Hosts)
        {
            if (!pool.TryGetValue(new MongoId(entry.Host), out Dictionary<string, HashSet<MongoId>>? slots) || slots == null)
            {
                continue;
            }
            if (!slots.TryGetValue(BayonetPatcher.SlotName, out HashSet<MongoId>? bayonets) || bayonets == null)
            {
                slots[BayonetPatcher.SlotName] = bayonets = [];
            }
            if (bayonets.Add(new MongoId(entry.Bayonet)))
            {
                added++;
            }
        }
        return added;
    }

    /// <summary>Removes an item from the scabbard pool of an equipment table (vanilla or Progressive Bot System's: any
    /// dictionary keyed by a slot enum whose name is Scabbard). Returns how many pools held it.</summary>
    public static int RemoveFromScabbard(System.Collections.IDictionary equipment, string item)
    {
        int removed = 0;
        var id = new MongoId(item);
        foreach (System.Collections.DictionaryEntry slot in equipment)
        {
            if (slot.Key?.ToString() == "Scabbard" && slot.Value is Dictionary<MongoId, double> pool && pool.Remove(id))
            {
                removed++;
            }
        }
        return removed;
    }

    /// <summary>The game skips a weapon mod slot whose chance is missing (it reads 0), so the bayonet slot needs one.</summary>
    public static void SetChance(Dictionary<string, double> chances, double percent) => chances[BayonetPatcher.SlotName] = percent;
}
