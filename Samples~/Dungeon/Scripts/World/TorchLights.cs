using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// A dungeon has dozens of torches but URP should not light that many, so a few point lights are
    /// shared between them. The lamps are sticky: a replay records where each one is and interpolates
    /// its movement, so lamps that swap torches would be seen flying across the room. A lamp therefore
    /// keeps its torch for as long as it can, and only moves while its GameObject is switched off,
    /// which the replay also records. Light.enabled, intensity and range are not recorded.
    /// </summary>
    public sealed class TorchLights : MonoBehaviour
    {
        [SerializeField] private Light[] lights;
        [SerializeField] private Light playerLight;
        [SerializeField] private float refreshSeconds = 0.25f;
        [Tooltip("Above the wall tops, or it would leave a bright spot on them.")]
        [SerializeField] private float playerLightHeight = 3.8f;
        [Tooltip("From the torch's mounting point to its flame, away from the wall.")]
        [SerializeField] private Vector3 flameOffset = new Vector3(0f, 0.6f, 0.7f);
        [Tooltip("Range and brightness multipliers while the camera shows the whole dungeon.")]
        [SerializeField] private float overviewBoost = 1.8f;
        [Tooltip("A lamp stays on its torch while it is among this many more than there are lamps.")]
        [SerializeField] private int keepExtra = 3;
        [SerializeField] private float fadeSeconds = 0.3f;
        [Tooltip("How long a lamp stays off and still before it moves. A replay takes 0.25 s to fade it out.")]
        [SerializeField] private float hiddenSeconds = 0.35f;
        [Tooltip("How long a moved lamp stays off before it lights. A replay samples positions less often than " +
                 "switching, so both in one frame could show the lamp sliding.")]
        [SerializeField] private float settleSeconds = 0.1f;

        private sealed class Lamp
        {
            public Light Light;
            /// <summary>Null while the lamp is off and waiting for a torch.</summary>
            public DungeonPiece Torch;
            public bool Leaving;
            public float Level;
            public float Dark;
            public float Settled;
        }

        private readonly List<DungeonPiece> _torches = new List<DungeonPiece>(64);
        private Lamp[] _lamps;
        // The torches closest to the player, nearest first: one per lamp, plus keepExtra.
        private DungeonPiece[] _nearest;
        private float[] _nearestDistance;
        private float _untilRefresh;
        private float _range;
        private float _intensity;
        private bool _overview;

        private void Awake()
        {
            _lamps = new Lamp[lights.Length];
            for (int i = 0; i < lights.Length; i++)
            {
                // Only the GameObject switches a lamp on and off.
                lights[i].enabled = true;
                _lamps[i] = new Lamp { Light = lights[i] };
            }
            _nearest = new DungeonPiece[lights.Length + keepExtra];
            _nearestDistance = new float[_nearest.Length];
            _range = lights[0].range;
            _intensity = lights[0].intensity;
            Clear();
        }

        /// <summary>In the overview the lamps spread over the whole dungeon and stay where they are put.</summary>
        public void SetOverview(bool overview)
        {
            _overview = overview;
            _untilRefresh = 0f;
            foreach (Lamp lamp in _lamps) lamp.Light.range = _range * (overview ? overviewBoost : 1f);
        }

        /// <summary>Takes note of the torches there are now. Lamps already on one stay there.</summary>
        public void Gather(IReadOnlyList<DungeonPiece> pieces)
        {
            _torches.Clear();
            foreach (DungeonPiece piece in pieces)
            {
                if (piece.Item.Kind == PieceKind.Torch) _torches.Add(piece);
            }
            _untilRefresh = 0f;
        }

        public void Clear()
        {
            _torches.Clear();
            SetOverview(false);
            foreach (Lamp lamp in _lamps) SwitchOff(lamp);
        }

        public void Tick(float dt, Vector3 player)
        {
            // It stays up when the player falls, or it would flare on the floor around the hole.
            playerLight.transform.position = new Vector3(player.x, Mathf.Max(0f, player.y) + playerLightHeight, player.z);

            foreach (Lamp lamp in _lamps) Fade(lamp, dt);

            _untilRefresh -= dt;
            if (_untilRefresh > 0f) return;
            _untilRefresh = refreshSeconds;

            if (_overview)
            {
                SpreadOneLamp();
                return;
            }

            FindNearest(player);
            ReleaseLamps(player);
            PlaceLamps();
        }

        private void Fade(Lamp lamp, float dt)
        {
            if (lamp.Torch == null)
            {
                lamp.Dark += dt;
                return;
            }

            if (!lamp.Light.gameObject.activeSelf)
            {
                Settle(lamp, dt);
                return;
            }

            lamp.Level = Mathf.MoveTowards(lamp.Level, lamp.Leaving ? 0f : 1f, dt / fadeSeconds);
            lamp.Light.intensity = _intensity * (_overview ? overviewBoost : 1f) * lamp.Level;
            if (lamp.Leaving && lamp.Level <= 0f) SwitchOff(lamp);
        }

        // The lamp is on its torch but still off, so there is nothing to fade if it has to give up now.
        private void Settle(Lamp lamp, float dt)
        {
            if (lamp.Leaving || IsGone(lamp.Torch))
            {
                SwitchOff(lamp);
                return;
            }

            lamp.Settled += dt;
            if (lamp.Settled >= settleSeconds) lamp.Light.gameObject.SetActive(true);
        }

        // Decides which lamps give up their torch. A lamp on a vanished torch always does. One that is
        // merely far away does only if a nearer torch is unlit and no other lamp is free to take it.
        private void ReleaseLamps(Vector3 player)
        {
            int unlit = 0;
            for (int i = 0; i < _lamps.Length; i++)
            {
                if (_nearest[i] != null && !IsHeld(_nearest[i])) unlit++;
            }

            int free = 0;
            foreach (Lamp lamp in _lamps)
            {
                if (lamp.Torch != null && !IsGone(lamp.Torch)) continue;
                lamp.Leaving = lamp.Torch != null;
                free++;
            }

            Lamp farthest = null;
            float farthestDistance = -1f;
            foreach (Lamp lamp in _lamps)
            {
                if (lamp.Torch == null || IsGone(lamp.Torch)) continue;

                if (IsNearby(lamp.Torch)) lamp.Leaving = false;
                else if (lamp.Leaving && free < unlit) free++;
                else
                {
                    lamp.Leaving = false;
                    float distance = (lamp.Torch.Item.Position - player).sqrMagnitude;
                    if (distance <= farthestDistance) continue;
                    farthest = lamp;
                    farthestDistance = distance;
                }
            }

            // One at a time, so the room never goes dark all at once.
            if (farthest != null && free < unlit) farthest.Leaving = true;
        }

        // A lamp that has been off long enough takes the nearest unlit torch.
        private void PlaceLamps()
        {
            int next = 0;
            foreach (Lamp lamp in _lamps)
            {
                if (!IsReady(lamp)) continue;

                while (next < _lamps.Length && (_nearest[next] == null || IsHeld(_nearest[next]))) next++;
                if (next == _lamps.Length) return;
                Place(lamp, _nearest[next]);
            }
        }

        // Overview: one lamp at a time goes to the torch farthest from those already lit.
        private void SpreadOneLamp()
        {
            foreach (Lamp lamp in _lamps)
            {
                if (!IsReady(lamp)) continue;

                DungeonPiece torch = FarthestUnlit();
                if (torch != null) Place(lamp, torch);
                return;
            }
        }

        private DungeonPiece FarthestUnlit()
        {
            DungeonPiece best = null;
            float bestDistance = -1f;
            foreach (DungeonPiece torch in _torches)
            {
                if (IsGone(torch) || IsHeld(torch)) continue;

                float distance = float.MaxValue;
                foreach (Lamp lamp in _lamps)
                {
                    if (lamp.Torch == null) continue;
                    distance = Mathf.Min(distance, (torch.Item.Position - lamp.Torch.Item.Position).sqrMagnitude);
                }
                if (distance <= bestDistance) continue;
                best = torch;
                bestDistance = distance;
            }
            return best;
        }

        // The lamp is off here, so the move is never seen. Settle switches it on a moment later.
        private void Place(Lamp lamp, DungeonPiece torch)
        {
            lamp.Torch = torch;
            lamp.Level = 0f;
            lamp.Settled = 0f;
            lamp.Light.intensity = 0f;
            // The torch may still be rising: aim for where it will end up.
            Vector3 flame = torch.Transform.TransformPoint(flameOffset) - torch.Transform.position + torch.Item.Position;
            lamp.Light.transform.position = flame;
        }

        private static void SwitchOff(Lamp lamp)
        {
            lamp.Light.gameObject.SetActive(false);
            lamp.Torch = null;
            lamp.Leaving = false;
            lamp.Level = 0f;
            lamp.Dark = 0f;
        }

        private bool IsReady(Lamp lamp) => lamp.Torch == null && lamp.Dark >= hiddenSeconds;

        // Fallen, sinking or destroyed: the torch is no longer on its wall.
        private static bool IsGone(DungeonPiece torch) =>
            torch.Dropped || torch.Transform == null || !torch.Transform.gameObject.activeSelf;

        private bool IsHeld(DungeonPiece torch)
        {
            foreach (Lamp lamp in _lamps)
            {
                if (lamp.Torch == torch) return true;
            }
            return false;
        }

        private bool IsNearby(DungeonPiece torch)
        {
            foreach (DungeonPiece near in _nearest)
            {
                if (near == torch) return true;
            }
            return false;
        }

        // Keeps the arrays sorted by distance without allocating.
        private void FindNearest(Vector3 player)
        {
            for (int i = 0; i < _nearest.Length; i++)
            {
                _nearest[i] = null;
                _nearestDistance[i] = float.MaxValue;
            }

            foreach (DungeonPiece torch in _torches)
            {
                if (!IsGone(torch)) Insert(torch, (torch.Item.Position - player).sqrMagnitude);
            }
        }

        private void Insert(DungeonPiece torch, float distance)
        {
            for (int i = 0; i < _nearest.Length; i++)
            {
                if (distance >= _nearestDistance[i]) continue;

                for (int j = _nearest.Length - 1; j > i; j--)
                {
                    _nearest[j] = _nearest[j - 1];
                    _nearestDistance[j] = _nearestDistance[j - 1];
                }
                _nearest[i] = torch;
                _nearestDistance[i] = distance;
                return;
            }
        }
    }
}
