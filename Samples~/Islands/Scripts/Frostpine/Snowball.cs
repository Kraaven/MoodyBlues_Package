using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>A snowball that grows as it rolls over snow.</summary>
    public sealed class Snowball : MonoBehaviour
    {
        private const float LargestScale = 2f;
        private const float GrowthPerMetre = 0.12f;
        private const int Most = 8;

        public static readonly List<Snowball> All = new List<Snowball>();

        [SerializeField] private Carryable item;

        private Vector3 _last;

        public Carryable Item => item;

        private void OnEnable()
        {
            All.Add(this);
            _last = transform.position;
        }

        private void OnDisable() => All.Remove(this);

        /// <summary>Destroys the oldest free snowball once there are many.</summary>
        public static void MakeRoom()
        {
            if (All.Count < Most) return;
            foreach (Snowball ball in All)
            {
                if (ball.item.Held) continue;
                Destroy(ball.gameObject);
                return;
            }
        }

        private void Update()
        {
            Vector3 position = transform.position;
            if (item.Loose && !item.Held && transform.localScale.x < LargestScale &&
                Probe.Ground(position + Vector3.up * 0.3f, transform, out RaycastHit hit, 0f, 0.8f) &&
                hit.collider.TryGetComponent(out Surface surface) && surface.Step == Sfx.StepSnow)
            {
                transform.localScale += Vector3.one * (Probe.Flat(position, _last) * GrowthPerMetre);
            }
            _last = position;
        }
    }
}
