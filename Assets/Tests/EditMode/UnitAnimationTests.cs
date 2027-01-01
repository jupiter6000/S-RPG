using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SRPG.Tests
{
    // Phase 1.5 9.2 / 9.5: every unit class has its battlefield animation, and
    // the Army prefab draws it as a squad with a Player / Enemy marker.
    public class UnitAnimationTests
    {
        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"Missing asset: {path}");
            return asset;
        }

        private static void AssertEightDirections(DirectionalSpriteAnimation animation, string label)
        {
            Assert.IsNotNull(animation, label);
            Assert.AreEqual(8, animation.DirectionCount, $"{label}: directions");
            Assert.Greater(animation.FramesPerSecond, 0f, $"{label}: fps");

            for (int direction = 0; direction < 8; direction++)
            {
                int count = animation.GetFrameCount(direction);
                Assert.Greater(count, 0, $"{label}: direction {direction} has no frames");

                for (int frame = 0; frame < count; frame++)
                    Assert.IsNotNull(animation.GetFrame(direction, frame), $"{label}: direction {direction} frame {frame}");
            }
        }

        [TestCase("Guard")]
        [TestCase("Archer")]
        [TestCase("Cavalry")]
        public void Unit_HasWalkAnimation(string name)
        {
            UnitDefinition unit = Load<UnitDefinition>($"Assets/Data/Armies/{name}.asset");
            AssertEightDirections(unit.WalkAnimation, $"{name} walk");
        }

        [Test]
        public void Guard_HasAttackAnimation()
        {
            UnitDefinition guard = Load<UnitDefinition>("Assets/Data/Armies/Guard.asset");
            AssertEightDirections(guard.AttackAnimation, "Guard attack");
        }

        [Test]
        public void ArmyPrefab_HasSquadAndSideMarker()
        {
            GameObject army = Load<GameObject>("Assets/Prefabs/Armies/Army.prefab");
            Assert.IsNotNull(army.GetComponent<SquadSpriteRenderer>(), "SquadSpriteRenderer");
            Assert.IsNotNull(army.GetComponent<UnitSideMarker>(), "UnitSideMarker");
        }
    }
}
