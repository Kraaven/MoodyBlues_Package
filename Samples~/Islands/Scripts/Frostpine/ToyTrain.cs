using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>A toy train running along a closed list of points. Whatever is in its wagon rides too.</summary>
    public sealed class ToyTrain : MonoBehaviour, ILeverTarget
    {
        private const float Speed = 1.8f;

        [SerializeField] private Transform[] cars;
        [Tooltip("Distance of each car behind the front of the train.")]
        [SerializeField] private float[] offsets;
        [SerializeField] private Vector3[] path;
        [SerializeField] private Sleeper sleeper;

        private float[] _lengths;
        private float _total, _travelled, _nextClack;
        private bool _running;

        public string LeverPrompt => _running ? "Stop the train" : "Start the train";

        private void Awake()
        {
            _lengths = new float[path.Length];
            for (int i = 0; i < path.Length; i++)
            {
                _lengths[i] = Vector3.Distance(path[i], path[(i + 1) % path.Length]);
                _total += _lengths[i];
            }
            Place();
        }

        public void Pull()
        {
            _running = !_running;
            if (_running) IslandsGame.Instance.Journal.Did("Drove the toy train");
        }

        private void Update()
        {
            if (!_running || !sleeper.Near) return;
            _travelled = Mathf.Repeat(_travelled + Speed * Time.deltaTime, _total);
            Place();

            if (Time.time < _nextClack) return;
            _nextClack = Time.time + 0.42f;
            IslandsGame.Instance.Sound.Play(Sfx.Clack, cars[0].position, 0.5f);
            IslandsGame.Instance.Effects.Emit(Fx.Puff, cars[0].position + Vector3.up * 1f, Vector3.up * 0.8f, 0.15f, 0.5f, 0.9f);
        }

        private void Place()
        {
            for (int i = 0; i < cars.Length; i++)
            {
                Vector3 position = Along(_travelled - offsets[i]);
                // Looking from a point just behind to one just ahead rounds off the corners.
                Vector3 heading = Along(_travelled - offsets[i] + 0.5f) - Along(_travelled - offsets[i] - 0.5f);
                cars[i].SetPositionAndRotation(position, Quaternion.LookRotation(heading));
            }
        }

        private Vector3 Along(float distance)
        {
            distance = Mathf.Repeat(distance, _total);
            int i = 0;
            while (distance > _lengths[i] && i < path.Length - 1) distance -= _lengths[i++];
            return Vector3.Lerp(path[i], path[(i + 1) % path.Length], distance / _lengths[i]);
        }
    }
}
