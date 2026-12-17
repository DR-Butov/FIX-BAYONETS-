using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using UnityEngine;

namespace FixBayonets
{
    /// <summary>
    /// The bayonet's placement per host: offsets.json, the live bones made on rifles, and the F12 sliders that move
    /// them for the host of the rifle in hands.
    /// </summary>
    internal static class Placement
    {
        private static string _path;
        private static BayonetOffsets _offsets;
        private static readonly List<(Transform bone, string host)> Bones = new List<(Transform, string)>();
        private static readonly HashSet<string> MissingLogged = new HashSet<string>();

        private static ConfigEntry<float> _px, _py, _pz, _rx, _ry, _rz;
        private static ConfigEntry<bool> _save;
        private static bool _loading;
        /// <summary>Unsaved slider changes, and when the last one was made: saved a second after the sliders stop.</summary>
        private static bool _dirty;
        private static float _changedAt;
        private const float SaveDelay = 1f;

        /// <summary>The host whose placement the sliders move: the rifle in hands in a raid, else the last host built
        /// (the rifle in the modding screen or the inspect window), or null.</summary>
        public static string CurrentHost { get; private set; }

        private static string _handsHost;
        private static string _lastBuiltHost;

        public static void Init(ConfigFile config, string path)
        {
            _path = path;
            _offsets = BayonetOffsets.Parse(File.Exists(path) ? File.ReadAllText(path) : "");

            const string section = "Placement (rifle in hands)";
            _px = Slider(config, section, "Position X", 0.5f);
            _py = Slider(config, section, "Position Y", 0.5f);
            _pz = Slider(config, section, "Position Z", 0.5f);
            _rx = Slider(config, section, "Rotation X", 180f);
            _ry = Slider(config, section, "Rotation Y", 180f);
            _rz = Slider(config, section, "Rotation Z", 180f);
            _save = config.Bind(section, "Save placement", false, new ConfigDescription(
                "Writes the placement into offsets.json now. Not needed: it is also saved by itself a second after a slider stops.",
                null, ConfigurationManagerAttributes.Hidden));
            _save.SettingChanged += (s, e) =>
            {
                if (!_save.Value)
                {
                    return;
                }
                Save();
                _save.Value = false;
            };
        }

        private static ConfigEntry<float> Slider(ConfigFile config, string section, string key, float range)
        {
            ConfigEntry<float> entry = config.Bind(section, key, 0f, new ConfigDescription(
                "Moves the bayonet on the rifle in hands (metres or degrees, local to its anchor). Not kept until saved.",
                new AcceptableValueRange<float>(-range, range), ConfigurationManagerAttributes.Hidden));
            entry.SettingChanged += (s, e) => OnSlider();
            return entry;
        }

        public static Offset Get(string host)
        {
            Offset offset = _offsets.Get(host, out bool found);
            if (!found && MissingLogged.Add(host))
            {
                Plugin.Log.LogInfo($"[Fix Bayonets] no placement for host {host} in offsets.json: the bayonet sits at its anchor");
            }
            return offset;
        }

        /// <summary>
        /// Remembers a bone made on a rifle. The bone stays at its anchor (the muzzle point or the model's root), so the
        /// modding screen's line points at the mount; the knife's model under it gets the placement instead.
        /// </summary>
        public static void Register(Transform bone, string host)
        {
            Bones.RemoveAll(b => b.bone == null || b.bone == bone);
            Bones.Add((bone, host));
            bone.localPosition = Vector3.zero;
            bone.localRotation = Quaternion.identity;
            Apply(bone, Get(host));
            _lastBuiltHost = host;
            Refresh();
        }

        /// <summary>Called every frame with the host of the bayonet on the rifle in hands (null outside a raid or
        /// without one).</summary>
        public static void SetHandsHost(string host)
        {
            _handsHost = host;
            Refresh();
        }

        /// <summary>The sliders show the current host's placement whenever that host changes.</summary>
        private static void Refresh()
        {
            string host = _handsHost ?? _lastBuiltHost;
            if (host == CurrentHost)
            {
                return;
            }
            CurrentHost = host;
            if (host == null)
            {
                return;
            }
            Offset o = Get(host);
            _loading = true;
            try
            {
                _px.Value = o.Px; _py.Value = o.Py; _pz.Value = o.Pz;
                _rx.Value = o.Rx; _ry.Value = o.Ry; _rz.Value = o.Rz;
            }
            finally
            {
                _loading = false;
            }
        }

        private static void OnSlider()
        {
            if (_loading || CurrentHost == null)
            {
                return;
            }
            var o = new Offset(_px.Value, _py.Value, _pz.Value, _rx.Value, _ry.Value, _rz.Value);
            _offsets.Set(CurrentHost, o);
            _dirty = true;
            _changedAt = Time.realtimeSinceStartup;
            foreach ((Transform bone, string host) in Bones)
            {
                if (bone != null && host == CurrentHost)
                {
                    Apply(bone, o);
                }
            }
        }

        /// <summary>The game puts an item's model under its slot bone turned Euler(90, 0, 0) (SlotView.InsertItem).</summary>
        public static readonly Quaternion SlotTurn = Quaternion.Euler(90f, 0f, 0f);

        /// <summary>Places the knife's model under a bayonet bone: the offset, then the game's own slot turn. Same result
        /// as the offset on the bone itself, so offsets.json keeps its meaning.</summary>
        private static void Apply(Transform bone, Offset o)
        {
            BayonetPin pin = bone.GetComponent<BayonetPin>() ?? bone.gameObject.AddComponent<BayonetPin>();
            pin.Placement = o;
            for (int i = 0; i < bone.childCount; i++)
            {
                Transform view = bone.GetChild(i);
                view.localPosition = new Vector3(o.Px, o.Py, o.Pz);
                view.localRotation = Quaternion.Euler(o.Rx, o.Ry, o.Rz) * SlotTurn;
            }
        }

        /// <summary>A live bayonet bone under the given transform (the rifle in hands), or null.</summary>
        public static Transform FindBoneUnder(Transform root)
        {
            foreach ((Transform bone, string _) in Bones)
            {
                if (bone != null && root != null && bone.IsChildOf(root))
                {
                    return bone;
                }
            }
            return null;
        }

        /// <summary>Called when the game has put a model into a bayonet bone.</summary>
        public static void OnItemInserted(Transform bone)
        {
            foreach ((Transform b, string host) in Bones)
            {
                if (b == bone)
                {
                    Apply(bone, Get(host));
                    return;
                }
            }
        }

        /// <summary>Called every frame: saves a second after the last slider change, and when the game quits.</summary>
        public static void Tick(bool quitting = false)
        {
            if (_dirty && (quitting || Time.realtimeSinceStartup - _changedAt >= SaveDelay))
            {
                Save();
            }
        }

        private static void Save()
        {
            _dirty = false;
            try
            {
                File.WriteAllText(_path, _offsets.ToJson());
                Plugin.Log.LogInfo($"[Fix Bayonets] placement saved to {_path}");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"[Fix Bayonets] cannot save {_path}: {e.Message}");
            }
        }
    }
}
