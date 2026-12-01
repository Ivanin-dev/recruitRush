using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RecruitRush.EditorTools
{
    /// <summary>
    /// Creates the shop's data assets and stub prefabs and fills the empty shop slots of GameAssets. Existing assets
    /// are never overwritten, so it is safe to run again.
    /// </summary>
    public static class ShopSetup
    {
        const string Root = "Assets/_Project";
        const string DataFolder = Root + "/Data/Shop";

        [MenuItem("Recruit Rush/Shop/Create Missing Shop Assets")]
        public static void CreateMissing()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SHOP] Stop Play Mode before creating shop assets.");
                return;
            }
            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>(Root + "/Data/GameAssets.asset");
            if (!assets) throw new Exception("GameAssets.asset is missing: restore it from git");
            if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder(Root + "/Data", "Shop");

            var skins = new[]
            {
                Def<SkinDef>("Skin_Recruit", "skin_recruit", "Recruit", 0, 1),
                Def<SkinDef>("Skin_Guardsman", "skin_guardsman", "Guardsman", 400, 4),
                Def<SkinDef>("Skin_Hussar", "skin_hussar", "Hussar", 1000, 15),
                Def<SkinDef>("Skin_Winged", "skin_winged", "Winged Hussar", 2000, 30)
            };
            var maps = new[]
            {
                Def<MapDef>("Map_Camp", "map_camp", "Field Camp", 0, 1),
                Def<MapDef>("Map_Airfield", "map_airfield", "Airfield", 1500, 8)
            };

            const string catalogPath = DataFolder + "/ShopCatalog.asset";
            var catalog = Existing<ShopCatalog>(catalogPath);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<ShopCatalog>();
                catalog.skins = skins;
                catalog.maps = maps;
                AssetDatabase.CreateAsset(catalog, catalogPath);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }

            var shop = Stub<ShopView>(Root + "/Prefabs/UI/Shop.prefab", true);
            Stub<ShopCard>(Root + "/Prefabs/UI/ShopCard.prefab", true);
            var stage = Stub<ShopStage>(Root + "/Prefabs/ShopStage.prefab", false);

            if (!assets.catalog) assets.catalog = catalog;
            if (!assets.shop) assets.shop = shop;
            if (!assets.shopStage) assets.shopStage = stage;
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssetIfDirty(assets);
            // An existing catalog is left as it is, so a def deleted and created again is not back in its list.
            if (assets.catalog.IsValid) Debug.Log("[SHOP] Shop assets are in place.");
            else
                Debug.LogError("[SHOP] The catalog has a lost or duplicate item, or no free base item: fix its lists " +
                               "in the Inspector.", assets.catalog);
        }

        /// <summary>The asset at this path, or null if there is no file. Never lets a file be created over.</summary>
        static T Existing<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset && System.IO.File.Exists(path))
                throw new Exception($"{path} exists but does not load as {typeof(T).Name}: fix it by hand");
            return asset;
        }

        static T Def<T>(string file, string id, string title, int price, int unlockLevel) where T : CosmeticDef
        {
            string path = $"{DataFolder}/{file}.asset";
            var def = Existing<T>(path);
            if (def) return def;
            def = ScriptableObject.CreateInstance<T>();
            def.id = id;
            def.title = title;
            def.price = price;
            def.unlockLevel = unlockLevel;
            AssetDatabase.CreateAsset(def, path);
            AssetDatabase.SaveAssetIfDirty(def);
            return def;
        }

        /// <summary>A prefab holding only its component (and a RectTransform for UI).</summary>
        static T Stub<T>(string path, bool ui) where T : Component
        {
            var existing = Existing<T>(path);
            if (existing) return existing;
            // Built in a preview scene, so the open scene is not touched.
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                var go = ui ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, preview);
                if (ui)
                {
                    go.layer = LayerMask.NameToLayer("UI");
                    var r = (RectTransform)go.transform;
                    r.anchorMin = Vector2.zero;
                    r.anchorMax = Vector2.one;
                    r.offsetMin = r.offsetMax = Vector2.zero;
                }
                go.AddComponent<T>();
                return PrefabUtility.SaveAsPrefabAsset(go, path).GetComponent<T>();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }
    }
}
