using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Possession.Tests
{
    public sealed class CampaignDifficultyTests
    {
        [TearDown]
        public void ResetDifficulty() => CampaignDifficulty.Select(GameDifficulty.Medium);

        [TestCase(GameDifficulty.Easy, 15f, 600f)]
        [TestCase(GameDifficulty.Medium, 10f, 480f)]
        [TestCase(GameDifficulty.Hard, 7f, 360f)]
        public void LevelFourUsesSelectedTiming(GameDifficulty difficulty, float possession, float level)
        {
            CampaignDifficulty.Select(difficulty);
            Assert.That(CampaignDifficulty.PossessionSeconds, Is.EqualTo(possession));
            Assert.That(CampaignDifficulty.LevelSeconds(CampaignLevels.FourthScene, 1f), Is.EqualTo(level));
        }

        [Test]
        public void TutorialKeepsItsAuthoredTime()
        {
            CampaignDifficulty.Select(GameDifficulty.Hard);
            Assert.That(CampaignDifficulty.LevelSeconds(TutorialScene.Name, 300f), Is.EqualTo(300f));
        }

        [UnityTest]
        public IEnumerator LevelSelectOffersAndSavesAllThreeDifficulties()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.OnPlayButton();
            yield return null;

            var buttons = menu.GetComponentsInChildren<Button>(true)
                .Where(b => b.name.StartsWith("Difficulty ")).ToArray();
            Assert.That(buttons.Select(b => b.GetComponentInChildren<Text>().text),
                Is.EquivalentTo(new[] { "EASY", "MEDIUM", "HARD" }));

            buttons.Single(b => b.name == "Difficulty HARD").onClick.Invoke();
            Assert.That(menu.SelectedDifficulty, Is.EqualTo(GameDifficulty.Hard));
        }
    }
}
