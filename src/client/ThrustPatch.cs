using System.Collections.Generic;
using EFT.Animations;
using HarmonyLib;
using UnityEngine;

namespace FixBayonets
{
    /// <summary>
    /// Plays the stab clip on the first-person rig, right after the game has placed the rifle for the frame
    /// (ProceduralWeaponAnimation.ApplyComplexRotation / ApplySimpleRotation) and before the body takes the rig's upper
    /// arms and the hand IK runs (Player late update: SetShoulders, ShiftWeaponRoot, limb IK).
    /// Each track is a change in the rig's space (its root, the parent of Weapon_root, stands for the chest): the
    /// transform's pose there is left-multiplied by it. The gun's track moves WeaponRootAnim; each upper arm's turns the
    /// weapon rig's upper arm and its elbow's bend goal, so the IK bends the elbow the clip's way.
    /// If the game did not place a transform again since our last change (its local pose is still exactly ours), the
    /// change is taken off first, so changes never pile up frame after frame. Local, not world: the bend goals hang
    /// under the gun, which the game moves every frame, so their world pose changes even when nothing set them.
    /// </summary>
    [HarmonyPatch]
    internal static class ThrustPatch
    {
        private struct Written
        {
            public Vector3 LocalPosition, OriginalLocalPosition;
            public Quaternion LocalRotation, OriginalLocalRotation;
        }

        private static readonly Dictionary<Transform, Written> Changed = new Dictionary<Transform, Written>();
        private static Transform _rigRoot;
        private static readonly Dictionary<string, Transform> RigBones = new Dictionary<string, Transform>();

        /// <summary>Which track moves which rig transform (by name under the rig's root).</summary>
        private static readonly (string track, string bone)[] Targets =
        {
            (StabClip.LeftUpperarm, "Base HumanLUpperarm"),
            (StabClip.RightUpperarm, "Base HumanRUpperarm"),
            (StabClip.LeftUpperarm, "Bend_Goal_Left"),
            (StabClip.RightUpperarm, "Bend_Goal_Right"),
        };

        [HarmonyPatch(typeof(ProceduralWeaponAnimation), nameof(ProceduralWeaponAnimation.ApplyComplexRotation))]
        [HarmonyPrefix]
        private static void ComplexPrefix(ProceduralWeaponAnimation __instance) => Undo(__instance);

        [HarmonyPatch(typeof(ProceduralWeaponAnimation), nameof(ProceduralWeaponAnimation.ApplyComplexRotation))]
        [HarmonyPostfix]
        private static void ComplexPostfix(ProceduralWeaponAnimation __instance) => Play(__instance);

        [HarmonyPatch(typeof(ProceduralWeaponAnimation), nameof(ProceduralWeaponAnimation.ApplySimpleRotation))]
        [HarmonyPrefix]
        private static void SimplePrefix(ProceduralWeaponAnimation __instance) => Undo(__instance);

        [HarmonyPatch(typeof(ProceduralWeaponAnimation), nameof(ProceduralWeaponAnimation.ApplySimpleRotation))]
        [HarmonyPostfix]
        private static void SimplePostfix(ProceduralWeaponAnimation __instance) => Play(__instance);

        private static void Undo(ProceduralWeaponAnimation pwa)
        {
            if (pwa != BayonetStab.ActiveAnimation || Changed.Count == 0)
            {
                return;
            }
            foreach (KeyValuePair<Transform, Written> pair in Changed)
            {
                Transform t = pair.Key;
                Written w = pair.Value;
                if (t != null && (t.localPosition - w.LocalPosition).sqrMagnitude < 1e-12f && Quaternion.Angle(t.localRotation, w.LocalRotation) < 0.001f)
                {
                    t.localPosition = w.OriginalLocalPosition;
                    t.localRotation = w.OriginalLocalRotation;
                }
            }
            Changed.Clear();
        }

        private static void Play(ProceduralWeaponAnimation pwa)
        {
            if (pwa != BayonetStab.ActiveAnimation || pwa.HandsContainer == null)
            {
                return;
            }
            StabClip clip = BayonetStab.ActiveClip;
            float t = BayonetStab.ActiveTime;
            Transform gun = pwa.HandsContainer.WeaponRootAnim;
            Transform root = pwa.HandsContainer.WeaponRoot != null ? pwa.HandsContainer.WeaponRoot.parent : null;
            if (clip == null || t < 0f || gun == null || root == null)
            {
                return;
            }
            if (root != _rigRoot)
            {
                _rigRoot = root;
                RigBones.Clear();
                foreach ((string _, string bone) in Targets)
                {
                    RigBones[bone] = TransformTools.FindTransformRecursive(root, bone, ignoreCase: false);
                }
            }
            Apply(clip, StabClip.Gun, t, gun, root);
            foreach ((string track, string bone) in Targets)
            {
                if (!clip.ElbowGoalsFollowArms && bone.StartsWith("Bend_Goal"))
                {
                    continue;
                }
                if (RigBones.TryGetValue(bone, out Transform target) && target != null)
                {
                    Apply(clip, track, t, target, root);
                }
            }
        }

        private static void Apply(StabClip clip, string track, float t, Transform target, Transform root)
        {
            if (!clip.TrySample(track, t, out System.Numerics.Vector3 dp, out System.Numerics.Quaternion dq))
            {
                return;
            }
            var deltaPosition = new Vector3(dp.X, dp.Y, dp.Z);
            var deltaRotation = new Quaternion(dq.X, dq.Y, dq.Z, dq.W);
            Vector3 originalLocalPosition = target.localPosition;
            Quaternion originalLocalRotation = target.localRotation;
            Vector3 originalPosition = target.position;
            Quaternion originalRotation = target.rotation;
            // The pose in the rig's space, changed there, and back to the world.
            Vector3 local = root.InverseTransformPoint(originalPosition);
            Quaternion localRotation = Quaternion.Inverse(root.rotation) * originalRotation;
            Vector3 position = root.TransformPoint(deltaRotation * local + deltaPosition);
            Quaternion rotation = root.rotation * (deltaRotation * localRotation);
            target.SetPositionAndRotation(position, rotation);
            // A transform changed twice in a frame keeps its first original.
            Changed.TryGetValue(target, out Written earlier);
            bool again = Changed.ContainsKey(target);
            Changed[target] = new Written
            {
                LocalPosition = target.localPosition, LocalRotation = target.localRotation,
                OriginalLocalPosition = again ? earlier.OriginalLocalPosition : originalLocalPosition,
                OriginalLocalRotation = again ? earlier.OriginalLocalRotation : originalLocalRotation
            };
        }
    }
}
