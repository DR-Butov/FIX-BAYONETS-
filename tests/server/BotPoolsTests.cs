using FixBayonetsServer;
using SPTarkov.Server.Core.Models.Common;
using Xunit;

namespace FixBayonetsServer.Tests;

public class BotPoolsTests
{
    private const string Ak = "5ac4cd105acfc40016339859";
    private const string Fsb = "5ae30e795acfc408fb139a0b";
    private const string Muzzle = "aaaaaaaaaaaaaaaaaaaaaa01";

    private static HostConfig Config() => new([
        new HostEntry(Ak, BayonetPatcher.Bayonet6Kh5, ""),
        new HostEntry(Fsb, BayonetPatcher.BayonetFulcrum, "")
    ]);

    private static Dictionary<MongoId, Dictionary<string, HashSet<MongoId>>> Pool() => new()
    {
        [new MongoId(Ak)] = new() { ["mod_muzzle"] = [new MongoId(Muzzle)] }
    };

    [Fact]
    public void AddsTheBayonetToHostsTheBotsUse()
    {
        var pool = Pool();

        int added = BotPools.AddBayonets(pool, Config());

        Assert.Equal(1, added);
        Assert.Equal(new HashSet<MongoId> { new(BayonetPatcher.Bayonet6Kh5) }, pool[new MongoId(Ak)][BayonetPatcher.SlotName]);
        Assert.Contains(new MongoId(Muzzle), pool[new MongoId(Ak)]["mod_muzzle"]);
    }

    [Fact]
    public void LeavesHostsTheBotsDoNotUse()
    {
        // The front sight is not in this pool: no bot of this kind builds it, so nothing is added for it.
        var pool = Pool();

        BotPools.AddBayonets(pool, Config());

        Assert.False(pool.ContainsKey(new MongoId(Fsb)));
    }

    [Fact]
    public void RunningTwiceAddsNothingMore()
    {
        var pool = Pool();
        BotPools.AddBayonets(pool, Config());

        Assert.Equal(0, BotPools.AddBayonets(pool, Config()));
        Assert.Single(pool[new MongoId(Ak)][BayonetPatcher.SlotName]);
    }

    [Fact]
    public void SetsTheSlotChance()
    {
        var chances = new Dictionary<string, double> { ["mod_muzzle"] = 55 };

        BotPools.SetChance(chances, 10);

        Assert.Equal(10, chances[BayonetPatcher.SlotName]);
        Assert.Equal(55, chances["mod_muzzle"]);
    }

    [Fact]
    public void KnifeLeavesScabbardPools()
    {
        // Progressive Bot System imports every knife into its scabbard pools; one with no in-hand use must leave them.
        var equipment = new Dictionary<SPTarkov.Server.Core.Models.Enums.EquipmentSlots, Dictionary<MongoId, double>>
        {
            [SPTarkov.Server.Core.Models.Enums.EquipmentSlots.Scabbard] = new() { [new MongoId(Muzzle)] = 5, [new MongoId(Ak)] = 3 },
            [SPTarkov.Server.Core.Models.Enums.EquipmentSlots.FirstPrimaryWeapon] = new() { [new MongoId(Muzzle)] = 1 }
        };

        int removed = BotPools.RemoveFromScabbard(equipment, Muzzle);

        Assert.Equal(1, removed);
        Assert.False(equipment[SPTarkov.Server.Core.Models.Enums.EquipmentSlots.Scabbard].ContainsKey(new MongoId(Muzzle)));
        Assert.True(equipment[SPTarkov.Server.Core.Models.Enums.EquipmentSlots.Scabbard].ContainsKey(new MongoId(Ak)));
        Assert.True(equipment[SPTarkov.Server.Core.Models.Enums.EquipmentSlots.FirstPrimaryWeapon].ContainsKey(new MongoId(Muzzle)));
    }

    [Fact]
    public void LoadsTheBotConfig()
    {
        BotConfig config = BotConfig.Load(System.IO.Path.Combine(AppContext.BaseDirectory, "config", "bots.json"));

        Assert.Equal(10, config.BayonetChancePercent);
    }
}
