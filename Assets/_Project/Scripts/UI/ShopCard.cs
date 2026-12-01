using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// One card of the shop carousel: picture, name and a state strip. Each state differs by its mark and its words,
    /// not only by colour. Look lives in Prefabs/UI/ShopCard.prefab; the shop places, scales and fades the card.
    /// </summary>
    public class ShopCard : MonoBehaviour, IPrefabParts
    {
        [SerializeField] CanvasGroup group;
        [Tooltip("Punches and shakes. The root belongs to the carousel.")]
        [SerializeField] RectTransform body;
        [SerializeField] Image picture;
        [SerializeField] TextMeshProUGUI nameText;
        [SerializeField] Block strip;
        [SerializeField] CoinTag stripTag;
        [Header("Marks")]
        [Tooltip("Around the selected item.")]
        [SerializeField] GameObject frame;
        [SerializeField] GameObject check;
        [SerializeField] GameObject lockBadge;
        [Tooltip("Unlocked and not looked at yet.")]
        [SerializeField] GameObject newDot;
        [Header("Sprites")]
        [Tooltip("Shown while an item has no icon of its own.")]
        [SerializeField] Sprite skinPlaceholder;
        [SerializeField] Sprite mapPlaceholder;
        [SerializeField] Sprite coinSprite, lockSprite;
        [Tooltip("Picture tint of a locked or unavailable item.")]
        [SerializeField] Color dimmed = new(0.7f, 0.74f, 0.88f, 1f);

        public CanvasGroup Group => group;
        public RectTransform Body => body;
        public RectTransform Picture => picture.rectTransform;

        public bool IsWired => group && body && picture && nameText && strip.faceImage && strip.lipImage && stripTag &&
                               stripTag.icon && stripTag.text && frame && check && lockBadge && newDot &&
                               skinPlaceholder && mapPlaceholder && coinSprite && lockSprite;

        /// <param name="def">Null for a lost catalog entry.</param>
        public void Show(CosmeticDef def, CosmeticKind kind, CosmeticState state, bool isNew)
        {
            var th = UiTheme.Current;
            nameText.text = def ? def.title.ToUpperInvariant() : "UNKNOWN";
            picture.sprite = def && def.icon ? def.icon : kind == CosmeticKind.Skin ? skinPlaceholder : mapPlaceholder;
            picture.color = state is CosmeticState.Locked or CosmeticState.Unavailable ? dimmed : Color.white;

            string text;
            Sprite icon = null;
            Color face = th.slateDeep, lip = th.slateLip, ink = th.textMain;
            switch (state)
            {
                case CosmeticState.Locked:
                    text = "LV " + def.unlockLevel;
                    icon = lockSprite;
                    ink = th.textMuted;
                    break;
                case CosmeticState.CanBuy:
                    text = def.price.ToString();
                    icon = Coin(th);
                    face = th.green;
                    lip = th.greenDark;
                    break;
                case CosmeticState.NotEnough:
                    text = def.price.ToString();
                    icon = Coin(th);
                    ink = th.textMuted;
                    break;
                case CosmeticState.Owned:
                    text = "OWNED";
                    face = th.blue;
                    lip = th.blueDark;
                    break;
                case CosmeticState.Equipped:
                    text = kind == CosmeticKind.Skin ? "EQUIPPED" : "SELECTED";
                    face = th.green;
                    lip = th.greenDark;
                    break;
                default:
                    text = "UNAVAILABLE";
                    ink = th.textMuted;
                    break;
            }
            strip.SetColors(face, lip);
            if (icon) stripTag.icon.sprite = icon;
            stripTag.text.color = ink;
            UiKit.InkLabel(stripTag.text, lip);
            stripTag.Set(text, icon);

            frame.SetActive(state == CosmeticState.Equipped);
            check.SetActive(state == CosmeticState.Equipped);
            lockBadge.SetActive(state == CosmeticState.Locked);
            newDot.SetActive(isNew);
        }

        Sprite Coin(UiTheme th) => th.coinIcon ? th.coinIcon : coinSprite;
    }
}
