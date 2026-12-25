using System;
using UnityEngine;

namespace BlockyTidy
{
    [CreateAssetMenu(menuName="Blocky Tidy/Item Catalog")]
    public sealed class ItemCatalog : ScriptableObject
    {
        [Serializable] public class Entry
        {
            public string name;
            public GameObject prefab;
            public Sprite icon;
            [Min(.1f)] public float scale=1;
        }

        public GameObject room;
        public GameObject workshop;
        public GameObject Room(bool alternate)=>alternate && workshop ? workshop : room;
        public Material dim;
        [Tooltip("Shared by the HUD chests, crates and sky.")]
        public Material voxel;
        [Tooltip("Soft shade under things and lantern glow.")]
        public Material soft;
        [Header("HUD models")]
        public Mesh chest;
        [Tooltip("Shut, with its hinge at the origin.")]
        public Mesh lid;
        public Mesh crate;
        [Tooltip("Stretched to fit the chests or crates.")]
        public Mesh shelf;
        [Header("Items")]
        [Tooltip("Array indices are saved group IDs. Append new entries; don't reorder existing ones.")]
        public Entry[] groups;
        public static ItemCatalog Load() => Resources.Load<ItemCatalog>("ItemCatalog");
        public Entry Get(int id)
        {
            if(id<0 || id>=groups.Length || groups[id]==null || !groups[id].prefab || !groups[id].icon ||
               !groups[id].prefab.TryGetComponent<BoxCollider>(out _) || !groups[id].prefab.TryGetComponent<MeshRenderer>(out _))
                throw new ArgumentException($"Group {id}: assign an icon and a prefab with root BoxCollider and MeshRenderer.");
            return groups[id];
        }
    }
}
