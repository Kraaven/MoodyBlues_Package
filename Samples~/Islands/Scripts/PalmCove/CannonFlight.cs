using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>The player as a cannonball: tumbling through the air until something stops them.</summary>
    public sealed class CannonFlight : IActivity
    {
        private const float Gravity = 9.81f;
        private const float Radius = 0.35f;

        private readonly Quaternion _upright;
        private Vector3 _velocity;
        private float _time;

        public CannonFlight(IslanderPlayer player, Vector3 velocity)
        {
            _velocity = velocity;
            _upright = player.Model.localRotation;
            player.Controller.enabled = false;
            // Fired from the deck cannon, the player leaves the ship behind.
            player.transform.SetParent(null, true);
            player.Anim.Forget();
            player.Anim.Play("jump");
        }

        public string Hint => "Wheee!";

        public CameraView View => new CameraView { Distance = 8f, Height = 1f, FieldOfView = 68f };

        public void Tick(IslanderPlayer player)
        {
            float step = Time.deltaTime;
            _time += step;
            _velocity.y -= Gravity * step;
            if (_velocity.y < 0f) player.Anim.Play("fall");
            player.Model.Rotate(400f * step, 0f, 0f, Space.Self);

            Vector3 move = _velocity * step;
            Vector3 centre = player.transform.position + Vector3.up * 0.6f;
            if (move.sqrMagnitude > 0f && Probe.Cast(centre, move.normalized, move.magnitude, Radius, player.transform, out RaycastHit hit))
            {
                var target = hit.collider.GetComponentInParent<Hittable>();
                if (target != null) target.Hit(_velocity);
                if (hit.normal.y > 0.5f)
                {
                    Land(player, hit);
                    return;
                }
                // Bounced off a wall, a mast or a tree.
                _velocity = Vector3.Reflect(_velocity, hit.normal) * 0.35f;
                IslandsGame.Instance.Sound.Play(Sfx.Thud, centre);
                return;
            }

            player.transform.position += move;
            if (_time > 8f) player.FallInWater();
        }

        private void Land(IslanderPlayer player, RaycastHit hit)
        {
            var game = IslandsGame.Instance;
            player.transform.position = hit.point;
            var ship = hit.collider.GetComponentInParent<Ship>();
            if (ship != null)
            {
                player.transform.SetParent(ship.transform, true);
                game.Journal.Did("Landed on the ship from the cannon", LogColor.Green);
            }
            game.Effects.Burst(Fx.Puff, hit.point, 6, 1.5f, 0.35f, 0.5f, 2f);
            game.Sound.Play(Sfx.Thud, hit.point);
            Finish(player);
            player.Act("emote-yes", 0.67f);
        }

        public void Cancel(IslanderPlayer player) => Finish(player);

        private void Finish(IslanderPlayer player)
        {
            player.Model.localRotation = _upright;
            player.Controller.enabled = true;
            player.End();
        }
    }
}
