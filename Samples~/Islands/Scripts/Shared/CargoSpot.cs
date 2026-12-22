using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>
    /// A place that takes things with it when it moves. The ship's deck keeps them where they were put;
    /// a train wagon snaps them to its middle and offers itself as the target of E.
    /// </summary>
    public sealed class CargoSpot : Interactable
    {
        [SerializeField] private Transform root;
        [SerializeField] private bool snaps;
        [SerializeField] private string displayName = "wagon";

        public Transform Root => root;
        public bool Snaps => snaps;
        public override int Priority => 1;
        public override Vector3 Point => root.position;

        private Carryable Cargo => root.childCount > 0 ? root.GetComponentInChildren<Carryable>() : null;

        public override string Prompt(IslanderPlayer player) =>
            snaps && player.Held != null && Cargo == null ? "Load the " + player.Held.DisplayName + " on the " + displayName : null;

        public override void Use(IslanderPlayer player)
        {
            Take(player.Release(), root.position);
            player.Act("interact-right");
        }

        public void Take(Carryable item, Vector3 point)
        {
            item.gameObject.SetActive(true);
            item.RestOn(root, snaps ? root.position : point, Quaternion.Euler(0f, item.transform.eulerAngles.y, 0f));
            IslandsGame.Instance.Sound.Play(Sfx.Thud, root.position, 0.4f, 1.3f);
        }
    }
}
