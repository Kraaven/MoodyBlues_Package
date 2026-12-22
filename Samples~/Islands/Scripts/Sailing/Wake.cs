using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>Foam rings left behind and spray at the bow, from small pooled meshes.</summary>
    public sealed class Wake : MonoBehaviour
    {
        private const float RingSeconds = 3f;
        private const float SpraySeconds = 0.6f;

        [SerializeField] private Ship ship;
        [SerializeField] private Transform[] rings;
        [SerializeField] private Transform[] spray;
        [SerializeField] private Transform stern;
        [SerializeField] private Transform bow;

        private float[] _ringAge, _sprayAge;
        private Vector3[] _sprayVelocity;
        private float _nextRing, _nextSpray;
        private int _ring, _drop;

        private void Awake()
        {
            _ringAge = new float[rings.Length];
            _sprayAge = new float[spray.Length];
            _sprayVelocity = new Vector3[spray.Length];
        }

        private void Update()
        {
            float step = Time.deltaTime;
            if (ship.Speed > 3f && Time.time >= _nextRing)
            {
                _nextRing = Time.time + 2.2f / ship.Speed;
                _ringAge[_ring] = 0.001f;
                rings[_ring].position = new Vector3(stern.position.x, 0.05f, stern.position.z);
                rings[_ring].gameObject.SetActive(true);
                _ring = (_ring + 1) % rings.Length;
            }

            if (ship.Speed > 7f && Time.time >= _nextSpray)
            {
                _nextSpray = Time.time + 0.12f;
                float side = _drop % 2 == 0 ? -1f : 1f;
                _sprayAge[_drop] = 0.001f;
                _sprayVelocity[_drop] = ship.transform.right * (side * 2.2f) + Vector3.up * 2.5f + ship.transform.forward * (ship.Speed * 0.5f);
                spray[_drop].position = bow.position + ship.transform.right * side;
                spray[_drop].gameObject.SetActive(true);
                _drop = (_drop + 1) % spray.Length;
            }

            for (int i = 0; i < rings.Length; i++)
            {
                if (_ringAge[i] <= 0f) continue;
                _ringAge[i] += step;
                float t = _ringAge[i] / RingSeconds;
                if (t >= 1f)
                {
                    _ringAge[i] = 0f;
                    rings[i].gameObject.SetActive(false);
                    continue;
                }
                float size = Mathf.Lerp(1.5f, 6f, t);
                rings[i].localScale = new Vector3(size, 1f, size);
                Vector3 position = rings[i].position;
                position.y = Mathf.Lerp(0.06f, -0.03f, t);
                rings[i].position = position;
            }

            for (int i = 0; i < spray.Length; i++)
            {
                if (_sprayAge[i] <= 0f) continue;
                _sprayAge[i] += step;
                if (_sprayAge[i] >= SpraySeconds)
                {
                    _sprayAge[i] = 0f;
                    spray[i].gameObject.SetActive(false);
                    continue;
                }
                _sprayVelocity[i].y -= 9f * step;
                spray[i].position += _sprayVelocity[i] * step;
                spray[i].localScale = Vector3.one * (0.45f * (1f - _sprayAge[i] / SpraySeconds) + 0.1f);
            }
        }
    }
}
