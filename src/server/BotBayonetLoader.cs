using System.Collections;
using System.Reflection;
using Path = System.IO.Path;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;

namespace FixBayonetsServer;

/// <summary>
/// Lets bots spawn with a bayonet fixed to their rifle (a look only: they fight in melee with the scabbard's knife, as
/// before). The game builds a bot's weapon from a mod pool and rolls each slot's chance, a missing chance counting as 0.
/// So each pool that already offers a host (a rifle or part with a lug) gets the bayonet slot, and every bot kind the
/// bayonet slot's chance (config/bots.json). Two kinds of pools: the vanilla bot types', and, when Progressive Bot System
/// is installed, its tiers' working data (it builds weapons from its own data), reached by reflection so this mod does
/// not depend on it.
/// Runs after APBS has loaded, imported and filtered its data (its last load step is at 1090010).
/// </summary>
[Injectable(InjectionType.Transient, int.MaxValue, TypePriority = 1100000)]
public class BotBayonetLoader(BotTable bots, ModHelper modHelper, IServiceProvider services, ISptLogger<BotBayonetLoader> logger)
    : IOnLoad
{
    private const string ApbsDataLoader = "ProgressiveBotSystem.Helpers.DataLoader";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string folder = Path.Combine(modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly()), "config");
        HostConfig hosts;
        BotConfig botConfig;
        try
        {
            hosts = HostConfig.Load(Path.Combine(folder, "hosts.json"));
            botConfig = BotConfig.Load(Path.Combine(folder, "bots.json"));
        }
        catch (Exception e)
        {
            logger.Error($"[Fix Bayonets] bots: cannot read the config: {e.Message}. Bots get no bayonets.");
            return Task.CompletedTask;
        }
        double chance = botConfig.BayonetChancePercent;

        // The SKS needle bayonet has no in-hand use: out of every scabbard pool (Progressive Bot System imports all knives).
        int vanillaHosts = 0, vanillaTypes = 0, scabbards = 0;
        foreach ((string _, BotType? type) in bots.Types)
        {
            if (type?.BotInventory?.Mods == null)
            {
                continue;
            }
            vanillaHosts += BotPools.AddBayonets(type.BotInventory.Mods, hosts);
            if (type.BotInventory.Equipment != null)
            {
                scabbards += BotPools.RemoveFromScabbard(type.BotInventory.Equipment, SksBayonetItem.Id);
            }
            if (type.BotChances?.WeaponModsChances != null)
            {
                BotPools.SetChance(type.BotChances.WeaponModsChances, chance);
                vanillaTypes++;
            }
        }
        logger.Info($"[Fix Bayonets] bots: bayonet in {vanillaHosts} vanilla pool entries, chance {chance}% for {vanillaTypes} bot types; SKS needle bayonet out of {scabbards} scabbard pools");

        try
        {
            AddToApbs(hosts, chance);
        }
        catch (Exception e)
        {
            logger.Warning($"[Fix Bayonets] bots: Progressive Bot System found but its data could not be extended: {e.Message}");
        }
        return Task.CompletedTask;
    }

    private void AddToApbs(HostConfig hosts, double chance)
    {
        Type? loaderType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType(ApbsDataLoader, throwOnError: false))
            .FirstOrDefault(t => t != null);
        if (loaderType == null)
        {
            return;
        }
        object loader = services.GetService(loaderType) ?? throw new InvalidOperationException("its DataLoader is not registered");
        int entries = 0, chanceTables = 0, scabbards = 0;
        // The working copy only. APBS saves its clean copy into its preset files from its web page, which would write the
        // bayonets into APBS's own data; a reload there rebuilds the working copy, and the bayonets come back at the
        // next server start.
        foreach (string name in new[] { "AllTierDataDirty" })
        {
            object? all = loaderType.GetProperty(name)?.GetValue(loader);
            if (all?.GetType().GetProperty("Tiers")?.GetValue(all) is not IDictionary tiers)
            {
                throw new InvalidOperationException($"{name}.Tiers not found");
            }
            foreach (object? tier in tiers.Values)
            {
                if (tier == null)
                {
                    continue;
                }
                if (tier.GetType().GetProperty("ModsData")?.GetValue(tier) is Dictionary<MongoId, Dictionary<string, HashSet<MongoId>>> mods)
                {
                    entries += BotPools.AddBayonets(mods, hosts);
                }
                object? chances = tier.GetType().GetProperty("ChancesData")?.GetValue(tier);
                chanceTables += SetApbsChances(chances, chance);
                scabbards += RemoveApbsScabbard(tier.GetType().GetProperty("EquipmentData")?.GetValue(tier));
            }
        }
        logger.Info($"[Fix Bayonets] bots: Progressive Bot System: bayonet in {entries} pool entries, chance {chance}% in {chanceTables} chance tables; SKS needle bayonet out of {scabbards} scabbard pools");
    }

    /// <summary>EquipmentTierData holds one table per bot kind, each with Equipment: slot (ApbsEquipmentSlots) to pool.</summary>
    private static int RemoveApbsScabbard(object? equipmentTier)
    {
        if (equipmentTier == null)
        {
            return 0;
        }
        int count = 0;
        foreach (PropertyInfo kind in equipmentTier.GetType().GetProperties())
        {
            object? table = kind.GetValue(equipmentTier);
            if (table?.GetType().GetProperty("Equipment")?.GetValue(table) is IDictionary equipment)
            {
                count += BotPools.RemoveFromScabbard(equipment, SksBayonetItem.Id);
            }
        }
        return count;
    }

    /// <summary>
    /// ChancesTierData holds one BotChancesData per bot kind, each with Chances: the weapon mods' chances, and the same per
    /// weapon class (assaultRifle, assaultCarbine...), which APBS uses instead when its per-weapon-type chances are on (the
    /// default). Every chance table there but the equipment ones gets the bayonet slot.
    /// </summary>
    private static int SetApbsChances(object? chancesTier, double chance)
    {
        if (chancesTier == null)
        {
            return 0;
        }
        int count = 0;
        foreach (PropertyInfo kind in chancesTier.GetType().GetProperties())
        {
            object? botChances = kind.GetValue(chancesTier);
            object? apbsChances = botChances?.GetType().GetProperty("Chances")?.GetValue(botChances);
            if (apbsChances == null)
            {
                continue;
            }
            foreach (PropertyInfo table in apbsChances.GetType().GetProperties())
            {
                if (!table.Name.StartsWith("Equipment") && table.GetValue(apbsChances) is Dictionary<string, double> weaponChances)
                {
                    BotPools.SetChance(weaponChances, chance);
                    count++;
                }
            }
        }
        return count;
    }
}
