using System.Linq;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using UnityEngine;

namespace FixBayonets
{
    /// <summary>
    /// The game draws an item in a slot at the transform named like the slot inside its holder's model, and draws
    /// nothing when there is none (ObjectsFactory.AttachMods). No model has a mod_bayonet transform, so one is added
    /// before the lookup, under the muzzle point when the model has one (AK rifles, G36 and AUG barrels: the
    /// weapon's axes, forward -Y, up +Z), else under the model's root (the M4 front sight: forward +Z, up +Y).
    /// offsets.json then puts it where the knife's ring sits on the barrel (tools/place_bayonet.py).
    /// </summary>
    [HarmonyPatch(typeof(ObjectsFactory), nameof(ObjectsFactory.AttachMods))]
    internal static class BayonetBonePatch
    {
        /// <summary>The muzzle points, in order of preference (the AUG A1 20" has mod_muzzle_000 and _001).</summary>
        private static readonly string[] Anchors = { "mod_muzzle", "mod_muzzle_000" };

        [HarmonyPrefix]
        private static void Prefix(ContainerCollection containerCollection, ContainerCollectionView collectionView)
        {
            if (containerCollection == null || collectionView?.GameObject == null)
            {
                return;
            }
            if (!containerCollection.Containers.OfType<Slot>().Any(s => s.ID == Slots.Bayonet))
            {
                return;
            }
            Transform root = collectionView.GameObject.transform;
            Transform bone = TransformTools.FindTransformRecursive(root, Slots.Bayonet, ignoreCase: true);
            if (bone == null)
            {
                Transform anchor = Anchors
                    .Select(name => TransformTools.FindTransformRecursive(root, name, ignoreCase: true))
                    .FirstOrDefault(t => t != null) ?? root;
                bone = new GameObject(Slots.Bayonet).transform;
                bone.SetParent(anchor, worldPositionStays: false);
                if (Plugin.LogBones.Value)
                {
                    Plugin.Log.LogInfo($"[Fix Bayonets] bone made on {root.name} under {anchor.name} for {containerCollection.StringTemplateId}");
                }
            }
            // A pooled model keeps its bone: its placement is set again every time.
            Placement.Register(bone, containerCollection.StringTemplateId);
        }
    }

    /// <summary>After the game has put the knife's model into the bayonet bone (at zero, turned 90 degrees), moves it to
    /// its placement.</summary>
    [HarmonyPatch(typeof(ContainerCollectionView.SlotView), nameof(ContainerCollectionView.SlotView.InsertItem))]
    internal static class BayonetInsertPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ContainerCollectionView.SlotView __instance)
        {
            Transform bone = __instance.Bone;
            if (bone != null && bone.name == Slots.Bayonet)
            {
                Placement.OnItemInserted(bone);
            }
        }
    }
}
