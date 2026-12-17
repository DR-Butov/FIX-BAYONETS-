using UnityEngine;

namespace FixBayonets
{
    /// <summary>
    /// Keeps the bayonet's blade where its placement puts it. When the rifle is built for the player's hands, the game
    /// starts the knife model's own animator (WeaponPrefab.Init with a player), which poses the blade as if held in a
    /// hand, away from the rifle. After animation, every frame, this puts the blade's node (bone_mele) back where it sits
    /// in the knife model's rest pose under the placement. In menus nothing animates and this changes nothing.
    /// </summary>
    internal class BayonetPin : MonoBehaviour
    {
        private const string BladeNode = "bone_mele";

        /// <summary>bone_mele in the knife model's root, at rest: the same for the 6Kh5 and the ER Fulcrum
        /// (tools/rest_pose.py on their bundles).</summary>
        private static readonly Vector3 RestPosition = new Vector3(0.20872f, -0.08481f, 0.37484f);
        private static readonly Quaternion RestRotation = new Quaternion(-0.71374f, -0.19983f, 0.05439f, 0.66909f);

        private Transform _view;
        private Transform _blade;

        public Offset Placement;

        private void LateUpdate()
        {
            if (transform.childCount == 0)
            {
                _view = null;
                _blade = null;
                return;
            }
            Transform view = transform.GetChild(0);
            if (view != _view)
            {
                _view = view;
                _blade = TransformTools.FindTransformRecursive(view, BladeNode, ignoreCase: false);
            }
            if (_blade == null)
            {
                return;
            }
            // The model's root under the bone: the placement, then the game's slot turn; the blade under that at rest.
            Quaternion viewRotation = Quaternion.Euler(Placement.Rx, Placement.Ry, Placement.Rz) * FixBayonets.Placement.SlotTurn;
            Vector3 viewPosition = new Vector3(Placement.Px, Placement.Py, Placement.Pz);
            Vector3 local = viewPosition + viewRotation * RestPosition;
            _blade.SetPositionAndRotation(transform.TransformPoint(local), transform.rotation * (viewRotation * RestRotation));
        }
    }
}
