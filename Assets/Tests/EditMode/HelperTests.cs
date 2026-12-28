using System.Linq;
using NUnit.Framework;
using Undercooked.Model;
using UnityEngine;

namespace Undercooked.Tests
{
    /// <summary>The helpers: how often each one sleeps, the face shown and the games available.</summary>
    public class HelperTests
    {
        private AssistentModel _helper;
        private Random.State _previousRandom;
        private bool _previousLog;

        [SetUp]
        public void SetUp()
        {
            _helper = ScriptableObject.CreateInstance<AssistentModel>();
            _helper.Nickname = "Ajudante";
            _previousRandom = Random.state;
            // nextShouldHelp logs three lines per call.
            _previousLog = Debug.unityLogger.logEnabled;
            Debug.unityLogger.logEnabled = false;
        }

        [TearDown]
        public void TearDown()
        {
            Debug.unityLogger.logEnabled = _previousLog;
            Random.state = _previousRandom;
            Object.DestroyImmediate(_helper);
        }

        // Of the 100 values that can be drawn (0 to 99), exactly the first "percent" ones are sleep.
        [TestCase(0f, 0)]
        [TestCase(0.1f, 10)]
        [TestCase(0.2f, 20)]
        [TestCase(0.3f, 30)]
        [TestCase(0.6f, 60)]
        [TestCase(1f, 100)]
        public void HelperSleepsExactlyInTheConfiguredPercentage(float probability, int percent)
        {
            const int seed = 2026;
            const int draws = 2000;
            Random.InitState(seed);
            var drawn = Enumerable.Range(0, draws).Select(_ => Random.Range(0, 100)).ToArray();
            CollectionAssert.IsSubsetOf(Enumerable.Range(0, 100), drawn, "The sample must include every value");

            _helper.probalityToSleep = probability;
            Random.InitState(seed);
            for (int i = 0; i < draws; i++)
            {
                Assert.AreEqual(drawn[i] >= percent, _helper.nextShouldHelp(), "drawn value " + drawn[i]);
            }
        }

        [TestCase(PersonalityType.Good, ResponseType.Happy)]
        [TestCase(PersonalityType.Neutral, ResponseType.Confused)]
        [TestCase(PersonalityType.Bad, ResponseType.Angry)]
        public void FaceFollowsThePersonality(PersonalityType personality, ResponseType expected)
        {
            _helper.personality = personality;

            Assert.AreEqual(expected, _helper.getFaceBasedPersona());
        }

        [Test]
        public void EachHelperHasItsOwnGameCounter()
        {
            var indexes = Resources.LoadAll<AssistentModel>("Assistant").Select(h => h.AssistentIndex).ToArray();

            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4 }, indexes);
        }

        [Test]
        public void PlayingWithAHelperUsesOneGameOfThatHelperOnly()
        {
            var lives = MainDatabase.LifeManager.GetInstance();
            var previous = (int[])lives.dataFromAassistants.Clone();
            try
            {
                for (int i = 0; i < 5; i++) lives.SetLives(i, 2);
                _helper.AssistentIndex = 3;

                _helper.reduceOneGame();
                CollectionAssert.AreEqual(new[] { 2, 2, 2, 1, 2 }, lives.dataFromAassistants);

                _helper.reduceOneGame();
                _helper.reduceOneGame();
                CollectionAssert.AreEqual(new[] { 2, 2, 2, 0, 2 }, lives.dataFromAassistants, "Never below zero");
            }
            finally
            {
                previous.CopyTo(lives.dataFromAassistants, 0);
            }
        }
    }
}
