using System;
using TMPro;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Pause card: two big toggles (sound, vibration), RESUME and RESTART.
    /// Layout and look live in Prefabs/UI/Pause.prefab (referenced by GameAssets); colours come from UiTheme.
    /// </summary>
    public class PauseView : MonoBehaviour, IScreenPrefab
    {
        const string SoundKey = "rr_sound", VibrationKey = "rr_vibration";

        /// <summary>A button with an ON / OFF pill.</summary>
        [Serializable]
        class Toggle
        {
            public TactileButton button;
            public Block state;
            public TextMeshProUGUI stateText;
            public bool IsWired => button && button.IsWired && state.root && state.faceImage && state.lipImage && stateText;
        }

        [Header("Prefab parts")]
        [Tooltip("Pops in when the card opens.")]
        [SerializeField] RectTransform card;
        [SerializeField] TitleText title;
        [SerializeField] Toggle sound, vibration;
        [SerializeField] TactileButton resume, restart;
        [Tooltip("Where RESUME (labelled CLOSE) sits in the lobby settings, where there is no RESTART.")]
        [SerializeField] Vector2 resumeInSettings = new(0f, 150f);

        Action onResume, onRestart;
        Vector2 resumeRest;

        public bool IsWired => card && title.face && title.back && sound != null && sound.IsWired && vibration != null &&
                               vibration.IsWired && resume && resume.IsWired && resume.label && restart && restart.IsWired;

        public static PauseView Create(RectTransform safe, Action onResume, Action onRestart)
        {
            Sfx.Muted = PlayerPrefs.GetInt(SoundKey, 1) == 0;
            Haptics.Enabled = PlayerPrefs.GetInt(VibrationKey, 1) == 1;
            var v = Instantiate(Art.Assets.pause, safe);
            v.name = "Pause";
            v.onResume = onResume;
            v.onRestart = onRestart;
            v.Bind();
            return v;
        }

        void Bind()
        {
            Themes.Apply(transform);
            resumeRest = ((RectTransform)resume.transform).anchoredPosition;
            sound.button.OnClick(ToggleSound);
            vibration.button.OnClick(ToggleVibration);
            resume.OnClick(() => onResume?.Invoke());
            restart.OnClick(() => onRestart?.Invoke());
            Refresh();
            gameObject.SetActive(false);
        }

        /// <param name="settings">Lobby settings: same toggles, titled SETTINGS, no RESTART, CLOSE instead of RESUME.</param>
        public void Show(bool settings = false)
        {
            title.Text = settings ? "SETTINGS" : "PAUSED";
            resume.label.text = settings ? "CLOSE" : "RESUME";
            restart.gameObject.SetActive(!settings);
            ((RectTransform)resume.transform).anchoredPosition = settings ? resumeInSettings : resumeRest;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Refresh();
            Pop.Play(card, 0.8f);
        }

        public void Hide()
        {
            PlayerPrefs.Save();
            gameObject.SetActive(false);
        }

        void Refresh()
        {
            Set(sound, !Sfx.Muted);
            Set(vibration, Haptics.Enabled);
        }

        static void Set(Toggle t, bool on)
        {
            var th = UiTheme.Current;
            t.state.SetColors(on ? th.green : th.red, on ? th.greenDark : th.redDark);
            UiKit.InkLabel(t.stateText, on ? th.greenDark : th.redDark);
            t.stateText.text = on ? "ON" : "OFF";
        }

        void ToggleSound()
        {
            Sfx.Muted = !Sfx.Muted;
            PlayerPrefs.SetInt(SoundKey, Sfx.Muted ? 0 : 1);
            Refresh();
            Pop.Play(sound.state.root, 1.25f);
        }

        void ToggleVibration()
        {
            Haptics.Enabled = !Haptics.Enabled;
            PlayerPrefs.SetInt(VibrationKey, Haptics.Enabled ? 1 : 0);
            if (Haptics.Enabled) Haptics.Medium();
            Refresh();
            Pop.Play(vibration.state.root, 1.25f);
        }
    }
}
