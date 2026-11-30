using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// Lobby upgrade tile (one of three in the bottom dock):
    ///   [icon]  SQUAD           (•) ← red dot when affordable
    ///           Lv.7
    ///        +1 SOLDIER          ← what the next level gives
    ///   [ coin  1.2K ]           ← price strip: green = buy, slate = saving, gold = MAX
    /// No glow halos or wells: state is read from the price color and the dot.
    /// Look lives in Prefabs/UI/UpgradeTile.prefab; the three tiles in the lobby prefab are instances of it.
    /// </summary>
    public class UpgradeTile : MonoBehaviour
    {
        public TactileButton button;
        [Tooltip("Coins land here after a purchase.")]
        public RectTransform priceAnchor;
        [SerializeField] Image icon;
        [SerializeField] TextMeshProUGUI levelText, effectText;
        [SerializeField] Block priceStrip;
        [SerializeField] CoinTag price;
        [Tooltip("Shown while the upgrade is affordable.")]
        [SerializeField] RectTransform dot;
        [Tooltip("Hops while the upgrade is affordable.")]
        [SerializeField] IdleHop hop;
        [Header("Icon tints")]
        [SerializeField] Color lockedIcon = new(0.55f, 0.58f, 0.68f, 0.7f);
        [Tooltip("Not affordable yet.")]
        [SerializeField] Color waitingIcon = new(0.88f, 0.9f, 0.96f, 1f);
        [SerializeField] Color waitingCoin = new(0.75f, 0.78f, 0.88f, 1f);
        bool wasAffordable;

        public bool IsWired => button && button.IsWired && button.block.root && priceAnchor && icon && levelText && effectText &&
                               priceStrip.faceImage && priceStrip.lipImage && price && price.icon && price.text && dot && hop;

        public void OnClick(Action action) => button.OnClick(action);

        /// <param name="unlockAt">0 when available; otherwise the level that opens it (tile shows a dimmed "LVL N").</param>
        public void SetState(int level, string effect, int price, int coins, bool affordable, bool maxed, int unlockAt = 0)
        {
            var th = UiTheme.Current;
            if (unlockAt > 0)
            {
                levelText.text = "LOCKED";
                effectText.text = effect;
                priceStrip.SetColors(th.slateDeep, th.slateLip);
                this.price.Set("LVL " + unlockAt, false);
                this.price.text.color = th.textMuted;
                UiKit.InkLabel(this.price.text, th.slateLip);
                dot.gameObject.SetActive(false);
                wasAffordable = false;
                hop.enabled = false;
                icon.color = lockedIcon;
                button.button.interactable = false;
                return;
            }
            levelText.text = "Lv." + level;
            effectText.text = maxed ? "" : effect;

            Color face = affordable ? th.green : maxed ? th.gold : th.slateDeep;
            Color lip = affordable ? th.greenDark : maxed ? th.goldDark : th.slateLip;
            priceStrip.SetColors(face, lip);
            this.price.Set(maxed ? "MAX" : RollingCounter.Format(price, true), !maxed);
            this.price.text.color = affordable || maxed ? th.textMain : th.textMuted;
            this.price.icon.color = affordable ? Color.white : waitingCoin;
            UiKit.InkLabel(this.price.text, lip);

            bool becameAffordable = affordable && !wasAffordable;
            dot.gameObject.SetActive(affordable);
            if (becameAffordable) Pop.Play(dot, 0.2f);
            wasAffordable = affordable;
            hop.enabled = affordable;
            icon.color = maxed || affordable ? Color.white : waitingIcon;
            button.button.interactable = !maxed;
        }

        /// <summary>Stagger this tile's idle hop so the three tiles (and PLAY) never jump together.</summary>
        public void HopOffset(float seconds) => hop.Offset(seconds);

        public void Bought()
        {
            Pop.Play(icon.transform, 1.35f);
            Pop.Play(levelText.transform, 1.4f);
            Pop.Play(button.block.root, 1.08f);
        }
    }
}
