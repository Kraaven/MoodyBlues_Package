using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>The name and reach of one island, for the arrival banner and the logs.</summary>
    public sealed class IslandArea : MonoBehaviour
    {
        [SerializeField] private string displayName;
        [SerializeField] private float radius = 38f;
        [SerializeField] private bool startVisited;

        private bool _visited;

        public string DisplayName => displayName;

        public bool Contains(Vector3 position) => Probe.Flat(position, transform.position) < radius;

        /// <summary>True the first time only; never for the island the game starts on.</summary>
        public bool Visit()
        {
            bool first = !_visited && !startVisited;
            _visited = true;
            return first;
        }
    }
}
