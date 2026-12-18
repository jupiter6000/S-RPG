using System.Collections.Generic;
using NUnit.Framework;

namespace SRPG.Tests
{
    // Project Context v1.4: 10.2 - 10.6. Phase 1.5: 5.2 (thresholds "below 60 / below 20").
    public class MoraleTests
    {
        private const float Tolerance = 0.0001f;

        private TestAssets assets;
        private MoraleConfig config;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            config = assets.Create<MoraleConfig>();
        }

        [TearDown]
        public void TearDown() => assets.DestroyAll();

        // 10.4: Pressure x1 / x3 / x7 / x7 by number of attacking units.
        [TestCase(1, 1f)]
        [TestCase(2, 3f)]
        [TestCase(3, 7f)]
        [TestCase(4, 7f)]
        [TestCase(6, 7f)]
        public void PressureMultiplier_ByAttackerCount(int attackers, float expected)
        {
            Assert.AreEqual(expected, config.GetPressureMultiplier(attackers), Tolerance);
        }

        // 10.4: Front 1.0, Flank 1.0, Rear 1.5.
        [TestCase(AttackDirection.Front, 1f)]
        [TestCase(AttackDirection.Flank, 1f)]
        [TestCase(AttackDirection.Rear, 1.5f)]
        public void FacingMoraleLossMultiplier_BySide(AttackDirection direction, float expected)
        {
            Assert.AreEqual(expected, config.GetFacingMoraleLossMultiplier(direction), Tolerance);
        }

        // 10.3: one attacker from the front on a Guard (class x1.0) = BaseMoraleLoss 1.
        [Test]
        public void NormalMoraleLoss_SingleFrontalHitIsBaseLoss()
        {
            Assert.AreEqual(1f, MoraleFormulas.NormalMoraleLoss(config, 1, AttackDirection.Front, 1f), Tolerance);
        }

        // 2 attackers (x3), from the rear (x1.5), on an Archer (x1.25) = 5.625. Decimals allowed.
        [Test]
        public void NormalMoraleLoss_MultipliesAllFactors()
        {
            Assert.AreEqual(5.625f, MoraleFormulas.NormalMoraleLoss(config, 2, AttackDirection.Rear, 1.25f), Tolerance);
        }

        [TestCase(110f, MoraleState.Steady)]
        [TestCase(60f, MoraleState.Steady)]
        [TestCase(59.99f, MoraleState.Shaken)]
        [TestCase(20f, MoraleState.Shaken)]
        [TestCase(19.99f, MoraleState.Routed)]
        [TestCase(0f, MoraleState.Routed)]
        public void GetState_UsesBelow60AndBelow20(float morale, MoraleState expected)
        {
            Assert.AreEqual(expected, MoraleFormulas.GetState(config, morale));
        }

        [Test]
        public void UnitMorale_StartsAtMaxAndSteady()
        {
            UnitMorale morale = new UnitMorale(config, 110f);

            Assert.AreEqual(110f, morale.Max, Tolerance);
            Assert.AreEqual(110f, morale.Current, Tolerance);
            Assert.AreEqual(MoraleState.Steady, morale.State);
        }

        [Test]
        public void UnitMorale_NeverBelowZero()
        {
            UnitMorale morale = new UnitMorale(config, 100f);

            morale.ApplyLoss(250f);

            Assert.AreEqual(0f, morale.Current, Tolerance);
            Assert.AreEqual(MoraleState.Routed, morale.State);
        }

        // 10.6: no morale recovery in Phase 1.
        [Test]
        public void UnitMorale_NegativeLossDoesNotRecover()
        {
            UnitMorale morale = new UnitMorale(config, 100f);
            morale.ApplyLoss(50f);

            morale.ApplyLoss(-30f);

            Assert.AreEqual(50f, morale.Current, Tolerance);
            Assert.AreEqual(MoraleState.Shaken, morale.State);
        }

        [Test]
        public void UnitMorale_RaisesStateChangedOncePerTransition()
        {
            UnitMorale morale = new UnitMorale(config, 100f);
            List<(MoraleState from, MoraleState to)> changes = new();
            morale.StateChanged += (from, to) => changes.Add((from, to));

            morale.ApplyLoss(30f);  // 70, still Steady
            morale.ApplyLoss(15f);  // 55, Shaken
            morale.ApplyLoss(10f);  // 45, still Shaken
            morale.ApplyLoss(30f);  // 15, Routed
            morale.ApplyLoss(10f);  // 5, still Routed

            Assert.AreEqual(2, changes.Count);
            Assert.AreEqual((MoraleState.Steady, MoraleState.Shaken), changes[0]);
            Assert.AreEqual((MoraleState.Shaken, MoraleState.Routed), changes[1]);
        }

        // A single big loss (e.g. ChargeShock) can go from Steady straight to Routed.
        [Test]
        public void UnitMorale_CanSkipFromSteadyToRouted()
        {
            UnitMorale morale = new UnitMorale(config, 100f);
            morale.ApplyLoss(39f); // 61
            MoraleState? reached = null;
            morale.StateChanged += (_, to) => reached = to;

            morale.ApplyLoss(45f); // 16

            Assert.AreEqual(MoraleState.Routed, reached);
        }
    }
}
