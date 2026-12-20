using NUnit.Framework;
using UnityEditor;

namespace SRPG.Tests
{
    // Phase 1.5 M3: Combat Feedback (section 6).
    public class CombatFeedbackTests
    {
        private const float Tolerance = 0.0001f;

        private static CombatFeedbackConfig LoadConfig()
        {
            const string path = "Assets/Data/Presentation/CombatFeedbackConfig.asset";
            CombatFeedbackConfig config = AssetDatabase.LoadAssetAtPath<CombatFeedbackConfig>(path);
            Assert.IsNotNull(config, $"Missing asset: {path}");
            return config;
        }

        // 6.4 example: 10 Front at 0.0 s, 5 Flank at 0.2 s, 10 Rear at 0.4 s,
        // window closes at 0.9 s. Shown: -10 -> -15 -> -25; flash Front -> Flank -> Rear.
        [Test]
        public void Aggregation_DocumentExample()
        {
            IncomingDamageAggregator aggregator = new IncomingDamageAggregator(0.5f);

            Assert.IsTrue(aggregator.AddHit(10, AttackDirection.Front), "First hit opens the window");
            Assert.AreEqual(10, aggregator.AccumulatedDamage);
            Assert.AreEqual(AttackDirection.Front, aggregator.StrongestFacing);

            Assert.IsFalse(aggregator.Tick(0.2f));
            Assert.IsFalse(aggregator.AddHit(5, AttackDirection.Flank));
            Assert.AreEqual(15, aggregator.AccumulatedDamage);
            Assert.AreEqual(5, aggregator.LastHitDamage);
            Assert.AreEqual(AttackDirection.Flank, aggregator.StrongestFacing);

            Assert.IsFalse(aggregator.Tick(0.2f));
            aggregator.AddHit(10, AttackDirection.Rear);
            Assert.AreEqual(25, aggregator.AccumulatedDamage);
            Assert.AreEqual(AttackDirection.Rear, aggregator.StrongestFacing);

            Assert.IsFalse(aggregator.Tick(0.49f), "Still open just before 0.9 s");
            Assert.IsTrue(aggregator.Tick(0.02f), "Closes at 0.9 s");
            Assert.IsFalse(aggregator.IsAggregating);
            Assert.AreEqual(0, aggregator.AccumulatedDamage);
        }

        // Rule 2: every hit resets the timeout.
        [Test]
        public void Aggregation_EachHitResetsTimeout()
        {
            IncomingDamageAggregator aggregator = new IncomingDamageAggregator(0.5f);
            aggregator.AddHit(3, AttackDirection.Front);

            for (int i = 0; i < 10; i++)
            {
                Assert.IsFalse(aggregator.Tick(0.4f));
                aggregator.AddHit(3, AttackDirection.Front);
            }

            Assert.AreEqual(33, aggregator.AccumulatedDamage);
            Assert.AreEqual(0.5f, aggregator.Remaining, Tolerance);
        }

        // Rule 3: facing priority can rise but never falls within a window.
        [Test]
        public void Aggregation_FacingNeverDecreasesInWindow()
        {
            IncomingDamageAggregator aggregator = new IncomingDamageAggregator(0.5f);

            aggregator.AddHit(5, AttackDirection.Rear);
            aggregator.AddHit(5, AttackDirection.Front);
            aggregator.AddHit(5, AttackDirection.Flank);

            Assert.AreEqual(AttackDirection.Rear, aggregator.StrongestFacing);
        }

        // A new window starts fresh after the previous one closed.
        [Test]
        public void Aggregation_NewWindowStartsFresh()
        {
            IncomingDamageAggregator aggregator = new IncomingDamageAggregator(0.5f);
            aggregator.AddHit(20, AttackDirection.Rear);
            aggregator.Tick(0.6f);

            Assert.IsTrue(aggregator.AddHit(4, AttackDirection.Front));
            Assert.AreEqual(4, aggregator.AccumulatedDamage);
            Assert.AreEqual(AttackDirection.Front, aggregator.StrongestFacing);
        }

