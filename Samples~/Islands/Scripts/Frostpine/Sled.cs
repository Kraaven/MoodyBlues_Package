using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>A sled ride down a path to the shore, steering through snow piles.</summary>
    public sealed class Sled : Interactable, IActivity
    {
        private const float TopSpeed = 9f;
        private const float HalfWidth = 1.4f;

        [SerializeField] private Vector3[] path;
        [SerializeField] private Transform seat;
        [SerializeField] private Hittable[] piles;

        private int _next;
        private float _speed, _offset, _returnAt = -1f;
        private Vector3 _onPath;

        public string Hint => "A/D  Steer";

        public CameraView View => new CameraView { Distance = 7f, Height = 1.5f, FieldOfView = 66f };

        private void Awake() => ToTop();

        public override string Prompt(IslanderPlayer player) => _returnAt < 0f ? "Ride the sled" : null;

        public override void Use(IslanderPlayer player)
        {
            if (player.Held != null) player.PutDown();
            player.Begin(this);
            player.Controller.enabled = false;
            player.transform.SetParent(seat, true);
            player.transform.position = seat.position;
            player.Anim.Forget();
            player.Anim.Play("sit");
            _next = 1;
            _speed = 1f;
            _offset = 0f;
            _onPath = path[0];
            IslandsGame.Instance.Sound.Play(Sfx.Whoosh, transform.position);
        }

        public void Tick(IslanderPlayer player)
        {
            float step = Time.deltaTime;
            _speed = Mathf.MoveTowards(_speed, TopSpeed, 4f * step);
            _onPath = Vector3.MoveTowards(_onPath, path[_next], _speed * step);

            Vector3 heading = path[_next] - path[_next - 1];
            Vector3 flat = Vector3.ProjectOnPlane(heading, Vector3.up).normalized;
            _offset = Mathf.Clamp(_offset + IslandsInput.Move.x * 3f * step, -HalfWidth, HalfWidth);
            Vector3 position = _onPath + Vector3.Cross(Vector3.up, flat) * _offset;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(heading));
            player.Model.rotation = Quaternion.LookRotation(flat);

            for (int i = 0; i < piles.Length; i++)
            {
                if (!piles[i].IsDown && Vector3.Distance(piles[i].transform.position, position) < 1f) piles[i].Hit(heading.normalized * _speed);
            }
            if (Random.value < _speed * step)
                IslandsGame.Instance.Effects.Emit(Fx.Snow, position - flat * 0.6f, Vector3.up, 0.25f, 0.05f, 0.5f, 3f);

            if ((_onPath - path[_next]).sqrMagnitude > 0.01f) return;
            if (++_next >= path.Length) Cancel(player);
        }

        public void Cancel(IslanderPlayer player)
        {
            player.transform.SetParent(null, true);
            player.transform.position = transform.position + Vector3.up * 0.2f;
            player.Controller.enabled = true;
            player.End();
            _returnAt = Time.time + 5f;
            IslandsGame.Instance.Journal.Did("Sledded down to the shore");
        }

        private void Update()
        {
            // The sled walks back up once the rider has moved away.
            if (_returnAt >= 0f && Time.time > _returnAt &&
                Vector3.Distance(IslandsGame.Instance.Player.transform.position, transform.position) > 3f)
            {
                _returnAt = -1f;
                ToTop();
            }
        }

        private void ToTop() => transform.SetPositionAndRotation(path[0], Quaternion.LookRotation(path[1] - path[0]));
    }
}
