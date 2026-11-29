using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Possession.Tests
{
    public sealed class ReferenceMenuTests
    {
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale=1f;
            var old=SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("ReferenceMenuCleanup"));
            yield return SceneManager.UnloadSceneAsync(old);
            EventBus.Clear();
        }

        [UnityTest]
        public IEnumerator MainActionsAndBackRemainVisibleAndReceiveRealPointerRaycasts()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;yield return null;
            var menu=Object.FindFirstObjectByType<MainMenuController>();
            foreach(string name in new[]{"PlayButton","AvatarButton","CharactersButton"})AssertClickable(menu,name);
            menu.OnPlayButton();yield return null;Canvas.ForceUpdateCanvases();
            AssertClickable(menu,"BackButton");
            Assert.That(menu.GetComponentsInChildren<RawImage>().All(i=>i.texture!=null),Is.True);
            menu.OnBackButton();yield return null;Canvas.ForceUpdateCanvases();
            AssertClickable(menu,"PlayButton");
        }

        [UnityTest]
        public IEnumerator CharacterGuideShowsAllRolesAndReturnsToUsableHome()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null; yield return null;
            var menu=Object.FindFirstObjectByType<MainMenuController>();
            var entry=menu.GetComponentsInChildren<Button>(true).Single(b=>b.name=="CharactersButton");
            entry.onClick.Invoke();
            yield return null;
            Assert.That(entry.gameObject.activeInHierarchy,Is.False);
            AssertClickable(menu,"CharacterGuideBackButton");
            foreach(string role in new[]{"GUARD","HEAVY","ENGINEER"})
            {
                var card=menu.GetComponentsInChildren<Transform>().Single(t=>t.name==role+" guide");
                Assert.That(card.GetComponentInChildren<RawImage>().texture,Is.Not.Null,role+" portrait");
                Assert.That(card.GetComponentsInChildren<Text>().Any(t=>t.name=="Instructions" && t.text.Length>0),Is.True);
            }
            menu.GetComponentsInChildren<Button>().Single(b=>b.name=="CharacterGuideBackButton").onClick.Invoke();
            yield return null;
            foreach(string name in new[]{"PlayButton","AvatarButton","CharactersButton"})AssertClickable(menu,name);
            Assert.That(Object.FindFirstObjectByType<CharacterGuideView>(),Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator Level0CardComesFirstAndLocksTheCampaignUntilItIsDone()
        {
            const string progressKey="Possession.LevelsUnlocked",level0Key="Possession.Level0Done";
            bool hadProgress=PlayerPrefs.HasKey(progressKey),hadLevel0=PlayerPrefs.HasKey(level0Key);
            int progress=PlayerPrefs.GetInt(progressKey),level0=PlayerPrefs.GetInt(level0Key);
            CampaignProgress.Reset();CampaignProgress.Set(3); // saved progress alone must not skip Level 0
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                var menu=Object.FindFirstObjectByType<MainMenuController>();
                menu.OnPlayButton();yield return null;
                Assert.That(menu.SelectedLevelIndex,Is.EqualTo(MainMenuController.Level0Index));
                Assert.That(menu.CanPlayLevel(MainMenuController.Level0Index),Is.True);
                for(int i=0;i<CampaignLevels.PlayableSceneNames.Length;i++)Assert.That(menu.CanPlayLevel(i),Is.False,"Level "+(i+1));
                var card=menu.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Level0Button");
                Assert.That(card.interactable && card.GetComponentInChildren<Text>().text=="LEVEL 0",Is.True);
                Assert.That(card.transform.parent.GetSiblingIndex(),Is.LessThan(menu.GetComponentsInChildren<Transform>(true)
                    .Single(t=>t.name=="Level 1 border").GetSiblingIndex()),"Level 0 sits before Level 1");
                Assert.That(menu.GetComponentsInChildren<Text>(true).Any(t=>t.text=="PLAY LEVEL 0"),Is.True);
                Assert.That(menu.GetComponentsInChildren<Text>(true).Count(t=>t.text=="FINISH LEVEL 0"),Is.EqualTo(4));
            }
            finally
            {
                if(hadProgress)PlayerPrefs.SetInt(progressKey,progress);else PlayerPrefs.DeleteKey(progressKey);
                if(hadLevel0)PlayerPrefs.SetInt(level0Key,level0);else PlayerPrefs.DeleteKey(level0Key);
                PlayerPrefs.Save();
            }
        }

        private static void AssertClickable(MainMenuController menu,string name)
        {
            Canvas.ForceUpdateCanvases();
            var button=menu.GetComponentsInChildren<Button>(true).Single(b=>b.name==name);
            Assert.That(button.gameObject.activeInHierarchy && button.interactable,Is.True,name);
            Assert.That(button.GetComponentInChildren<Text>().gameObject.activeInHierarchy,Is.True,name+" label");
            var rect=(RectTransform)button.transform;
            var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
            Assert.That(hits,Is.Not.Empty,name);
            Assert.That(hits[0].gameObject.GetComponentInParent<Button>(),Is.SameAs(button),name+" must not be covered by artwork or panels");
        }
    }
}
