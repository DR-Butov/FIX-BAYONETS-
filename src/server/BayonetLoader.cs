using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;

namespace FixBayonetsServer;

/// <summary>
/// Gives the items in config/hosts.json the bayonet slot, and labels the slot in every language.
/// Runs late in the database stage (just before trader registration), so other mods' items already exist.
/// </summary>
[Injectable(InjectionType.Transient, int.MaxValue, TypePriority = OnLoadOrder.TraderRegistration - 1)]
public class BayonetLoader(TemplateTable templates, LocaleTable locales, ModHelper modHelper, ISptLogger<BayonetLoader> logger)
    : IOnLoad
{
    private const string LabelKey = "MOD_BAYONET";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string path = Path.Combine(modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly()), "config", "hosts.json");
        HostConfig config;
        try
        {
            config = HostConfig.Load(path);
        }
        catch (Exception e)
        {
            logger.Error($"[Fix Bayonets] cannot read {path}: {e.Message}. No bayonet slots added.");
            return Task.CompletedTask;
        }

        PatchReport report = BayonetPatcher.Apply(templates.Items, config);
        foreach (string note in report.Notes)
        {
            logger.Info($"[Fix Bayonets] {note}");
        }
        foreach (string warning in report.Warnings)
        {
            logger.Warning($"[Fix Bayonets] {warning}");
        }
        logger.Info($"[Fix Bayonets] bayonet slot on {report.SlotsAdded} items");

        foreach ((string language, var lazy) in locales.Global)
        {
            string label = language == "ru" ? "ШТЫК-НОЖ" : "BAYONET";
            lazy.AddTransformer(data =>
            {
                data![LabelKey] = label;
                return data;
            });
        }
        return Task.CompletedTask;
    }
}
