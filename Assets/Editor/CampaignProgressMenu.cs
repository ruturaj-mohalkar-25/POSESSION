using UnityEditor;

namespace Possession
{
    public static class CampaignProgressMenu
    {
        [MenuItem("Possession/Campaign/Unlock All Levels")]
        private static void UnlockAll()
        {
            // Every level is locked until Level 0 is done, so open that gate too.
            CampaignProgress.CompleteLevel0();
            CampaignProgress.Set(CampaignLevels.PlayableSceneNames.Length);
        }

        [MenuItem("Possession/Campaign/Reset Progress")]
        private static void ResetAll() => CampaignProgress.Reset();
    }
}
