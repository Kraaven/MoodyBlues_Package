using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>The props that are standing in the dungeon right now.</summary>
    public sealed class PropRegistry
    {
        private readonly List<DungeonProp> _props = new List<DungeonProp>(128);

        public void Add(DungeonProp prop) => _props.Add(prop);

        public void Clear() => _props.Clear();

        public void Tick(float dt)
        {
            // Index loop: a broken barrel may add a coin while this runs.
            for (int i = 0; i < _props.Count; i++)
            {
                if (IsLive(_props[i])) _props[i].Tick(dt);
            }
        }

        public int Strike(in Strike strike)
        {
            int hits = 0;
            for (int i = 0; i < _props.Count; i++)
            {
                if (IsLive(_props[i]) && _props[i].TakeStrike(strike)) hits++;
            }
            return hits;
        }

        /// <summary>The closest prop that offers an interaction from here, or null.</summary>
        public DungeonProp Interactable(Vector3 from)
        {
            DungeonProp best = null;
            float bestDistance = float.MaxValue;
            foreach (DungeonProp prop in _props)
            {
                if (!IsLive(prop) || prop.Prompt == null) continue;

                float distance = Flat.Distance(from, prop.transform.position);
                if (distance > prop.Reach || distance >= bestDistance) continue;
                best = prop;
                bestDistance = distance;
            }
            return best;
        }

        private static bool IsLive(DungeonProp prop) => prop != null && prop.isActiveAndEnabled;
    }
}
