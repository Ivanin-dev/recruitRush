using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    /// <summary>
    /// Adds the MUSIC row to the pause card by copying the SOUND row, between SOUND and VIBRATION.
    /// Safe to run again: does nothing once the row is wired.
    /// </summary>
    static class MusicToggleSetup
    {
        const string PrefabPath = "Assets/_Project/Prefabs/UI/Pause.prefab";

        [MenuItem("Recruit Rush/Add Music Toggle")]
        static void Add()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var view = new SerializedObject(root.GetComponent<PauseView>());
                if (view.FindProperty("music.button").objectReferenceValue)
                {
                    Debug.Log("[MUSIC] the pause card already has the music toggle");
                    return;
                }

                var sound = ((TactileButton)view.FindProperty("sound.button").objectReferenceValue).transform as RectTransform;
                var vibration = ((TactileButton)view.FindProperty("vibration.button").objectReferenceValue).transform as RectTransform;
                var card = (RectTransform)sound.parent;
                var row = Object.Instantiate(sound.gameObject, card).GetComponent<RectTransform>();
                row.name = "MUSIC";
                row.SetSiblingIndex(sound.GetSiblingIndex() + 1);

                // The card grows by one row; RESUME / RESTART hang from its bottom edge and follow by themselves.
                float pitch = sound.anchoredPosition.y - vibration.anchoredPosition.y;
                row.anchoredPosition = vibration.anchoredPosition;
                vibration.anchoredPosition -= new Vector2(0f, pitch);
                card.sizeDelta += new Vector2(0f, pitch);

                foreach (var label in row.GetComponentsInChildren<TextMeshProUGUI>(true).Where(t => t.text == "SOUND"))
                    label.text = "MUSIC";

                Copy(view, sound, row);
                view.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("[MUSIC] music toggle added to " + PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Points every reference of music.* at the matching object inside the copied row.</summary>
        static void Copy(SerializedObject view, Transform from, Transform to)
        {
            var it = view.FindProperty("sound");
            var end = it.GetEndProperty();
            while (it.Next(true) && !SerializedProperty.EqualContents(it, end))
            {
                if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                var target = view.FindProperty("music" + it.propertyPath.Substring("sound".Length));
                var source = it.objectReferenceValue as Component;
                target.objectReferenceValue = source ? Twin(source, from, to) : null;
            }
        }

        static Component Twin(Component source, Transform from, Transform to)
        {
            var chain = new System.Collections.Generic.Stack<int>();
            for (var t = source.transform; t != from; t = t.parent) chain.Push(t.GetSiblingIndex());
            var twin = to;
            foreach (int i in chain) twin = twin.GetChild(i);
            return twin.GetComponent(source.GetType());
        }
    }
}
