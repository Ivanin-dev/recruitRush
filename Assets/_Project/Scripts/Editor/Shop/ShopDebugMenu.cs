using System.Text;
using UnityEditor;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    /// <summary>
    /// Shop testing without the shop screen. Select an item in Data/Shop, then use Recruit Rush/Shop/Debug. These
    /// commands change the real save of this computer's Editor.
    /// </summary>
    static class ShopDebugMenu
    {
        const string Menu = "Recruit Rush/Shop/Debug/";

        [MenuItem(Menu + "Try On Selected Item (Play Mode)", false, 100)]
        static void Preview()
        {
            if (!Selected(out var def)) return;
            Cosmetics.Preview(def);
            Debug.Log($"[SHOP] trying on {def.name}: showing skin={Id(Cosmetics.Skin)}, map={Id(Cosmetics.Map)}");
        }

        [MenuItem(Menu + "Revert Try-On (Play Mode)", false, 101)]
        static void Revert()
        {
            if (!Playing()) return;
            Cosmetics.Revert();
            Debug.Log($"[SHOP] showing skin={Id(Cosmetics.Skin)}, map={Id(Cosmetics.Map)}");
        }

        [MenuItem(Menu + "Buy Selected Item (Play Mode)", false, 102)]
        static void Buy()
        {
            if (!Selected(out var def)) return;
            int level = GameManager.I.Level;
            var state = MetaProgress.StateOf(def, level);
            bool ok = MetaProgress.TryBuy(def, level);
            Debug.Log($"[SHOP] buy {def.name} at level {level}: {(ok ? "bought" : "refused, " + state)}, coins={MetaProgress.Coins}");
            RefreshScreens();
        }

        [MenuItem(Menu + "Equip Selected Item (Play Mode)", false, 103)]
        static void Equip()
        {
            if (!Selected(out var def)) return;
            bool ok = MetaProgress.Equip(def);
            Debug.Log($"[SHOP] equip {def.name}: {(ok ? "done" : "refused (not owned or unavailable)")}");
            RefreshScreens();
        }

        [MenuItem(Menu + "Give 100 Coins", false, 200)]
        static void Give100() => SetCoins(MetaProgress.Coins + 100);

        [MenuItem(Menu + "Give 1000 Coins", false, 201)]
        static void Give1000() => SetCoins(MetaProgress.Coins + 1000);

        [MenuItem(Menu + "Set Coins To 0", false, 202)]
        static void ZeroCoins() => SetCoins(0);

        [MenuItem(Menu + "Reset Purchases", false, 203)]
        static void ResetPurchases()
        {
            var catalog = Catalog();
            if (!catalog) return;
            MetaProgress.ResetPurchases(catalog);
            if (Application.isPlaying) Cosmetics.Revert();
            Debug.Log("[SHOP] purchases and choices forgotten; coins kept.");
            RefreshScreens();
        }

        [MenuItem(Menu + "Log State (Play Mode)", false, 300)]
        static void LogState()
        {
            if (!Playing()) return;
            int level = GameManager.I.Level;
            var text = new StringBuilder($"[SHOP] level {level}, coins {MetaProgress.Coins}");
            foreach (var def in Cosmetics.Catalog.All)
                text.Append($"\n{def.id}: {MetaProgress.StateOf(def, level)} (price {def.price}, level {def.unlockLevel})");
            text.Append($"\nshowing skin={Id(Cosmetics.Skin)}, map={Id(Cosmetics.Map)}");
            Debug.Log(text.ToString());
        }

        static void SetCoins(int value)
        {
            MetaProgress.Coins = value;
            PlayerPrefs.Save();
            Debug.Log($"[SHOP] coins={MetaProgress.Coins}");
            RefreshScreens();
        }

        static void RefreshScreens()
        {
            var game = Application.isPlaying ? GameManager.I : null;
            if (!game || !game.UI) return;
            game.UI.SetCoins(MetaProgress.Coins, false);
            if (game.UI.LobbyVisible) game.UI.RefreshLobby();
            game.UI.RefreshShop();
        }

        static bool Playing()
        {
            if (Application.isPlaying && GameManager.I && Cosmetics.Catalog) return true;
            Debug.LogWarning("[SHOP] Enter Play Mode in the Game scene first.");
            return false;
        }

        static bool Selected(out CosmeticDef def)
        {
            def = Selection.activeObject as CosmeticDef;
            if (!Playing()) return false;
            if (def) return true;
            Debug.LogWarning("[SHOP] Select a skin or map in Assets/_Project/Data/Shop first.");
            return false;
        }

        static ShopCatalog Catalog()
        {
            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/_Project/Data/GameAssets.asset");
            if (assets && assets.catalog) return assets.catalog;
            Debug.LogWarning("[SHOP] GameAssets.catalog is not assigned.");
            return null;
        }

        static string Id(CosmeticDef def) => def ? def.id : "none";
    }
}
