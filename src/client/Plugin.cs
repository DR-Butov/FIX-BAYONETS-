using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace FixBayonets
{
    public static class Slots
    {
        public const string Bayonet = "mod_bayonet";
    }

    /// <summary>
    /// Read by the BepInEx Configuration Manager (F12) by name. IsAdvanced: shown only with "Advanced settings" ticked,
    /// for the tuning and debug settings.
    /// </summary>
    internal sealed class ConfigurationManagerAttributes
    {
        public bool? IsAdvanced;

        public static ConfigurationManagerAttributes Hidden => new ConfigurationManagerAttributes { IsAdvanced = true };
    }

    [BepInPlugin("fixbayonets.client", "Fix Bayonets", "0.7.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        internal static ConfigEntry<KeyboardShortcut> StabKey;
        internal static ConfigEntry<float> Cooldown;
        internal static ConfigEntry<float> Reach;
        internal static ConfigEntry<float> ThrustDistance;
        internal static ConfigEntry<float> ThrustTime;
        internal static ConfigEntry<bool> LogBones;
        internal static ConfigEntry<bool> UseClip;
        internal static ConfigEntry<float> ErgonomicsPenalty;

        /// <summary>stab_clip.json beside the DLL (tools/export_stab_clip.py), or null.</summary>
        private static StabClip _fileClip;

        /// <summary>The clip for the next stab.</summary>
        internal static StabClip PickClip() =>
            UseClip.Value && _fileClip != null ? _fileClip : StabClip.FromProcedural(ThrustDistance.Value, ThrustTime.Value);

        private void Awake()
        {
            Log = Logger;

            StabKey = Config.Bind("Stab", "Stab key", new KeyboardShortcut(KeyCode.Mouse4),
                "Stabs with the bayonet fixed to the rifle in hands. Mouse4 is the second side mouse button.");
            Cooldown = Config.Bind("Stab", "Cooldown", 0.8f,
                new ConfigDescription("Seconds between stabs.", new AcceptableValueRange<float>(0.2f, 3f)));
            Reach = Config.Bind("Stab", "Reach past the muzzle", 0.45f,
                new ConfigDescription("How far past the muzzle the stab hits, in metres.", new AcceptableValueRange<float>(0.1f, 1f)));
            ThrustDistance = Config.Bind("Stab", "Thrust distance", 0.25f,
                new ConfigDescription("How far the rifle moves forward, in metres (procedural thrust).", new AcceptableValueRange<float>(0f, 0.6f), ConfigurationManagerAttributes.Hidden));
            ThrustTime = Config.Bind("Stab", "Thrust time", 0.35f,
                new ConfigDescription("Seconds from the start of the thrust back to rest (procedural thrust).", new AcceptableValueRange<float>(0.15f, 1f), ConfigurationManagerAttributes.Hidden));
            LogBones = Config.Bind("Debug", "Log bones", false, new ConfigDescription("Logs each bayonet bone made on a rifle and where it hangs.", null, ConfigurationManagerAttributes.Hidden));
            ErgonomicsPenalty = Config.Bind("Bayonet", "Ergonomics with a bayonet", -10f,
                new ConfigDescription("Added to the rifle's ergonomics while a bayonet is fixed. A change reaches the rifle in hands at its next swap or modification.", new AcceptableValueRange<float>(-30f, 0f)));
            UseClip = Config.Bind("Stab", "Use Blender clip", true,
                new ConfigDescription("Plays stab_clip.json (the animation made in Blender). Off, or without the file, the procedural thrust plays (Thrust distance, Thrust time).", null, ConfigurationManagerAttributes.Hidden));

            string clipPath = Path.Combine(Path.GetDirectoryName(Info.Location), "stab_clip.json");
            if (File.Exists(clipPath))
            {
                _fileClip = StabClip.Parse(File.ReadAllText(clipPath));
                Log.LogInfo(_fileClip != null
                    ? $"[Fix Bayonets] stab clip: {_fileClip.Duration:0.###} s, hit at {_fileClip.HitTime:0.###} s, arms {(_fileClip.HasTrack(StabClip.LeftUpperarm) ? "yes" : "no")}"
                    : $"[Fix Bayonets] cannot read {clipPath}: the procedural thrust plays");
            }

            Placement.Init(Config, Path.Combine(Path.GetDirectoryName(Info.Location), "offsets.json"));
            SlotIcon.Register(Path.Combine(Path.GetDirectoryName(Info.Location), "slot_bayonet.png"));

            var harmony = new Harmony("fixbayonets.client");
            // One by one: a patch whose target is missing or ambiguous logs and leaves the others working.
            foreach (System.Type patch in new[] { typeof(BayonetBonePatch), typeof(BayonetInsertPatch), typeof(BayonetColorPatch), typeof(BuildEditorPatches), typeof(ErgonomicsPatch), typeof(InsurancePatches), typeof(ThrustPatch), typeof(QuestPatches) })
            {
                try
                {
                    harmony.PatchAll(patch);
                }
                catch (System.Exception e)
                {
                    Log.LogError($"[Fix Bayonets] {patch.Name} not applied: {e.Message}");
                }
            }

            gameObject.AddComponent<BayonetStab>();
            Log.LogInfo("[Fix Bayonets] loaded");
        }
    }
}
