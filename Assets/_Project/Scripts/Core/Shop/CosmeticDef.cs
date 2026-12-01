using UnityEngine;

namespace RecruitRush
{
    public enum CosmeticKind { Skin, Map }

    /// <summary>What the shop shows for an item. Only <see cref="MetaProgress.StateOf"/> works it out.</summary>
    public enum CosmeticState { Unavailable, Locked, CanBuy, NotEnough, Owned, Equipped }

    /// <summary>
    /// One thing the shop sells: a squad skin or a roadside map. Price and unlock level live only here; what the
    /// player owns and wears lives only in <see cref="MetaProgress"/>.
    /// </summary>
    public abstract class CosmeticDef : ScriptableObject
    {
        [Tooltip("Save key. Never change it after release.")]
        public string id;
        [Tooltip("Shown in the shop.")]
        public string title;
        [Min(0)] public int price;
        [Tooltip("Level from which it can be bought.")]
        [Min(1)] public int unlockLevel = 1;
        [Tooltip("Shop card picture.")]
        public Sprite icon;

        public abstract CosmeticKind Kind { get; }

        /// <summary>
        /// Something differs from the base look. An item without content is unavailable, unless it is the base item
        /// of the catalog.
        /// </summary>
        public abstract bool HasContent { get; }
    }
}
