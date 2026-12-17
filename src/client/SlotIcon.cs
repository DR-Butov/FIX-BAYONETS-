using System.IO;
using EFT.Utilities;
using UnityEngine;

namespace FixBayonets
{
    /// <summary>
    /// The empty bayonet slot's picture. The game takes a slot's picture from ResourcesCache.Pop&lt;Sprite&gt;("Slots/" +
    /// slot name), which loads from its Resources and keeps the result in ResourcesCache._storage; there is none for
    /// mod_bayonet (the game logs "Icon ... is null"). This puts slot_bayonet.png (tools/make_slot_icon.py) in that cache
    /// under the slot's key, made like the game's own slot sprites: 100 pixels a unit, centred, point filtering.
    /// </summary>
    internal static class SlotIcon
    {
        private static Sprite _sprite;

        /// <summary>Never throws: the picture is optional, a failure here must not stop the plugin's Awake.</summary>
        public static void Register(string path)
        {
            try
            {
                Load(path);
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning($"[Fix Bayonets] cannot load {path}: {e.Message}. The bayonet slot has no picture");
            }
        }

        private static void Load(string path)
        {
            if (!File.Exists(path))
            {
                Plugin.Log.LogWarning($"[Fix Bayonets] {path} missing: the bayonet slot has no picture");
                return;
            }
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "mod_bayonet"
            };
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                Plugin.Log.LogWarning($"[Fix Bayonets] cannot read {path}: the bayonet slot has no picture");
                return;
            }
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "mod_bayonet";
            // Made at run time, so not owned by any scene: kept through Resources.UnloadUnusedAssets.
            texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            _sprite = sprite;
            ResourcesCache._storage["Slots/" + Slots.Bayonet] = sprite;
        }
    }
}
