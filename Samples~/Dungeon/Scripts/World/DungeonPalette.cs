using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>The small effect meshes, pooled by EffectPool.</summary>
    public enum EffectKind { Plank, Puff, Star, Warning, Crystal, Heart }

    /// <summary>
    /// Every prefab the game spawns, and the look of the walls. The scene refers to this asset, which
    /// is how the MoodyBlues prefab library finds everything by itself.
    /// </summary>
    [CreateAssetMenu(menuName = "MoodyBlues Samples/Dungeon Palette")]
    public sealed class DungeonPalette : ScriptableObject
    {
        [Tooltip("One prefab per PieceKind, in enum order.")]
        [SerializeField] private GameObject[] pieces;

        [Tooltip("One prefab per EffectKind, in enum order.")]
        [SerializeField] private GameObject[] effects;

        [Tooltip("Walls and pillars are squashed to this, so the camera can see over them.")]
        [SerializeField, Range(0.3f, 1f)] private float wallHeight = 0.6f;

        [Tooltip("Doorways stay taller than the walls, so the player fits through.")]
        [SerializeField, Range(0.7f, 1f)] private float doorwayHeight = 0.8f;

        public float WallHeight => wallHeight;
        public float DoorwayHeight => doorwayHeight;

        public GameObject Piece(PieceKind kind) => pieces[(int)kind];

        public GameObject Effect(EffectKind kind) => effects[(int)kind];
    }
}
