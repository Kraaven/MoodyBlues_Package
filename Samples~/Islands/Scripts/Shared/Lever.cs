using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>Something a lever works: the toy train, the bowling pins.</summary>
    public interface ILeverTarget
    {
        string LeverPrompt { get; }
        void Pull();
    }

    /// <summary>A lever whose handle tips over each time it is pulled.</summary>
    public sealed class Lever : Interactable
    {
        [SerializeField] private Transform handle;
        [SerializeField] private MonoBehaviour target;

        private float _angle = -35f;

        public override string Prompt(IslanderPlayer player) => ((ILeverTarget)target).LeverPrompt;

        public override void Use(IslanderPlayer player)
        {
            _angle = -_angle;
            player.Act("interact-right");
            IslandsGame.Instance.Sound.Play(Sfx.Clack, transform.position, 1f, 0.7f);
            ((ILeverTarget)target).Pull();
        }

        private void Update()
        {
            Quaternion wanted = Quaternion.Euler(_angle, 0f, 0f);
            if (handle.localRotation != wanted) handle.localRotation = Quaternion.RotateTowards(handle.localRotation, wanted, 240f * Time.deltaTime);
        }
    }
}
