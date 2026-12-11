using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecruitRush
{
    /// <summary>
    /// The campaign map screen: chest countdown, the road, PLAY and back. Look and layout live in Prefabs/UI/Front.prefab
    /// (built by the Front editor setup).
    /// </summary>
    public class FrontView : MonoBehaviour, IScreenPrefab
    {
        const float FieldWidth = 900f, FieldHeight = 1200f, Above = 320f, Below = 240f;
        /// <summary>So that a double tap on the button that opened the map does not start a run.</summary>
        const float InputDelay = 0.3f;
        const string SeenKey = "rr_front_seen";

        [Header("Prefab parts")]
        [Tooltip("Follows the safe area; the paper under it bleeds to the screen edges.")]
        [SerializeField] RectTransform safe;
        [SerializeField] RectTransform field;
        [SerializeField] FrontSheet sheet;
        [SerializeField] TextMeshProUGUI chestText;
        [SerializeField] TactileButton play, back;
        [SerializeField] TextMeshProUGUI playSub;

        Action onPlay, onBack;
        /// <summary>Escape, and Android's system "back", as in the shop.</summary>
        InputAction systemBack;
        CanvasGroup group;
        float shownFor;
        Vector2 fitted;
        float playSubSize;
        int level;

        public bool IsWired => safe && field && sheet && sheet.IsWired && chestText && play &&
                               play.IsWired && back && back.IsWired && playSub;

        public static bool CanCreate => Art.Assets && Art.Assets.front && Art.Assets.front.IsWired;
        public bool Visible => gameObject.activeSelf;

        /// <summary>
        /// True once per level gained: the map then opens by itself and plays the advance. Remembered before it plays,
        /// so quitting halfway does not replay it. While the statistics question is still open it waits for another
        /// time.
        /// </summary>
        public static bool TakeAdvance(int level)
        {
            int seen = PlayerPrefs.GetInt(SeenKey, 0);
            bool gained = seen > 0 && seen < level;
            if (gained && !Analytics.Asked && Art.Assets.consent) return false;
            if (seen != level)
            {
                PlayerPrefs.SetInt(SeenKey, level);
                PlayerPrefs.Save();
            }
            return gained;
        }

        public static FrontView Create(RectTransform root, Action onPlay, Action onBack)
        {
            var v = Instantiate(Art.Assets.front, root);
            v.name = "Front";
            v.playSubSize = v.playSub.fontSize;
            v.group = v.gameObject.AddComponent<CanvasGroup>();
            v.systemBack = new InputAction("FrontBack", InputActionType.Button, "<Keyboard>/escape");
            v.onPlay = onPlay;
            v.onBack = onBack;
            Themes.Apply(v.transform);
            v.play.OnClick(() => v.onPlay?.Invoke());
            v.back.OnClick(() => v.onBack?.Invoke());
            v.gameObject.SetActive(false);
            return v;
        }

        /// <param name="tag">The level scenario caption, as under the lobby's PLAY; null for plain levels.</param>
        public void Show(int level, string tag = null, bool advance = false)
        {
            gameObject.SetActive(true);
            shownFor = 0f;
            group.blocksRaycasts = false;
            systemBack.Enable();
            int d = (MetaProgress.RewardEvery - level % MetaProgress.RewardEvery) % MetaProgress.RewardEvery;
            chestText.text = d == 0 ? "BEAT THIS LEVEL TO OPEN THE CHEST" : "CHEST IN " + (d + 1);
            // One line, shrunk to fit, like the lobby's.
            playSub.text = string.IsNullOrEmpty(tag) ? "LEVEL " + level : "LEVEL " + level + "  " + tag;
            playSub.fontSizeMax = playSubSize;
            playSub.fontSizeMin = playSubSize * 0.5f;
            playSub.enableAutoSizing = true;
            Fit();
            if (advance) sheet.Advance(level);
            else sheet.Show(level);
            this.level = level;
        }

        public void Hide()
        {
            systemBack.Disable();
            gameObject.SetActive(false);
        }

        void OnDestroy() => systemBack?.Dispose();

        void Update()
        {
            // The safe area settles a frame after the first show.
            if (safe.rect.size != fitted) Fit();
            // Capped: the first frame after a scene load is long and would use up the whole delay.
            shownFor += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (shownFor < InputDelay) return;
            group.blocksRaycasts = true;
            // A tap anywhere skips to the end; the buttons keep working.
            if (sheet.Advancing && Pointer.current != null && Pointer.current.press.wasPressedThisFrame) sheet.Show(level);
            if (systemBack.WasPerformedThisFrame()) onBack?.Invoke();
        }

        // Short screens shrink the field to what is left between the title and PLAY; tall ones leave more paper.
        void Fit()
        {
            Canvas.ForceUpdateCanvases();
            fitted = safe.rect.size;
            float room = safe.rect.height - Above - Below;
            float scale = Mathf.Min(1f, room / FieldHeight, safe.rect.width / FieldWidth);
            field.localScale = new Vector3(scale, scale, 1f);
            field.anchoredPosition = new Vector2(0f, Below + (room - FieldHeight * scale) * 0.5f);
        }
    }
}
