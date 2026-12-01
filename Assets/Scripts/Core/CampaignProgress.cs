using UnityEngine;

namespace Possession
{
    // Highest campaign level the player may enter. Every level stays locked until Level 0 (the
    // tutorial) is finished; after that Level 1 is open and each completed level opens the next.
    public static class CampaignProgress
    {
        private const string Key = "Possession.LevelsUnlocked";
        private const string Level0Key = "Possession.Level0Done";
        private const string MigrationKey = "Possession.Level0MigrationV1";

        public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt(Key, 1), 1, CampaignLevels.PlayableSceneNames.Length);
        public static bool Level0Done
        {
            get
            {
                MigrateLegacyProgress();
                return PlayerPrefs.GetInt(Level0Key, 0) == 1;
            }
        }
        public static bool IsUnlocked(int index) => Level0Done && index >= 0 && index < Unlocked;

        private static void MigrateLegacyProgress()
        {
            if (PlayerPrefs.GetInt(MigrationKey, 0) == 1) return;
            if (!PlayerPrefs.HasKey(Level0Key) && PlayerPrefs.HasKey(Key)) PlayerPrefs.SetInt(Level0Key, 1);
            PlayerPrefs.SetInt(MigrationKey, 1);
            PlayerPrefs.Save();
        }

        // Finishing Level 0 opens the campaign; finishing a campaign level opens the next one.
        // Other scenes (menus, fixtures) are ignored.
        public static void OnLevelCompleted(string sceneName)
        {
            if (sceneName == TutorialScene.Name) { CompleteLevel0(); return; }
            int number = CampaignLevels.NumberFor(sceneName);
            if (number > 0) Set(number + 1);
        }

        public static void CompleteLevel0()
        {
            if (Level0Done) return;
            PlayerPrefs.SetInt(Level0Key, 1);
            PlayerPrefs.Save();
        }

        public static void Set(int count)
        {
            count = Mathf.Clamp(count, 1, CampaignLevels.PlayableSceneNames.Length);
            if (count <= Unlocked) return;
            PlayerPrefs.SetInt(Key, count);
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(Level0Key);
            // Reset creates a new-profile state; later progress must not be mistaken for a legacy save.
            PlayerPrefs.SetInt(MigrationKey, 1);
            PlayerPrefs.Save();
        }
    }
}
