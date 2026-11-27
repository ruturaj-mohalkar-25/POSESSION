using System.Collections.Generic;
using UnityEngine;

namespace Possession
{
    // Uses shared possession and patrol rules, then retraces its controlled route
    // after ejection so it returns naturally instead of snapping across the room.
    public sealed class EngineerEnemy : EnemyBase
    {
        private const float TrailSpacing = .45f;
        private readonly List<Vector3> returnTrail = new List<Vector3>();
        private int returnIndex = -1;
        private Quaternion returnFacing;

        public bool IsReturningHome => returnIndex >= 0;
        public Vector3 ReturnDestination => returnTrail.Count > 0 ? returnTrail[0] : transform.position;

        private void Reset()
        {
            moveSpeed = 5f;
            maxHP = 3;
        }

        protected override void Update()
        {
            bool controlled = isPossessed;
            base.Update();
            if (controlled && isPossessed) RecordControlledPosition();
        }

        public override void OnPossessed()
        {
            base.OnPossessed();
            returnTrail.Clear();
            returnTrail.Add(transform.position);
            returnFacing = transform.rotation;
            returnIndex = -1;
        }

        public override void OnEjected()
        {
            base.OnEjected();
            BeginWalkingBack();
        }

        public override void OnForcedEject(float hostileDuration)
        {
            base.OnForcedEject(hostileDuration);
            BeginWalkingBack();
        }

        protected override void HandlePatrol()
        {
            if (returnIndex < 0)
            {
                base.HandlePatrol();
                return;
            }

            Vector3 target = returnTrail[returnIndex];
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            if (delta.magnitude <= waypointArrivalDistance)
            {
                returnIndex--;
                if (returnIndex < 0) transform.rotation = returnFacing;
                return;
            }
            // The recorded route was already walked by the player, so retracing it is
            // safe even where a saved patrol route touches the room-bounds edge.
            MoveTowards(target, waypointArrivalDistance, constrainToHome: false);
        }

        private void RecordControlledPosition()
        {
            if (returnTrail.Count == 0)
            {
                returnTrail.Add(transform.position);
                return;
            }
            Vector3 delta = transform.position - returnTrail[returnTrail.Count - 1];
            delta.y = 0f;
            if (delta.sqrMagnitude >= TrailSpacing * TrailSpacing)
                returnTrail.Add(transform.position);
        }

        private void BeginWalkingBack()
        {
            RecordControlledPosition();
            returnIndex = returnTrail.Count - 2;
            if (returnIndex < 0 && returnTrail.Count > 0) returnIndex = 0;
        }
    }
}
