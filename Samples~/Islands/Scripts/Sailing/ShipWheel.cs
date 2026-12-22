using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>The wheel. The player becomes part of the ship while steering.</summary>
    public sealed class ShipWheel : Interactable, IActivity
    {
        [SerializeField] private Ship ship;

        private bool _docking;
        private int _startFrame;
        private float _lastForward;

        public string Hint
        {
            get
            {
                if (_docking) return string.Empty;
                return ship.DockInRange() != null
                    ? "E  Dock    Q  Leave the wheel"
                    : "W/S  Sail    A/D  Steer    E  Leave the wheel";
            }
        }

        public CameraView View => new CameraView
        {
            Distance = Mathf.Lerp(11f, 16f, ship.Speed / Ship.TopSpeed),
            Height = 4f,
            FieldOfView = Mathf.Lerp(55f, 66f, ship.Speed / Ship.TopSpeed)
        };

        public override string Prompt(IslanderPlayer player) => ship.Sliding ? null : "Take the wheel";

        public override void Use(IslanderPlayer player)
        {
            if (player.Held != null) player.PutDown();
            player.Begin(this);
            player.Controller.enabled = false;
            player.transform.SetParent(ship.Model, true);
            player.transform.position = ship.Helm.position;
            player.Model.rotation = ship.Helm.rotation;
            player.Anim.Forget();
            player.Anim.Play("drive");
            ship.Manned = true;
            _docking = false;
            _startFrame = Time.frameCount;
            _lastForward = 0f;
        }

        public void Tick(IslanderPlayer player)
        {
            player.Model.rotation = ship.Helm.rotation;

            if (_docking)
            {
                if (!ship.Sliding) Leave(player);
                return;
            }

            Vector2 move = IslandsInput.Move;
            ship.Steer(Mathf.Abs(move.x) > 0.3f ? Mathf.Sign(move.x) : 0f);
            float forward = Mathf.Abs(move.y) > 0.6f ? Mathf.Sign(move.y) : 0f;
            if (forward != 0f && forward != _lastForward) ship.ChangeSail((int)forward);
            _lastForward = forward;

            if (Time.frameCount == _startFrame) return;
            if (IslandsInput.InteractPressed)
            {
                Dock dock = ship.DockInRange();
                if (dock != null)
                {
                    ship.MoorAt(dock, 2f);
                    _docking = true;
                }
                else Leave(player);
            }
            else if (IslandsInput.PutDownPressed) Leave(player);
        }

        public void Cancel(IslanderPlayer player) => Leave(player);

        private void Leave(IslanderPlayer player)
        {
            ship.Release();
            player.transform.SetParent(ship.transform, true);
            player.transform.position = ship.Helm.position;
            player.Controller.enabled = true;
            player.End();
        }
    }
}
