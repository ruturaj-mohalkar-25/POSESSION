using NUnit.Framework;
using UnityEngine;

namespace Possession.Tests
{
    public class CampaignProgressTests
    {
        private const string ProgressKey = "Possession.LevelsUnlocked";
        private const string Level0Key = "Possession.Level0Done";
        private const string MigrationKey = "Possession.Level0MigrationV1";
        private bool hadSavedProgress, hadLevel0, hadMigration;
        private int savedProgress, savedLevel0, savedMigration;

        [SetUp] public void SetUp()
        {
            hadSavedProgress = PlayerPrefs.HasKey(ProgressKey);
            savedProgress = PlayerPrefs.GetInt(ProgressKey);
            hadLevel0 = PlayerPrefs.HasKey(Level0Key);
            savedLevel0 = PlayerPrefs.GetInt(Level0Key);
            hadMigration = PlayerPrefs.HasKey(MigrationKey);
            savedMigration = PlayerPrefs.GetInt(MigrationKey);
            CampaignProgress.Reset();
        }
        [TearDown] public void TearDown()
        {
            if (hadSavedProgress) PlayerPrefs.SetInt(ProgressKey, savedProgress);
            else PlayerPrefs.DeleteKey(ProgressKey);
            if (hadLevel0) PlayerPrefs.SetInt(Level0Key, savedLevel0);
            else PlayerPrefs.DeleteKey(Level0Key);
            if (hadMigration) PlayerPrefs.SetInt(MigrationKey, savedMigration);
            else PlayerPrefs.DeleteKey(MigrationKey);
            PlayerPrefs.Save();
        }

        [Test] public void ExistingCampaignProgressCompletesLevel0DuringOneTimeMigration()
        {
            PlayerPrefs.DeleteKey(MigrationKey);
            PlayerPrefs.SetInt(ProgressKey, 3);
            PlayerPrefs.Save();

            Assert.IsTrue(CampaignProgress.Level0Done);
            Assert.AreEqual(1, PlayerPrefs.GetInt(Level0Key));
            Assert.AreEqual(1, PlayerPrefs.GetInt(MigrationKey));
            Assert.IsTrue(CampaignProgress.IsUnlocked(2));
        }

        [Test] public void EveryLevelLockedUntilLevel0IsDone()
        {
            Assert.IsFalse(CampaignProgress.Level0Done);
            for (int i = 0; i < CampaignLevels.PlayableSceneNames.Length; i++)
                Assert.IsFalse(CampaignProgress.IsUnlocked(i));
            // Campaign progress alone never bypasses Level 0
            CampaignProgress.Set(CampaignLevels.PlayableSceneNames.Length);
            Assert.IsFalse(CampaignProgress.IsUnlocked(0));
        }

        [Test] public void FinishingLevel0OpensOnlyLevel1()
        {
            CampaignProgress.OnLevelCompleted(TutorialScene.Name);
            Assert.IsTrue(CampaignProgress.Level0Done);
            Assert.AreEqual(1, PlayerPrefs.GetInt(Level0Key));
            Assert.IsTrue(CampaignProgress.IsUnlocked(0));
            Assert.IsFalse(CampaignProgress.IsUnlocked(1));
        }

        [Test] public void OnlyFirstLevelOpenAfterLevel0()
        {
            CampaignProgress.CompleteLevel0();
            Assert.IsTrue(CampaignProgress.IsUnlocked(0));
            Assert.IsFalse(CampaignProgress.IsUnlocked(1));
            Assert.IsFalse(CampaignProgress.IsUnlocked(2));
            Assert.IsFalse(CampaignProgress.IsUnlocked(3));
        }

        [Test] public void CompletingALevelUnlocksTheNext()
        {
            CampaignProgress.CompleteLevel0();
            CampaignProgress.OnLevelCompleted(CampaignLevels.FirstScene);
            Assert.IsTrue(CampaignProgress.IsUnlocked(1));
            Assert.IsFalse(CampaignProgress.IsUnlocked(2));
        }

        [Test] public void ReplayingAnEarlierLevelNeverRelocks()
        {
            CampaignProgress.CompleteLevel0();
            CampaignProgress.OnLevelCompleted(CampaignLevels.SecondScene);
            CampaignProgress.OnLevelCompleted(CampaignLevels.FirstScene);
            Assert.IsTrue(CampaignProgress.IsUnlocked(2));
        }

        [TestCase("MainMenu")]
        [TestCase("Level_01")]
        [TestCase("MissingScene")]
        public void NonCampaignScenesDoNotUnlock(string scene)
        {
            CampaignProgress.OnLevelCompleted(scene);
            Assert.AreEqual(1, CampaignProgress.Unlocked);
            Assert.IsFalse(CampaignProgress.IsUnlocked(1));
        }

        [Test] public void CompletingThirdLevelUnlocksFourthAndPersistsAfterReplay()
        {
            CampaignProgress.CompleteLevel0();
            CampaignProgress.OnLevelCompleted(CampaignLevels.ThirdScene);
            Assert.AreEqual(4, CampaignProgress.Unlocked);
            Assert.IsTrue(CampaignProgress.IsUnlocked(3));
            Assert.AreEqual(4, PlayerPrefs.GetInt(ProgressKey));
            CampaignProgress.OnLevelCompleted(CampaignLevels.FirstScene);
            Assert.AreEqual(4, CampaignProgress.Unlocked);
        }

        [Test] public void FinalLevelCannotOverflow()
        {
            CampaignProgress.OnLevelCompleted(CampaignLevels.FourthScene);
            CampaignProgress.OnLevelCompleted(CampaignLevels.FourthScene);
            CampaignProgress.Set(999);
            Assert.AreEqual(CampaignLevels.PlayableSceneNames.Length, CampaignProgress.Unlocked);
            Assert.AreEqual(4, PlayerPrefs.GetInt(ProgressKey));
            Assert.IsFalse(CampaignProgress.IsUnlocked(4));
        }

        [TestCase(-2)]
        [TestCase(-1)]
        [TestCase(4)]
        [TestCase(5)]
        public void InvalidMenuIndicesStayLockedEvenWhenTheCampaignIsOpen(int index)
        {
            CampaignProgress.CompleteLevel0();
            CampaignProgress.Set(CampaignLevels.PlayableSceneNames.Length);
            Assert.IsFalse(CampaignProgress.IsUnlocked(index));
        }
    }
}
