using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>What the result screen shows.</summary>
    public struct ResultInfo
    {
        public bool win;
        public int level, survivors, kills;
        /// <summary>Level reward (0 on defeat); the x2 button doubles this part only.</summary>
        public int reward;
        /// <summary>Bonus from the reward chest when this clear completed the track.</summary>
        public int chest;
        /// <summary>Coins picked up during the run (already banked and shown in the HUD).</summary>
        public int runCoins;
        /// <summary>Coin balance before reward + chest were added.</summary>
        public int coinsBefore;
        public float trackFrom, trackTo;
        public string tip;
    }

    /// <summary>
    /// Victory / defeat. Order of reading: result ribbon → what you achieved → what you earn → progress to the next
    /// chest → one big button. Win: COLLECT (+ optional x2), coins fly into the counter, next level loads.
    /// Defeat: RETRY reloads instantly.
    /// Layout and look live in Prefabs/UI/Result.prefab (referenced by GameAssets); colours come from UiTheme.
    /// </summary>
    public class ResultView : MonoBehaviour, IScreenPrefab
    {
        [Header("Title")]
        [SerializeField] RectTransform ribbonRoot;
        [Tooltip("Soft glow behind the title: gold on a win, red on a defeat.")]
        [SerializeField] Image titleGlow;
        [SerializeField] TitleText title;
        [SerializeField] TextMeshProUGUI subtitle;

        [Header("Cards")]
        [Tooltip("Pops in with the screen.")]
        [SerializeField] RectTransform card;
        [Tooltip("The kills card moves to the middle on a defeat, where there are no survivors.")]
        [SerializeField] RollingCounter survivors, kills;
        [Tooltip("Coins fly out of this card.")]
        [SerializeField] RectTransform rewardRow;
        [SerializeField] RollingCounter reward;
        [SerializeField] RectTransform trackCard, trackRoot, giftIcon, chestBonus;
        [SerializeField] ProgressBar track;
        [SerializeField] TextMeshProUGUI chestBonusText;
        [SerializeField] RectTransform tipCard;
        [SerializeField] TextMeshProUGUI tipText;

        [Header("Buttons")]
        [SerializeField] TactileButton collect;
        [SerializeField] TactileButton doubleButton;
        [Tooltip("The coin and x2 on the double button.")]
        [SerializeField] CoinTag doubleTag;

        CoinFlight flight;
        CoinCounter coins;
        float killsRestX;

        ResultInfo info;
        Action<int> onCollect;
        Action onDone;
        float time;
        int stage;
        bool collecting;
        int rewardMult = 1; // 2 once the rewarded ad has paid out

        public bool IsWired => ribbonRoot && titleGlow && title.face && title.back && subtitle && card && survivors &&
                               survivors.text && kills && kills.text && rewardRow && reward && Complete(reward.coinTag) &&
                               trackCard && trackRoot && giftIcon && chestBonus && track && track.fill && track.fillImage &&
                               chestBonusText && tipCard && tipText && collect && collect.IsWired && collect.label &&
                               doubleButton && doubleButton.IsWired && Complete(doubleTag);

        static bool Complete(CoinTag tag) => tag && tag.icon && tag.text;

        public static ResultView Create(RectTransform safe, RectTransform root, CoinCounter coins)
        {
            var v = Instantiate(Art.Assets.result, safe);
            v.name = "Result";
            v.coins = coins;
            v.Bind(root);
            return v;
        }

        void Bind(RectTransform root)
        {
            Themes.Apply(transform);
            killsRestX = ((RectTransform)kills.transform).anchoredPosition.x;
            doubleButton.OnClick(OnDouble);
            collect.OnClick(OnCollect);
            doubleTag.Set("x2");
            collect.SetShine(true);
            doubleButton.SetShine(true);
            flight = CoinFlight.Create(root);
            gameObject.SetActive(false);
        }

        /// <param name="onCollect">Called once with the reward multiplier (1, or 2 after a watched ad).</param>
        /// <param name="onDone">Called when the screen is finished (coins landed / retry pressed).</param>
        public void Show(ResultInfo result, Action<int> onCollect, Action onDone)
        {
            var th = UiTheme.Current;
            info = result;
            this.onCollect = onCollect;
            this.onDone = onDone;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            coins.transform.SetAsLastSibling(); // the counter sits above the dim so coins visibly land in it
            coins.Set(result.coinsBefore, true);
            time = 0f;
            stage = 0;
            collecting = false;
            rewardMult = 1;

            bool win = result.win;
            title.Text = win ? "VICTORY!" : "DEFEAT";
            if (win) title.SetGradient(th.titleGoldTop, th.titleGoldBottom);
            else title.SetGradient(th.titleSilverTop, th.titleSilverBottom);
            titleGlow.color = win ? new Color(1f, 0.75f, 0.2f, 0.45f) : new Color(th.red.r, th.red.g, th.red.b, 0.4f);
            subtitle.text = win ? $"LEVEL {result.level} CLEARED" : $"LEVEL {result.level}";

            survivors.Set(0, true);
            kills.Set(0, true);
            survivors.transform.gameObject.SetActive(win);
            var killsRect = (RectTransform)kills.transform;
            killsRect.anchoredPosition = new Vector2(win ? killsRestX : 0f, killsRect.anchoredPosition.y);

            int shownReward = win ? result.reward : result.runCoins;
            rewardRow.gameObject.SetActive(shownReward > 0);
            reward.Set(0, true);

            trackRoot.gameObject.SetActive(win);
            trackCard.gameObject.SetActive(win);
            track.Set(result.trackFrom, true);
            chestBonus.gameObject.SetActive(false);
            giftIcon.localScale = Vector3.one;

            tipText.gameObject.SetActive(!win && !string.IsNullOrEmpty(result.tip));
            tipCard.gameObject.SetActive(tipText.gameObject.activeSelf);
            tipText.text = result.tip;

            collect.label.text = win ? "COLLECT" : "RETRY";
            collect.SetColors(th.green, th.greenDark);
            collect.button.interactable = true;
            doubleButton.gameObject.SetActive(win && result.reward > 0 && RewardedAds.IsReady);
            doubleButton.button.interactable = true;
            doubleButton.SetPulse(true);
            collect.SetPulse(!doubleButton.gameObject.activeSelf);

            Pop.Play(ribbonRoot, 0.4f);
            Pop.Play(card, 0.6f);
        }

        void Update()
        {
            time += Time.unscaledDeltaTime;
            // Staged reveal: stats → reward → track.
            if (stage == 0 && time > 0.3f)
            {
                stage = 1;
                if (info.win) survivors.Set(info.survivors);
                kills.Set(info.kills);
            }
            if (stage == 1 && time > 0.7f)
            {
                stage = 2;
                reward.Set(info.win ? info.reward * rewardMult : info.runCoins);
                if (info.win) Sfx.Pickup();
            }
            if (stage == 2 && time > 1.15f && info.win)
            {
                stage = 3;
                track.Set(info.trackTo);
            }
            if (stage == 3 && info.chest > 0 && track.shown >= 0.999f)
            {
                stage = 4;
                chestBonus.gameObject.SetActive(true);
                chestBonusText.text = "+" + info.chest;
                Pop.Play(giftIcon, 1.6f);
                Pop.Play(chestBonus, 0.3f);
                Sfx.Upgrade();
                Haptics.Medium();
            }
            if (stage == 4)
            {
                float s = 1f + Mathf.Abs(Mathf.Sin(time * 5f)) * 0.08f;
                giftIcon.localScale = new Vector3(s, s, 1f);
            }
        }

        void OnDouble()
        {
            if (collecting) return;
            // Both buttons wait for the ad: collecting x1 while it loads would run the coin flight twice.
            doubleButton.button.interactable = false;
            collect.button.interactable = false;
            const string placement = "result_double";
            Analytics.AdButton(placement);
            RewardedAds.Show(ok =>
            {
                Analytics.AdResult(placement, ok);
                if (!this || collecting) return; // the level was reloaded, or the reward is already collected
                if (!ok)
                {
                    doubleButton.button.interactable = true;
                    collect.button.interactable = true;
                    return;
                }
                doubleButton.gameObject.SetActive(false);
                rewardMult = 2;
                reward.Set(info.reward * rewardMult);
                Collect(rewardMult);
            });
        }

        void OnCollect()
        {
            if (collecting) return;
            if (!info.win)
            {
                collecting = true;
                onDone?.Invoke();
                return;
            }
            Collect(1);
        }

        void Collect(int mult)
        {
            collecting = true;
            collect.button.interactable = false;
            doubleButton.button.interactable = false;
            onCollect?.Invoke(mult);

            int total = info.reward * mult + info.chest;
            int start = info.coinsBefore;
            const int n = 12;
            flight.Launch(rewardRow, coins.icon, n, remaining =>
            {
                int landed = n - remaining;
                coins.Set(start + Mathf.RoundToInt(total * landed / (float)n), false);
                coins.Bump();
                Sfx.Pickup();
                Haptics.Light();
            }, () => StartCoroutine(FinishLater()));
        }

        System.Collections.IEnumerator FinishLater()
        {
            yield return new WaitForSecondsRealtime(0.45f);
            onDone?.Invoke();
        }
    }
}
