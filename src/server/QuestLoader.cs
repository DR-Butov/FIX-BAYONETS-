using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Utils;
using Path = System.IO.Path;

namespace FixBayonetsServer;

/// <summary>
/// Adds the five Jaeger bayonet quests (config/quests.json) and their texts (config/quest_locales.json). Runs with the
/// bayonet loader, after the SKS bayonet exists. The client mod narrows two of their checks (src/client/QuestPatches.cs).
/// </summary>
[Injectable(InjectionType.Transient, int.MaxValue, TypePriority = OnLoadOrder.TraderRegistration - 1)]
public class QuestLoader(TemplateTable templates, LocaleTable locales, JsonUtil jsonUtil, ModHelper modHelper,
    ISptLogger<QuestLoader> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string config = Path.Combine(modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly()), "config");
        try
        {
            Load(config);
        }
        catch (Exception e)
        {
            logger.Error($"[Fix Bayonets] quests not added: {e.Message}");
        }
        return Task.CompletedTask;
    }

    private void Load(string config)
    {
        HostConfig hosts = HostConfig.Load(Path.Combine(config, "hosts.json"));
        var quests = JsonNode.Parse(File.ReadAllText(Path.Combine(config, "quests.json")))?.AsArray()
                     ?? throw new InvalidDataException("quests.json is empty");
        var texts = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(
                        File.ReadAllText(Path.Combine(config, "quest_locales.json")))
                    ?? throw new InvalidDataException("quest_locales.json is empty");

        QuestTemplate.Resolve(quests, QuestTemplate.Bayonets(hosts), QuestTemplate.NightVision(templates.Items));

        // Parse everything first: a broken quest adds none.
        var parsed = new List<Quest>();
        foreach (JsonNode? node in quests)
        {
            Quest quest = jsonUtil.Deserialize<Quest>(node!.ToJsonString())
                          ?? throw new InvalidDataException("a quest did not parse");
            parsed.Add(quest);
        }
        foreach (Quest quest in parsed)
        {
            templates.Quests[quest.Id] = quest;
        }

        foreach ((string language, var lazy) in locales.Global)
        {
            Dictionary<string, string> forLanguage = QuestTemplate.TextsFor(language, texts);
            lazy.AddTransformer(data =>
            {
                foreach ((string key, string text) in forLanguage)
                {
                    data![key] = text;
                }
                return data;
            });
        }
        logger.Info($"[Fix Bayonets] {parsed.Count} Jaeger quests added");
    }
}
