using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>The reward nobody is told about: five bursts of stars over the ship when all beacons burn.</summary>
    public sealed class Fireworks : MonoBehaviour
    {
        private const int Bursts = 5;
        private const int StarsPerBurst = 14;
        private const float Interval = 2.2f;
        private const float RiseSeconds = 1.1f;
        private const float GlowSeconds = 1.8f;

        [SerializeField] private Transform[] stars;

        private readonly float[] _born = new float[Bursts * StarsPerBurst];
        private readonly Vector3[] _origin = new Vector3[Bursts];
        private readonly bool[] _burst = new bool[Bursts];
        private float _started = -1f;

        public void Play()
        {
            if (_started >= 0f) return;
            // A few seconds' pause lets the last beacon have its moment.
            _started = Time.time + 2f;
            Vector3 centre = IslandsGame.Instance.Ship.transform.position;
            for (int i = 0; i < Bursts; i++)
            {
                _origin[i] = centre + new Vector3((i % 3 - 1) * 9f, 14f + i % 2 * 4f, (i % 2 * 2 - 1) * 6f);
                _burst[i] = false;
            }
        }

        private void Update()
        {
            if (_started < 0f) return;
            float time = Time.time - _started;
            if (time < 0f) return;

            var game = IslandsGame.Instance;
            bool anyLeft = false;
            for (int b = 0; b < Bursts; b++)
            {
                float age = time - b * Interval;
                if (age < RiseSeconds + GlowSeconds) anyLeft = true;
                if (age < 0f) continue;

                Vector3 ground = new Vector3(_origin[b].x, 2f, _origin[b].z);
                Transform rocket = stars[b * StarsPerBurst];
                if (age < RiseSeconds)
                {
                    Show(rocket, Vector3.Lerp(ground, _origin[b], Mathf.Sin(age / RiseSeconds * Mathf.PI * 0.5f)), 0.5f);
                    continue;
                }
                if (!_burst[b])
                {
                    _burst[b] = true;
                    game.Sound.Play(Sfx.Pop, game.Camera.transform.position, 0.8f, 0.85f + 0.08f * b);
                }

                float since = age - RiseSeconds;
                for (int s = 0; s < StarsPerBurst; s++)
                {
                    Transform star = stars[b * StarsPerBurst + s];
                    if (since >= GlowSeconds)
                    {
                        if (star.gameObject.activeSelf) star.gameObject.SetActive(false);
                        continue;
                    }
                    float angle = s * Mathf.PI * 2f / StarsPerBurst;
                    // Alternate bursts face different ways, so the rings are seen from anywhere.
                    Vector3 side = b % 2 == 0 ? Vector3.right : Vector3.forward;
                    Vector3 direction = side * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
                    float spread = 7f * (1f - Mathf.Exp(-3f * since));
                    Show(star, _origin[b] + direction * spread + Vector3.down * (since * since), 0.9f * (1f - since / GlowSeconds));
                }
            }
            if (!anyLeft) _started = -1f;
        }

        private static void Show(Transform star, Vector3 position, float size)
        {
            if (!star.gameObject.activeSelf) star.gameObject.SetActive(true);
            star.position = position;
            star.localScale = Vector3.one * size;
            star.Rotate(0f, 0f, 200f * Time.deltaTime);
        }
    }
}
