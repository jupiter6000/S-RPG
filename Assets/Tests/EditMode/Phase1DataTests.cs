using NUnit.Framework;
using UnityEditor;

namespace SRPG.Tests
{
    // Phase 1 balance lock: the data assets used by the battle must match
    // Project Context v1.4. A failure here means a balance value changed,
    // which needs the project owner's approval (Phase 1.5, 11.1).
    public class Phase1DataTests
    {
        private const float Tolerance = 0.0001f;

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"Missing asset: {path}");
            return asset;
        }

        private static UnitDefinition Unit(string name) => Load<UnitDefinition>($"Assets/Data/Armies/{name}.asset");

        // 9.1 - 9.3 initial stats, 5.3 facing modifiers.
        [TestCase("Guard", 200, 25, 50, 0f, 1f, 1, 3, 1f, 0.75f, 1f, 1.25f)]
        [TestCase("Archer", 160, 25, 0, 100f, 1f, 3, 5, 1.25f, 1f, 1.25f, 1.5f)]
        [TestCase("Cavalry", 180, 30, 0, 0f, 3f, 1, 3, 1f, 0.8f, 1f, 1.5f)]
        public void UnitStats_MatchPhase1(
            string name, int hp, int attack, int defense, float speed, float movement,
            int range, int searchRange, float moraleLoss, float front, float flank, float rear)
        {
            UnitDefinition unit = Unit(name);

            Assert.AreEqual(hp, unit.BaseHP, "MaxHP");
            Assert.AreEqual(attack, unit.BaseAttack, "ATK");
            Assert.AreEqual(defense, unit.BaseDefense, "DEF");
            Assert.AreEqual(speed, unit.BaseSpeed, Tolerance, "SPD");
            Assert.AreEqual(movement, unit.BaseMovement, Tolerance, "MovementSPD");
            Assert.AreEqual(100, unit.BaseMorale, "BaseMorale");
            Assert.AreEqual(range, unit.BaseRange, "AttackRange");
            Assert.AreEqual(searchRange, unit.SearchRange, "SearchRange");
            Assert.AreEqual(moraleLoss, unit.ClassMoraleLossMultiplier, Tolerance, "ClassMoraleLossMultiplier");
            Assert.AreEqual(front, unit.FacingModifier.front, Tolerance, "Front");
            Assert.AreEqual(flank, unit.FacingModifier.flank, Tolerance, "Flank");
            Assert.AreEqual(rear, unit.FacingModifier.rear, Tolerance, "Rear");
        }

        [TestCase("Guard", typeof(EngagedDefinition))]
        [TestCase("Archer", typeof(FocusFireDefinition))]
        [TestCase("Cavalry", typeof(ChargeDefinition))]
        public void EachClassHasItsPassiveSkill(string name, System.Type skillType)
        {
            UnitDefinition unit = Unit(name);

            Assert.AreEqual(1, unit.Skills.Count, "Phase 1 uses one passive skill slot");
            Assert.IsInstanceOf(skillType, unit.Skills[0]);
        }

        // 5.1, 5.4, 6.1, 7.1, 8.3.
        [Test]
        public void BattleBalance_MatchesPhase1()
        {
            BattleBalanceConfig config = Load<BattleBalanceConfig>("Assets/Data/Config/BattleBalanceConfig.asset");

            Assert.AreEqual(0.6f, config.HpScalingExponent, Tolerance);
            Assert.AreEqual(100f, config.DefenseScale, Tolerance);
            Assert.AreEqual(1, config.MinimumDamage);
            Assert.AreEqual(0.7f, config.WoundedRatio, Tolerance);
            Assert.AreEqual(5f, config.BaseAttackInterval, Tolerance);
            Assert.AreEqual(100f, config.AttackSpeedScale, Tolerance);
            Assert.AreEqual(60f, config.FrontMaxAngle, Tolerance);
            Assert.AreEqual(120f, config.RearMinAngle, Tolerance);
        }

        // 10.2 - 10.4.
        [Test]
        public void Morale_MatchesPhase1()
        {
            MoraleConfig config = Load<MoraleConfig>("Assets/Data/Config/MoraleConfig.asset");

            Assert.AreEqual(60f, config.ShakenBelow, Tolerance);
            Assert.AreEqual(20f, config.RoutedBelow, Tolerance);
            Assert.AreEqual(1f, config.BaseMoraleLoss, Tolerance);
            Assert.AreEqual(1f, config.GetPressureMultiplier(1), Tolerance);
            Assert.AreEqual(3f, config.GetPressureMultiplier(2), Tolerance);
            Assert.AreEqual(7f, config.GetPressureMultiplier(3), Tolerance);
            Assert.AreEqual(7f, config.GetPressureMultiplier(4), Tolerance);
            Assert.AreEqual(1f, config.GetFacingMoraleLossMultiplier(AttackDirection.Front), Tolerance);
            Assert.AreEqual(1f, config.GetFacingMoraleLossMultiplier(AttackDirection.Flank), Tolerance);
            Assert.AreEqual(1.5f, config.GetFacingMoraleLossMultiplier(AttackDirection.Rear), Tolerance);
        }

        // 12.2, 12.3.
        [Test]
        public void Veteran_MatchesPhase1()
        {
            VeteranConfig config = Load<VeteranConfig>("Assets/Data/Config/VeteranConfig.asset");

            Assert.AreEqual(6, config.LevelCount);
            int[] thresholds = { 0, 100, 300, 700, 1500, 3000 };

            for (int level = 1; level <= 6; level++)
                Assert.AreEqual(thresholds[level - 1], config.GetLevel(level).totalExp, $"Level {level}");

            Assert.AreEqual(10f, config.ParticipationExp, Tolerance);
            Assert.AreEqual(0.2f, config.ExpPerWounded, Tolerance);
            Assert.AreEqual(0.5f, config.ExpPerCasualty, Tolerance);
            Assert.AreEqual(1.5f, config.VictoryModifier, Tolerance);
            Assert.AreEqual(1f, config.DefeatModifier, Tolerance);
        }

        // 12.5 / Phase 1.5 5.2: Veteran I (Level 2) gives Max Morale +10, bonuses not cumulative.
        [Test]
        public void VeteranBonus_LevelTwoGivesMorale110()
        {
            VeteranConfig config = Load<VeteranConfig>("Assets/Data/Config/VeteranConfig.asset");
            UnitStats stats = new UnitStats(Unit("Guard"));

            UnitVeteran recruit = new UnitVeteran(config, 80);
            recruit.ApplyLevelBonuses(stats);
            Assert.AreEqual(100f, stats.Get(StatType.Morale), Tolerance, "Recruit");

            UnitVeteran veteran = new UnitVeteran(config, 125);
            veteran.ApplyLevelBonuses(stats);
            Assert.AreEqual(110f, stats.Get(StatType.Morale), Tolerance, "Veteran I");
            Assert.AreEqual("Morale +10", veteran.DescribeBonuses(2));

            // Re-applying replaces the bonus instead of adding it again.
            veteran.ApplyLevelBonuses(stats);
            Assert.AreEqual(110f, stats.Get(StatType.Morale), Tolerance, "Re-applied");
        }

        // 9.1 - 9.3 skill parameters.
        [Test]
        public void Skills_MatchPhase1()
        {
            EngagedDefinition engaged = Load<EngagedDefinition>("Assets/Data/Skills/Engaged.asset");
            Assert.AreEqual(30f, engaged.MovementPenaltyPercent, Tolerance);
            Assert.AreEqual(10.1f, engaged.Duration, Tolerance);
            Assert.IsTrue(engaged.MeleeOnly);

            FocusFireDefinition focusFire = Load<FocusFireDefinition>("Assets/Data/Skills/FocusFire.asset");
            Assert.AreEqual(2f, focusFire.DamageBonusPerStackPercent, Tolerance);
            Assert.AreEqual(10, focusFire.MaxStacks);

            ChargeDefinition charge = Load<ChargeDefinition>("Assets/Data/Skills/Charge.asset");
            Assert.AreEqual(5f, charge.BuildupSeconds, Tolerance);
            Assert.AreEqual(5f, charge.GetChargeShock(AttackDirection.Front), Tolerance);
            Assert.AreEqual(7f, charge.GetChargeShock(AttackDirection.Flank), Tolerance);
            Assert.AreEqual(10f, charge.GetChargeShock(AttackDirection.Rear), Tolerance);
        }

        // End-to-end damage with the real data (5.1 - 5.4, 6.2):
        // Cavalry (ATK 30, full HP) hits an Archer (DEF 0) from the rear (x1.5) = 45.
        [Test]
        public void Damage_CavalryRearOnArcherIs45()
        {
            BattleBalanceConfig config = Load<BattleBalanceConfig>("Assets/Data/Config/BattleBalanceConfig.asset");
            UnitDefinition cavalry = Unit("Cavalry");
            UnitDefinition archer = Unit("Archer");

            float attack = CombatFormulas.EffectiveAttack(cavalry.BaseAttack, cavalry.BaseHP, cavalry.BaseHP, config.HpScalingExponent);
            float raw = CombatFormulas.RawDamage(attack, 1f, archer.FacingModifier.rear,
                CombatFormulas.EffectiveDefense(archer.BaseDefense, 0f), config.DefenseScale);

            Assert.AreEqual(45, CombatFormulas.RoundDamage(raw, config.MinimumDamage));
        }
    }
}
