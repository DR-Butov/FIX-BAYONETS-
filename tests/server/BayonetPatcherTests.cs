using FixBayonetsServer;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using Xunit;

namespace FixBayonetsServer.Tests;

public class BayonetPatcherTests
{
    private const string Ak = "5ac4cd105acfc40016339859";
    private const string Fsb = "5ae30e795acfc408fb139a0b";
    private const string Launcher = "5648b62b4bdc2d9d488b4585";
    private const string Sup1 = "aaaaaaaaaaaaaaaaaaaaaa01";
    private const string Sup2 = "aaaaaaaaaaaaaaaaaaaaaa02";
    private const string Unrelated = "aaaaaaaaaaaaaaaaaaaaaa03";
    private const string Missing = "aaaaaaaaaaaaaaaaaaaaaa04";
    private const string ModParent = "5448fe124bdc2da5018b4567";

    private static TemplateItem Item(string id, string parent, List<Slot>? slots = null) => new()
    {
        Id = new MongoId(id),
        Name = id,
        Parent = new MongoId(parent),
        Type = "Item",
        Properties = new TemplateItemProperties { Slots = slots, ConflictingItems = [] }
    };

    private static Slot LauncherSlot() => new()
    {
        Name = "mod_launcher",
        Id = new MongoId(),
        Parent = new MongoId(Ak),
        Properties = new SlotProperties { Filters = [new SlotFilter { Filter = [new MongoId(Launcher)] }] }
    };

    private static Dictionary<MongoId, TemplateItem> Database()
    {
        var items = new[]
        {
            Item(Ak, "5447b5f14bdc2d61278b4567", [LauncherSlot()]),
            Item(Fsb, "56ea9461d2720b67698b456f"),
            Item(Sup1, BayonetPatcher.SuppressorClass),
            Item(Sup2, BayonetPatcher.SuppressorClass),
            Item(Unrelated, ModParent),
            Item(Launcher, ModParent),
            Item(BayonetPatcher.Bayonet6Kh5, "5447e1d04bdc2dff2f8b4567"),
            Item(BayonetPatcher.BayonetFulcrum, "5447e1d04bdc2dff2f8b4567"),
        };
        return items.ToDictionary(i => i.Id);
    }

    private static HostConfig Config(params (string host, string bayonet)[] entries) =>
        new(entries.Select(e => new HostEntry(e.host, e.bayonet, "")).ToList());

    private static List<Slot> BayonetSlots(Dictionary<MongoId, TemplateItem> db, string host) =>
        (db[new MongoId(host)].Properties!.Slots ?? []).Where(s => s.Name == BayonetPatcher.SlotName).ToList();

    private static HashSet<MongoId> FilterOf(Slot slot) => slot.Properties!.Filters!.Single().Filter!;

    [Fact]
    public void AddsSlotWithBayonetFilter()
    {
        var db = Database();
        PatchReport report = BayonetPatcher.Apply(db, Config((Ak, BayonetPatcher.Bayonet6Kh5)));

        Slot slot = Assert.Single(BayonetSlots(db, Ak));
        Assert.False(slot.Required);
        Assert.False(slot.Id!.Value.IsEmpty);
        Assert.Equal(new MongoId(Ak), slot.Parent);
        Assert.Equal(new HashSet<MongoId> { new(BayonetPatcher.Bayonet6Kh5) }, FilterOf(slot));
        Assert.Equal(1, report.SlotsAdded);
        Assert.Empty(report.Warnings);
    }

    [Fact]
    public void BayonetConflictsWithSuppressorsAndHostLaunchers()
    {
        var db = Database();
        BayonetPatcher.Apply(db, Config((Ak, BayonetPatcher.Bayonet6Kh5)));

        HashSet<MongoId> conflicts = db[new MongoId(BayonetPatcher.Bayonet6Kh5)].Properties!.ConflictingItems!;
        Assert.Contains(new MongoId(Sup1), conflicts);
        Assert.Contains(new MongoId(Sup2), conflicts);
        Assert.Contains(new MongoId(Launcher), conflicts);
        Assert.DoesNotContain(new MongoId(Unrelated), conflicts);
    }

