using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Diz.Binding;
using EFT;
using EFT.Hideout;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;

namespace FixBayonets
{
    /// <summary>
    /// The weapon build editor (EditBuildScreen) knows only mods: its choices come from ItemFactory.CreateAllModsEver
    /// and the stash's mods, it counts only mods as the build's parts, and WeaponAssembler moves only mods. A bayonet is
    /// a knife, so each of those places is widened for knives here; after the game has assembled a build, its bayonet
    /// is moved from the stash into the rifle's bayonet slot.
    /// </summary>
    [HarmonyPatch]
    internal static class BuildEditorPatches
    {
        private static readonly AccessTools.FieldRef<EditBuildScreen, Item> BodyRef =
            AccessTools.FieldRefAccess<EditBuildScreen, Item>("_itemBody");
        private static readonly AccessTools.FieldRef<EditBuildScreen, List<Item>> PlayerItemsRef =
            AccessTools.FieldRefAccess<EditBuildScreen, List<Item>>("_playerItems");
        private static readonly AccessTools.FieldRef<EditBuildScreen, DropdownManipulation> AvailableRef =
            AccessTools.FieldRefAccess<EditBuildScreen, DropdownManipulation>("_useAvailableManipulation");
        private static readonly AccessTools.FieldRef<EditBuildScreen, Profile> ProfileRef =
            AccessTools.FieldRefAccess<EditBuildScreen, Profile>("_profile");
        private static readonly AccessTools.FieldRef<EditBuildScreen, IEftSession> SessionRef =
            AccessTools.FieldRefAccess<EditBuildScreen, IEftSession>("_session");

        /// <summary>The build shown (ItemObserveScreen.Item, protected).</summary>
        private static Item BuildItem(EditBuildScreen screen) => Traverse.Create(screen).Field<Item>("Item").Value;

        private static bool IsBayonetSlot(Slot slot) => slot?.ID == Slots.Bayonet;

