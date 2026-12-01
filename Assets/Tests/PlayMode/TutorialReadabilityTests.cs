using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Possession.Tests
{
    public class TutorialReadabilityTests
    {
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1f;
            var scene = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("ReadabilityCleanup"));
            yield return SceneManager.UnloadSceneAsync(scene);
            EventBus.Clear();
        }

        private static IEnumerator Load(string scene)
        {
            Time.timeScale = 1f;
            EventBus.Clear();
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TutorialProvidesTheDocumentedFiveMinuteBudget()
        {
            yield return Load(TutorialScene.Name);
            Assert.That(GameManager.Instance.LevelTimer, Is.InRange(298f, 300f));
        }

        [UnityTest]
        public IEnumerator TutorialDoesNotStackSharedPossessLabelOverItsGuide()
        {
            yield return Load(TutorialScene.Name);
            var hud = Object.FindFirstObjectByType<HUDManager>();
            var prompt = (GameObject)typeof(HUDManager).GetField("possessPrompt",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hud);
            EventBus.PossessPromptUpdated?.Invoke(true);
            Assert.That(prompt.activeSelf, Is.False);
            Assert.That(Object.FindFirstObjectByType<TutorialGuide>().Title, Is.Not.Empty);
        }

        [UnityTest]
        public IEnumerator FieldGuideShowsOneRowAndChangesToHeavyAfterTheTarget()
        {
            yield return Load(TutorialScene.Name);
            var panel = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include,
                FindObjectsSortMode.None).Single(t => t.name == "FieldGuide");
            Assert.That(panel.Cast<Transform>().Count(t => t.name.StartsWith("Row_") && t.gameObject.activeSelf), Is.EqualTo(1));
            var guide = Object.FindFirstObjectByType<TutorialGuide>();
            var charges = guide.Spirit.GetComponent<PossessionCharge>();
            if (!charges.HasCharge) charges.TryCollect();
            guide.Progress.TargetWasHit();
            yield return new WaitForSecondsRealtime(2f);
            yield return null;
            yield return null;
            Assert.That(panel.Find("Row_HEAVY").gameObject.activeSelf, Is.True);
            Assert.That(panel.sizeDelta.y, Is.LessThan(160f));
        }

        [UnityTest]
        public IEnumerator FirstCampaignObjectiveMatchesHeavyThenGuardRoute()
        {
            yield return Load(CampaignLevels.FirstScene);
            var hud = Object.FindFirstObjectByType<HUDManager>();
            var objective = (Text)typeof(HUDManager).GetField("objectiveText",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hud);
            Assert.That(objective.text, Does.Contain("POSSESS HEAVY"));
            var wall = Object.FindObjectsByType<BreakableWall>(FindObjectsSortMode.None)
                .Single(w => w.name == "BreakableWall_Entry");
            wall.TakeDamage(999);
            yield return null;
            Assert.That(objective.text, Does.Contain("POSSESS GUARD"));
            Assert.That(objective.text, Does.Contain("HIT TARGET"));
        }
    }
}
