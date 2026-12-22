using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>Third person camera, and the slow circle behind the title screen.</summary>
    public sealed class OrbitCamera : MonoBehaviour
    {
        [SerializeField] private Camera lens;

        private float _yaw = 30f, _pitch = 18f, _distance = 6f, _kick, _lastLook;
        private Vector3 _pivot, _orbitCentre;
        private bool _orbiting;

        public float Yaw => _yaw;

        public void Orbit(Vector3 centre)
        {
            _orbiting = true;
            _orbitCentre = centre;
        }

        public void Follow()
        {
            if (!_orbiting) return;
            _orbiting = false;
            _distance = 5f;
            _pivot = IslandsGame.Instance.Player.transform.position + Vector3.up;
        }

        /// <summary>A short shake, for the cannon.</summary>
        public void Kick(float amount = 0.25f) => _kick = amount;

        private void LateUpdate()
        {
            var game = IslandsGame.Instance;
            float step = Time.deltaTime;

            if (_orbiting)
            {
                float angle = Time.time * 5f;
                Quaternion around = Quaternion.Euler(22f, angle, 0f);
                transform.SetPositionAndRotation(_orbitCentre + around * new Vector3(0f, 0f, -55f), around);
                return;
            }

            IslanderPlayer player = game.Player;
            CameraView view = player.Activity != null ? player.Activity.View : CameraView.OnFoot;

            if (game.Phase == GamePhase.Playing)
            {
                Vector2 look = IslandsInput.Look;
                _yaw += look.x;
                _pitch = Mathf.Clamp(_pitch - look.y, -10f, 65f);
                if (look.sqrMagnitude > 0.01f) _lastLook = Time.time;
                // At the wheel the camera drifts back behind the ship when left alone.
                else if (player.Activity is ShipWheel && Time.time - _lastLook > 1.5f)
                    _yaw = Mathf.LerpAngle(_yaw, game.Ship.transform.eulerAngles.y, 1f - Mathf.Exp(-1.2f * step));
            }
            else if (game.Phase == GamePhase.FallingAsleep || game.Phase == GamePhase.DayCard)
            {
                // Look down on the sleeper.
                _pitch = Mathf.Lerp(_pitch, 40f, 1f - Mathf.Exp(-2f * step));
                view = new CameraView { Distance = 4.5f, Height = 0.6f, FieldOfView = 50f };
            }

            float ease = 1f - Mathf.Exp(-12f * step);
            Vector3 target = player.transform.position + Vector3.up * view.Height;
            // Far jumps (boarding, falling in) should not swoop across the island.
            _pivot = (target - _pivot).sqrMagnitude > 100f ? target : Vector3.Lerp(_pivot, target, ease);

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 back = rotation * Vector3.back;
            float wanted = view.Distance;
            // Don't go through things. The ship's own rails and mast are ignored while aboard.
            Transform aboard = player.transform.parent;
            if (Probe.Cast(_pivot, back, wanted, 0.25f, aboard != null ? game.Ship.transform : player.transform, out RaycastHit hit))
                wanted = Mathf.Max(1.2f, hit.distance);
            _distance = wanted < _distance ? wanted : Mathf.Lerp(_distance, wanted, 1f - Mathf.Exp(-4f * step));

            Vector3 position = _pivot + back * _distance;
            position.y = Mathf.Max(position.y, 0.4f);
            _kick = Mathf.MoveTowards(_kick, 0f, step);
            if (_kick > 0f) position += Random.insideUnitSphere * _kick;

            transform.SetPositionAndRotation(position, rotation);
            lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, view.FieldOfView, ease * 0.3f);
        }
    }
}
