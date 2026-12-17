using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using EFT.Quests;
using HarmonyLib;

namespace FixBayonets
{
    /// <summary>
    /// The two checks the Jaeger bayonet quests need (see QuestRules).
    /// Handover: the game's weapon handover takes the first target model only and ignores found-in-raid; for quest 1 it
    /// takes either SKS, found in raid with a found-in-raid needle bayonet on it.
    /// Kills: a kill's weapon is the bayonet itself (BayonetStab puts it in the damage); the same 6Kh5 or Fulcrum held in
    /// hand would count too, so for the bayonet quests a kill counts only when the knife sits in a bayonet slot. The kill
    /// is checked inside OnEnemyKill, so the flag is set there and cleared after.
    /// </summary>
    [HarmonyPatch]
    internal static class QuestPatches
    {
        [ThreadStatic] private static bool _killByFixedBayonet;

        private static bool IsFixedBayonet(Item item) =>
            item is Knife && item.CurrentAddress?.Container is Slot slot && slot.ID == Slots.Bayonet;

        [HarmonyPatch(typeof(Inventory), nameof(Inventory.GetWeaponAssembly))]
        [HarmonyPostfix]
        private static void HandoverPostfix(IEnumerable<Item> collection, ConditionWeaponAssembly condition,
            ref List<Item> __result)
        {
            if (condition == null || collection == null || condition.id.ToString() != QuestRules.HandoverCondition)
            {
                return;
            }
            __result = collection.OfType<Weapon>()
                .Where(w => !w.MissingVitalParts.Any())
                .Where(w => QuestRules.HandoverAccepts(w.TemplateId.ToString(), w.MarkedAsSpawnedInSession, condition.target,
                    w.AllSlots.Where(s => s.ContainedItem != null)
                        .Select(s => new KeyValuePair<string, bool>(s.ContainedItem.TemplateId.ToString(), s.ContainedItem.SpawnedInSession)),
                    condition.containsItems))
                .Where(w => Inventory.IsWeaponFitsCondition(w, condition))
                .Cast<Item>()
                .ToList();
        }

        [HarmonyPatch(typeof(BaseStatisticsManager), nameof(BaseStatisticsManager.OnEnemyKill))]
        [HarmonyPrefix]
        private static void KillPrefix(DamageInfo damage)
        {
            _killByFixedBayonet = damage.Weapon != null && IsFixedBayonet(damage.Weapon);
        }

        [HarmonyPatch(typeof(BaseStatisticsManager), nameof(BaseStatisticsManager.OnEnemyKill))]
        [HarmonyFinalizer]
        private static void KillFinalizer()
        {
            _killByFixedBayonet = false;
        }

        [HarmonyPatch(typeof(ConditionHitProgressChecker), nameof(ConditionHitProgressChecker.Test))]
        [HarmonyPrefix]
        private static bool HitTestPrefix(ConditionHitProgressChecker __instance, object testValue, ref bool __result)
        {
            if (testValue is HitConditionCheck && __instance.Condition != null
                && !QuestRules.KillCounts(__instance.Condition.id.ToString(), _killByFixedBayonet))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }
}
