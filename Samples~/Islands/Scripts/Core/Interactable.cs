using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>
    /// Anything the player can use with E. Subclasses only say what the prompt is and what using it
    /// does; <see cref="Interactor"/> decides which one is meant.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        [SerializeField] private float range = 2.2f;

        public float Range => range;

        /// <summary>Where the player has to be close to.</summary>
        public virtual Vector3 Point => transform.position;

        /// <summary>Above 0 for things that want what is in the player's hands, so they win over the rest.</summary>
        public virtual int Priority => 0;

        /// <summary>What E would do right now, such as "Ring the bell", or null if nothing.</summary>
        public abstract string Prompt(IslanderPlayer player);

        public abstract void Use(IslanderPlayer player);

        protected virtual void OnEnable() => All.Add(this);

        protected virtual void OnDisable() => All.Remove(this);
    }
}
