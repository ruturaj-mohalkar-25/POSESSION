using UnityEngine;

namespace Possession
{
    // Highest campaign level the player may enter. Every level stays locked until Level 0 (the
    // tutorial) is finished; after that Level 1 is open and each completed level opens the next.
    public static class CampaignProgress
    {
        private const string Key = "Possession.LevelsUnlocked";
        private const string Level0Key = "Possession.Level0Done";

        public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt(Key, 1), 1, CampaignLevels.PlayableSceneNames.Length);
        public static bool Level0Done => PlayerPrefs.GetInt(Level0Key, 0) == 1;
        public static bool IsUnlocked(int index) => Level0Done && index >= 0 && index < Unlocked;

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
            PlayerPrefs.Save();
        }
    }
}
