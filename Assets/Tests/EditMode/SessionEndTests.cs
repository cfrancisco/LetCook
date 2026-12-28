using NUnit.Framework;
using Undercooked.Managers;

namespace Undercooked.Tests
{
    /// <summary>Checks on when the session ends (after Level10).</summary>
    public class SessionEndTests
    {
        [Test]
        public void SessionIsNotOverDuringTrainingOrLevels()
        {
            for (int i = 0; i <= LevelManager.LastLevelIndex; i++)
            {
                Assert.IsFalse(LevelManager.IsSessionOver(i), "level " + i);
            }
        }

        [Test]
        public void SessionIsOverAfterLevel10()
        {
            Assert.AreEqual(10, LevelManager.LastLevelIndex);
            Assert.IsTrue(LevelManager.IsSessionOver(11));
        }
    }
}
