using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Every burst, puff and warning ring: small opaque meshes that move and scale, because particle
    /// systems are not part of a replay. Instances are made on first use and then reused.
    /// </summary>
    public sealed class EffectPool : MonoBehaviour
    {
        [SerializeField] private Transform root;
        [SerializeField] private int maxPerKind = 24;

        private enum Shape { Pop, Shrink, Grow }

        private sealed class Effect
        {
            public Transform Transform;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Gravity;
            public float Age;
            public float Life;
            public float Size;
            public Shape Shape;
            public int Generation;
        }

        /// <summary>Identifies one running effect, even after its instance has been reused.</summary>
        public readonly struct Handle
        {
            internal readonly EffectKind Kind;
            internal readonly int Index, Generation;

            internal Handle(EffectKind kind, int index, int generation)
            {
                Kind = kind;
                Index = index;
                Generation = generation;
            }
        }

        private readonly Dictionary<EffectKind, List<Effect>> _effects = new Dictionary<EffectKind, List<Effect>>();
        private DungeonPalette _palette;

        public void Bind(DungeonPalette palette) => _palette = palette;

        /// <summary>A barrel coming apart.</summary>
        public void Planks(Vector3 position)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 velocity = Around(i, 4, 3f) + Vector3.up * Random.Range(4f, 6f);
                Launch(EffectKind.Plank, position + Vector3.up * 0.6f, velocity, 14f, 0.8f, 1f, Shape.Shrink,
                    Random.insideUnitSphere * 540f);
            }
        }

        public void Dust(Vector3 position, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Launch(EffectKind.Puff, position + Vector3.up * 0.3f, Around(i, count, 1.6f) + Vector3.up * 0.8f, 0f, 0.6f,
                    Random.Range(0.35f, 0.6f), Shape.Pop, Vector3.zero);
            }
        }

        public void Stars(Vector3 position, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                Launch(EffectKind.Star, position, Around(i, count, 4f) + Vector3.up * Random.Range(1f, 3f), 8f, 0.35f, size,
                    Shape.Pop, new Vector3(0f, 0f, 360f));
            }
        }

        public void Heart(Vector3 position) =>
            Launch(EffectKind.Heart, position, Vector3.up * 1.4f, 0f, 1.3f, 0.7f, Shape.Pop, new Vector3(0f, 200f, 0f));

        /// <summary>The ring under a skeleton that is about to strike. It grows until the blow lands.</summary>
        public Handle Warning(Vector3 floor, float duration, float size) =>
            Launch(EffectKind.Warning, floor + Vector3.up * 0.06f, Vector3.zero, 0f, duration, size, Shape.Grow, Vector3.zero);

        public void Cancel(Handle handle)
        {
            if (!_effects.TryGetValue(handle.Kind, out List<Effect> pool) || handle.Index >= pool.Count) return;

            Effect effect = pool[handle.Index];
            if (effect.Generation == handle.Generation) effect.Transform.gameObject.SetActive(false);
        }

        public void Clear()
        {
            foreach (List<Effect> pool in _effects.Values)
            {
                foreach (Effect effect in pool) effect.Transform.gameObject.SetActive(false);
            }
        }

        public void Tick(float dt)
        {
            foreach (KeyValuePair<EffectKind, List<Effect>> pool in _effects)
            {
                foreach (Effect effect in pool.Value)
                {
                    if (!effect.Transform.gameObject.activeSelf) continue;

                    effect.Age += dt;
                    float t = effect.Age / effect.Life;
                    if (t >= 1f)
                    {
                        effect.Transform.gameObject.SetActive(false);
                        continue;
                    }

                    effect.Velocity += Vector3.down * (effect.Gravity * dt);
                    effect.Transform.position += effect.Velocity * dt;
                    effect.Transform.Rotate(effect.Spin * dt, Space.Self);
                    effect.Transform.localScale = Vector3.one * (effect.Size * Scale(effect.Shape, t));
                }
            }
        }

        private Handle Launch(EffectKind kind, Vector3 position, Vector3 velocity, float gravity, float life,
            float size, Shape shape, Vector3 spin)
        {
            if (!_effects.TryGetValue(kind, out List<Effect> pool)) _effects[kind] = pool = new List<Effect>(maxPerKind);

            int index = FreeIndex(kind, pool);
            Effect effect = pool[index];
            effect.Velocity = velocity;
            effect.Gravity = gravity;
            effect.Spin = spin;
            effect.Age = 0f;
            effect.Life = life;
            effect.Size = size;
            effect.Shape = shape;
            effect.Generation++;
            effect.Transform.SetPositionAndRotation(position, Quaternion.identity);
            effect.Transform.localScale = Vector3.one * (size * Scale(shape, 0f));
            effect.Transform.gameObject.SetActive(true);
            return new Handle(kind, index, effect.Generation);
        }

        // A free instance, a new one while there is room, and otherwise the oldest.
        private int FreeIndex(EffectKind kind, List<Effect> pool)
        {
            int oldest = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                if (!pool[i].Transform.gameObject.activeSelf) return i;
                if (pool[i].Age / pool[i].Life > pool[oldest].Age / pool[oldest].Life) oldest = i;
            }
            if (pool.Count >= maxPerKind) return oldest;

            pool.Add(new Effect { Transform = Instantiate(_palette.Effect(kind), root).transform });
            return pool.Count - 1;
        }

        private static float Scale(Shape shape, float t)
        {
            switch (shape)
            {
                case Shape.Pop: return Mathf.Max(0.05f, Mathf.Sin(t * Mathf.PI));
                case Shape.Grow: return Mathf.Lerp(0.25f, 1f, t);
                default: return t < 0.7f ? 1f : Mathf.Max(0.05f, 1f - (t - 0.7f) / 0.3f);
            }
        }

        private static Vector3 Around(int index, int count, float speed)
        {
            float angle = (index + Random.value * 0.5f) / count * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * speed;
        }
    }
}
