using NUnit.Framework;

namespace SRPG.Tests
{
    // Project Context v1.4: 12.2 - 12.4.
    public class VeteranTests
    {
        private TestAssets assets;
        private VeteranConfig config;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            config = assets.Create<VeteranConfig>();
        }

        [TearDown]
        public void TearDown() => assets.DestroyAll();

        // 16.3 example: (10 + 50 x 0.2 + 20 x 0.5) x 1.5 = 45.
        [Test]
        public void BattleExp_DocumentExampleIs45()
        {
            Assert.AreEqual(45, VeteranFormulas.BattleExp(config, 50, 20, true));
        }

        [Test]
        public void BattleExp_DefeatWithNoDamageIsParticipationOnly()
        {
            Assert.AreEqual(10, VeteranFormulas.BattleExp(config, 0, 0, false));
        }

        // 12.3: rounded up to an integer. 10.2 -> 11; (10 + 0.6 + 0.5) x 1.5 = 16.65 -> 17.
        [TestCase(1, 0, false, 11)]
        [TestCase(3, 1, true, 17)]
        public void BattleExp_RoundsUp(int wounded, int casualties, bool victory, int expected)
        {
            Assert.AreEqual(expected, VeteranFormulas.BattleExp(config, wounded, casualties, victory));
        }

        // Exact results must not be pushed up by float noise: 10 + 25 x 0.2 = 15.
        [Test]
        public void BattleExp_ExactValueIsNotRoundedUp()
        {
            Assert.AreEqual(15, VeteranFormulas.BattleExp(config, 25, 0, false));
        }

        // 12.2: 0 / 100 / 300 / 700 / 1500 / 3000.
        [TestCase(0, 1)]
        [TestCase(99, 1)]
        [TestCase(100, 2)]
        [TestCase(299, 2)]
        [TestCase(300, 3)]
        [TestCase(700, 4)]
        [TestCase(1500, 5)]
        [TestCase(2999, 5)]
        [TestCase(3000, 6)]
        [TestCase(100000, 6)]
        public void LevelForExp_FollowsThresholds(int exp, int expectedLevel)
        {
            Assert.AreEqual(expectedLevel, config.GetLevelForExp(exp));
        }

        [Test]
        public void RankNames_MatchLevels()
        {
            Assert.AreEqual("Recruit", config.GetLevel(1).rankName);
            Assert.AreEqual("Veteran I", config.GetLevel(2).rankName);
            Assert.AreEqual("Legendary", config.GetLevel(6).rankName);
        }

        // 12.4: the demo Guard starts with 80 EXP, Level 1; +45 takes it to Level 2.
        [Test]
        public void UnitVeteran_DemoGuardLevelsUp()
        {
            UnitVeteran veteran = new UnitVeteran(config, 80);
            Assert.AreEqual(1, veteran.Level);

            int previousLevel = veteran.AddExp(45);

            Assert.AreEqual(1, previousLevel);
            Assert.AreEqual(2, veteran.Level);
            Assert.AreEqual(125, veteran.Exp);
            Assert.AreEqual("Veteran I", veteran.RankName);
        }

        [Test]
        public void UnitVeteran_NegativeExpIsIgnored()
        {
            UnitVeteran veteran = new UnitVeteran(config, -10);
            Assert.AreEqual(0, veteran.Exp);

            veteran.AddExp(-5);
            Assert.AreEqual(0, veteran.Exp);
        }

        [Test]
        public void UnitVeteran_RecordsInflictedLosses()
        {
            UnitVeteran veteran = new UnitVeteran(config, 0);

            veteran.RecordInflicted(28, 12);
            veteran.RecordInflicted(9, 4);

            Assert.AreEqual(37, veteran.WoundedInflicted);
            Assert.AreEqual(16, veteran.CasualtiesInflicted);
        }
    }
}
