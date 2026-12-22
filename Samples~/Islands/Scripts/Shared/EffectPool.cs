using System;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    public enum Fx { Puff, Star, Heart, Sand, Plank, Snow, Splash, Zed }

    /// <summary>
    /// Effects made of small pooled meshes, because particle systems do not appear in a replay.
    /// The pieces are built into the scene; an effect turns some on, moves them and turns them off.
    /// </summary>
    public sealed class EffectPool : MonoBehaviour
    {
        [Serializable]
        private struct Set
        {
            public Fx kind;
            public Transform[] pieces;
        }

        private struct Piece
        {
            public Transform Transform;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Gravity, Age, Life, StartSize, EndSize;
        }

        [SerializeField] private Set[] sets;

        private Piece[][] _pieces;
        private int[] _next;

        private void Awake()
        {
            int kinds = Enum.GetValues(typeof(Fx)).Length;
            _pieces = new Piece[kinds][];
            _next = new int[kinds];
            foreach (Set set in sets)
            {
                var array = new Piece[set.pieces.Length];
                for (int i = 0; i < array.Length; i++) array[i].Transform = set.pieces[i];
                _pieces[(int)set.kind] = array;
            }
        }

        /// <summary>Shows one piece, taking the oldest if all are busy.</summary>
        public void Emit(Fx kind, Vector3 position, Vector3 velocity, float startSize, float endSize, float life, float gravity = 0f)
        {
            Piece[] array = _pieces[(int)kind];
            if (array == null || array.Length == 0) return;
            int i = _next[(int)kind];
            _next[(int)kind] = (i + 1) % array.Length;

            ref Piece piece = ref array[i];
            piece.Velocity = velocity;
            piece.Gravity = gravity;
            piece.Age = 0f;
            piece.Life = life;
            piece.StartSize = startSize;
            piece.EndSize = endSize;
            bool tumbles = kind == Fx.Plank || kind == Fx.Sand || kind == Fx.Star;
            piece.Spin = tumbles ? UnityEngine.Random.insideUnitSphere * 360f : Vector3.zero;
            piece.Transform.SetPositionAndRotation(position, tumbles ? UnityEngine.Random.rotation : Quaternion.identity);
            piece.Transform.localScale = Vector3.one * startSize;
            piece.Transform.gameObject.SetActive(true);
        }

        /// <summary>A handful of pieces flying outwards and up.</summary>
        public void Burst(Fx kind, Vector3 position, int count, float speed, float size, float life, float gravity = 9f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 direction = UnityEngine.Random.onUnitSphere;
                direction.y = Mathf.Abs(direction.y) + 0.4f;
                Emit(kind, position, direction * speed, size, size * 0.3f, life, gravity);
            }
        }

        private void Update()
        {
            float step = Time.deltaTime;
            for (int k = 0; k < _pieces.Length; k++)
            {
                Piece[] array = _pieces[k];
                if (array == null) continue;
                for (int i = 0; i < array.Length; i++)
                {
                    ref Piece piece = ref array[i];
                    if (piece.Life <= 0f) continue;
                    piece.Age += step;
                    if (piece.Age >= piece.Life)
                    {
                        piece.Life = 0f;
                        piece.Transform.gameObject.SetActive(false);
                        continue;
                    }
                    piece.Velocity.y -= piece.Gravity * step;
                    piece.Transform.position += piece.Velocity * step;
                    if (piece.Spin != Vector3.zero) piece.Transform.Rotate(piece.Spin * step);
                    piece.Transform.localScale = Vector3.one * Mathf.Lerp(piece.StartSize, piece.EndSize, piece.Age / piece.Life);
                }
            }
        }
    }
}
