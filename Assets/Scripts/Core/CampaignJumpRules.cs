using System;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Possession
{
    public static class CampaignJumpRules
    {
        // Floor jump: about 3.2 m, enough for every crate and cover block (tallest 2.7 m).
        // Cover hop: about 1.3 m, so a jump from cover tops out near 4 m, under the 6 m boundary walls.
        public const float GroundSpeed = 8f;
        public const float CoverSpeed = 5f;
        public static float Speed(Scene scene, float configured, Collider support = null)
        {
            // Tutorial and two-storey stage retain their independently authored movement.
            if (Array.IndexOf(CampaignLevels.SceneNames, scene.name) < 0) return configured;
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
