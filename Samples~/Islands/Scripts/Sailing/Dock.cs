using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>A pier: where the ship lies, where it comes from when called, and the gangplank.</summary>
    public sealed class Dock : MonoBehaviour
    {
        public static readonly List<Dock> All = new List<Dock>();

        [SerializeField] private string islandName;
        [SerializeField] private Transform berth;
        [SerializeField] private Transform approach;
        [SerializeField] private GameObject gangplank;
        [SerializeField] private float reach = 12f;

        public string IslandName => islandName;
        public Transform Berth => berth;
        public Transform Approach => approach;
        public float Reach => reach;

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        public void SetGangplank(bool down) => gangplank.SetActive(down);
    }
}
