using System;
using System.Collections.Generic;

namespace FixBayonets
{
    /// <summary>The thrust's forward offset over time. The hit is checked at the peak, 40% into the thrust.</summary>
    public static class ThrustCurve
    {
        public const float PeakAt = 0.4f;

        /// <summary>Eases out to <paramref name="distance"/> at the peak, then eases back in to 0.</summary>
        public static float Offset(float t, float total, float distance)
        {
            if (t <= 0f || t >= total || total <= 0f)
            {
                return 0f;
            }
            float peak = total * PeakAt;
            if (t < peak)
            {
                float u = t / peak;
                return distance * (1f - (1f - u) * (1f - u)); // ease out: fast lunge
            }
            float v = (t - peak) / (total - peak);
            return distance * (1f - v * v * (3f - 2f * v)); // smooth step back
        }

        /// <summary>True on the one frame whose step crosses the peak.</summary>
        public static bool IsHitFrame(float prevT, float t, float total)
        {
            float peak = total * PeakAt;
            return prevT < peak && t >= peak;
        }
    }

    /// <summary>The stab's damage, as the game's knife computes it (BaseKnifeController.ProcessHit).</summary>
    public static class StabDamage
    {
        public static float Compute(int stabDamage, float strengthBuff, bool exhausted, float exhaustedMultiplier)
        {
            int damage = exhausted ? (int)(stabDamage * exhaustedMultiplier) : stabDamage;
            return damage * (1f + strengthBuff);
        }
    }

    /// <summary>Whether a stab may start now.</summary>
    public static class StabGate
    {
        public static bool CanStab(bool hasBayonetInHands, bool cursorVisible, bool sprinting, bool reloading,
            bool changingWeapon, bool cannotInterrupt, bool stationary, float sinceLast, float cooldown)
        {
            return hasBayonetInHands && !cursorVisible && !sprinting && !reloading && !changingWeapon
                   && !cannotInterrupt && !stationary && sinceLast >= cooldown;
        }
    }

    /// <summary>Hand stamina, as the game's knife spends it: the stab's own cost on every stab, more on a solid surface.</summary>
    public static class StabStamina
    {
        /// <summary>The extra cost of a hit: the game's knife spends DeflectionConsumption only on the HighPolyCollider layer.</summary>
        public static float OnHit(bool hitDeflectLayer, float deflectionConsumption) => hitDeflectLayer ? deflectionConsumption : 0f;
    }

    /// <summary>The rifle's ergonomics with a bayonet fixed (Weapon.ErgonomicsDelta: the mods' sum over max(1, base)).</summary>
    public static class BayonetErgonomics
    {
        public static float Delta(float delta, float baseErgonomics, float penalty) =>
            delta + penalty / System.Math.Max(1f, baseErgonomics);
    }

    /// <summary>Picks what the stab hits among sphere cast hits sorted by distance.</summary>
    public static class HitFilter
    {
        /// <param name="hits">Per hit: the profile id of the player it belongs to (null for the world), and whether it has a ballistic collider.</param>
        public static int FirstValid(IReadOnlyList<(string ownerProfileId, bool hasBallistic)> hits, string selfProfileId)
        {
            for (int i = 0; i < hits.Count; i++)
            {
                (string owner, bool ballistic) = hits[i];
                if (ballistic && !string.Equals(owner, selfProfileId, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
