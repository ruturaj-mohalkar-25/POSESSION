using System;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Possession
{
    public static class CampaignJumpRules
    {
        // Floor jump (rise): Easy 8 m/s (3.3 m), Medium 7.6 (2.9 m), Hard 7.2 (2.6 m). Every setting clears a 2.28 m crate.
        // Cover hop (rise): Easy 5 m/s (1.3 m), Medium 3.75 (0.7 m), Hard 2.5 (0.3 m), so a jump from cover
        // cannot reach the 4.5 m (Level 4) or 6 m boundary walls.
        public static float GroundSpeed => CampaignDifficulty.Current switch
        {
            GameDifficulty.Easy => 8f,
            GameDifficulty.Hard => 7.2f,
            _ => 7.6f
        };
        public static float CoverSpeed => CampaignDifficulty.Current switch
        {
            GameDifficulty.Easy => 5f,
            GameDifficulty.Hard => 2.5f,
            _ => 3.75f
        };
        public static float Speed(Scene scene, float configured, Collider support = null)
        {
            // The tutorial keeps its own authored jump; the four campaign stages share one rule.
            if (!CampaignDifficulty.AppliesTo(scene.name)) return configured;
            return Mathf.Min(configured, SolidCover.Is(support) ? CoverSpeed : GroundSpeed);
        }
    }
    public static class SolidCover
    {
        public static bool Is(Collider collider)
        {
            if (collider == null) return false;
            if (collider.GetComponentInParent<HidingCrate>() != null) return true;
            for (var node = collider.transform; node != null; node = node.parent)
                if (node.name.StartsWith("Cover_", StringComparison.OrdinalIgnoreCase)
                    || node.name.IndexOf("Crate", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
    }
}
