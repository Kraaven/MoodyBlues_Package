using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>Distances on the ground, ignoring height.</summary>
    public static class Flat
    {
        public static Vector3 Offset(Vector3 from, Vector3 to)
        {
            Vector3 offset = to - from;
            offset.y = 0f;
            return offset;
        }

        public static float Distance(Vector3 a, Vector3 b) => Offset(a, b).magnitude;
    }
}
