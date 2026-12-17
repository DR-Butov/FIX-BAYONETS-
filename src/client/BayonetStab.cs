using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using UnityEngine;

namespace FixBayonets
{
    /// <summary>
    /// The stab: on the stab key, with a bayonet fixed to the rifle in hands, the rifle thrusts forward and at the
    /// thrust's furthest point everything in front of the muzzle within reach is checked once, as the game's knife does.
    /// </summary>
    internal class BayonetStab : MonoBehaviour
    {
        /// <summary>The clip of the stab playing now, and its time; null and -1 between stabs. For <see cref="ThrustPatch"/>.</summary>
        public static StabClip ActiveClip { get; private set; }
        public static float ActiveTime => ActiveClip != null ? _thrustT : -1f;

        /// <summary>The main player's procedural animation, the only one <see cref="ThrustPatch"/> moves.</summary>
        public static EFT.Animations.ProceduralWeaponAnimation ActiveAnimation { get; private set; }

        /// <summary>The layers the game's knife hits (BaseKnifeController setup).</summary>
        private static int _hitMask;
        /// <summary>Solid surfaces: a hit there costs the knife's DeflectionConsumption.</summary>
        private static int _deflectLayer;
        private const float SphereRadius = 0.15f;

        private float _sinceLast = 999f;
        private static float _thrustT = -1f;
        private Item _bayonet;
        private Player _player;
        private readonly List<(string, bool)> _hitOwners = new List<(string, bool)>();

        private void Awake()
        {
            _hitMask = LayerMask.GetMask("HitCollider", "HighPolyCollider", "TransparentCollider", "Water");
            _deflectLayer = LayerMask.NameToLayer("HighPolyCollider");
        }

        private void OnApplicationQuit() => Placement.Tick(quitting: true);

        private void Update()
        {
            Placement.Tick();
            _sinceLast += Time.deltaTime;
            Player player = Singleton<GameWorld>.Instance?.MainPlayer;
            if (player != _player)
            {
                StopThrust();
                _player = player;
            }
            if (player == null)
            {
                ActiveAnimation = null;
                Placement.SetHandsHost(null);
                return;
            }
            ActiveAnimation = player.ProceduralWeaponAnimation;

            var firearm = player.HandsController as Player.FirearmController;
            Slot bayonetSlot = firearm?.Weapon?.AllSlots.FirstOrDefault(s => s.ID == Slots.Bayonet && s.ContainedItem != null);
            Placement.SetHandsHost(bayonetSlot?.ParentItem?.StringTemplateId);

            if (_thrustT >= 0f)
            {
                Advance(player, firearm);
                return;
            }

            if (bayonetSlot == null || !StabKeyDown())
            {
                return;
            }
            bool canStab = StabGate.CanStab(
                hasBayonetInHands: true,
                cursorVisible: Cursor.visible,
                sprinting: player.MovementContext.IsSprintEnabled,
                reloading: firearm != null && firearm.IsInReloadOperation(),
                changingWeapon: player.InventoryController.IsChangingWeapon,
                cannotInterrupt: player.HandsController.InCanNotBeInterruptedOperation(),
                stationary: player.MovementContext.IsStationaryWeaponInHands,
                sinceLast: _sinceLast,
                cooldown: Plugin.Cooldown.Value);
            if (!canStab)
            {
                return;
            }
            _bayonet = bayonetSlot.ContainedItem;
            KnifeComponent knife = _bayonet.GetItemComponent<KnifeComponent>();
            if (knife != null)
            {
                // The game's knife spends this on every stab, hit or miss (its OnFire).
                player.Physical.ConsumeAsMelee(knife.Template.SecondaryConsumption);
            }
            firearm.SetAim(false);
            _sinceLast = 0f;
            ActiveClip = Plugin.PickClip();
            _thrustT = 0f;
            PlaySwing(player);
        }

        private void Advance(Player player, Player.FirearmController firearm)
        {
            StabClip clip = ActiveClip;
            float prev = _thrustT;
            _thrustT += Time.deltaTime;
            if (prev < clip.HitTime && _thrustT >= clip.HitTime && firearm != null && _bayonet != null)
            {
                Hit(player, firearm);
            }
            if (_thrustT > clip.Duration)
            {
                StopThrust();
            }
        }

        /// <summary>
        /// The key's own press, with its modifiers held. Not KeyboardShortcut.IsDown, which fails while any other
        /// modifier (Shift, Ctrl, Alt) is held, and those are held while moving.
        /// </summary>
        private static bool StabKeyDown()
        {
            KeyboardShortcut key = Plugin.StabKey.Value;
            return key.MainKey != KeyCode.None && Input.GetKeyDown(key.MainKey) && key.Modifiers.All(Input.GetKey);
        }

