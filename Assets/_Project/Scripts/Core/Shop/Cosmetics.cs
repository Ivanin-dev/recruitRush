using System;
using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// The looks the game shows right now: what the player equipped, or what is being tried on in the shop.
    /// Read <see cref="Skin"/> and <see cref="Map"/> when you spawn, and subscribe to the change events to follow
    /// later switches. These are static events: unsubscribe in OnDisable / OnDestroy.
    /// </summary>
    public static class Cosmetics
    {
        public static ShopCatalog Catalog { get; private set; }
        /// <summary>Skin to show; the base skin is empty. Null only before <see cref="Init"/> or without a catalog.</summary>
        public static SkinDef Skin { get; private set; }
        /// <summary>Map to show; same rules as <see cref="Skin"/>.</summary>
        public static MapDef Map { get; private set; }

        public static event Action SkinChanged;
        public static event Action MapChanged;

        static SkinDef triedSkin;
        static MapDef triedMap;
        static readonly HashSet<CosmeticDef> Reported = new();

        // Domain reload is off in this project, so statics would survive from one Play session into the next.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Catalog = null;
            Skin = triedSkin = null;
            Map = triedMap = null;
            SkinChanged = MapChanged = null;
            Reported.Clear();
        }

        /// <summary>
        /// Called by GameManager before anything spawns. Drops any preview and raises no events.
        /// </summary>
        public static void Init(ShopCatalog catalog)
        {
            Catalog = catalog;
            triedSkin = null;
            triedMap = null;
            Reported.Clear();
            if (!catalog || !catalog.IsValid)
                Debug.LogError("[SHOP] The catalog is missing or broken (GameAssets.catalog).", catalog);
            Skin = MetaProgress.Equipped(CosmeticKind.Skin) as SkinDef;
            Map = MetaProgress.Equipped(CosmeticKind.Map) as MapDef;
        }

        /// <summary>Listed in the catalog, with a save id, and either the base item or one with content.</summary>
        public static bool IsAvailable(CosmeticDef def) =>
            def && Catalog && Catalog.Find(def.Kind, def.id) == def &&
            (def == Catalog.Base(def.Kind) || def.HasContent);

        /// <summary>Logs, once per item, why it can't be shown or bought.</summary>
        public static void ReportUnavailable(CosmeticDef def)
        {
            if (def && Reported.Add(def))
                Debug.LogError($"[SHOP] {def.name} is unavailable (empty, without an id or not in the catalog): " +
                               "the base look is shown.", def);
        }

        /// <summary>
        /// Shows an item without saving anything; an unavailable one shows the base look. Does nothing before
        /// <see cref="Init"/>.
        /// </summary>
        public static void Preview(CosmeticDef def)
        {
            if (!def || !Catalog) return;
            if (!IsAvailable(def))
            {
                ReportUnavailable(def);
                def = Catalog.Base(def.Kind);
            }
            if (def is SkinDef skin) triedSkin = skin;
            else if (def is MapDef map) triedMap = map;
            Apply();
        }

        /// <summary>Back to the equipped looks.</summary>
        public static void Revert()
        {
            triedSkin = null;
            triedMap = null;
            Apply();
        }

        /// <summary>For <see cref="MetaProgress"/>: a newly equipped item replaces a preview of the same kind.</summary>
        internal static void OnEquipped(CosmeticKind kind)
        {
            if (kind == CosmeticKind.Skin) triedSkin = null;
            else triedMap = null;
            Apply();
        }

        static void Apply()
        {
            var skin = triedSkin ? triedSkin : MetaProgress.Equipped(CosmeticKind.Skin) as SkinDef;
            var map = triedMap ? triedMap : MetaProgress.Equipped(CosmeticKind.Map) as MapDef;
            bool newSkin = skin != Skin, newMap = map != Map;
            // Both are set before either event, so a subscriber always reads the current pair.
            Skin = skin;
            Map = map;
            if (newSkin) SkinChanged?.Invoke();
            if (newMap) MapChanged?.Invoke();
        }
    }
}
