using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>
    /// Stops what the player cannot see. Every moving bone costs recording data, so animators turn
    /// off beyond <see cref="animateRange"/> and scripts stop moving things beyond <see cref="moveRange"/>.
    /// </summary>
    public sealed class Sleeper : MonoBehaviour
    {
        private const float CheckSeconds = 0.5f;

        [SerializeField] private Animator[] animators;
        [SerializeField] private float animateRange = 25f;
        [SerializeField] private float moveRange = 40f;

        private float _nextCheck;

        /// <summary>True while the player is close enough for this to move.</summary>
        public bool Near { get; private set; }

        private void Start()
        {
            // Spread the checks over different frames.
            _nextCheck = Time.time + Random.value * CheckSeconds;
            Check();
        }

        private void Update()
        {
            if (Time.time < _nextCheck) return;
            _nextCheck = Time.time + CheckSeconds;
            Check();
        }

        private void Check()
        {
            var game = IslandsGame.Instance;
            float distance = game != null ? Vector3.Distance(game.Player.transform.position, transform.position) : 0f;
            Near = distance <= moveRange;
            bool animate = distance <= animateRange;
            for (int i = 0; i < animators.Length; i++)
            {
                if (animators[i] != null && animators[i].enabled != animate) animators[i].enabled = animate;
            }
        }
    }
}
