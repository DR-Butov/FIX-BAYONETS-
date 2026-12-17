using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace FixBayonetsServer;

public record PatchReport(int SlotsAdded, List<string> Warnings, List<string> Notes);

/// <summary>Adds the bayonet slot and the bayonets' conflicts to the item templates. No server services: tested alone.</summary>
public static class BayonetPatcher
{
    public const string SlotName = "mod_bayonet";
    public const string Bayonet6Kh5 = "5bffdc370db834001d23eca8";
    public const string BayonetFulcrum = "54491bb74bdc2d09088b4567";
    public const string SuppressorClass = "550aa4cd4bdc2dd8348b456c";
    /// <summary>The prototype every vanilla weapon mod slot carries.</summary>
    private const string SlotPrototype = "55d30c4c4bdc2db4468b457e";
    private const string LauncherSlot = "mod_launcher";

    private const string ScabbardSlot = "Scabbard";
    private const string ExcludedFilterKey = "ExcludedFilter";

    /// <summary>
    /// Keeps a bayonet out of the scabbard (one with no in-hand use, the SKS needle bayonet): the equipment's Scabbard
    /// slot takes the whole Knife class. SPT's slot filter model has no ExcludedFilter, so the list goes into the
    /// filter's extension data, which the server sends to the client as "ExcludedFilter". False if there is no such slot.
    /// </summary>
    public static bool ExcludeFromScabbard(TemplateItem equipment, string bayonet)
    {
        Slot? slot = equipment.Properties?.Slots?.FirstOrDefault(s => s.Name == ScabbardSlot);
        SlotFilter? filter = slot?.Properties?.Filters?.FirstOrDefault();
        if (filter == null)
        {
            return false;
        }
#pragma warning disable CS8714 // SPT's model declares the extension data's keys nullable
        filter.ExtensionData ??= new Dictionary<string?, object?>();
#pragma warning restore CS8714
        var excluded = new List<string>();
        if (filter.ExtensionData.TryGetValue(ExcludedFilterKey, out object? existing))
        {
            switch (existing)
            {
                case List<string> list:
                    excluded = list;
                    break;
                case System.Text.Json.JsonElement { ValueKind: System.Text.Json.JsonValueKind.Array } element:
                    excluded.AddRange(element.EnumerateArray().Select(e => e.GetString()).OfType<string>());
                    break;
            }
        }
        if (!excluded.Contains(bayonet))
        {
            excluded.Add(bayonet);
        }
        filter.ExtensionData[ExcludedFilterKey] = excluded;
        return true;
    }

    public static PatchReport Apply(IDictionary<MongoId, TemplateItem> items, HostConfig config)
    {
        var warnings = new List<string>();
        var notes = new List<string>();
        int added = 0;
        // Each bayonet used, with the hosts it went on.
        var used = new Dictionary<MongoId, List<TemplateItem>>();
        // Hosts whose slot this run made, and hosts already reported for a slot made elsewhere.
        var made = new HashSet<MongoId>();
        // Bayonets that some entry does not allow with suppressors.
        var blockedBySuppressors = new HashSet<MongoId>();
        var reported = new HashSet<MongoId>();

        foreach (HostEntry entry in config.Hosts)
        {
            if (!items.TryGetValue(new MongoId(entry.Host), out TemplateItem? host) || host.Properties == null)
            {
                (entry.Optional ? notes : warnings).Add($"host {entry.Host} ({entry.Comment}) is not in the database: skipped");
                continue;
            }
            var bayonetId = new MongoId(entry.Bayonet);
            if (!items.TryGetValue(bayonetId, out TemplateItem? bayonet) || bayonet.Properties == null)
            {
                warnings.Add($"bayonet {entry.Bayonet} for host {entry.Host} is not in the database: skipped");
                continue;
            }

            List<Slot> slots = host.Properties.Slots?.ToList() ?? [];
            Slot? slot = slots.FirstOrDefault(s => s.Name == SlotName);
            if (slot == null)
            {
                slot = new Slot
                {
                    Name = SlotName,
                    Id = new MongoId(),
                    Parent = host.Id,
                    Required = false,
                    MergeSlotWithChildren = false,
                    Prototype = SlotPrototype,
                    Properties = new SlotProperties { Filters = [new SlotFilter { Filter = [] }] }
                };
                slots.Add(slot);
                host.Properties.Slots = slots;
                made.Add(host.Id);
                added++;
            }
            else if (!made.Contains(host.Id) && reported.Add(host.Id))
            {
                warnings.Add($"host {entry.Host} ({entry.Comment}) already has a {SlotName} slot (another mod?): its bayonets are added to that slot");
            }
            slot.Properties ??= new SlotProperties();
            SlotFilter? filter = slot.Properties.Filters?.FirstOrDefault();
            if (filter == null)
            {
                filter = new SlotFilter();
                slot.Properties.Filters = [filter];
            }
            filter.Filter ??= [];
            filter.Filter.Add(bayonetId);

            if (!used.TryGetValue(bayonetId, out List<TemplateItem>? hosts))
            {
                used[bayonetId] = hosts = [];
            }
            hosts.Add(host);
            if (!entry.SuppressorsAllowed)
            {
                blockedBySuppressors.Add(bayonetId);
            }
        }

        var suppressorClass = new MongoId(SuppressorClass);
        List<MongoId> suppressors = items.Values.Where(i => i.Parent == suppressorClass).Select(i => i.Id).ToList();
        foreach ((MongoId bayonetId, List<TemplateItem> hosts) in used)
        {
            TemplateItemProperties properties = items[bayonetId].Properties!;
            // A fixed bayonet makes the rifle one cell longer, as a suppressor does: a forced cell is added on top of
            // the rest (a long barrel's cells), where plain extra cells only take the largest. The game skips an item's
            // own extra size for itself, so the bayonet alone keeps its 2x1.
            properties.ExtraSizeLeft = 1;
            properties.ExtraSizeForceAdd = true;
            properties.ConflictingItems ??= [];
            if (blockedBySuppressors.Contains(bayonetId))
            {
                properties.ConflictingItems.UnionWith(suppressors);
            }
            foreach (TemplateItem host in hosts)
            {
                IEnumerable<MongoId> launchers = (host.Properties!.Slots ?? [])
                    .Where(s => s.Name == LauncherSlot)
                    .SelectMany(s => s.Properties?.Filters ?? [])
                    .SelectMany(f => f.Filter ?? []);
                properties.ConflictingItems.UnionWith(launchers);
            }
        }

        return new PatchReport(added, warnings, notes);
    }
}
