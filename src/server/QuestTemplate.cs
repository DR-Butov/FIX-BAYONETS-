using System.Text.Json.Nodes;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace FixBayonetsServer;

/// <summary>
/// The Jaeger bayonet quests (config/quests.json, written by tools/make_quests.py) as the game's JSON, with two lists
/// left as tokens: "$bayonets" (every bayonet of config/hosts.json) and "$nightVision" (each night-vision or thermal
/// device and scope, one per exclusive group, as the Eagle-Owl quest lists them).
/// </summary>
public static class QuestTemplate
{
    public const string BayonetsToken = "$bayonets";
    public const string NightVisionToken = "$nightVision";

    /// <summary>The game's "special scope" node: night-vision goggles, thermal goggles and night and thermal scopes all
    /// descend from it.</summary>
    public const string SpecialScopeClass = "55818aeb4bdc2ddc698b456a";

    /// <summary>Distinct bayonets of the hosts list, in their order.</summary>
    public static List<string> Bayonets(HostConfig config) =>
        config.Hosts.Select(h => h.Bayonet).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>Every item (not node) under the special-scope node, other mods' included.</summary>
    public static List<string> NightVision(IReadOnlyDictionary<MongoId, TemplateItem> items)
    {
        var root = new MongoId(SpecialScopeClass);
        var result = new List<string>();
        foreach ((MongoId id, TemplateItem item) in items)
        {
            if (item.Type == "Item" && DescendsFrom(items, item, root))
            {
                result.Add(id.ToString());
            }
        }
        result.Sort(StringComparer.Ordinal);
        return result;
    }

    private static bool DescendsFrom(IReadOnlyDictionary<MongoId, TemplateItem> items, TemplateItem item, MongoId root)
    {
        TemplateItem? current = item;
        for (int depth = 0; depth < 32 && current != null; depth++)
        {
            if (current.Parent == root)
            {
                return true;
            }
            if (!items.TryGetValue(current.Parent, out current))
            {
                return false;
            }
        }
        return false;
    }

    /// <summary>Puts the lists in place of the tokens. Throws on any other "$" token, so a typo cannot reach the
    /// game.</summary>
    public static JsonArray Resolve(JsonArray quests, IReadOnlyList<string> bayonets, IReadOnlyList<string> nightVision)
    {
        Walk(quests, bayonets, nightVision);
        return quests;
    }

    private static void Walk(JsonNode node, IReadOnlyList<string> bayonets, IReadOnlyList<string> nightVision)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (string key in obj.Select(p => p.Key).ToList())
                {
                    JsonNode? value = obj[key];
                    if (Token(value) is { } token)
                    {
                        obj[key] = Expand(token, bayonets, nightVision);
                    }
                    else if (value != null)
                    {
                        Walk(value, bayonets, nightVision);
                    }
                }
                break;
            case JsonArray array:
                for (int i = 0; i < array.Count; i++)
                {
                    if (Token(array[i]) is { } token)
                    {
                        throw new InvalidDataException($"token {token} inside a list: it must stand for the whole list");
                    }
                    if (array[i] != null)
                    {
                        Walk(array[i]!, bayonets, nightVision);
                    }
                }
                break;
        }
    }

    private static string? Token(JsonNode? node) =>
        node is JsonValue v && v.TryGetValue(out string? s) && s.StartsWith('$') ? s : null;

    private static JsonArray Expand(string token, IReadOnlyList<string> bayonets, IReadOnlyList<string> nightVision) =>
        token switch
        {
            BayonetsToken => new JsonArray(bayonets.Select(b => (JsonNode)JsonValue.Create(b)).ToArray()),
            NightVisionToken => new JsonArray(nightVision
                .Select(n => (JsonNode)new JsonArray(JsonValue.Create(n))).ToArray()),
            _ => throw new InvalidDataException($"unknown token {token}")
        };

    /// <summary>Quest texts for one game language: Russian for "ru", English for every other.</summary>
    public static Dictionary<string, string> TextsFor(string language, Dictionary<string, Dictionary<string, string>> texts) =>
        texts.TryGetValue(language == "ru" ? "ru" : "en", out var t) ? t : [];
}
