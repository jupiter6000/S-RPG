using System.Collections.Generic;
using NUnit.Framework;

namespace SRPG.Tests
{
    // Stat modifiers: final = (base + sum of flat) x (1 + sum of percent), never below 0.
    // Timed effects (Engaged, 9.1): no stacking, refresh on re-apply, expire in game time.
    public class UnitStatsTests
    {
        private const float Tolerance = 0.0001f;

        private TestAssets assets;
        private UnitDefinition definition;
        private UnitStats stats;

        // Code defaults: HP 200, ATK 25, DEF 10, SPD 0, Movement 1, Morale 100.
        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            definition = assets.Create<UnitDefinition>();
            stats = new UnitStats(definition);
        }

        [TearDown]
        public void TearDown() => assets.DestroyAll();

        [Test]
        public void NoModifiers_ReturnsBase()
        {
            Assert.AreEqual(definition.BaseAttack, stats.Get(StatType.Attack), Tolerance);
            Assert.AreEqual(definition.BaseMovement, stats.Get(StatType.Movement), Tolerance);
        }

        // (25 + 5) x (1 + 0.1) = 33.
        [Test]
        public void FlatThenPercent()
        {
            object source = new object();
            stats.AddModifier(StatModifier.AddFlat(StatType.Attack, 5f, source));
            stats.AddModifier(StatModifier.AddPercent(StatType.Attack, 0.1f, source));

            Assert.AreEqual(33f, stats.Get(StatType.Attack), Tolerance);
        }

        [Test]
        public void PercentsAddTogether()
        {
            stats.AddModifier(StatModifier.AddPercent(StatType.Movement, -0.3f, "a"));
            stats.AddModifier(StatModifier.AddPercent(StatType.Movement, 0.5f, "b"));

            Assert.AreEqual(1.2f, stats.Get(StatType.Movement), Tolerance);
        }

        [Test]
        public void NeverBelowZero()
        {
            stats.AddModifier(StatModifier.AddPercent(StatType.Defense, -2f, "debuff"));

            Assert.AreEqual(0f, stats.Get(StatType.Defense), Tolerance);
        }

        [Test]
        public void ModifierOnlyAffectsItsStat()
        {
            stats.AddModifier(StatModifier.AddFlat(StatType.Morale, 10f, "veteran"));

            Assert.AreEqual(110f, stats.Get(StatType.Morale), Tolerance);
            Assert.AreEqual(definition.BaseAttack, stats.Get(StatType.Attack), Tolerance);
        }

        [Test]
        public void RemoveBySource_RemovesOnlyThatSource()
        {
            object engaged = new object();
            object other = new object();
            stats.AddModifier(StatModifier.AddPercent(StatType.Movement, -0.3f, engaged));
            stats.AddModifier(StatModifier.AddFlat(StatType.Movement, 1f, other));

            int removed = stats.RemoveModifiersFromSource(engaged);

            Assert.AreEqual(1, removed);
            Assert.IsFalse(stats.HasModifierFrom(engaged));
            Assert.IsTrue(stats.HasModifierFrom(other));
            Assert.AreEqual(2f, stats.Get(StatType.Movement), Tolerance);
        }

        [Test]
        public void StatChanged_RaisedOnAddAndRemove()
        {
            List<StatType> changed = new();
            stats.StatChanged += changed.Add;

            stats.AddModifier(StatModifier.AddFlat(StatType.Speed, 50f, "x"));
            stats.RemoveModifiersFromSource("x");

            CollectionAssert.AreEqual(new[] { StatType.Speed, StatType.Speed }, changed);
        }

        [Test]
        public void BaseDefinitionIsNeverChanged()
        {
            stats.AddModifier(StatModifier.AddFlat(StatType.MaxHP, 50f, "x"));

            Assert.AreEqual(250, stats.GetInt(StatType.MaxHP));
            Assert.AreEqual(200, definition.BaseHP);
        }

        // Engaged: Movement -30% for 10.1 s.
        [Test]
        public void TimedEffect_AppliesAndExpires()
        {
            TimedEffects effects = new TimedEffects(stats);
            object engaged = new object();
            bool expired = false;
            effects.EffectExpired += _ => expired = true;

            effects.Apply(engaged, 10.1f, StatModifier.AddPercent(StatType.Movement, -0.3f, engaged));
            Assert.AreEqual(0.7f, stats.Get(StatType.Movement), Tolerance);

            effects.Tick(10f);
            Assert.IsTrue(effects.IsActive(engaged));

            effects.Tick(0.2f);
            Assert.IsFalse(effects.IsActive(engaged));
            Assert.IsTrue(expired);
            Assert.AreEqual(1f, stats.Get(StatType.Movement), Tolerance);
        }

        // Engaged does not stack; a new hit refreshes the duration.
        [Test]
        public void TimedEffect_ReapplyRefreshesWithoutStacking()
        {
            TimedEffects effects = new TimedEffects(stats);
            object engaged = new object();

            effects.Apply(engaged, 10.1f, StatModifier.AddPercent(StatType.Movement, -0.3f, engaged));
            effects.Tick(8f);
            effects.Apply(engaged, 10.1f, StatModifier.AddPercent(StatType.Movement, -0.3f, engaged));

            Assert.AreEqual(0.7f, stats.Get(StatType.Movement), Tolerance);
            Assert.AreEqual(10.1f, effects.GetRemaining(engaged), Tolerance);
        }

        // Paused (deltaTime 0): nothing counts down.
        [Test]
        public void TimedEffect_PausedTickChangesNothing()
        {
            TimedEffects effects = new TimedEffects(stats);
            object engaged = new object();
            effects.Apply(engaged, 10.1f, StatModifier.AddPercent(StatType.Movement, -0.3f, engaged));

            effects.Tick(0f);

            Assert.AreEqual(10.1f, effects.GetRemaining(engaged), Tolerance);
        }
    }
}
