using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Base of everything in the dungeon that does something. Props are ticked by PropRegistry rather
    /// than by Unity, so they all stop together and a fallen one simply gets disabled.
    /// </summary>
    public abstract class DungeonProp : MonoBehaviour
    {
        protected IDungeonWorld World { get; private set; }

        public virtual void Bind(IDungeonWorld world) => World = world;

        public virtual void Tick(float dt)
        {
        }

        /// <summary>A sword swing. True if this prop was hit.</summary>
        public virtual bool TakeStrike(in Strike strike) => false;

        /// <summary>What the interact key would do here, or null if nothing.</summary>
        public virtual string Prompt => null;

        /// <summary>How close the player must be to interact.</summary>
        public virtual float Reach => 2.3f;

        public virtual void Interact()
        {
        }
    }
}
