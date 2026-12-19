using NUnit.Framework;

namespace SRPG.Tests
{
    // Phase 1.5 M1: pause sources (4.3.3, 4.3.4, 8.5), Battle Timer (4.3.1),
    // Army Strength (4.3.2).
    public class BattleHudTests
    {
        private const float Tolerance = 0.0001f;

        // 4.3.4 example: Space -> ESC -> Resume -> Space.
        [Test]
        public void ClosingMenu_KeepsTacticalPause()
        {
            PauseState pause = new PauseState();

            pause.Set(PauseSource.Tactical, true);   // Space
            pause.Set(PauseSource.Menu, true);       // ESC
            Assert.IsTrue(pause.IsPaused);
            Assert.IsTrue(pause.IsInputBlocked);

            pause.Set(PauseSource.Menu, false);      // Resume
            Assert.IsTrue(pause.IsPaused, "Tactical Pause must remain active");
            Assert.IsTrue(pause.IsTacticalPaused);
            Assert.IsFalse(pause.IsInputBlocked, "Orders are allowed again under Tactical Pause");

            pause.Set(PauseSource.Tactical, false);  // Space
            Assert.IsFalse(pause.IsPaused);
        }

        [Test]
        public void MenuAlone_PausesAndBlocksInput()
        {
            PauseState pause = new PauseState();

            pause.Set(PauseSource.Menu, true);
            Assert.IsTrue(pause.IsPaused);
            Assert.IsTrue(pause.IsInputBlocked);
            Assert.IsFalse(pause.IsTacticalPaused);

            pause.Set(PauseSource.Menu, false);
            Assert.IsFalse(pause.IsPaused);
        }

        // 4.3.3: units can still be selected and commanded while tactically paused.
        [Test]
        public void TacticalPause_DoesNotBlockInput()
        {
            PauseState pause = new PauseState();
            pause.Set(PauseSource.Tactical, true);

            Assert.IsTrue(pause.IsPaused);
            Assert.IsFalse(pause.IsInputBlocked);
        }

        [Test]
        public void TutorialAndBattleEnd_BlockInput()
        {
            PauseState pause = new PauseState();

            pause.Set(PauseSource.Tutorial, true);
            Assert.IsTrue(pause.IsInputBlocked);
            pause.Set(PauseSource.Tutorial, false);

            pause.Set(PauseSource.BattleEnd, true);
            Assert.IsTrue(pause.IsInputBlocked);
            Assert.IsTrue(pause.IsBattleOver);
        }

        [Test]
        public void Set_ReportsOnlyRealChanges()
        {
            PauseState pause = new PauseState();

            Assert.IsTrue(pause.Set(PauseSource.Tactical, true));
            Assert.IsFalse(pause.Set(PauseSource.Tactical, true));
            Assert.IsTrue(pause.Set(PauseSource.Tactical, false));
            Assert.IsFalse(pause.Set(PauseSource.Menu, false));
        }

        // 4.3.1: MM:SS, e.g. 01:25.
        [TestCase(0f, "00:00")]
        [TestCase(0.99f, "00:00")]
        [TestCase(85f, "01:25")]
        [TestCase(599.5f, "09:59")]
        [TestCase(3600f, "60:00")]
        [TestCase(6000f, "100:00")]
        [TestCase(-5f, "00:00")]
        public void FormatBattleTime(float seconds, string expected)
        {
            Assert.AreEqual(expected, HudFormulas.FormatBattleTime(seconds));
        }

        // 4.3.2 example: Player 60% / Enemy 40%.
        [Test]
        public void StrengthRatios_ShareOfTotalHealthy()
        {
            HudFormulas.StrengthRatios(300, 200, out float player, out float enemy);

            Assert.AreEqual(0.6f, player, Tolerance);
            Assert.AreEqual(0.4f, enemy, Tolerance);
        }

        [Test]
        public void StrengthRatios_OneSideEmpty()
        {
            HudFormulas.StrengthRatios(250, 0, out float player, out float enemy);

            Assert.AreEqual(1f, player, Tolerance);
            Assert.AreEqual(0f, enemy, Tolerance);
        }

        // 4.3.2: when TotalStrength = 0, both ratios are 0.
        [Test]
        public void StrengthRatios_BothZeroWhenNoHealthyLeft()
        {
            HudFormulas.StrengthRatios(0, 0, out float player, out float enemy);

            Assert.AreEqual(0f, player, Tolerance);
            Assert.AreEqual(0f, enemy, Tolerance);
        }
    }
}
