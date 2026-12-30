using NUnit.Framework;
using UnityEditor;

namespace SRPG.Tests
{
    // Phase 1.5 M2: the morale overlay animations exist and are wired as designed.
    public class MoralePresentationTests
    {
        private static UiOverlayAnimation Load(string name)
        {
            string path = $"Assets/Data/Presentation/{name}.asset";
            UiOverlayAnimation asset = AssetDatabase.LoadAssetAtPath<UiOverlayAnimation>(path);
            Assert.IsNotNull(asset, $"Missing asset: {path}");
            return asset;
        }

        // 5.3.2: subtle looping animation, no excessive flashing.
        [Test]
        public void ShakenOverlay_PulsesGently()
        {
            UiOverlayAnimation shaken = Load("ShakenCardOverlay");

            Assert.GreaterOrEqual(shaken.FrameCount, 1);
            Assert.IsTrue(shaken.PulseOpacity);
            Assert.GreaterOrEqual(shaken.MinOpacity, 0.3f, "Should not flash off");
            Assert.GreaterOrEqual(shaken.PulsePeriod, 1f, "Should not flash quickly");
        }

        // Unit Card Overhaul Addendum: the white flag's opacity goes 30% -> 100%,
        // looping every 3 seconds; no movement.
        [Test]
        public void RoutedFlag_PulsesEveryThreeSeconds()
        {
            UiOverlayAnimation flag = Load("RoutedWhiteFlag");

            Assert.GreaterOrEqual(flag.FrameCount, 1);
            Assert.IsTrue(flag.PulseOpacity);
            Assert.AreEqual(0.3f, flag.MinOpacity, 0.001f);
            Assert.AreEqual(1f, flag.MaxOpacity, 0.001f);
            Assert.AreEqual(3f, flag.PulsePeriod, 0.001f);
            Assert.IsFalse(flag.Sway);
        }

        // Overhaul: pentagon frame + one rank icon per Veteran Level 2-6; nothing for Recruits.
        [Test]
        public void VeteranRankArt_HasFrameAndIcons()
        {
            const string path = "Assets/Data/Presentation/VeteranRankArt.asset";
            VeteranRankArt art = AssetDatabase.LoadAssetAtPath<VeteranRankArt>(path);
            Assert.IsNotNull(art, $"Missing asset: {path}");

            Assert.IsNotNull(art.Frame);
            Assert.IsNull(art.GetIcon(1), "Recruits show no rank");

            for (int level = 2; level <= 6; level++)
                Assert.IsNotNull(art.GetIcon(level), $"Level {level}");

            Assert.AreNotSame(art.GetIcon(2), art.GetIcon(6));
        }

        [Test]
        public void GetFrame_WrapsAround()
        {
            UiOverlayAnimation flag = Load("RoutedWhiteFlag");

            Assert.AreSame(flag.GetFrame(0), flag.GetFrame(flag.FrameCount));
            Assert.AreSame(flag.GetFrame(0), flag.GetFrame(-flag.FrameCount));
        }
    }
}
