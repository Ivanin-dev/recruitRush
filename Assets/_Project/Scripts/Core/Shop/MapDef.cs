using System;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// A roadside theme: ground materials and decor. Every empty field keeps the field camp of
    /// Prefabs/World.prefab, so the base map is empty. Light, fog and sky belong to Game.unity: no map changes them.
    /// </summary>
    [CreateAssetMenu(menuName = "Recruit Rush/Shop/Map")]
    public class MapDef : CosmeticDef
    {
        [Serializable]
        public struct MaterialSwap
        {
            [Tooltip("Material used by the camp world.")]
            public Material from;
            [Tooltip("What this map shows instead.")]
            public Material to;
        }

        public MaterialSwap[] materials;

        [Header("Large buildings (empty = the camp ones)")]
        [Tooltip("In place of the camp tower.")]
        public GameObject tower;
        [Tooltip("In place of the barracks; no longer along the road than it is.")]
        public GameObject barracks;

        [Header("Scatter (empty = the camp ones)")]
        [Tooltip("Small props behind the barriers.")]
        public WorldBuilder.Prop[] props;
        [Tooltip("Rocks farther out.")]
        public GameObject[] farRocks;

        public override CosmeticKind Kind => CosmeticKind.Map;

        public override bool HasContent =>
            tower || barracks ||
            materials != null && Array.Exists(materials, m => m.from && m.to) ||
            props != null && Array.Exists(props, p => p != null && p.prefab) ||
            farRocks != null && Array.Exists(farRocks, r => r);
    }
}
