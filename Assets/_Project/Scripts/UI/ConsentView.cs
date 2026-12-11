using System;
using TMPro;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// First-launch question about game statistics, over the lobby. Yes and No are the same size on purpose: refusing
    /// must be as easy as agreeing. Look lives in Prefabs/UI/Consent.prefab.
    /// </summary>
    public class ConsentView : MonoBehaviour, IScreenPrefab
    {
        [Header("Prefab parts")]
        [SerializeField] RectTransform card;
        [SerializeField] TitleText title;
        [SerializeField] TextMeshProUGUI body;
        [SerializeField] TactileButton yes, no, privacy;

        [Tooltip("Your privacy policy page. While empty, the link is hidden: fill it in before release.")]
        [SerializeField] string privacyUrl;

        Action onClosed;

        public bool IsWired => card && title.face && title.back && body && yes && yes.IsWired && no && no.IsWired &&
                               privacy && privacy.IsWired;

        public static void Create(RectTransform root, Action onClosed)
        {
            var v = Instantiate(Art.Assets.consent, root);
            v.name = "Consent";
            v.onClosed = onClosed;
            v.Bind();
        }

        void Bind()
        {
            Themes.Apply(transform);
            yes.SetPulse(false); // no nudging towards either answer
            yes.OnClick(() => Answer(true));
            no.OnClick(() => Answer(false));
            privacy.gameObject.SetActive(!string.IsNullOrEmpty(privacyUrl));
            privacy.OnClick(() => Application.OpenURL(privacyUrl));
            Pop.Play(card, 0.8f);
        }

        void Answer(bool granted)
        {
            Analytics.SetConsent(granted);
            onClosed?.Invoke();
            Destroy(gameObject);
        }
    }
}
