using System;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// A uniform for the player's squad. Every empty field keeps what the unit prefab has, so the base skin is
    /// empty. Enemies never wear it.
    /// </summary>
    [CreateAssetMenu(menuName = "Recruit Rush/Shop/Skin")]
    public class SkinDef : CosmeticDef
    {
        /// <summary>Meshes of one unit; null = as in the prefab.</summary>
        [Serializable]
        public struct Look
        {
            public Mesh head;
            public Mesh headExtra;
            public Mesh back;

            public bool IsEmpty => !head && !headExtra && !back;
        }

        [Tooltip("Shared by every unit wearing the skin (no per-unit copies). Empty = the prefab's material.")]
        public Material material;
        [Tooltip("Squad soldiers, and the recruits waiting on the road or on crates.")]
        public Look soldier;
        public Look commander;

        public override CosmeticKind Kind => CosmeticKind.Skin;
        public override bool HasContent => material || !soldier.IsEmpty || !commander.IsEmpty;
    }
}
