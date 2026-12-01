using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>Everything the shop offers, in shop order. Element 0 of each list is the free base look.</summary>
    [CreateAssetMenu(menuName = "Recruit Rush/Shop/Catalog")]
    public class ShopCatalog : ScriptableObject
    {
        public SkinDef[] skins;
        public MapDef[] maps;

        IReadOnlyList<CosmeticDef> Of(CosmeticKind kind) => kind == CosmeticKind.Skin ? skins : maps;

        public CosmeticDef Base(CosmeticKind kind) => Of(kind) is { Count: > 0 } list ? list[0] : null;

        /// <summary>The item with this save id, or null.</summary>
        public CosmeticDef Find(CosmeticKind kind, string id)
        {
            var list = Of(kind);
            if (list == null || string.IsNullOrEmpty(id)) return null;
            foreach (var def in list)
                if (def && def.id == id) return def;
            return null;
        }

        /// <summary>All assigned items, skins first.</summary>
        public IEnumerable<CosmeticDef> All
        {
            get
            {
                if (skins != null)
                    foreach (var s in skins)
                        if (s) yield return s;
                if (maps != null)
                    foreach (var m in maps)
                        if (m) yield return m;
            }
        }

        /// <summary>
        /// No lost entry, every id filled and used once across skins and maps (ownership is saved by id alone),
        /// and a free base item in each list.
        /// </summary>
        public bool IsValid
        {
            get
            {
                var ids = new HashSet<string>();
                return Valid(CosmeticKind.Skin, ids) && Valid(CosmeticKind.Map, ids);
            }
        }

        bool Valid(CosmeticKind kind, HashSet<string> ids)
        {
            var list = Of(kind);
            if (list == null || list.Count == 0) return false;
            foreach (var def in list)
                if (!def || string.IsNullOrEmpty(def.id) || !ids.Add(def.id)) return false;
            return list[0].price == 0 && list[0].unlockLevel <= 1;
        }
    }
}