        /// <summary>A knife lying loose in the stash: not equipped, not locked, not in a hideout area's stash.</summary>
        private static bool IsFreeKnife(EditBuildScreen screen, Item item)
        {
            if (!(item is Knife) || item.GetRootItem() != item || item.PinLockState == EItemPinLockState.Locked
                || item.CurrentAddress == null || !item.Parent.Container.ParentItem.IsContainer)
            {
                return false;
            }
            InventoryController controller = screen.InventoryController;
            if (controller.IsItemEquipped(item))
            {
                return false;
            }
            foreach (KeyValuePair<EAreaType, CompoundItem> pair in controller.Inventory.HideoutAreaStashes)
            {
                if (HideoutAreaStashController.IsContainerOfItemIsLocalStash(item.CurrentAddress.Container, pair.Value))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>"All items": every knife joins the mods; the slots' filters keep only the bayonets on offer.</summary>
        [HarmonyPatch(typeof(ItemFactory), nameof(ItemFactory.CreateAllModsEver))]
        [HarmonyPostfix]
        private static void AllModsPostfix(ItemFactory __instance, ref Item[] __result)
        {
            Item[] knives = __instance.ItemTemplates
                .Where(x => x.Value is KnifeTemplate && x.Value._type == NodeType.Item)
                .Select(x => __instance.CreateItem(__instance.NextId, x.Key, null))
                .ToArray();
            __result = __result.Concat(knives).ToArray();
        }

        /// <summary>
        /// Installing in the modding and build screens plays a mod's install sound and nothing for anything else
        /// (DropdownManipulation.PlayInstallationSound returns at once for a non-mod), while taking an item off plays its
        /// own use sound (PlayUseSound). A bayonet put on now sounds as it does when taken off.
        /// </summary>
        [HarmonyPatch(typeof(DropdownManipulation), nameof(DropdownManipulation.PlayInstallationSound))]
        [HarmonyPrefix]
        private static bool InstallSoundPrefix(Item item)
        {
            if (!(item is Knife))
            {
                return true;
            }
            DropdownManipulation.PlayUseSound(item);
            return false;
        }

        /// <summary>The stash's knives count as usable parts (the game's own check wants a mod at the root).</summary>
        [HarmonyPatch(typeof(EditBuildScreen), nameof(EditBuildScreen.IsAcceptableItem))]
        [HarmonyPostfix]
        private static void AcceptablePostfix(EditBuildScreen __instance, Item itemToCheck, ref bool __result)
        {
            if (!__result && itemToCheck != null && IsFreeKnife(__instance, itemToCheck))
            {
                __result = true;
            }
        }

        /// <summary>"Available items": rebuilt from the stash's mods and free knives (the game takes mods only).</summary>
        [HarmonyPatch(typeof(EditBuildScreen), nameof(EditBuildScreen.CreateBuildManipulation))]
        [HarmonyPostfix]
        private static void ManipulationPostfix(EditBuildScreen __instance)
        {
            try
            {
                Profile profile = ProfileRef(__instance);
                IEftSession session = SessionRef(__instance);
                IEnumerable<Item> items = profile.Inventory.Stash.GetAllItemsFromCollection()
                    .Where(i => (i is Mod && i.GetRootItem() is Mod) || IsFreeKnife(__instance, i))
                    .Select(i => i.CloneItem());
                ItemController fake = __instance.CreateFakeController(items);
                AvailableRef(__instance) = new EditBuildManipulation(new InventoryController(profile, examined: false),
                    new[] { (CompoundItem)fake.RootItem }, null, null, session.RagFair.Available);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"[Fix Bayonets] build editor: available items not widened: {e}");
            }
        }

        /// <summary>The build's parts include its bayonet (the game counts mods only), so it is searched for and bought.</summary>
        [HarmonyPatch(typeof(EditBuildScreen), nameof(EditBuildScreen.GetItemsInBuild))]
        [HarmonyPostfix]
        private static void ItemsInBuildPostfix(EditBuildScreen __instance, List<Item> __result)
        {
            if (BuildItem(__instance) is Weapon weapon)
            {
                __result.AddRange(weapon.AllSlots.Where(IsBayonetSlot).Select(s => s.ContainedItem).Where(i => i != null));
            }
        }

        /// <summary>A bayonet already fixed to the rifle being built is not missing (the game counts installed mods only).</summary>
        [HarmonyPatch(typeof(EditBuildScreen), nameof(EditBuildScreen.GetMissingBuildItems))]
        [HarmonyPostfix]
        private static void MissingPostfix(EditBuildScreen __instance, List<Item> __result)
        {
            if (!(BodyRef(__instance) is Weapon body))
            {
                return;
            }
            List<MongoID> fixedOn = body.AllSlots.Where(IsBayonetSlot).Select(s => s.ContainedItem)
                .Where(i => i != null).Select(i => i.TemplateId).ToList();
            foreach (MongoID template in fixedOn)
            {
                int index = __result.FindIndex(i => i is Knife && i.TemplateId == template);
                if (index >= 0)
                {
                    __result.RemoveAt(index);
                }
            }
        }

        /// <summary>
        /// The game hides "Assemble" when the rifle's mods already match the build (it counts mods only): offer it again
        /// while the build's bayonet can still be fixed from the stash.
        /// </summary>
        [HarmonyPatch(typeof(EditBuildScreen), nameof(EditBuildScreen.CheckForVitalParts))]
        [HarmonyPostfix]
        private static void VitalPartsPostfix(EditBuildScreen __instance)
        {
            try
            {
                if (Traverse.Create(__instance).Property<bool>("RefreshingWeapon").Value)
                {
                    return;
                }
                if (BuildItem(__instance) is Weapon build && BodyRef(__instance) is Weapon body
                    && WeaponAssembler.CheckIfAlreadyBuilt(WeaponAssembler.GetInstalledMods(body), build)
                    && PlanFor(__instance, build, body).plan.Count > 0)
                {
                    __instance.SetItemReadyToAssembleActive(readyToAssemble: true, noMissingMods: true);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"[Fix Bayonets] build editor: assemble button not checked: {e}");
            }
        }

        /// <summary>After the game has assembled the build (or found it already built), fixes its bayonet.</summary>
        [HarmonyPatch(typeof(EditBuildScreen), nameof(EditBuildScreen.PerformAssemble))]
        [HarmonyPostfix]
        private static void AssemblePostfix(EditBuildScreen __instance, ref Task __result)
        {
            __result = FitAfter(__result, __instance);
        }

        private static async Task FitAfter(Task assembling, EditBuildScreen screen)
        {
            await assembling;
            BindableState<bool> inProgress = Traverse.Create(screen).Field<BindableState<bool>>("_assemblingInProgress").Value;
            try
            {
                // Only after an assembly that came out as the build (a failed one leaves the mods different), and with
                // the screen's buttons held off as the game does while it assembles.
                if (BuildItem(screen) is Weapon build && BodyRef(screen) is Weapon body
                    && WeaponAssembler.CheckIfAlreadyBuilt(WeaponAssembler.GetInstalledMods(body), build))
                {
                    inProgress.Value = true;
                    await FitBayonets(screen, build, body);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"[Fix Bayonets] build editor: bayonet not fixed: {e}");
            }
            finally
            {
                inProgress.Value = false;
                screen.CheckForVitalParts();
            }
        }

        /// <summary>The build's bayonet slots, the rifle's, the stash's free knives and which go where.</summary>
        private static (List<(string, string)> buildSlots, List<Slot> bodySlots, List<Item> knives, List<(int stash, int slot)> plan)
            PlanFor(EditBuildScreen screen, Weapon build, Weapon body)
        {
            var buildSlots = build.AllSlots.Where(s => IsBayonetSlot(s) && s.ContainedItem != null)
                .Select(s => ((string)s.ParentItem.StringTemplateId, s.ContainedItem.StringTemplateId)).ToList();
            List<Slot> bodySlots = body.AllSlots.Where(IsBayonetSlot).ToList();
            List<Item> knives = (PlayerItemsRef(screen) ?? new List<Item>()).Where(i => IsFreeKnife(screen, i)).ToList();
            List<(int, int)> plan = buildSlots.Count == 0
                ? new List<(int, int)>()
                : BayonetFit.Plan(buildSlots,
                    bodySlots.Select(s => (s.ParentItem.StringTemplateId, s.ContainedItem?.StringTemplateId)).ToList(),
                    knives.Select(k => k.StringTemplateId).ToList());
            return (buildSlots, bodySlots, knives, plan);
        }

        private static async Task FitBayonets(EditBuildScreen screen, Weapon build, Weapon body)
        {
            (List<(string, string)> buildSlots, List<Slot> bodySlots, List<Item> knives, List<(int stash, int slot)> plan) =
                PlanFor(screen, build, body);
            if (buildSlots.Count == 0)
            {
                return;
            }
            InventoryController controller = screen.InventoryController;
            foreach ((int stash, int slot) in plan)
            {
                Item knife = knives[stash];
                var result = await controller.TryRunNetworkTransaction(
                    ItemManipulator.Move(knife, bodySlots[slot].CreateItemAddress(), controller, simulate: true));
                Plugin.Log.LogInfo(result.Failed
                    ? $"[Fix Bayonets] build editor: could not fix {knife.StringTemplateId}: {result.Error}"
                    : $"[Fix Bayonets] build editor: fixed {knife.StringTemplateId} on {bodySlots[slot].ParentItem.StringTemplateId}");
            }
            if (buildSlots.Count > plan.Count)
            {
                Plugin.Log.LogInfo($"[Fix Bayonets] build editor: {buildSlots.Count - plan.Count} bayonet(s) of the build not fixed (none free in the stash, or the slot is taken)");
            }
        }
    }
}
