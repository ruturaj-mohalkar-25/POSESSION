using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Possession
{
    public enum GameDifficulty { Easy, Medium, Hard }

    public static class CampaignDifficulty
    {
        private const string PreferenceKey = "CampaignDifficulty";

        public static GameDifficulty Current => (GameDifficulty)Mathf.Clamp(
            PlayerPrefs.GetInt(PreferenceKey, (int)GameDifficulty.Medium), 0, 2);

        public static void Select(GameDifficulty difficulty)
        {
            PlayerPrefs.SetInt(PreferenceKey, (int)difficulty);
            PlayerPrefs.Save();
        }

        public static bool AppliesTo(string sceneName) => CampaignLevels.NumberFor(sceneName) > 0;

        public static float LevelSeconds(string sceneName, float authored)
        {
            int level = CampaignLevels.NumberFor(sceneName);
            if (level == 0) return authored;
            float[,] seconds =
            {
                { 240f, 180f, 135f },
                { 300f, 240f, 180f },
                { 480f, 360f, 270f },
                { 600f, 480f, 360f }
            };
            return seconds[level - 1, (int)Current];
        }

        public static float PossessionSeconds => Current switch
        {
            GameDifficulty.Easy => 15f,
            GameDifficulty.Hard => 7f,
            _ => 10f
        };

        public static float AttackCooldown(float authored) => authored * (Current switch
        {
            GameDifficulty.Easy => 1.5f,
            GameDifficulty.Hard => 0.75f,
            _ => 1f
        });

        public static float DetectionReactionSeconds => Current switch
        {
            GameDifficulty.Easy => 1f,
            GameDifficulty.Hard => 0.25f,
            _ => 0.6f
        };

        public static int PickupCount(string sceneName)
        {
            int level = CampaignLevels.NumberFor(sceneName);
            if (level == 0) return -1;
            int[,] counts =
            {
                { 6, 4, 3 },
                { 11, 8, 6 },
                { 12, 9, 7 },
                { 12, 9, 7 }
            };
            return counts[level - 1, (int)Current];
        }
    }

    // Adjusts only campaign pickups. Tutorial content remains authored and unchanged.
    public static class DifficultyPickupLayout
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Apply(scene);

        private static void Apply(Scene scene)
        {
            int target = CampaignDifficulty.PickupCount(scene.name);
            if (target < 0) return;

            var pickups = UnityEngine.Object.FindObjectsByType<PossessionChargePickup>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(p => p.gameObject.scene == scene)
                .OrderBy(p => p.transform.position.x)
                .ThenBy(p => p.transform.position.z)
                .ToList();

            for (int i = target; i < pickups.Count; i++) pickups[i].gameObject.SetActive(false);
            if (pickups.Count == 0 || target <= pickups.Count) return;

            int originalCount = pickups.Count;
            for (int i = originalCount; i < target; i++)
            {
                var source = pickups[i % originalCount];
                var clone = UnityEngine.Object.Instantiate(source.gameObject, source.transform.parent);
                clone.name = source.name + " (Easy bonus)";
                clone.SetActive(true);
                var floor = PickupRoomRespawn.HomeFloor(source.transform);
                if (PickupRoomRespawn.TryNewSpot(floor, source.transform.position, clone.transform, out Vector3 spot))
                    clone.transform.position = spot;
                else
                    clone.transform.position = source.transform.position + new Vector3(1.5f * (i % 2 == 0 ? 1f : -1f), 0f, 1.5f);
                pickups.Add(clone.GetComponent<PossessionChargePickup>());
            }
        }
    }
}
