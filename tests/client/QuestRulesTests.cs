using System.Collections.Generic;
using FixBayonets;
using Xunit;

namespace FixBayonets.Tests
{
    public class QuestRulesTests
    {
        private const string Toz = "574d967124597745970e7c94";
        private const string Op = "587e02ff24597743df3deaeb";
        private const string Bayonet = "6669786261796f6e6574736b";
        private static readonly string[] Targets = { Toz, Op };
        private static readonly string[] Required = { Bayonet };

        private static KeyValuePair<string, bool> Part(string tpl, bool fir) => new KeyValuePair<string, bool>(tpl, fir);

        [Fact]
        public void EitherSksWithFoundBayonet()
        {
            Assert.True(QuestRules.HandoverAccepts(Toz, true, Targets, new[] { Part("x", false), Part(Bayonet, true) }, Required));
            Assert.True(QuestRules.HandoverAccepts(Op, true, Targets, new[] { Part(Bayonet, true) }, Required));
        }

        [Fact]
        public void RefusesBoughtRifleOrBayonetOrNone()
        {
            Assert.False(QuestRules.HandoverAccepts(Toz, false, Targets, new[] { Part(Bayonet, true) }, Required));
            Assert.False(QuestRules.HandoverAccepts(Toz, true, Targets, new[] { Part(Bayonet, false) }, Required));
            Assert.False(QuestRules.HandoverAccepts(Toz, true, Targets, new[] { Part("x", true) }, Required));
        }

        [Fact]
        public void RefusesOtherRifles()
        {
            Assert.False(QuestRules.HandoverAccepts("5ac4cd105acfc40016339859", true, Targets, new[] { Part(Bayonet, true) }, Required));
        }

        [Fact]
        public void BayonetQuestKillsNeedAFixedBayonet()
        {
            foreach (string id in QuestRules.StabOnlyKills)
            {
                Assert.True(QuestRules.KillCounts(id, true));
                Assert.False(QuestRules.KillCounts(id, false));
            }
            Assert.Equal(4, QuestRules.StabOnlyKills.Count);
        }

        [Fact]
        public void OtherQuestsUntouched()
        {
            Assert.True(QuestRules.KillCounts("5d25feb086f77444001e2e4e", false));
            Assert.True(QuestRules.KillCounts(QuestRules.HandoverCondition, false));
        }
    }
}
