using UnityEngine;

namespace Possession
{
    public class ShootAbility : Ability
    {
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private Transform firePoint;

        private void Reset()
        {
            maxUses = 3;
        }

        private Camera mainCam;

        // The single aim shared by the gun and its aim line (PossessionCues): from the shooter's centre
        // toward the cursor point at the guard's height, starting at the muzzle's height and reach. The shot
        // travels straight along this line, so it follows the drawn line whichever way the body faces.
        public bool TryGetAim(out Vector3 origin, out Vector3 direction)
        {
            origin = direction = Vector3.zero;
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam == null || firePoint == null) return false;
            Ray ray = mainCam.ScreenPointToRay(Input.mousePosition);
            // Cursor point at the guard's own height, the same point the possessed body turns to face
            // (CharacterAvatarView), so the body, aim line and bullet agree on every floor of every level
            Vector3 pivot = transform.position;
            if (!new Plane(Vector3.up, pivot).Raycast(ray, out float distance)) return false;

            direction = ray.GetPoint(distance) - pivot;
            direction.y = 0f;
            // Clicking right under the shooter leaves no direction: fire the way it is facing
            if (direction.sqrMagnitude < 0.0001f) direction = transform.forward;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return false;
            direction.Normalize();

            Vector3 muzzle = firePoint.position - pivot;
            float reach = new Vector2(muzzle.x, muzzle.z).magnitude;
            Vector3 body = new Vector3(pivot.x, firePoint.position.y, pivot.z);
            origin = body + direction * reach;
            // Backed against a wall: start just short of it so the shot can never spawn beyond it
            if (Physics.Raycast(body, direction, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(transform))
                origin = body + direction * Mathf.Max(0f, hit.distance - 0.05f);
            return true;
        }

        protected override void Execute()
        {
            if (!TryGetAim(out Vector3 origin, out Vector3 aimDir) || projectilePrefab == null) return;

            GameObject proj = Instantiate(projectilePrefab, origin, Quaternion.LookRotation(aimDir));
            var projectile = proj.GetComponent<Projectile>();
            if (projectile != null)
            {
                var col = GetComponent<Collider>();
                if (col == null) col = GetComponentInParent<Collider>();
                if (col != null) projectile.SetOwner(col);
            }
        }
    }
}
