using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>A cannon that fires anything carryable, or the player.</summary>
    public sealed class Cannon : Interactable, IActivity
    {
        private const float YawLimit = 60f;
        private const float TurnRate = 45f;

        [SerializeField] private Transform turntable;
        [SerializeField] private Transform barrel;
        [SerializeField] private Transform muzzle;
        [SerializeField] private float shotSpeed = 13f;

        private Carryable _loaded;
        private bool _playerInside;
        private float _yaw, _recoil;
        private Vector3 _barrelRest;
        private int _startFrame;
        private IslanderPlayer _gunner;

        public override int Priority => _gunner == null && IslandsGame.Instance.Player.Held != null ? 1 : 0;

        public string Hint => _playerInside
            ? "A/D  Turn    E  Fire yourself    Q  Climb out"
            : "A/D  Turn    E  Fire    Q  Step back";

        public CameraView View => new CameraView { Distance = 7f, Height = 2.2f, FieldOfView = 60f };

        private void Awake() => _barrelRest = barrel.localPosition;

        public override string Prompt(IslanderPlayer player)
        {
            if (player.Held != null) return _loaded == null ? "Load the " + player.Held.DisplayName + " into the cannon" : null;
            return _loaded != null ? "Fire the cannon" : "Climb into the cannon";
        }

        public override void Use(IslanderPlayer player)
        {
            if (player.Held != null)
            {
                _loaded = player.Release();
                _loaded.Stow(muzzle);
                IslandsGame.Instance.Sound.Play(Sfx.Thud, transform.position, 0.8f, 0.8f);
            }
            else if (_loaded == null)
            {
                _playerInside = true;
            }

            player.Begin(this);
            _gunner = player;
            _startFrame = Time.frameCount;
            player.Controller.enabled = false;
            if (_playerInside)
            {
                player.ShowModel(false);
                player.transform.SetParent(turntable, true);
                player.transform.position = turntable.position;
            }
            else
            {
                // Stand behind the breech.
                Vector3 behind = turntable.position - turntable.forward * 1.5f;
                if (Probe.Ground(behind, transform, out RaycastHit hit, 1f, 2f)) behind.y = hit.point.y;
                player.transform.position = behind;
                player.Face(turntable.forward);
                player.Anim.Play("holding-both");
            }
        }

        public void Tick(IslanderPlayer player)
        {
            float turn = IslandsInput.Move.x;
            if (turn != 0f)
            {
                _yaw = Mathf.Clamp(_yaw + turn * TurnRate * Time.deltaTime, -YawLimit, YawLimit);
                turntable.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            }

            if (Time.frameCount == _startFrame) return;
            if (IslandsInput.InteractPressed || IslandsInput.UsePressed) Fire(player);
            else if (IslandsInput.PutDownPressed) Cancel(player);
        }

        public void Cancel(IslanderPlayer player)
        {
            if (_playerInside)
            {
                _playerInside = false;
                StepOut(player);
                Vector3 beside = turntable.position - turntable.forward * 1.5f;
                if (Probe.Ground(beside, transform, out RaycastHit hit, 1f, 3f)) beside.y = hit.point.y;
                player.transform.position = beside;
            }
            player.Controller.enabled = true;
            _gunner = null;
            player.End();
        }

        private void StepOut(IslanderPlayer player)
        {
            Ship ship = GetComponentInParent<Ship>();
            player.transform.SetParent(ship != null ? ship.transform : null, true);
            player.ShowModel(true);
        }

        private void Fire(IslanderPlayer player)
        {
            var game = IslandsGame.Instance;
            Vector3 velocity = muzzle.forward * shotSpeed;
            string ammunition;

            if (_playerInside)
            {
                _playerInside = false;
                ammunition = "yourself";
                StepOut(player);
                player.transform.position = muzzle.position;
                player.Face(muzzle.forward);
                _gunner = null;
                player.Begin(new CannonFlight(player, velocity));
            }
            else
            {
                if (_loaded == null) return;
                ammunition = "a " + _loaded.DisplayName;
                _loaded.Launch(muzzle.position, velocity);
                _loaded = null;
                Cancel(player);
                player.Act("emote-yes", 0.67f);
            }

            _recoil = 1f;
            game.Sound.Play(Sfx.Boom, muzzle.position);
            game.Camera.Kick(0.35f);
            for (int i = 0; i < 6; i++)
                game.Effects.Emit(Fx.Puff, muzzle.position, muzzle.forward * (1f + i * 0.5f) + Random.insideUnitSphere * 0.6f, 0.3f, 1f, 0.9f);
            game.Journal.Did("Fired " + ammunition + " from the cannon");
        }

        private void Update()
        {
            if (_recoil <= 0f) return;
            _recoil = Mathf.MoveTowards(_recoil, 0f, Time.deltaTime * 2.5f);
            barrel.localPosition = _barrelRest + Vector3.back * (0.35f * _recoil * _recoil);
        }
    }
}
