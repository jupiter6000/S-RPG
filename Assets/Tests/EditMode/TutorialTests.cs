using NUnit.Framework;
using UnityEditor;

namespace SRPG.Tests
{
    // Phase 1.5 section 8 / 13.5: Tutorial rules.
    public class TutorialTests
    {
        [Test]
        public void FirstPage_PreviousDisabled()
        {
            var nav = new TutorialNavigator(5);

            Assert.AreEqual(0, nav.Current);
            Assert.IsFalse(nav.CanGoPrevious);
            Assert.IsFalse(nav.Previous());
            Assert.AreEqual(0, nav.Current);
        }

        [Test]
        public void Next_WalksToLastPage_ThenStartsBattle()
        {
            var nav = new TutorialNavigator(5);

            for (int expected = 1; expected <= 4; expected++)
            {
                Assert.IsFalse(nav.IsLastPage);
                Assert.IsTrue(nav.Next());
                Assert.AreEqual(expected, nav.Current);
            }

            // Final page: Next becomes Start Battle (returns false, the overlay closes).
            Assert.IsTrue(nav.IsLastPage);
            Assert.IsFalse(nav.Next());
            Assert.AreEqual(4, nav.Current);
        }

        [Test]
        public void Previous_GoesBack()
        {
            var nav = new TutorialNavigator(5);
            nav.Next();
            nav.Next();

            Assert.IsTrue(nav.CanGoPrevious);
            Assert.IsTrue(nav.Previous());
            Assert.AreEqual(1, nav.Current);
        }

        [Test]
        public void Content_HasExactlyFivePages()
        {
            const string path = "Assets/Data/Presentation/TutorialContent.asset";
            TutorialContent content = AssetDatabase.LoadAssetAtPath<TutorialContent>(path);
            Assert.IsNotNull(content, $"Missing asset: {path}");

            Assert.AreEqual(TutorialContent.RequiredPageCount, content.PageCount);

            string[] titles = { "Unit Selection", "Movement & Targeting", "Tactical Pause",
                "Unit Roles & Positioning", "Morale & Rout" };

            for (int i = 0; i < content.PageCount; i++)
            {
                TutorialContent.Page page = content.GetPage(i);
                Assert.AreEqual(titles[i], page.title, $"Page {i + 1} title");
                Assert.IsFalse(string.IsNullOrWhiteSpace(page.body), $"Page {i + 1} body");
            }
        }

        [Test]
        public void TutorialPause_BlocksInput_AndKeepsTacticalPause()
        {
            var state = new PauseState();
            state.Set(PauseSource.Tactical, true);
            state.Set(PauseSource.Tutorial, true);

            Assert.IsTrue(state.IsInputBlocked);

            // Closing the tutorial restores the previous Tactical Pause (8.5).
            state.Set(PauseSource.Tutorial, false);
            Assert.IsTrue(state.IsPaused);
            Assert.IsTrue(state.IsTacticalPaused);
            Assert.IsFalse(state.IsInputBlocked);
        }
    }
}
