using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RecruitRush
{
    /// <summary>
    /// The shop screen ("Parade ground"), over the live scene:
    ///   back / title / coins (the shared HUD counter) → the showcase (<see cref="ShopStage"/>) → item name →
    ///   SQUAD | MAPS tabs → carousel → one button.
    /// The centred card is tried on once the carousel rests; leaving, changing tabs and starting a run go back to what
    /// is equipped. Item states come from <see cref="MetaProgress.StateOf"/> and nothing is computed here.
    /// Layout and look live in Prefabs/UI/Shop.prefab (referenced by GameAssets); colours come from UiTheme.
    /// </summary>
    public class ShopView : MonoBehaviour, IScreenPrefab
    {
        /// <summary>The carousel rests this long before the centred item is tried on.</summary>
        const float PreviewDelay = 0.15f;
        /// <summary>The camera's way back to the lobby.</summary>
        const float CameraBack = 0.45f;
        const float ConfirmTime = 2.5f;
        /// <summary>A second tap sooner than this is a double tap, not a confirmation.</summary>
        const float ConfirmGuard = 0.35f;
        const float CelebrationTime = 1.1f;
        /// <summary>Input comes back after this even if the coin flight never reports.</summary>
        const float BuyTimeout = 3f;
        const float ToastTime = 1.6f;
        /// <summary>Carousel speed (units per second) from which a release moves on to the next card.</summary>
        const float FlickSpeed = 500f;

        [SerializeField] CanvasGroup group;
        [SerializeField] TactileButton back;

        [Header("Showcase")]
        [Tooltip("The open part of the screen: a finger there turns the squad or slides along the road.")]
        [SerializeField] ShopDragArea showcase;
        [Tooltip("Parade view / battle view of the squad.")]
        [SerializeField] TactileButton viewButton;
        [SerializeField] TextMeshProUGUI viewLabel;

        [Header("Item")]
        [SerializeField] TitleText itemName;
        [Tooltip("Over the name while something not owned is tried on.")]
        [SerializeField] GameObject previewTag;
        [SerializeField] TactileButton squadTab;
        [SerializeField] TactileButton mapsTab;
        [Tooltip("Red dot: the tab holds something new.")]
        [SerializeField] GameObject squadDot;
        [SerializeField] GameObject mapsDot;

        [Header("Carousel")]
        [SerializeField] ShopDragArea drag;
        [SerializeField] RectTransform cardRoot;
        [SerializeField] ShopCard cardPrefab;
        [Tooltip("Distance between card centres.")]
        [SerializeField] float cardSpacing = 270f;
        [Tooltip("Size of the cards beside the centred one.")]
        [SerializeField] float sideScale = 0.82f;

        [Header("Button")]
        [SerializeField] TactileButton action;
        [SerializeField] CoinTag actionTag;
        [SerializeField] Sprite coinSprite;
        [SerializeField] Sprite lockSprite, checkSprite;

        [Header("Feedback")]
        [SerializeField] CanvasGroup toast;
        [SerializeField] TextMeshProUGUI toastText;
        [Tooltip("Slams down after a purchase.")]
        [SerializeField] CanvasGroup stamp;
        [SerializeField] TitleText stampTitle;

        [Header("Enter / exit")]
        [SerializeField] float enterDuration = 0.45f;
        [SerializeField] float exitDuration = 0.22f;
        [SerializeField] LobbyView.Slide[] slides;

        readonly List<ShopCard> cards = new();
        CosmeticDef[] items = Array.Empty<CosmeticDef>();
        Vector2[] slideRest;
        CoinCounter coins;
        RectTransform screen;
        /// <summary>The showcase in the world; null when its prefab is incomplete.</summary>
        ShopStage stage;
        /// <summary>The coins of the purchase being celebrated; its own layer, so leaving can take it away.</summary>
        CoinFlight flight;
        /// <summary>Escape, and Android's system "back". An action also catches a press released within one frame.</summary>
        InputAction systemBack;
        Action onBack, onBought;

        CosmeticKind tab;
        int level, selected;
        float position, glide, rest, animTime, confirmSince, busyUntil, toastLeft, stampTime;
        bool entering, leaving, held, previewPending, confirming, busy;

        public bool IsWired
        {
            get
            {
                if (!(group && back && back.IsWired && itemName.face && itemName.back && previewTag && squadTab &&
                      squadTab.IsWired && mapsTab && mapsTab.IsWired && squadDot && mapsDot && drag && cardRoot &&
                      cardPrefab && cardPrefab.IsWired && action && action.IsWired && actionTag && actionTag.icon &&
                      actionTag.text && coinSprite && lockSprite && checkSprite && toast && toastText && stamp &&
                      stampTitle.face && stampTitle.back && slides != null && showcase && viewButton &&
                      viewButton.IsWired && viewLabel)) return false;
                foreach (var s in slides)
                    if (!s.rect || !s.group) return false;
                return true;
            }
        }

        public bool Visible => gameObject.activeSelf && !leaving;

        /// <summary>The prefab is assigned and complete, so the lobby may offer the shop.</summary>
        public static bool CanCreate => Art.Assets && Art.Assets.shop && Art.Assets.shop.IsWired;

        /// <param name="onBack">The back button or the system "back" was pressed.</param>
        /// <param name="onBought">Coins were just spent: refresh the counter.</param>
        public static ShopView Create(RectTransform safe, RectTransform root, CoinCounter coins, Action onBack,
            Action onBought)
        {
            if (!CanCreate)
            {
                Debug.LogError("[SHOP] The shop prefab (GameAssets.shop) is missing or incomplete.");
                return null;
            }
            var v = Instantiate(Art.Assets.shop, safe);
            v.name = "Shop";
            v.coins = coins;
            v.onBack = onBack;
            v.onBought = onBought;
            v.screen = root;
            v.stage = ShopStage.Create();
            v.Bind();
            return v;
        }

        void Bind()
        {
            Themes.Apply(transform);
            back.OnClick(() => onBack?.Invoke());
            squadTab.OnClick(() => ChangeTab(CosmeticKind.Skin));
            mapsTab.OnClick(() => ChangeTab(CosmeticKind.Map));
            action.OnClick(OnAction);
            drag.Pressed += OnPressed;
            drag.Dragged += OnDragged;
            drag.Released += OnReleased;
            drag.Tapped += OnTapped;
            showcase.Pressed += () =>
            {
                if (stage && !leaving) stage.Press();
            };
            showcase.Dragged += dx =>
            {
                if (stage && !leaving) stage.Drag(dx);
            };
            showcase.Released += speed =>
            {
                if (stage && !leaving) stage.Release(speed);
            };
            viewButton.OnClick(ToggleView);
            slideRest = new Vector2[slides.Length];
            for (int i = 0; i < slides.Length; i++) slideRest[i] = slides[i].rect.anchoredPosition;
            systemBack = new InputAction("ShopBack", InputActionType.Button, "<Keyboard>/escape");
            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            systemBack?.Dispose();
            if (stage) Destroy(stage.gameObject);
        }

        // ---------------- Show / hide ----------------

        /// <param name="level">The player's current level.</param>
        public void Show(int level)
        {
            this.level = level;
            gameObject.SetActive(true);
            entering = true;
            leaving = busy = held = false;
            animTime = toastLeft = 0f;
            group.alpha = 0f;
            group.blocksRaycasts = true;
            toast.gameObject.SetActive(false);
            stamp.gameObject.SetActive(false);
            systemBack.Enable();
            MetaProgress.MarkShopOpened();
            if (stage && GameManager.I) stage.Show(GameManager.I.Squad, GameManager.I.Cam);
            ShowTab(CosmeticKind.Skin);
            for (int i = 0; i < slides.Length; i++)
            {
                slides[i].rect.anchoredPosition = slideRest[i] + slides[i].enterFrom;
                slides[i].group.alpha = 0f;
            }
        }

        /// <summary>Slides away. Whatever was tried on comes off at once.</summary>
        public void Hide()
        {
            if (!Visible) return;
            leaving = true;
            entering = held = confirming = busy = false;
            animTime = 0f;
            group.blocksRaycasts = false;
            toast.gameObject.SetActive(false);
            stamp.gameObject.SetActive(false);
            systemBack.Disable();
            ClearFlight();
            if (stage) stage.Hide(CameraBack); // before the revert: the showcase must not replay it as a change
            Cosmetics.Revert();
            PlayerPrefs.Save();
        }

        void ClearFlight()
        {
            if (flight) Destroy(flight.gameObject);
            flight = null;
        }

        /// <summary>Gone without an animation (a run is starting).</summary>
        public void Close()
        {
            if (!gameObject.activeSelf) return;
            if (stage) stage.Hide(0f);
            Hide();
            Finish();
        }

        void Finish()
        {
            leaving = false;
            for (int i = 0; i < slides.Length; i++) slides[i].rect.anchoredPosition = slideRest[i];
            gameObject.SetActive(false);
        }

        /// <summary>Redraws the states after coins or purchases changed outside the shop.</summary>
        public void Refresh()
        {
            if (!Visible) return;
            confirming = false;
            RefreshAll();
        }

        // ---------------- Tabs and cards ----------------

        CosmeticDef Current => selected < items.Length ? items[selected] : null;

        void ChangeTab(CosmeticKind kind)
        {
            if (busy || leaving || kind == tab) return;
            Sfx.Pickup();
            ShowTab(kind);
        }

        void ShowTab(CosmeticKind kind)
        {
            Cosmetics.Revert();
            tab = kind;
            confirming = held = false;
            foreach (var card in cards) Destroy(card.gameObject);
            cards.Clear();

            var catalog = Cosmetics.Catalog;
            CosmeticDef[] list = !catalog ? null : kind == CosmeticKind.Skin ? catalog.skins : (CosmeticDef[])catalog.maps;
            items = list ?? Array.Empty<CosmeticDef>();
            foreach (var _ in items)
            {
                var card = Instantiate(cardPrefab, cardRoot);
                Themes.Apply(card.transform);
                cards.Add(card);
            }
            selected = Mathf.Max(0, Array.IndexOf(items, MetaProgress.Equipped(kind)));
            position = selected;
            glide = rest = 0f;
            previewPending = true;
            if (selected < cards.Count) cards[selected].transform.SetAsLastSibling();
            if (stage) stage.ShowRoadside(kind == CosmeticKind.Map);
            RefreshView();
            RefreshAll();
            LayoutCards();
        }

        void ToggleView()
        {
            if (!stage || leaving) return;
            stage.ShowBattleView(!stage.BattleView);
            Sfx.Pickup();
            RefreshView();
        }

        void RefreshView()
        {
            var th = UiTheme.Current;
            viewButton.gameObject.SetActive(stage && tab == CosmeticKind.Skin);
            viewButton.SetColors(th.slateFace, th.slateLip); // a secondary control: green is the purchase
            if (stage) viewLabel.text = stage.BattleView ? "PARADE VIEW" : "BATTLE VIEW";
        }

        void Select(int index)
        {
            if (cards.Count == 0) return;
            index = Mathf.Clamp(index, 0, cards.Count - 1);
            if (index == selected) return;
            selected = index;
            confirming = false;
            previewPending = true;
            rest = 0f;
            cards[selected].transform.SetAsLastSibling(); // the centred card overlaps its neighbours
            Haptics.Light();
            RefreshText();
            RefreshAction();
        }

        void TryOn()
        {
            previewPending = false;
            var def = Current;
            // A lost catalog entry (Cosmetics.Init has logged it) shows the base look.
            Cosmetics.Preview(def ? def : Cosmetics.Catalog ? Cosmetics.Catalog.Base(tab) : null);
            if (!MetaProgress.IsNew(def, level)) return;
            MetaProgress.MarkSeen(def, level);
            RefreshCards();
            RefreshTabs();
        }

        void LayoutCards()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                float offset = i - position, distance = Mathf.Abs(offset);
                var card = cards[i];
                var rect = (RectTransform)card.transform;
                rect.anchoredPosition = new Vector2(offset * cardSpacing, 0f);
                float scale = Mathf.Lerp(1f, sideScale, distance);
                rect.localScale = new Vector3(scale, scale, 1f);
                card.Group.alpha = distance <= 1f ? Mathf.Lerp(1f, 0.85f, distance) : Mathf.Lerp(0.85f, 0f, distance - 1f);
                card.Group.blocksRaycasts = card.Group.alpha > 0.2f;
            }
        }

        void MoveCarousel(float dt)
        {
            if (!held && dt > 0f)
            {
                position = Mathf.SmoothDamp(position, selected, ref glide, 0.09f, Mathf.Infinity, dt);
                if (Mathf.Abs(position - selected) < 0.01f)
                {
                    position = selected;
                    glide = 0f;
                    rest += dt;
                    if (previewPending && rest >= PreviewDelay) TryOn();
                }
                else rest = 0f;
            }
            LayoutCards();
        }

        void OnPressed()
        {
            if (busy || leaving) return;
            held = true;
            glide = rest = 0f;
        }

        void OnDragged(float dx)
        {
            if (!held || cards.Count == 0) return;
            float step = -dx / cardSpacing, next = position + step;
            if (next < 0f || next > cards.Count - 1) next = position + step * 0.35f; // rubber band past the ends
            position = Mathf.Clamp(next, -0.5f, cards.Count - 0.5f);
            Select(Mathf.RoundToInt(position));
        }

        void OnReleased(float speed)
        {
            if (!held) return;
            held = false;
            if (speed < -FlickSpeed) Select(Mathf.FloorToInt(position) + 1);
            else if (speed > FlickSpeed) Select(Mathf.CeilToInt(position) - 1);
            else Select(Mathf.RoundToInt(position));
        }

        void OnTapped(GameObject under)
        {
            if (busy || leaving || !under) return;
            int index = cards.IndexOf(under.GetComponentInParent<ShopCard>());
            if (index < 0) return;
            if (index != selected)
            {
                Select(index);
                return;
            }
            var state = MetaProgress.StateOf(Current, level);
            if (state is CosmeticState.Locked or CosmeticState.NotEnough or CosmeticState.Unavailable) Refuse(state);
            else Pop.Play(cards[selected].Body, 1.06f);
        }

        // ---------------- The button ----------------

        void OnAction()
        {
            if (busy || leaving || cards.Count == 0) return;
            var def = Current;
            var state = MetaProgress.StateOf(def, level);
            switch (state)
            {
                case CosmeticState.CanBuy:
                    if (!confirming)
                    {
                        confirming = true;
                        confirmSince = Time.unscaledTime;
                        RefreshAction();
                        Pop.Play(action.block.root, 1.08f); // the root's scale belongs to PressFeedback
                        Sfx.Pickup();
                    }
                    else if (Time.unscaledTime - confirmSince >= ConfirmGuard) Buy(def);
                    break;
                case CosmeticState.Owned:
                    if (!MetaProgress.Equip(def)) break;
                    previewPending = false;
                    RefreshAll();
                    Pop.Play(cards[selected].Body, 1.15f);
                    Sfx.Upgrade();
                    Haptics.Medium();
                    break;
                case CosmeticState.Equipped:
                    Pop.Play(cards[selected].Body, 1.05f);
                    Haptics.Light();
                    break;
                default:
                    Refuse(state);
                    break;
            }
        }

        /// <summary>The card and the button shake; the camera does not.</summary>
        void Refuse(CosmeticState state)
        {
            Shake.Play(cards[selected].Body, 16f);
            Shake.Play(action.body, 14f);
            Sfx.Deny();
            Haptics.Light();
            if (state != CosmeticState.NotEnough) return;
            toastText.text = "Earn coins in battle";
            toastLeft = ToastTime;
            toast.gameObject.SetActive(true);
            Pop.Play(toast.transform, 0.7f);
        }

        void Buy(CosmeticDef def)
        {
            confirming = false;
            // Paid, owned, equipped and saved here, before anything animates: quitting now loses nothing.
            if (!MetaProgress.TryBuy(def, level))
            {
                RefreshAll();
                return;
            }
            Debug.Log($"[SHOP] bought {def.id}, coins={MetaProgress.Coins}");
            Analytics.ShopBuy(def.id, def.price);
            previewPending = held = false;
            position = selected;
            busy = true; // further taps wait for the celebration
            busyUntil = Time.unscaledTime + BuyTimeout;
            toast.gameObject.SetActive(false);
            onBought?.Invoke();
            RefreshAll();
            Sfx.Pickup();
            ClearFlight();
            flight = CoinFlight.Create(UiKit.Stretch(screen, "ShopCoins"));
            flight.Launch(coins.icon, cards[selected].Picture, 8, _ => Haptics.Light(), Celebrate);
        }

        void Celebrate()
        {
            if (!this || !Visible || !busy) return;
            busyUntil = Time.unscaledTime + CelebrationTime;
            stampTitle.Text = tab == CosmeticKind.Skin ? "ENLISTED" : "UNLOCKED";
            stampTime = 0f;
            stamp.gameObject.SetActive(true);
            AnimateStamp();
            Pop.Play(cards[selected].Body, 1.2f);
            if (stage) stage.Celebrate();
            Sfx.Stamp();
            Sfx.Upgrade();
            Haptics.Heavy();
        }

        // ---------------- Refresh ----------------

        void RefreshAll()
        {
            RefreshCards();
            RefreshText();
            RefreshAction();
            RefreshTabs();
        }

        void RefreshCards()
        {
            for (int i = 0; i < cards.Count; i++)
                cards[i].Show(items[i], tab, MetaProgress.StateOf(items[i], level), MetaProgress.IsNew(items[i], level));
        }

        void RefreshText()
        {
            var def = Current;
            itemName.Text = def ? def.title.ToUpperInvariant() : "UNKNOWN";
            previewTag.SetActive(MetaProgress.StateOf(def, level) is CosmeticState.Locked or CosmeticState.CanBuy
                or CosmeticState.NotEnough);
        }

        void RefreshTabs()
        {
            var th = UiTheme.Current;
            bool squad = tab == CosmeticKind.Skin;
            squadTab.SetColors(squad ? th.blue : th.slateDeep, squad ? th.blueDark : th.slateLip);
            mapsTab.SetColors(squad ? th.slateDeep : th.blue, squad ? th.slateLip : th.blueDark);
            squadDot.SetActive(MetaProgress.HasNew(CosmeticKind.Skin, level));
            mapsDot.SetActive(MetaProgress.HasNew(CosmeticKind.Map, level));
        }

        void RefreshAction()
        {
            var th = UiTheme.Current;
            var def = Current;
            var state = MetaProgress.StateOf(def, level);
            bool skin = tab == CosmeticKind.Skin;
            var coin = th.coinIcon ? th.coinIcon : coinSprite;
            string text;
            Sprite icon = null;
            Color face = th.slateDeep, lip = th.slateLip;
            switch (state)
            {
                case CosmeticState.Locked:
                    text = "UNLOCKS AT LV " + def.unlockLevel;
                    icon = lockSprite;
                    break;
                case CosmeticState.CanBuy:
                    text = (confirming ? "CONFIRM " : "BUY ") + def.price;
                    icon = coin;
                    face = confirming ? th.gold : th.green;
                    lip = confirming ? th.goldDark : th.greenDark;
                    break;
                case CosmeticState.NotEnough:
                    text = $"NEED {MetaProgress.Missing(def)} MORE";
                    icon = coin;
                    break;
                case CosmeticState.Owned:
                    text = skin ? "EQUIP" : "SELECT";
                    face = th.green;
                    lip = th.greenDark;
                    break;
                case CosmeticState.Equipped:
                    text = skin ? "EQUIPPED" : "SELECTED";
                    icon = checkSprite;
                    break;
                default:
                    text = "UNAVAILABLE";
                    break;
            }
            if (state != CosmeticState.NotEnough) toast.gameObject.SetActive(false); // its advice no longer applies
            action.SetColors(face, lip);
            if (icon) actionTag.icon.sprite = icon;
            actionTag.Set(text, icon);
            action.SetPulse(state == CosmeticState.CanBuy);
        }

        // ---------------- Frame ----------------

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (leaving)
            {
                Leave(dt);
                return;
            }
            // Android's system "back" arrives as Escape.
            if (systemBack.WasPerformedThisFrame())
            {
                onBack?.Invoke();
                return;
            }
            if (entering) Enter(dt);
            MoveCarousel(dt);
            if (confirming && Time.unscaledTime - confirmSince > ConfirmTime)
            {
                confirming = false;
                RefreshAction();
            }
            if (busy && Time.unscaledTime > busyUntil)
            {
                busy = false;
                stamp.gameObject.SetActive(false);
            }
            if (stamp.gameObject.activeSelf)
            {
                stampTime += dt;
                AnimateStamp();
            }
            if (toast.gameObject.activeSelf)
            {
                toastLeft -= dt;
                toast.alpha = Mathf.Clamp01(toastLeft / 0.25f);
                if (toastLeft <= 0f) toast.gameObject.SetActive(false);
            }
        }

        /// <summary>Slams down from large, holds, fades with the end of the celebration.</summary>
        void AnimateStamp()
        {
            float k = Mathf.Clamp01(stampTime / 0.2f);
            float scale = Mathf.LerpUnclamped(2.4f, 1f, Ease.OutBack(k, 1.2f));
            stamp.transform.localScale = new Vector3(scale, scale, 1f);
            stamp.alpha = Mathf.Min(Mathf.Clamp01(k * 2f), Mathf.Clamp01((CelebrationTime - stampTime) / 0.25f));
        }

        void Enter(float dt)
        {
            animTime += dt;
            group.alpha = Mathf.Clamp01(animTime / 0.2f);
            bool done = group.alpha >= 1f;
            for (int i = 0; i < slides.Length; i++)
            {
                var s = slides[i];
                float k = Mathf.Clamp01((animTime - s.delay) / enterDuration);
                if (k < 1f) done = false;
                s.rect.anchoredPosition = Vector2.LerpUnclamped(slideRest[i] + s.enterFrom, slideRest[i], Ease.OutBack(k, 1.1f));
                s.group.alpha = Mathf.Clamp01(k * 2f);
            }
            if (done) entering = false;
        }

        void Leave(float dt)
        {
            animTime += dt;
            float k = Mathf.Clamp01(animTime / exitDuration), e = k * k;
            for (int i = 0; i < slides.Length; i++)
                slides[i].rect.anchoredPosition = Vector2.Lerp(slideRest[i], slideRest[i] + slides[i].exitTo, e);
            group.alpha = 1f - Ease.InOutQuad(k);
            if (k >= 1f) Finish();
        }
    }
}
