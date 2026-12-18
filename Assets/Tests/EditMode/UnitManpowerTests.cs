using System;
using NUnit.Framework;

namespace SRPG.Tests
{
    // Project Context v1.4: 4.2 (MaxHP = Healthy + Wounded + Casualty), 6.1 - 6.3.
    public class UnitManpowerTests
    {
        private const float WoundedRatio = 0.7f;

        [Test]
        public void StartsFullyHealthy()
        {
            UnitManpower manpower = new UnitManpower(200);

            Assert.AreEqual(200, manpower.Max);
            Assert.AreEqual(200, manpower.Healthy);
            Assert.AreEqual(0, manpower.Wounded);
            Assert.AreEqual(0, manpower.Casualty);
        }

        // 6.1 example: Healthy 200, 40 damage -> Healthy 160, Wounded 28, Casualty 12.
        [Test]
        public void ApplyDamage_MatchesDocumentExample()
        {
            UnitManpower manpower = new UnitManpower(200);

            manpower.ApplyDamage(40, WoundedRatio, out int applied, out int wounded, out int casualty);

            Assert.AreEqual(40, applied);
            Assert.AreEqual(28, wounded);
            Assert.AreEqual(12, casualty);
            Assert.AreEqual(160, manpower.Healthy);
            Assert.AreEqual(28, manpower.Wounded);
            Assert.AreEqual(12, manpower.Casualty);
        }

        // 5.4 / 6.3: damage applied cannot exceed the current Healthy.
        [Test]
        public void ApplyDamage_IsCappedAtHealthy()
        {
            UnitManpower manpower = new UnitManpower(200);
            manpower.ApplyDamage(190, WoundedRatio, out _, out _, out _);

            manpower.ApplyDamage(25, WoundedRatio, out int applied, out int wounded, out int casualty);

            Assert.AreEqual(10, applied);
            Assert.AreEqual(7, wounded);
            Assert.AreEqual(3, casualty);
            Assert.AreEqual(0, manpower.Healthy);
        }

        [Test]
        public void ApplyDamage_NegativeDamageChangesNothing()
        {
            UnitManpower manpower = new UnitManpower(200);

            manpower.ApplyDamage(-5, WoundedRatio, out int applied, out _, out _);

            Assert.AreEqual(0, applied);
            Assert.AreEqual(200, manpower.Healthy);
        }

        [Test]
        public void Invariant_HoldsAfterManyHits()
        {
            UnitManpower manpower = new UnitManpower(180);
            int[] hits = { 13, 1, 45, 8, 21, 3, 30, 60, 99 };

            foreach (int hit in hits)
            {
                manpower.ApplyDamage(hit, WoundedRatio, out _, out _, out _);

                Assert.AreEqual(manpower.Max, manpower.Healthy + manpower.Wounded + manpower.Casualty);
                Assert.GreaterOrEqual(manpower.Healthy, 0);
            }

            Assert.AreEqual(0, manpower.Healthy);
        }

        [Test]
        public void NegativeMaxHP_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new UnitManpower(-1));
        }
    }
}
