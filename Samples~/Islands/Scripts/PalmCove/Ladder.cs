using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>A climbable ladder between the ground and a platform.</summary>
    public sealed class Ladder : Interactable, IActivity
    {
        private const float ClimbSpeed = 2f;

        [SerializeField] private Transform bottom;
        [SerializeField] private Transform top;
        [SerializeField] private Transform exit;

        private float _progress;
        private int _direction, _startFrame;

        public string Hint => "W/S  Climb    E  Let go";

        public CameraView View => new CameraView { Distance = 8f, Height = 1.5f, FieldOfView = 60f };

        public override Vector3 Point => AtTop(IslandsGame.Instance.Player) ? exit.position : bottom.position;

        private bool AtTop(IslanderPlayer player) => player.transform.position.y > (bottom.position.y + top.position.y) * 0.5f;

        public override string Prompt(IslanderPlayer player) => AtTop(player) ? "Climb down" : "Climb the ladder";

        public override void Use(IslanderPlayer player)
        {
            bool down = AtTop(player);
            _progress = down ? 1f : 0f;
            _direction = down ? -1 : 1;
            _startFrame = Time.frameCount;
            player.Begin(this);
            player.Controller.enabled = false;
            player.transform.position = down ? top.position : bottom.position;
            player.Face(bottom.forward);
        }

        public void Tick(IslanderPlayer player)
        {
            float input = IslandsInput.Move.y;
            if (Mathf.Abs(input) > 0.3f) _direction = input > 0f ? 1 : -1;
            float length = Vector3.Distance(bottom.position, top.position);
            _progress += _direction * ClimbSpeed * Time.deltaTime / length;
            player.transform.position = Vector3.Lerp(bottom.position, top.position, _progress);
            player.Anim.Play("walk");

            if (_progress >= 1f) Step(player, exit.position);
            else if (_progress <= 0f) Step(player, bottom.position - bottom.forward * 0.4f);
            else if (Time.frameCount != _startFrame && IslandsInput.InteractPressed) Cancel(player);
        }

        public void Cancel(IslanderPlayer player) => Step(player, _progress > 0.8f ? exit.position : bottom.position - bottom.forward * 0.4f);

        private void Step(IslanderPlayer player, Vector3 position)
        {
            bool arrivedOnTop = position == exit.position;
            player.transform.position = position;
            player.Controller.enabled = true;
            player.End();
            if (arrivedOnTop) IslandsGame.Instance.Journal.Did("Climbed the watch tower");
        }
    }
}
