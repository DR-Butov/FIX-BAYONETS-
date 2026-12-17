using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace FixBayonetsServer;

/// <summary>
/// The SKS needle bayonet: a knife cloned from the 6Kh5 with its own model (bundles/fixbayonets_sks_needle.bundle, built
/// in the EFT SDK by tools/unity/FixBayonetsSksBuilder.cs), kept out of the scabbard (it has no in-hand use) and sold by
/// Prapor. Its hosts (the SKS barrels) are in config/hosts.json, so the bayonet loader that runs later gives them the slot.
/// </summary>
[Injectable(InjectionType.Transient, int.MaxValue, TypePriority = OnLoadOrder.Preload + 2)]
public class SksBayonetItem(CustomItemService customItems, TemplateTable templates, TradersTable traders, ISptLogger<SksBayonetItem> logger)
    : IOnLoad
{
    public const string Id = "6669786261796f6e6574736b";
    public const string BundleKey = "fixbayonets_sks_needle.bundle";
    private const string KnifeClass = "5447e1d04bdc2dff2f8b4567";
    private const string MeleeHandbookCategory = "5b5f7a0886f77409407a7f96";
    private const string EquipmentTemplate = "55d7217a4bdc2d86028b456d";
    private const string Prapor = "54cb50c76803fa8b248b4571";
    private const string Roubles = "5449016a4bdc2d6f028b456f";
    /// <summary>Its offer at Prapor: a fixed id, so it stays the same offer across server starts.</summary>
    private const string OfferId = "6669786261796f6e65746173";
    private const double Price = 23500;

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var result = customItems.CreateItemFromClone(new NewItemFromCloneDetails
        {
            ItemTplToClone = new MongoId(BayonetPatcher.Bayonet6Kh5),
            ParentId = new MongoId(KnifeClass),
            NewId = new MongoId(Id),
            NewItemName = "weapon_fixbayonets_sks_needle",
            OverrideProperties = new TemplateItemProperties
            {
                Prefab = new Prefab { Path = BundleKey, Rcid = "" },
                KnifeHitStabDam = 40,
                KnifeHitSlashDam = 10,
                Weight = 0.25
            },
            HandbookParentId = MeleeHandbookCategory,
            HandbookPriceRoubles = Price,
            FleaPriceRoubles = Price,
            // English first: the server gives languages without a text the first entry's.
            Locales = new Dictionary<string, LocaleDetails>
            {
                ["en"] = new()
                {
                    Name = "SKS needle bayonet",
                    ShortName = "SKS bayonet",
                    Description = "A three-edged Chinese-made needle bayonet for the Simonov self-loading carbine from the 1960s, made for thrusting. With the same mount, it also fits the original Soviet-made SKS."
                },
                ["ru"] = new()
                {
                    Name = "Игольчатый штык-нож для СКС",
                    ShortName = "Штык СКС",
                    Description = "Трёхгранный игольчатый штык китайского производства для Самозарядного Карабина Симонова периода 1960х годов, предназначенный для нанесения колющих ударов. Из-за одинакового крепления, штык можно устанавливать и на оригинальные СКС советского производства."
                }
            }
        });
        if (result.Success != true)
        {
            logger.Error($"[Fix Bayonets] could not create the SKS needle bayonet: {string.Join("; ", result.Errors ?? [])}");
            return Task.CompletedTask;
        }

        if (!templates.Items.TryGetValue(new MongoId(EquipmentTemplate), out TemplateItem? equipment)
            || !BayonetPatcher.ExcludeFromScabbard(equipment, Id))
        {
            logger.Warning("[Fix Bayonets] the scabbard slot was not found: the SKS needle bayonet can go into the scabbard");
        }

        AddToPrapor();
        logger.Info("[Fix Bayonets] SKS needle bayonet added");
        return Task.CompletedTask;
    }

    private void AddToPrapor()
    {
        if (!traders.TryGetValue(new MongoId(Prapor), out Trader? prapor) || prapor?.Assort == null)
        {
            logger.Warning("[Fix Bayonets] Prapor not found: the SKS needle bayonet is not sold");
            return;
        }
        var offer = new MongoId(OfferId);
        TraderAssort assort = prapor.Assort;
        assort.Items.RemoveAll(i => i.Id == offer);
        assort.Items.Add(new Item
        {
            Id = offer,
            Template = new MongoId(Id),
            ParentId = "hideout",
            SlotId = "hideout",
            Upd = new Upd { UnlimitedCount = true, StackObjectsCount = 9999999 }
        });
        assort.BarterScheme[offer] = [[new BarterScheme { Count = Price, Template = new MongoId(Roubles) }]];
        assort.LoyalLevelItems[offer] = 1;
    }
}
