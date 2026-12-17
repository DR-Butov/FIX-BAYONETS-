using System.Collections.Generic;
using EFT.InventoryLogic;
using EFT.UI.Insurance;
using HarmonyLib;

namespace FixBayonets
{
    /// <summary>
    /// A bayonet fixed to a rifle can be insured with it. The game's insurance screen refuses every knife
    /// (InsuranceCompany._restrictedTypes) and lists a weapon's parts among mods only (GetItemChildren), so both are widened
    /// for a knife in a bayonet slot; a loose knife stays uninsurable. The server takes any item id for insurance and
    /// returns a lost insured part with its rifle as for any mod. The server keeps insurance by item id: a bayonet insured
    /// on a rifle stays insured when taken off.
    /// </summary>
    [HarmonyPatch]
    internal static class InsurancePatches
    {
        private static bool IsFixedBayonet(Item item) =>
            item is Knife && item.CurrentAddress?.Container is Slot slot && slot.ID == Slots.Bayonet;

        /// <summary>
        /// What else the game asks of an insurable item, but its discard limit: both bayonets carry DiscardLimit 0 (with
        /// DiscardLimitsEnabled that alone forbids insurance in the client), and the server's insurance does not read it.
        /// </summary>
        private static bool OtherwiseInsurable(Item item) => !item.Template.InsuranceDisabled;

        [HarmonyPatch(typeof(InsuranceCompany), nameof(InsuranceCompany.ItemTypeAvailableForInsurance), typeof(Item))]
        [HarmonyPostfix]
        private static void ItemPostfix(Item item, ref bool __result)
        {
            if (!__result && item != null && IsFixedBayonet(item) && OtherwiseInsurable(item))
            {
                __result = true;
            }
        }

        [HarmonyPatch(typeof(InsuranceCompany), nameof(InsuranceCompany.ItemTypeAvailableForInsurance), typeof(InsuredItem))]
        [HarmonyPostfix]
        private static void InsuredItemPostfix(InsuredItem item, ref bool __result)
        {
            if (!__result && item?.Item != null && IsFixedBayonet(item.Item) && OtherwiseInsurable(item.Item))
            {
                __result = true;
            }
        }

        /// <summary>A rifle's parts: the game takes its slots' mods only; its bayonet joins them. (On a part such as the M4's
        /// front sight the game already lists every item of the part's slots, the bayonet included.)</summary>
        [HarmonyPatch(typeof(InsuranceCompany), nameof(InsuranceCompany.GetItemChildren), typeof(InsuredItem))]
        [HarmonyPostfix]
        private static void ChildrenPostfix(InsuredItem insuredItem, List<InsuredItem> __result)
        {
            if (!(insuredItem?.Item is Weapon weapon))
            {
                return;
            }
            foreach (Slot slot in weapon.Slots)
            {
                if (slot.ID == Slots.Bayonet && slot.ContainedItem != null)
                {
                    InsuredItem bayonet = InsuredItem.FindOrCreate(slot.ContainedItem);
                    bayonet.SetParent(insuredItem);
                    __result.Add(bayonet);
                }
            }
        }
    }
}