    [Fact]
    public void BayonetMakesTheRifleOneCellLonger()
    {
        // As a suppressor: one forced cell to the left, added on top of whatever else lengthens the rifle.
        var db = Database();
        BayonetPatcher.Apply(db, Config((Ak, BayonetPatcher.Bayonet6Kh5)));

        TemplateItemProperties bayonet = db[new MongoId(BayonetPatcher.Bayonet6Kh5)].Properties!;
        Assert.Equal(1, bayonet.ExtraSizeLeft);
        Assert.True(bayonet.ExtraSizeForceAdd);
    }

    [Fact]
    public void BayonetAllowedWithSuppressorsGetsNoSuppressorConflict()
    {
        // The SKS needle bayonet's mount clears suppressors: its hosts' entries say so.
        var db = Database();
        var config = new HostConfig([new HostEntry(Ak, BayonetPatcher.Bayonet6Kh5, "", SuppressorsAllowed: true)]);

        BayonetPatcher.Apply(db, config);

        HashSet<MongoId> conflicts = db[new MongoId(BayonetPatcher.Bayonet6Kh5)].Properties!.ConflictingItems!;
        Assert.DoesNotContain(new MongoId(Sup1), conflicts);
        Assert.Contains(new MongoId(Launcher), conflicts);
    }

