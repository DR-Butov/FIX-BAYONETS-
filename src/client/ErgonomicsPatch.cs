using EFT.InventoryLogic;
using HarmonyLib;

namespace FixBayonets
{
    /// <summary>
    /// A fixed bayonet costs ergonomics (setting, -10 by default). The game sums only mods' ergonomics
    /// (Weapon.ErgonomicsDelta, then ErgonomicsTotal = base * (1 + delta)), and a knife is not a mod, so the penalty is
    /// added to that delta: the handling, the stats window and quest checks all read it through ErgonomicsTotal.
    /// </summary>
    [HarmonyPatch(typeof(Weapon), nameof(Weapon.ErgonomicsDelta), MethodType.Getter)]
    internal static class ErgonomicsPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Weapon __instance, ref float __result)
        {
            float penalty = Plugin.ErgonomicsPenalty.Value;
            if (penalty == 0f)
            {
                return;
            }
            foreach (Slot slot in __instance.AllSlots)
            {
                if (slot.ID == Slots.Bayonet && slot.ContainedItem != null)
                {
                    __result = BayonetErgonomics.Delta(__result, __instance.Template.Ergonomics, penalty);
                    return;
                }
            }
        }
    }
}
