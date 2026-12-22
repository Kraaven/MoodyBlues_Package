using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>A heap of snow to make snowballs from.</summary>
    public sealed class SnowballPile : Interactable
    {
        [SerializeField] private Snowball snowball;

        public override string Prompt(IslanderPlayer player) => player.Held == null ? "Make a snowball" : null;

        public override void Use(IslanderPlayer player)
        {
            Snowball.MakeRoom();
            Snowball ball = Instantiate(snowball, transform.position + Vector3.up * 0.5f, Quaternion.identity);
            player.PickUp(ball.Item);
            IslandsGame.Instance.Effects.Burst(Fx.Snow, transform.position + Vector3.up * 0.3f, 5, 1.5f, 0.15f, 0.5f);
        }
    }
}
