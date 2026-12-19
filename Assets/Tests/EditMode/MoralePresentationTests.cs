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

        // 5.3.3: subtle white flag animation, no excessive movement.
        [Test]
        public void RoutedFlag_SwaysGently()
        {
            UiOverlayAnimation flag = Load("RoutedWhiteFlag");

            Assert.GreaterOrEqual(flag.FrameCount, 1);
            Assert.IsTrue(flag.Sway);
            Assert.LessOrEqual(flag.SwayDegrees, 15f, "Should not move excessively");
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
