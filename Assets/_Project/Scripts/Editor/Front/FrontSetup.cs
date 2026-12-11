using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush.EditorTools
{
    /// <summary>
    /// Builds Prefabs/UI/Front.prefab. Buttons, level nodes and badges are copied out of the lobby and shop prefabs, so
    /// the map speaks the same visual language. Running it again rebuilds the prefab from scratch.
    /// </summary>
    static partial class FrontSetup
    {
        const string Ui = "Assets/_Project/Prefabs/UI/", PrefabPath = Ui + "Front.prefab";
        [MenuItem("Recruit Rush/Build Front Screen")]
        public static string Build()
        {
            BuildArt();
            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/_Project/Data/GameAssets.asset");
            var lobby = PrefabUtility.LoadPrefabContents(Ui + "Lobby.prefab");
            var shop = PrefabUtility.LoadPrefabContents(Ui + "Shop.prefab");
            var root = new GameObject("Front", typeof(RectTransform), typeof(FrontView));
            try
            {
                Assemble(root, new SerializedObject(lobby.GetComponent<LobbyView>()),
                    new SerializedObject(shop.GetComponent<ShopView>()));
                var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                assets.front = saved.GetComponent<FrontView>();
                EditorUtility.SetDirty(assets);
                AssetDatabase.SaveAssetIfDirty(assets);
                return "Front.prefab built, wired=" + assets.front.IsWired + "; " + AddLobbyButton();
            }
            finally
            {
                Object.DestroyImmediate(root);
                PrefabUtility.UnloadPrefabContents(lobby);
                PrefabUtility.UnloadPrefabContents(shop);
            }
        }

        // FRONT mirrors the SHOP button on the other edge of the lobby.
        static string AddLobbyButton()
        {
            const string path = Ui + "Lobby.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view = new SerializedObject(root.GetComponent<LobbyView>());
                if (Ref(view, "frontSlot")) return "lobby button already there";
                var shopSlot = (RectTransform)((GameObject)Ref(view, "shopSlot")).transform;
                var slot = Copy(shopSlot, shopSlot.parent, "FrontSlot");
                slot.SetSiblingIndex(shopSlot.GetSiblingIndex() + 1);
                slot.anchorMin = new Vector2(0f, shopSlot.anchorMin.y);
                slot.anchorMax = new Vector2(0f, shopSlot.anchorMax.y);
                slot.anchoredPosition = new Vector2(-shopSlot.anchoredPosition.x, shopSlot.anchoredPosition.y);

                var button = slot.GetComponentInChildren<TactileButton>(true);
                button.name = "Front";
                var body = button.body;
                Object.DestroyImmediate(body.Find("Dot").gameObject);
                Object.DestroyImmediate(body.Find("New").gameObject);
                var content = button.content;
                content.GetComponentInChildren<TextMeshProUGUI>(true).text = "FRONT";
                var icon = content.Find("Icon").GetComponent<Image>();
                icon.sprite = Art("Flag");
                icon.preserveAspect = true;

                Set(view, "front", button);
                Set(view, "frontSlot", slot.gameObject);
                var slides = view.FindProperty("slides");
                for (int i = slides.arraySize - 1; i >= 0; i--)
                {
                    var from = slides.GetArrayElementAtIndex(i);
                    if (from.FindPropertyRelative("rect").objectReferenceValue != shopSlot) continue;
                    slides.InsertArrayElementAtIndex(i);
                    var added = slides.GetArrayElementAtIndex(i + 1);
                    added.FindPropertyRelative("rect").objectReferenceValue = slot;
                    added.FindPropertyRelative("group").objectReferenceValue = slot.GetComponent<CanvasGroup>();
                    foreach (var offset in new[] { "enterFrom", "exitTo" })
                    {
                        var v = added.FindPropertyRelative(offset);
                        v.vector2Value = new Vector2(-v.vector2Value.x, v.vector2Value.y);
                    }
                }
                view.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return "lobby button added";
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void Assemble(GameObject root, SerializedObject lobby, SerializedObject shop)
        {
            var theme = UiTheme.Current;
            var all = (RectTransform)root.transform;
            Stretch(all);
            // Invisible: the territories cover the screen. It only keeps taps from reaching what is underneath.
            var paper = Picture("Paper", all, null, Color.clear);
            Stretch(paper.rectTransform);
            paper.raycastTarget = true;

            var safe = Node("Safe", all);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();

            var field = Node("Field", safe);
            field.anchorMin = field.anchorMax = field.pivot = new Vector2(0.5f, 0f);
            field.sizeDelta = new Vector2(900f, 1200f);
            var sheet = Sheet(field, lobby);

            var plate = Picture("TitlePlate", safe, Sprite("UiRounded"), theme.slateFace);
            plate.type = Image.Type.Sliced;
            Top(plate.rectTransform, -190f, new Vector2(760f, 96f));
            var lip = plate.gameObject.AddComponent<Shadow>();
            lip.effectColor = theme.slateLip;
            lip.effectDistance = new Vector2(0f, -8f);

            var chestText = Copy((RectTransform)((TextMeshProUGUI)Ref(lobby, "chestText")).transform, safe, "ChestText");
            Top(chestText, -190f, new Vector2(520f, 48f));
            chestText.localScale = Vector3.one * 1.35f;

            var backFrom = (TactileButton)Ref(shop, "back");
            var back = Copy((RectTransform)backFrom.transform, safe, "Back");
            back.anchorMin = back.anchorMax = new Vector2(0f, 1f);
            back.anchoredPosition = new Vector2(76f, -76f);

            var playFrom = (RectTransform)((TactileButton)Ref(lobby, "play")).transform;
            var subFrom = (TextMeshProUGUI)Ref(lobby, "playSub");
            var playRoot = Copy((RectTransform)playFrom.parent, safe, "PlayRoot");
            playRoot.anchorMin = playRoot.anchorMax = new Vector2(0.5f, 0f);
            playRoot.anchoredPosition = new Vector2(0f, 128f);
            var play = playRoot.GetComponentInChildren<TactileButton>(true);
            var sub = play.GetComponentsInChildren<TextMeshProUGUI>(true).First(t => t.name == subFrom.name);

            var view = new SerializedObject(root.GetComponent<FrontView>());
            Set(view, "safe", safe);
            Set(view, "field", field);
            Set(view, "sheet", sheet);
            Set(view, "chestText", chestText.GetComponentInChildren<TextMeshProUGUI>(true));
            Set(view, "play", play);
            Set(view, "back", back.GetComponent<TactileButton>());
            Set(view, "playSub", sub);
            view.ApplyModifiedPropertiesWithoutUndo();
        }

        static FrontSheet Sheet(RectTransform field, SerializedObject lobby)
        {
            var sheet = Node("Sheet", field);
            Stretch(sheet);
            var component = sheet.gameObject.AddComponent<FrontSheet>();

            var front = Node("Front", sheet, typeof(FrontLineGraphic));
            Floor(front, Vector2.zero, Vector2.zero);
            front.GetComponent<FrontLineGraphic>().raycastTarget = false;

            var grain = Picture("Grain", sheet, Art("PaperGrain"), Color.white);
            grain.type = Image.Type.Tiled;
            grain.rectTransform.sizeDelta = new Vector2(2400f, 3600f);

            var so = new SerializedObject(component);
            Set(so, "front", front.GetComponent<FrontLineGraphic>());
            Set(so, "grain", grain.rectTransform);
            foreach (var name in new[] { "done", "current", "next", "elite" })
            {
                var copy = Template((RectTransform)((LevelNode)Ref(lobby, "road." + name)).transform, sheet, name);
                var node = copy.GetComponent<LevelNode>();
                // Endless levels: five digits still have to fit the node.
                var number = node.number;
                number.fontSizeMax = number.fontSize;
                number.fontSizeMin = number.fontSize * 0.35f;
                number.enableAutoSizing = true;
                number.textWrappingMode = TextWrappingModes.NoWrap;
                Set(so, name, node);
            }
            foreach (var name in new[] { "chest", "newTag", "skull" })
                Set(so, name, Template((RectTransform)Ref(lobby, "road." + name), sheet, name));

            // The NEW label's gold text with a coin in front of it.
            var reward = Template((RectTransform)Ref(lobby, "road.newTag"), sheet, "reward");
            var coin = Picture("Coin", reward, Sprite("IconCoin"), Color.white).rectTransform;
            coin.anchoredPosition = new Vector2(-34f, 0f);
            coin.sizeDelta = new Vector2(28f, 28f);
            Set(so, "reward", reward);

            Set(so, "dot", Template("Dot", sheet, Sprite("UiCircle"), new Vector2(22f, 22f)));
            Set(so, "fortress", Template("Fortress", sheet, Art("Fortress"), new Vector2(240f, 210f)));
            var flag = Template("Flag", sheet, Art("Flag"), new Vector2(120f, 140f));
            flag.pivot = new Vector2(0.15f, 0f);
            Set(so, "flag", flag);

            var scenery = new[]
            {
                Template("Trees", sheet, Art("Trees"), new Vector2(180f, 180f)),
                Template("Hill", sheet, Art("Hill"), new Vector2(200f, 200f)),
                Template("Village", sheet, Art("Village"), new Vector2(175f, 175f)),
                Template("River", sheet, Art("River"), new Vector2(190f, 190f))
            };
            var array = so.FindProperty("scenery");
            array.arraySize = scenery.Length;
            for (int i = 0; i < scenery.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = scenery[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        // ---------------- Helpers ----------------

        static Object Ref(SerializedObject from, string path) => from.FindProperty(path).objectReferenceValue;

        static void Set(SerializedObject on, string path, Object value) =>
            on.FindProperty(path).objectReferenceValue = value;

        static RectTransform Node(string name, Transform parent, params System.Type[] components)
        {
            var go = new GameObject(name, new[] { typeof(RectTransform) }.Concat(components).ToArray());
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image Picture(string name, Transform parent, Sprite sprite, Color color)
        {
            var image = Node(name, parent, typeof(Image)).GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static RectTransform Template(RectTransform source, Transform parent, string name)
        {
            var copy = Copy(source, parent, name);
            copy.gameObject.SetActive(false);
            return copy;
        }

        static RectTransform Template(string name, Transform parent, Sprite sprite, Vector2 size)
        {
            var image = Picture(name, parent, sprite, Color.white);
            image.rectTransform.sizeDelta = size;
            image.gameObject.SetActive(false);
            return image.rectTransform;
        }

        static RectTransform Copy(RectTransform source, Transform parent, string name)
        {
            var copy = Object.Instantiate(source.gameObject, parent).GetComponent<RectTransform>();
            copy.name = name;
            return copy;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        /// <summary>Placed from the bottom centre of the parent, the map's coordinates.</summary>
        static void Floor(RectTransform r, Vector2 at, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
            r.anchoredPosition = at;
            r.sizeDelta = size;
        }

        static void Top(RectTransform r, float y, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, y);
            r.sizeDelta = size;
        }

        static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Textures/UI/{name}.png");
    }
}
