using NUnit.Framework;
using UnityEngine;

namespace SRPG.Tests
{
    // Project Context v1.4: 5 (damage), 6 (Wounded / Casualty), 7 (attack speed), 8.3 (facing).
    public class CombatFormulasTests
    {
        private const float Tolerance = 0.001f;

        private TestAssets assets;
        private BattleBalanceConfig config;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            config = assets.Create<BattleBalanceConfig>();
        }

        [TearDown]
        public void TearDown() => assets.DestroyAll();

        // 7.1 table: SPD 0 = 5.0 s, 50 = 3.33 s, 100 = 2.5 s.
        [TestCase(0f, 5f)]
        [TestCase(50f, 3.3333f)]
        [TestCase(100f, 2.5f)]
        public void AttackInterval_MatchesTable(float speed, float expectedSeconds)
        {
            Assert.AreEqual(expectedSeconds, CombatFormulas.AttackInterval(speed, config), Tolerance);
        }

        [Test]
        public void AttackInterval_IsAlwaysPositive()
        {
            Assert.Greater(CombatFormulas.AttackInterval(-50f, config), 0f);
            Assert.Greater(CombatFormulas.AttackInterval(100000f, config), 0f);
        }

        // 5.1 table: 100% -> 100%, 75% -> 84%, 50% -> 66%, 25% -> 43%, 10% -> 25%.
        [TestCase(200, 1.0f)]
        [TestCase(150, 0.8415f)]
        [TestCase(100, 0.6598f)]
        [TestCase(50, 0.4353f)]
        [TestCase(20, 0.2512f)]
        public void EffectiveAttack_ScalesWithHealthyRatio(int healthy, float expectedRatio)
        {
            float effective = CombatFormulas.EffectiveAttack(100f, healthy, 200, config.HpScalingExponent);
            Assert.AreEqual(100f * expectedRatio, effective, 0.01f);
        }

        [Test]
        public void EffectiveAttack_IsZeroWithNoHealthySoldiers()
        {
            Assert.AreEqual(0f, CombatFormulas.EffectiveAttack(25f, 0, 200, 0.6f));
        }

        [Test]
        public void EffectiveDefense_NeverBelowZero()
        {
            Assert.AreEqual(50f, CombatFormulas.EffectiveDefense(50f, 0f));
            Assert.AreEqual(0f, CombatFormulas.EffectiveDefense(10f, 30f));
        }

        // Guard (ATK 25, full HP) hits a Guard (DEF 50) from the front (x0.75):
        // 25 x 1 x 0.75 x 100 / 150 = 12.5 -> rounded half-up to 13.
        [Test]
        public void Damage_GuardHitsGuardFromFront_Is13()
        {
            float raw = CombatFormulas.RawDamage(25f, 1f, 0.75f, 50f, config.DefenseScale);
            Assert.AreEqual(12.5f, raw, Tolerance);
            Assert.AreEqual(13, CombatFormulas.RoundDamage(raw, config.MinimumDamage));
        }

        [Test]
        public void RawDamage_IsNeverNegative()
        {
            Assert.AreEqual(0f, CombatFormulas.RawDamage(25f, -1f, 1f, 0f, 100f));
            Assert.AreEqual(0f, CombatFormulas.RawDamage(25f, 1f, -1f, 0f, 100f));
        }

        // 6.2 step 1: half-up rounding, then minimum damage 1.
        [TestCase(12.5f, 13)]
        [TestCase(12.49f, 12)]
        [TestCase(13.5f, 14)]
        [TestCase(0.2f, 1)]
        [TestCase(0f, 1)]
        public void RoundDamage_HalfUpWithMinimumOne(float raw, int expected)
        {
            Assert.AreEqual(expected, CombatFormulas.RoundDamage(raw, config.MinimumDamage));
        }

        // 6.1 example: 40 damage -> 28 Wounded + 12 Casualty.
        [TestCase(40, 28, 12)]
        [TestCase(13, 9, 4)]
        [TestCase(3, 2, 1)]
        [TestCase(1, 0, 1)]
        [TestCase(0, 0, 0)]
        public void SplitDamage_WoundedFloorCasualtyRemainder(int damage, int wounded, int casualty)
        {
            CombatFormulas.SplitDamage(damage, config.WoundedRatio, out int woundedGain, out int casualtyGain);

            Assert.AreEqual(wounded, woundedGain);
            Assert.AreEqual(casualty, casualtyGain);
        }

        [Test]
        public void SplitDamage_AlwaysConservesManpower()
        {
            for (int damage = 0; damage <= 1000; damage++)
            {
                CombatFormulas.SplitDamage(damage, config.WoundedRatio, out int wounded, out int casualty);
                Assert.AreEqual(damage, wounded + casualty, $"damage {damage}");
                Assert.GreaterOrEqual(wounded, 0);
                Assert.GreaterOrEqual(casualty, 0);
            }
        }

        // 8.3: defender at (5,5) facing north (0,1).
        //   F F F
        //   L U L
        //   R R R
        [TestCase(5, 6, AttackDirection.Front)]
        [TestCase(4, 6, AttackDirection.Front)]
        [TestCase(6, 6, AttackDirection.Front)]
        [TestCase(4, 5, AttackDirection.Flank)]
        [TestCase(6, 5, AttackDirection.Flank)]
        [TestCase(4, 4, AttackDirection.Rear)]
        [TestCase(5, 4, AttackDirection.Rear)]
        [TestCase(6, 4, AttackDirection.Rear)]
        public void AttackDirection_FollowsFacingGrid(int attackerX, int attackerY, AttackDirection expected)
        {
            AttackDirection direction = CombatFormulas.GetAttackDirection(
                new Vector2Int(0, 1),
                new Vector3Int(5, 5, 0),
                new Vector3Int(attackerX, attackerY, 0),
                config);

            Assert.AreEqual(expected, direction);
        }

        // Ranged attacks use the same angles (8.3).
        [Test]
        public void AttackDirection_RangedFromBehindIsRear()
        {
            AttackDirection direction = CombatFormulas.GetAttackDirection(
                new Vector2Int(1, 0),
                new Vector3Int(5, 5, 0),
                new Vector3Int(2, 5, 0),
                config);

            Assert.AreEqual(AttackDirection.Rear, direction);
        }

        [Test]
        public void FacingStat_MapsEachSide()
        {
            Assert.AreEqual(StatType.FrontDamageTaken, CombatFormulas.FacingStat(AttackDirection.Front));
            Assert.AreEqual(StatType.FlankDamageTaken, CombatFormulas.FacingStat(AttackDirection.Flank));
            Assert.AreEqual(StatType.RearDamageTaken, CombatFormulas.FacingStat(AttackDirection.Rear));
        }

        [Test]
        public void GridDistance_DiagonalCountsAsOne()
        {
            Assert.AreEqual(1, CombatFormulas.GridDistance(new Vector3Int(0, 0, 0), new Vector3Int(1, 1, 0)));
            Assert.AreEqual(3, CombatFormulas.GridDistance(new Vector3Int(0, 0, 0), new Vector3Int(3, 2, 0)));
        }
    }
}