        /// <summary>The knife's own swing (its model's sound player, "SndSwing"), heard as the player's own action.</summary>
        private static void PlaySwing(Player player)
        {
            try
            {
                Transform root = player.ProceduralWeaponAnimation?.HandsContainer?.WeaponRoot;
                Transform bone = Placement.FindBoneUnder(root != null ? root.parent : null);
                BaseSoundPlayer sounds = bone != null ? bone.GetComponentInChildren<BaseSoundPlayer>(true) : null;
                BaseSoundPlayer.SoundElement swing = sounds?.AdditionalSounds.Find(s => s.EventName == "SndSwing");
                AudioClip clip = swing?.RandomSoundClip;
                if (clip != null)
                {
                    Singleton<BetterAudio>.Instance.PlayNonspatial(clip, BetterAudio.AudioSourceGroupType.Weaponry, 0f, swing.Volume);
                }
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning($"[Fix Bayonets] no swing sound: {e.Message}");
            }
        }

        private void StopThrust()
        {
            _thrustT = -1f;
            ActiveClip = null;
            _bayonet = null;
        }

        private void Hit(Player player, Player.FirearmController firearm)
        {
            KnifeComponent knife = _bayonet.GetItemComponent<KnifeComponent>();
            if (knife == null)
            {
                Plugin.Log.LogWarning($"[Fix Bayonets] {_bayonet.StringTemplateId} in the bayonet slot is not a knife: no stab");
                return;
            }
            Vector3 origin = firearm.CurrentFireport.position;
            Vector3 direction = player.LookDirection;
            RaycastHit[] hits = Physics.SphereCastAll(origin, SphereRadius, direction, Plugin.Reach.Value, _hitMask,
                QueryTriggerInteraction.Collide); // as the game's knife casts
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            _hitOwners.Clear();
            foreach (RaycastHit h in hits)
            {
                BallisticCollider ballistic = h.collider.GetComponent<BallisticCollider>();
                string owner = (ballistic as BodyPartCollider)?.Player?.ProfileId;
                _hitOwners.Add((owner, ballistic != null));
            }
            int index = HitFilter.FirstValid(_hitOwners, player.ProfileId);
            if (index < 0)
            {
                Plugin.Log.LogInfo("[Fix Bayonets] stab: miss");
                return;
            }
            RaycastHit hit = hits[index];
            BallisticCollider target = hit.collider.GetComponent<BallisticCollider>();
            // SphereCastAll gives a zero point for colliders it starts inside; the game's knife uses the collider's position then.
            Vector3 point = hit.point.sqrMagnitude < 0.1f ? hit.collider.transform.position : hit.point;

            float damage = StabDamage.Compute(
                knife.Template.KnifeHitStabDam,
                (float)player.Skills.StrengthBuffMeleePowerInc,
                player.Physical.HandsStamina.Exhausted,
                Singleton<GlobalConfiguration>.Instance.Stamina.ExhaustedMeleeDamageMultiplier);
            var info = new DamageInfo
            {
                DamageType = EDamageType.Melee,
                Damage = damage,
                PenetrationPower = knife.Template.StabPenetration,
                ArmorDamage = 1f,
                Direction = direction,
                HitCollider = hit.collider,
                HitPoint = point,
                Player = Singleton<GameWorld>.Instance.GetEverExistedBridgeByProfileID(player.ProfileId),
                HittedBallisticCollider = target,
                HitNormal = hit.normal,
                Weapon = _bayonet,
                IsForwardHit = true,
                StaminaBurnRate = knife.Template.StaminaBurnRate
            };
            Singleton<GameWorld>.Instance.HackShot(info);
            float extra = StabStamina.OnHit(hit.collider.gameObject.layer == _deflectLayer, knife.Template.DeflectionConsumption);
            if (extra > 0f)
            {
                player.Physical.ConsumeAsMelee(extra);
            }

            if (target is BodyPartCollider)
            {
                // As the game's knife does on a body: melee practice for Strength.
                player.ExecuteSkill(() => player.Skills.FistfightAction.Complete());
            }

            string what = (target as BodyPartCollider)?.Player?.ProfileId ?? hit.collider.name;
            Plugin.Log.LogInfo($"[Fix Bayonets] stab: hit {what} ({hit.collider.name}) for {damage:0.#}");
        }
    }
}