        // Paused (deltaTime 0): the window never closes.
        [Test]
        public void Aggregation_PausedDoesNotClose()
        {
            IncomingDamageAggregator aggregator = new IncomingDamageAggregator(0.5f);
            aggregator.AddHit(7, AttackDirection.Front);

            for (int i = 0; i < 100; i++)
                Assert.IsFalse(aggregator.Tick(0f));

            Assert.IsTrue(aggregator.IsAggregating);
        }

        // HP bar transition: reaches the target within the duration, eases on the way,
        // and a new target mid-way just continues (no restart).
        [Test]
        public void Approach_ReachesTargetWithinDuration()
        {
            float value = 1f;
            float elapsed = 0f;

            while (elapsed < 0.25f)
            {
                value = HudFormulas.Approach(value, 0.5f, 1f / 60f, 0.25f);
                elapsed += 1f / 60f;
            }

            Assert.AreEqual(0.5f, value, 0.01f);
        }

        [Test]
        public void Approach_RetargetContinuesFromCurrent()
        {
            float value = HudFormulas.Approach(1f, 0.5f, 0.05f, 0.25f);
            Assert.Less(value, 1f);
            Assert.Greater(value, 0.5f);

            float next = HudFormulas.Approach(value, 0.2f, 0.05f, 0.25f);
            Assert.Less(next, value, "Moves on toward the new target without jumping back");
        }

        [Test]
        public void Approach_PausedHoldsValue()
        {
            Assert.AreEqual(0.8f, HudFormulas.Approach(0.8f, 0.2f, 0f, 0.25f), Tolerance);
        }

        // 6.2 table: "100" / "125 Flank!" / "150 Backstab!!", scale 1.0 / 1.1 / 1.5.
        [Test]
        public void DamageText_FormatAndScale()
        {
            CombatFeedbackConfig config = LoadConfig();

            Assert.AreEqual("100", config.FormatDamage(100, AttackDirection.Front));
            Assert.AreEqual("125 Flank!", config.FormatDamage(125, AttackDirection.Flank));
            Assert.AreEqual("150 Backstab!!", config.FormatDamage(150, AttackDirection.Rear));

            Assert.AreEqual(1f, config.GetDamageScale(AttackDirection.Front), Tolerance);
            Assert.AreEqual(1.1f, config.GetDamageScale(AttackDirection.Flank), Tolerance);
            Assert.AreEqual(1.5f, config.GetDamageScale(AttackDirection.Rear), Tolerance);

            Assert.AreEqual(1f, config.DamageDuration, Tolerance);
            Assert.AreEqual(20f, config.DamageFontSize, Tolerance);
        }

        // 6.5: "Charged! (-10 Morale)", rising for 2 s.
        [Test]
        public void ChargeText_FormatAndDuration()
        {
            CombatFeedbackConfig config = LoadConfig();

            Assert.AreEqual("Charged! (-10 Morale)", config.FormatCharge(10f));
            Assert.AreEqual("Charged! (-7 Morale)", config.FormatCharge(7f));
            Assert.AreEqual(2f, config.ChargeDuration, Tolerance);
            Assert.Greater(config.ChargeStartAboveDamage, 0f, "Starts above the damage text");
        }

        // 6.3 / 6.4 initial values.
        [Test]
        public void IncomingDamage_Timing()
        {
            CombatFeedbackConfig config = LoadConfig();

            Assert.AreEqual(0.5f, config.AggregationTimeout, Tolerance);
            Assert.That(config.HpBarTransitionDuration, Is.InRange(0.2f, 0.3f));
        }

        [TestCase("Engaged")]
        [TestCase("FocusFire")]
        [TestCase("Charge")]
        public void EverySkillHasAnIcon(string skill)
        {
            string path = $"Assets/Data/Skills/{skill}.asset";
            PassiveSkillDefinition definition = AssetDatabase.LoadAssetAtPath<PassiveSkillDefinition>(path);

            Assert.IsNotNull(definition, $"Missing asset: {path}");
            Assert.IsNotNull(definition.Icon, $"{skill} has no icon");
        }
    }
}
