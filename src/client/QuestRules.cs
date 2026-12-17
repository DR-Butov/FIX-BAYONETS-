using System.Collections.Generic;
using System.Linq;

namespace FixBayonets
{
    /// <summary>
    /// The rules the Jaeger bayonet quests (server: config/quests.json, written by tools/make_quests.py) need beyond the
    /// game's own checks. Condition ids are shared with the server's quests.
    /// </summary>
    public static class QuestRules
    {
        /// <summary>Quest 1: hand over a TOZ SKS or OP-SKS with the needle bayonet fixed.</summary>
        public const string HandoverCondition = "666978626179710000011000";

        /// <summary>Quests 2-5: kills that count only by a bayonet fixed to a rifle, not by the same knife in hand.</summary>
        public static readonly HashSet<string> StabOnlyKills = new HashSet<string>
        {
            "666978626179710000021200", "666978626179710000031200", "666978626179710000041200", "666978626179710000051200"
        };

        public static bool KillCounts(string conditionId, bool byFixedBayonet) =>
            byFixedBayonet || !StabOnlyKills.Contains(conditionId);

        /// <summary>
        /// A weapon the handover takes: one of the targets (the game takes the first only), found in raid, and carrying
        /// each required item found in raid too. fitted: template and found-in-raid flag of each item in its slots, at any
        /// depth.
        /// </summary>
        public static bool HandoverAccepts(string weaponTemplate, bool weaponFoundInRaid, IEnumerable<string> targets,
            IEnumerable<KeyValuePair<string, bool>> fitted, IEnumerable<string> required)
        {
            if (!weaponFoundInRaid || targets == null || !targets.Contains(weaponTemplate))
            {
                return false;
            }
            List<KeyValuePair<string, bool>> parts = fitted?.ToList() ?? new List<KeyValuePair<string, bool>>();
            return (required ?? Enumerable.Empty<string>()).All(r => parts.Any(p => p.Key == r && p.Value));
        }
    }
}
