using System.Collections.Generic;

namespace FixBayonets
{
    /// <summary>Which knives in the stash go into which bayonet slots of an assembled rifle. No game types: tested alone.</summary>
    public static class BayonetFit
    {
        /// <param name="build">The build's bayonet slots: (host template, bayonet template).</param>
        /// <param name="body">The assembled rifle's bayonet slots: (host template, template in it or null).</param>
        /// <param name="stash">Templates of the knives the stash offers.</param>
        /// <returns>(stash index, body slot index) per knife to move.</returns>
        public static List<(int stash, int slot)> Plan(IReadOnlyList<(string host, string bayonet)> build,
            IReadOnlyList<(string host, string contained)> body, IReadOnlyList<string> stash)
        {
            var moves = new List<(int, int)>();
            var usedKnives = new HashSet<int>();
            var usedSlots = new HashSet<int>();
            foreach ((string host, string bayonet) in build)
            {
                // The body's slot on the same host; one already holding something is left as it is.
                int slot = -1;
                for (int i = 0; i < body.Count; i++)
                {
                    if (!usedSlots.Contains(i) && body[i].host == host)
                    {
                        slot = i;
                        break;
                    }
                }
                if (slot < 0 || body[slot].contained != null)
                {
                    continue;
                }
                int knife = -1;
                for (int i = 0; i < stash.Count; i++)
                {
                    if (!usedKnives.Contains(i) && stash[i] == bayonet)
                    {
                        knife = i;
                        break;
                    }
                }
                if (knife < 0)
                {
                    continue;
                }
                usedSlots.Add(slot);
                usedKnives.Add(knife);
                moves.Add((knife, slot));
            }
            return moves;
        }
    }
}
