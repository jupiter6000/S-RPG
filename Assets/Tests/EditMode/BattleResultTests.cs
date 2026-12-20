using NUnit.Framework;

namespace SRPG.Tests
{
    // Phase 1.5 M4: Battle Result & Veteran presentation (section 7).
    public class BattleResultTests
    {
        // 7.3.2: status comes from runtime outcomes, not from Healthy.
        [TestCase(false, false, UnitFinalStatus.Survived)]
        [TestCase(false, true, UnitFinalStatus.Routed)]
        [TestCase(true, false, UnitFinalStatus.Eliminated)]
        [TestCase(true, true, UnitFinalStatus.Eliminated)]
        public void FinalStatus(bool eliminated, bool routed, UnitFinalStatus expected)
        {
            Assert.AreEqual(expected, BattleResultFormulas.GetFinalStatus(eliminated, routed));
        }

        // 7.2 table.
        [TestCase(1, "")]
        [TestCase(2, "I")]
        [TestCase(3, "II")]
        [TestCase(4, "III")]
        [TestCase(5, "IV")]
        [TestCase(6, "V")]
        public void RankNumeral(int level, string expected)
        {
            Assert.AreEqual(expected, BattleResultFormulas.RankNumeral(level));
        }

        [TestCase(1, BattleResultFormulas.RankTier.None)]
        [TestCase(2, BattleResultFormulas.RankTier.Bronze)]
        [TestCase(3, BattleResultFormulas.RankTier.Bronze)]
        [TestCase(4, BattleResultFormulas.RankTier.Silver)]
        [TestCase(5, BattleResultFormulas.RankTier.Silver)]
        [TestCase(6, BattleResultFormulas.RankTier.Gold)]
        public void RankTier(int level, BattleResultFormulas.RankTier expected)
        {
            Assert.AreEqual(expected, BattleResultFormulas.GetRankTier(level));
        }

        // 7.3.2 example.
        [Test]
        public void KillDeath_Format()
        {
            Assert.AreEqual("K: 30 / D: 20", BattleResultFormulas.FormatKillDeath(30, 20));
        }

        // 7.3.3 example: "Archer | Lv1 | 60/100 EXP (+30 EXP)".
        [Test]
        public void Progress_Format()
        {
            Assert.AreEqual("Archer | Lv1 | 60/100 EXP (+30 EXP)",
                BattleResultFormulas.FormatProgress("Archer", 1, 60, 100, 30));
        }

        [Test]
        public void Progress_MaxLevel()
        {
            Assert.AreEqual("Guard | Lv6 | 3200 EXP (MAX) (+45 EXP)",
                BattleResultFormulas.FormatProgress("Guard", 6, 3200, 0, 45));
        }

        // 7.3.3 example: "Guard Lv1 → Lv2 | LEVEL UP! | +10 Morale" (bonus text from VeteranConfig).
        [Test]
        public void LevelUp_Format()
        {
            Assert.AreEqual("Guard Lv1 → Lv2 | LEVEL UP! | Morale +10",
                BattleResultFormulas.FormatLevelUp("Guard", 1, 2, "Morale +10"));
            Assert.AreEqual("Guard Lv2 → Lv4 | LEVEL UP!",
                BattleResultFormulas.FormatLevelUp("Guard", 2, 4, ""));
        }
    }
}
