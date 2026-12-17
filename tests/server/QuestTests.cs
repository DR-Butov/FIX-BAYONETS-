using System.Text.Json;
using System.Text.Json.Nodes;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Json;
using Xunit;
using Path = System.IO.Path;

namespace FixBayonetsServer.Tests;

public class QuestTests
{
    private const string Jaeger = "5c0647fdd443bc2504c2d371";
    private const string SksBayonet = "6669786261796f6e6574736b";

    // Shared with the client (src/client/QuestRules.cs).
    private const string HandoverCondition = "666978626179710000011000";
    private static readonly string[] KillConditions =
        ["666978626179710000021200", "666978626179710000031200", "666978626179710000041200", "666978626179710000051200"];

    private static string ConfigPath(string file) => Path.Combine(AppContext.BaseDirectory, "config", file);

    private static JsonArray Raw() => JsonNode.Parse(File.ReadAllText(ConfigPath("quests.json")))!.AsArray();

    private static JsonArray Resolved() =>
        QuestTemplate.Resolve(Raw(), ["b1", "b2"], ["nv1", "nv2", "nv3"]);

    private static Dictionary<string, Dictionary<string, string>> Texts() =>
        JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(
            File.ReadAllText(ConfigPath("quest_locales.json")))!;

    private static IEnumerable<JsonObject> Objects(JsonNode node)
    {
        if (node is JsonObject o)
        {
            yield return o;
            foreach (var p in o)
            {
                if (p.Value != null)
                {
                    foreach (JsonObject inner in Objects(p.Value)) yield return inner;
                }
            }
        }
        else if (node is JsonArray a)
        {
            foreach (JsonNode? n in a)
            {
                if (n != null)
                {
                    foreach (JsonObject inner in Objects(n)) yield return inner;
                }
            }
        }
    }

    [Fact]
    public void FiveJaegerQuestsInAChain()
    {
        JsonArray quests = Resolved();
        Assert.Equal(5, quests.Count);
        string? previous = null;
        foreach (JsonNode? q in quests)
        {
            Assert.Equal(Jaeger, (string?)q!["traderId"]);
            JsonArray start = q["conditions"]!["AvailableForStart"]!.AsArray();
            var after = start.Where(c => (string?)c!["conditionType"] == "Quest").Select(c => (string?)c!["target"]).ToList();
            if (previous == null)
            {
                Assert.Equal(["5d24b81486f77439c92d6ba8"], after); // Acquaintance only: no level, no loyalty above 1
                Assert.Single(start);
            }
            else
            {
                Assert.Equal([previous], after);
            }
            previous = (string?)q["_id"];
        }
    }

    [Fact]
    public void IdsAreUniqueAndValid()
    {
        var ids = Objects(Resolved()).Select(o => (string?)o["id"] ?? (string?)o["_id"]).Where(i => i != null).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, i => Assert.Matches("^[0-9a-f]{24}$", i));
    }

    [Fact]
    public void TokensAreReplaced()
    {
        JsonArray quests = Resolved();
        Assert.DoesNotContain("$", quests.ToJsonString());
        var kills = Objects(quests).Where(o => (string?)o["conditionType"] == "Kills").ToList();
        Assert.Equal([SksBayonet], kills[0]["weapon"]!.AsArray().Select(w => (string?)w));
        Assert.All(kills.Skip(1), k => Assert.Equal(["b1", "b2"], k["weapon"]!.AsArray().Select(w => (string?)w)));
        var equipment = Objects(quests).Single(o => (string?)o["conditionType"] == "Equipment");
        Assert.Equal(3, equipment["equipmentExclusive"]!.AsArray().Count);
        Assert.Equal("nv2", (string?)equipment["equipmentExclusive"]![1]![0]);
    }

    [Fact]
    public void UnknownTokenThrows()
    {
        var bad = JsonNode.Parse("""[{"weapon": "$bayonet"}]""")!.AsArray();
        Assert.Throws<InvalidDataException>(() => QuestTemplate.Resolve(bad, [], []));
    }

    [Fact]
    public void ClientConditionIdsExist()
    {
        var ids = Objects(Resolved()).Select(o => (string?)o["id"]).ToHashSet();
        Assert.Contains(HandoverCondition, ids);
        Assert.All(KillConditions, k => Assert.Contains(k, ids));
        var handover = Objects(Resolved()).Single(o => (string?)o["id"] == HandoverCondition);
        Assert.Equal("WeaponAssembly", (string?)handover["conditionType"]);
        Assert.Equal([SksBayonet], handover["containsItems"]!.AsArray().Select(w => (string?)w));
    }

    [Fact]
    public void EveryTextInBothLanguages()
    {
        var texts = Texts();
        Assert.Equal(texts["ru"].Keys.OrderBy(k => k), texts["en"].Keys.OrderBy(k => k));
        foreach (JsonNode? q in Resolved())
        {
            foreach (string field in new[] { "name", "description", "successMessageText", "startedMessageText", "note" })
            {
                Assert.True(texts["ru"].ContainsKey((string)q![field]!), field);
            }
            foreach (JsonNode? c in q!["conditions"]!["AvailableForFinish"]!.AsArray())
            {
                Assert.False(string.IsNullOrEmpty(texts["ru"][(string)c!["id"]!]));
                Assert.False(string.IsNullOrEmpty(texts["en"][(string)c["id"]!]));
            }
        }
        Assert.Equal(texts["ru"], QuestTemplate.TextsFor("ru", texts));
        Assert.Equal(texts["en"], QuestTemplate.TextsFor("de", texts));
    }

    [Fact]
    public void ParsesAsServerQuests()
    {
        var json = new JsonUtil([new SptJsonConverterRegistrator()]);
        foreach (JsonNode? node in Resolved())
        {
            Quest quest = json.Deserialize<Quest>(node!.ToJsonString())!;
            Assert.Equal((string?)node["_id"], quest.Id.ToString());
            Assert.NotEmpty(quest.Rewards!["Success"]);
        }
    }

    [Fact]
    public void NightVisionIsEverythingUnderSpecialScope()
    {
        TemplateItem Item(string id, string parent, string type = "Item") =>
            new() { Id = new MongoId(id), Name = id, Parent = new MongoId(parent), Type = type };
        const string nvNode = "5a2c3a9486f774688b05e574";
        var items = new[]
        {
            Item(QuestTemplate.SpecialScopeClass, "5448fe7a4bdc2d6f028b456b", "Node"),
            Item(nvNode, QuestTemplate.SpecialScopeClass, "Node"),
            Item("aaaaaaaaaaaaaaaaaaaaaa01", nvNode),
            Item("aaaaaaaaaaaaaaaaaaaaaa02", QuestTemplate.SpecialScopeClass),
            Item("aaaaaaaaaaaaaaaaaaaaaa03", "5448fe7a4bdc2d6f028b456b"),
        }.ToDictionary(i => i.Id);
        Assert.Equal(["aaaaaaaaaaaaaaaaaaaaaa01", "aaaaaaaaaaaaaaaaaaaaaa02"], QuestTemplate.NightVision(items));
    }

    [Fact]
    public void BayonetsAreDistinct()
    {
        var config = new HostConfig([new("h1", "b1", ""), new("h2", "b1", ""), new("h3", "b2", "")]);
        Assert.Equal(["b1", "b2"], QuestTemplate.Bayonets(config));
    }
}
