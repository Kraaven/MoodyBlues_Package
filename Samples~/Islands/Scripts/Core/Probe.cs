using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>Physics queries that only see the world: no triggers, no loose objects, not the caller.</summary>
    public static class Probe
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        /// <summary>The closest solid surface along a ray (a sphere when radius is above 0).</summary>
        public static bool Cast(Vector3 origin, Vector3 direction, float distance, float radius, Transform ignore, out RaycastHit closest)
        {
            int count = radius > 0f
                ? Physics.SphereCastNonAlloc(origin, radius, direction, Hits, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                : Physics.RaycastNonAlloc(origin, direction, Hits, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore);

            closest = default;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                // A distance of 0 means the sphere started inside the collider; there is no surface to report.
                if (hit.distance <= 0f || hit.distance >= best) continue;
                var body = hit.collider.attachedRigidbody;
                if (body != null && !body.isKinematic) continue;
                if (hit.collider is CharacterController) continue;
                if (ignore != null && hit.collider.transform.IsChildOf(ignore)) continue;
                best = hit.distance;
                closest = hit;
            }
            return best < float.MaxValue;
        }

        /// <summary>The surface below a point, searching from a little above it.</summary>
        public static bool Ground(Vector3 point, Transform ignore, out RaycastHit hit, float above = 1f, float below = 20f)
            => Cast(point + Vector3.up * above, Vector3.down, above + below, 0f, ignore, out hit);

        /// <summary>Distance on the ground plane.</summary>
        public static float Flat(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }
    }
}
