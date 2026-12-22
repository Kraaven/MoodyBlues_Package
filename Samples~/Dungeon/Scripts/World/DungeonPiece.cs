using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>One spawned object and where it belongs.</summary>
    public sealed class DungeonPiece
    {
        public readonly SpawnItem Item;
        public readonly Transform Transform;
        public readonly DungeonProp Prop;

        public DungeonPiece(SpawnItem item, Transform transform, DungeonProp prop)
        {
            Item = item;
            Transform = transform;
            Prop = prop;
        }

        /// <summary>True once the collapse or the restart has taken it away from its place.</summary>
        public bool Dropped { get; set; }
    }
}
