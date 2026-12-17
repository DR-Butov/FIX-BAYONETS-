using EFT.InventoryLogic;
using HarmonyLib;
using JsonType;

namespace FixBayonets
{
    /// <summary>
    /// A bayonet in its slot gets the blue background of weapon parts; anywhere else (stash, scabbard) it keeps the
    /// knife's own grey. The colour is read from the template (Item.BackgroundColor), so only that getter changes.
    /// </summary>
    [HarmonyPatch(typeof(Item), nameof(Item.BackgroundColor), MethodType.Getter)]
    internal static class BayonetColorPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Item __instance, ref TaxonomyColor __result)
        {
            if (__instance is Knife && __instance.CurrentAddress?.Container is Slot slot && slot.ID == Slots.Bayonet)
            {
                __result = TaxonomyColor.blue;
            }
        }
    }
}