    [Fact]
    public void SuppressorFlagDefaultsToForbidden()
    {
        var entry = System.Text.Json.JsonSerializer.Deserialize<HostEntry>("{\"host\":\"" + Ak + "\",\"bayonet\":\"x\",\"comment\":\"\"}",
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        Assert.False(entry!.SuppressorsAllowed);
    }

    [Fact]
    public void ScabbardRefusesTheBayonet()
    {
        var scabbard = new Slot
        {
            Name = "Scabbard",
            Properties = new SlotProperties { Filters = [new SlotFilter { Filter = [new MongoId("5447e1d04bdc2dff2f8b4567")] }] }
        };
        var equipment = Item("55d7217a4bdc2d86028b456d", "55d720f24bdc2d88028b456d", [scabbard]);

        // SPT's model has no ExcludedFilter: it travels to the client in the filter's extension data.
        Assert.True(BayonetPatcher.ExcludeFromScabbard(equipment, Unrelated));
        Assert.True(BayonetPatcher.ExcludeFromScabbard(equipment, Unrelated));
        var excluded = Assert.IsType<List<string>>(scabbard.Properties.Filters.Single().ExtensionData!["ExcludedFilter"]);
        Assert.Equal(new List<string> { Unrelated }, excluded);
        // The serialised filter carries it as the client expects.
        string json = System.Text.Json.JsonSerializer.Serialize(scabbard.Properties.Filters.Single());
        Assert.Contains("\"ExcludedFilter\":[\"" + Unrelated + "\"]", json);
    }

    [Fact]
    public void UnusedBayonetGetsNoConflicts()
    {
        var db = Database();
        BayonetPatcher.Apply(db, Config((Ak, BayonetPatcher.Bayonet6Kh5)));

        Assert.Empty(db[new MongoId(BayonetPatcher.BayonetFulcrum)].Properties!.ConflictingItems!);
    }

    [Fact]
    public void UnknownHostIsSkippedWithWarning()
    {
        var db = Database();
        PatchReport report = BayonetPatcher.Apply(db, Config((Missing, BayonetPatcher.Bayonet6Kh5)));

        string warning = Assert.Single(report.Warnings);
        Assert.Contains(Missing, warning);
        Assert.Equal(0, report.SlotsAdded);
    }

    [Fact]
    public void MissingOptionalHostIsOnlyANote()
    {
        var db = Database();
        var config = new HostConfig([new HostEntry(Missing, BayonetPatcher.Bayonet6Kh5, "other mod", Optional: true)]);
        PatchReport report = BayonetPatcher.Apply(db, config);

        Assert.Empty(report.Warnings);
        Assert.Contains(Missing, Assert.Single(report.Notes));
        Assert.Equal(0, report.SlotsAdded);
    }

    [Fact]
    public void UnknownBayonetIsSkippedWithWarning()
    {
        var db = Database();
        PatchReport report = BayonetPatcher.Apply(db, Config((Ak, Missing)));

        Assert.Contains(Missing, Assert.Single(report.Warnings));
        Assert.Empty(BayonetSlots(db, Ak));
    }

    [Fact]
    public void ExistingSlotIsNotDuplicated()
    {
        var db = Database();
        BayonetPatcher.Apply(db, Config((Ak, BayonetPatcher.Bayonet6Kh5)));
        PatchReport second = BayonetPatcher.Apply(db, Config((Ak, BayonetPatcher.Bayonet6Kh5)));

        Assert.Single(BayonetSlots(db, Ak));
        Assert.Equal(0, second.SlotsAdded);
    }

    [Fact]
    public void SlotFromElsewhereIsReportedOnce()
    {
        var db = Database();
        BayonetPatcher.Apply(db, Config((Ak, BayonetPatcher.Bayonet6Kh5)));
        PatchReport second = BayonetPatcher.Apply(db, Config((Ak, BayonetPatcher.Bayonet6Kh5), (Ak, BayonetPatcher.BayonetFulcrum)));

        Assert.Contains(Ak, Assert.Single(second.Warnings));
    }

    [Fact]
    public void SecondBayonetOnOwnNewSlotGivesNoWarning()
    {
        var db = Database();
        PatchReport report = BayonetPatcher.Apply(db, Config((Ak, BayonetPatcher.Bayonet6Kh5), (Ak, BayonetPatcher.BayonetFulcrum)));

        Assert.Empty(report.Warnings);
    }

    [Fact]
    public void TwoBayonetsOnOneHostShareTheSlot()
    {
        var db = Database();
        BayonetPatcher.Apply(db, Config((Ak, BayonetPatcher.Bayonet6Kh5), (Ak, BayonetPatcher.BayonetFulcrum)));

        Slot slot = Assert.Single(BayonetSlots(db, Ak));
        Assert.Equal(
            new HashSet<MongoId> { new(BayonetPatcher.Bayonet6Kh5), new(BayonetPatcher.BayonetFulcrum) },
            FilterOf(slot));
    }

    [Fact]
    public void HostWithNullSlotsGetsSlotList()
    {
        var db = Database();
        BayonetPatcher.Apply(db, Config((Fsb, BayonetPatcher.BayonetFulcrum)));

        Assert.Single(BayonetSlots(db, Fsb));
    }

    [Fact]
    public void KeepsExistingSlots()
    {
        var db = Database();
        BayonetPatcher.Apply(db, Config((Ak, BayonetPatcher.Bayonet6Kh5)));

        Assert.Contains(db[new MongoId(Ak)].Properties!.Slots!, s => s.Name == "mod_launcher");
    }

    [Fact]
    public void LoadsDefaultConfig()
    {
        HostConfig config = HostConfig.Load(System.IO.Path.Combine(AppContext.BaseDirectory, "config", "hosts.json"));

        Assert.Equal(21, config.Hosts.Count);
        Assert.Equal(16, config.Hosts.Count(h => h.Bayonet == BayonetPatcher.Bayonet6Kh5));
        Assert.Equal(3, config.Hosts.Count(h => h.Bayonet == BayonetPatcher.BayonetFulcrum));
        Assert.DoesNotContain(config.Hosts, h => h.Host is "5ac66d9b5acfc4001633997a" or "5ac66d725acfc43b321d4b60" or "5ac66d015acfc400180ae6e4" or "6333f05d1bc0e6217a0e9d34" or "630e39c3bd357927e4007c15");
        Assert.Equal(2, config.Hosts.Count(h => h.Bayonet == SksBayonetItem.Id && h.SuppressorsAllowed));
        Assert.Equal(["689166b6c2d6fa42e7044756"], config.Hosts.Where(h => h.Optional).Select(h => h.Host));
    }
}
