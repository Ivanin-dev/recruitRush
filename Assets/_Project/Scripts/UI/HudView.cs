using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// In-run HUD. Everything hugs the top edge (≈12% of the screen height) so the lanes stay clear:
    /// [pause]      [LVL n][==== progress ====][skull]      [coin 1234]
    ///                     [gun T2] [dmg x1.6] [rate x1.5]
    /// plus a short solid banner for wave/boss announcements.
    /// Layout and look live in Prefabs/UI/Hud.prefab (referenced by GameAssets); colours come from UiTheme.
    /// </summary>
    public class HudView : MonoBehaviour, IScreenPrefab
    {
        static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
        [Header("Prefab parts (Combat and Coins move under the safe area, Banner under the canvas)")]
        [SerializeField] RectTransform combatGroup;
        [SerializeField] CoinCounter coins;
        [SerializeField] TactileButton pauseButton;
        [SerializeField] TextMeshProUGUI levelText;
        [SerializeField] ProgressBar progress;
        [Tooltip("Pulses in the final phase.")]
        [SerializeField] RectTransform bossMarker;
        [SerializeField] RectTransform bossVisual;
        [SerializeField] BuffBadge weaponBuff, damageBuff, rateBuff;
        [SerializeField] RectTransform banner;
        [SerializeField] CanvasGroup bannerGroup;
        [SerializeField] Block bannerBlock;
        [SerializeField] TextMeshProUGUI bannerText;

        public CoinCounter Coins => coins;

        readonly List<BuffBadge> buffs = new();
        float bannerTime, bannerTotal;
        Vector2 bannerRest;
        bool final;

        public bool IsWired => combatGroup && coins && coins.icon && coins.counter && pauseButton && pauseButton.block.faceImage &&
                               levelText && progress && progress.fill && progress.fillImage && bossMarker && bossVisual &&
                               weaponBuff && damageBuff && rateBuff && banner && bannerGroup && bannerBlock.root &&
                               bannerBlock.faceImage && bannerBlock.lipImage && bannerText;

        public static HudView Create(RectTransform safe, RectTransform root, Action onPause)
        {
            var hud = Instantiate(Art.Assets.hud, safe);
            hud.name = "Hud";
            hud.Bind(safe, root, onPause);
            return hud;
        }

        void Bind(RectTransform safe, RectTransform root, Action onPause)
        {
            Themes.Apply(transform);
            // The pieces anchor to different parents: the safe area, or the whole screen for the banner.
            combatGroup.SetParent(safe, false);
            coins.transform.SetParent(safe, false);
            banner.SetParent(root, false);
            bannerRest = banner.anchoredPosition;
            pauseButton.OnClick(onPause);
            buffs.Add(weaponBuff);
            buffs.Add(damageBuff);
            buffs.Add(rateBuff);
            foreach (var b in buffs) b.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);
            SetCombatVisible(false);
        }

        public void SetCombatVisible(bool on) => combatGroup.gameObject.SetActive(on);

        public void HideBanner()
        {
            bannerTime = 0f;
            banner.gameObject.SetActive(false);
        }

        public void SetLevel(int level) => levelText.text = "LVL " + level;

        public void SetProgress(float t01, bool finalPhase)
        {
            var th = UiTheme.Current;
            progress.Set(finalPhase ? 1f : t01);
            progress.SetColor(finalPhase ? th.red : Color.Lerp(th.green, th.gold, Mathf.InverseLerp(0.65f, 1f, progress.shown)));
            if (finalPhase && !final) Pop.Play(bossVisual, 1.5f);
            final = finalPhase;
        }

        public void SetBuffs(PlayerSquad squad)
        {
            weaponBuff.Set("T" + (squad.Tier + 1), true);
            damageBuff.Set("x" + squad.DamageMul.ToString("0.#", Inv), squad.DamageMul > 1.04f);
            rateBuff.Set("x" + squad.FireRateMul.ToString("0.#", Inv), squad.FireRateMul > 1.04f);
            LayoutBuffs();
        }

        /// <summary>Flash the badge that matches a picked-up upgrade (even if its rounded value didn't change).</summary>
        public void PunchBuff(UpgradeType type)
        {
            var b = type switch
            {
                UpgradeType.Weapon => weaponBuff,
                UpgradeType.Damage => damageBuff,
                UpgradeType.FireRate => rateBuff,
                _ => null
            };
            if (b && b.gameObject.activeSelf) b.Punch();
        }

        void LayoutBuffs()
        {
            var th = UiTheme.Current;
            float step = ((RectTransform)weaponBuff.transform).sizeDelta.x + th.gap + 20f;
            int n = 0;
            foreach (var b in buffs) if (b.gameObject.activeSelf) n++;
            float x = -(n - 1) * step * 0.5f;
            foreach (var b in buffs)
            {
                if (!b.gameObject.activeSelf) continue;
                var r = (RectTransform)b.transform;
                r.anchoredPosition = new Vector2(x, r.anchoredPosition.y);
                x += step;
            }
        }

        public void ShowBanner(string text, Color color)
        {
            var th = UiTheme.Current;
            bannerText.text = text;
            float w = Mathf.Clamp(bannerText.GetPreferredValues(text, 9999f, 200f).x * bannerText.fontSizeMax / Mathf.Max(1f, bannerText.fontSize) + 120f, 520f, 960f);
            banner.sizeDelta = new Vector2(w, banner.sizeDelta.y);
            bannerBlock.root.sizeDelta = new Vector2(w, bannerBlock.root.sizeDelta.y);
            bannerBlock.SetColors(color, UiKit.Deep(color));
            UiKit.InkLabel(bannerText, UiKit.Deep(color));
            banner.gameObject.SetActive(true);
            bannerGroup.alpha = 1f;
            banner.anchoredPosition = bannerRest;
            bannerTotal = bannerTime = th.bannerDuration;
            Pop.Play(bannerBlock.root, 0.55f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (final)
            {
                float s = 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) * 0.14f;
                bossMarker.localScale = new Vector3(s, s, 1f);
            }

            if (bannerTime > 0f)
            {
                bannerTime -= dt;
                const float outTime = 0.25f;
                if (bannerTime < outTime)
                {
                    float k = 1f - bannerTime / outTime;
                    bannerGroup.alpha = 1f - k;
                    banner.anchoredPosition = bannerRest + new Vector2(0f, Ease.OutQuad(k) * 60f);
                }
                if (bannerTime <= 0f) banner.gameObject.SetActive(false);
            }
        }
    }
}
