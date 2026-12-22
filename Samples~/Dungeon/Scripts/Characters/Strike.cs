using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>The area a sword swing covers: a wedge in front of the attacker.</summary>
    public readonly struct Strike
    {
        public readonly Vector3 Origin;
        public readonly Vector3 Forward;
        public readonly float Range;
        private readonly float _minDot;

        public Strike(Vector3 origin, Vector3 forward, float range, float halfAngle)
        {
            Origin = origin;
            Forward = forward;
            Range = range;
            _minDot = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
        }

        /// <summary>True if a target of this radius is inside the wedge.</summary>
        public bool Covers(Vector3 target, float radius)
        {
            Vector3 offset = Flat.Offset(Origin, target);
            float distance = offset.magnitude;
            if (distance > Range + radius) return false;
            // Something touching the attacker is hit whichever way they face.
            return distance < radius + 0.3f || Vector3.Dot(offset / distance, Forward) >= _minDot;
        }
    }
}
