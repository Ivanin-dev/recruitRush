using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// Start screen over the live scene. The squad (framed close-up by the camera) is the hero; the UI is thin and
    /// hugs the edges, answering three questions in reading order:
    ///   where am I going → level road (5 nodes, chest milestones) + "CHEST IN N"
    ///   what can I do now → PLAY (thumb zone) and the affordable upgrade (red dot, green price)
    ///   what do I have   → coins (shared HUD counter, top-right)
    /// Layout: [gear] ............ [coins] / level road / (squad) / hand hint / PLAY / dock of three upgrade tiles.
    /// Soft indigo gradients at the top and bottom keep text readable without panels. Enters with a short stagger,
    /// leaves in sync with the camera glide on PLAY.
    /// Layout and look live in Prefabs/UI/Lobby.prefab (referenced by GameAssets); colours come from UiTheme.
    /// </summary>
    public class LobbyView : MonoBehaviour, IScreenPrefab
    {
        static readonly MetaUpgrade[] Order = { MetaUpgrade.Squad, MetaUpgrade.Damage, MetaUpgrade.FireRate };

        /// <summary>A block of the screen that slides in on show and out when PLAY is pressed.</summary>
        [Serializable]
        public struct Slide
        {
            public RectTransform rect;
            public CanvasGroup group;
            [Tooltip("Offset it slides in from.")]
            public Vector2 enterFrom;
            [Tooltip("Offset it leaves to.")]
            public Vector2 exitTo;
            public float delay;
        }

        /// <summary>The level road: templates saved in the prefab, cloned for the five levels around the current one.</summary>
        [Serializable]
        public struct LevelRoad
        {
            public RectTransform root;
            [Header("Templates (they preview the road in the editor and are hidden in the game)")]
            public RectTransform segmentDone;
            public RectTransform segmentOpen, glow, chest;
            [Tooltip("Only the look: they are placed by the heights below, not by their own position.")]
            public RectTransform newTag, skull;
            public LevelNode current, done, next, elite;
            [Header("Spacing (canvas units)")]
            [Tooltip("Distance between two levels; the length of a connector is set on the segment templates. " +
                     "A node's height comes from its template.")]
            public float spacing;
            [Tooltip("Height of the markers over an upcoming level.")]
            public float badgeY;
            [Tooltip("Height of the markers over the current level.")]
            public float currentBadgeY;
            [Tooltip("Lift of the NEW label and of the skull from that height.")]
            public float newTagLift, skullLift;
            [Tooltip("Extra height of the skull when NEW sits under it.")]
            public float badgeStack;

            public bool IsWired => root && segmentDone && segmentOpen && glow && chest && newTag && skull && current &&
                                   current.number && current.gift && done && done.number && next && next.number && elite &&
                                   elite.number;
        }

        [SerializeField] CanvasGroup group;
        [Tooltip("The gear in the top-left corner.")]
        [SerializeField] Button settings;

        [Header("Level road")]
        [SerializeField] LevelRoad road;
        [SerializeField] TextMeshProUGUI chestText;

        [Header("Play")]
        [SerializeField] TactileButton play;
        [Tooltip("The level line under PLAY. Auto-size is set by the script: off without a scenario tag, " +
                 "down to half of this font size with one.")]
        [SerializeField] TextMeshProUGUI playSub;
        [SerializeField] IdleHop playHop;

        [Header("Drag hint (first levels)")]
        [SerializeField] RectTransform hand;
        [Tooltip("Distance to each side.")]
        [SerializeField] float handRange = 90f;
        [SerializeField] float handSpeed = 2.4f;
        [Tooltip("Degrees at the ends of the swing.")]
        [SerializeField] float handTilt = 8f;

        [Header("Upgrade dock")]
        [Tooltip("Squad, damage, fire rate.")]
        [SerializeField] UpgradeTile[] tiles;

        [Header("Shop")]
        [SerializeField] TactileButton shop;
        [Tooltip("Holds the SHOP button and slides with it; hidden before the shop's level.")]
        [SerializeField] GameObject shopSlot;
        [Tooltip("Until the shop has been opened once.")]
        [SerializeField] GameObject shopNew;
        [Tooltip("Something unlocked since then and not looked at yet.")]
        [SerializeField] GameObject shopDot;

        [Header("Enter / exit")]
        [SerializeField] float enterDuration = 0.42f;
        [SerializeField] float exitDuration = 0.3f;
        [SerializeField] Slide[] slides;

        readonly List<GameObject> spawned = new();
        Vector2[] slideRest;
        Vector2 handRest;
        Quaternion handRestRotation;
        float playSubSize;
        CoinCounter coins;
        CoinFlight flight;
        Func<MetaUpgrade, bool> onBuy;
        Action onPlay, onSettings, onShop;
        bool hiding, entering;
        float animT, handT, inputDelay;
        int level;

        public bool IsWired
        {
            get
            {
                if (!(group && settings && road.IsWired && chestText && play && play.IsWired && playSub && playHop && hand &&
                      tiles != null && tiles.Length == Order.Length && slides != null && shop && shop.IsWired && shopSlot &&
                      shopNew && shopDot)) return false;
                foreach (var tile in tiles)
                    if (!tile || !tile.IsWired) return false;
                foreach (var s in slides)
                    if (!s.rect || !s.group) return false;
                return true;
            }
        }

        public bool Visible => gameObject.activeSelf && !hiding;

        /// <param name="onShop">Null = there is no shop to open: its button stays hidden.</param>
        public static LobbyView Create(RectTransform safe, RectTransform root, CoinCounter coins, Action onPlay,
            Func<MetaUpgrade, bool> onBuy, Action onSettings, Action onShop = null)
        {
            var v = Instantiate(Art.Assets.lobby, safe);
            v.name = "Lobby";
            v.onPlay = onPlay;
            v.onBuy = onBuy;
            v.onSettings = onSettings;
            v.onShop = onShop;
            v.coins = coins;
            v.flight = CoinFlight.Create(root);
            v.Bind();
            return v;
        }

        void Bind()
        {
            Themes.Apply(transform);
            settings.onClick.AddListener(() => onSettings?.Invoke());
            play.OnClick(() => onPlay?.Invoke());
            if (shop) shop.OnClick(() => onShop?.Invoke());
            for (int i = 0; i < tiles.Length; i++)
            {
                int idx = i;
                tiles[i].OnClick(() => Buy(idx));
            }

            slideRest = new Vector2[slides.Length];
            for (int i = 0; i < slides.Length; i++) slideRest[i] = slides[i].rect.anchoredPosition;
            handRest = hand.anchoredPosition;
            handRestRotation = hand.localRotation;
            playSubSize = playSub.fontSize;

            var templates = new Component[]
            {
                road.segmentDone, road.segmentOpen, road.glow, road.chest, road.newTag, road.skull,
                road.current, road.done, road.next, road.elite
            };
            foreach (var template in templates) template.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        // ---------------- Level road ----------------

        /// <summary>A copy of a road template at <paramref name="x"/>, keeping the template's name, and its height unless given.</summary>
        T Spawn<T>(T template, float x, float? y = null) where T : Component
        {
            var copy = Instantiate(template, road.root);
            copy.name = template.name;
            var r = (RectTransform)copy.transform;
            r.anchoredPosition = new Vector2(x, y ?? r.anchoredPosition.y);
            copy.gameObject.SetActive(true);
            spawned.Add(copy.gameObject);
            return copy;
        }

        void BuildRoad()
        {
            foreach (var old in spawned) Destroy(old);
            spawned.Clear();

            int first = Mathf.Max(1, level - 1);
            const int nodes = 5;
            float spacing = road.spacing;
            // Connectors first (behind the nodes).
            for (int i = 0; i < nodes - 1; i++)
            {
                bool done = first + i + 1 <= level;
                Spawn(done ? road.segmentDone : road.segmentOpen, (i - 2) * spacing + spacing * 0.5f);
            }
            for (int i = 0; i < nodes; i++)
            {
                int n = first + i;
                float x = (i - 2) * spacing;
                bool current = n == level, done = n < level;
                bool chest = MetaProgress.ChestAt(n) && n >= level;
                if (current)
                {
                    Spawn(road.glow, x);
                    var node = Spawn(road.current, x);
                    node.number.text = n.ToString();
                    node.gift.SetActive(chest);
                    Pop.Play(node.transform, 0.6f);
                }
                else if (chest) Spawn(road.chest, x);
                else
                {
                    bool elite = !done && n >= 5 && n % 5 == 0;
                    var node = Spawn(done ? road.done : elite ? road.elite : road.next, x);
                    node.number.text = n.ToString();
                }
                if (!done) RoadBadges(n, x, current ? road.currentBadgeY : road.badgeY);
            }

            int d = (MetaProgress.RewardEvery - level % MetaProgress.RewardEvery) % MetaProgress.RewardEvery;
            chestText.text = d == 0 ? "BEAT THIS LEVEL TO OPEN THE CHEST" : "CHEST IN " + (d + 1);
        }

        /// <summary>Upcoming-level markers on the road: a gold NEW over unlock levels, a skull over elite ones.</summary>
        void RoadBadges(int n, float x, float y)
        {
            if (Unlocks.NewAt(n) != null)
            {
                Spawn(road.newTag, x, y + road.newTagLift);
                y += road.badgeStack;
            }
            if (n >= 5 && n % 5 == 0) Spawn(road.skull, x, y + road.skullLift);
        }

        // ---------------- Show / hide ----------------

        /// <param name="inputDelay">Seconds before taps count, so a double tap on the previous screen stays there.</param>
        public void Show(int level, string tag = null, float inputDelay = 0f)
        {
            this.level = level;
            gameObject.SetActive(true);
            hiding = false;
            group.alpha = 1f;
            this.inputDelay = inputDelay;
            group.blocksRaycasts = inputDelay <= 0f;
            if (shopSlot) shopSlot.SetActive(onShop != null && level >= Unlocks.Shop);
            // Long scenario captions stay on one line: TMP auto-size shrinks them inside the PLAY button.
            playSub.text = string.IsNullOrEmpty(tag) ? "LEVEL " + level : "LEVEL " + level + "  " + tag;
            playSub.enableAutoSizing = false;
            playSub.fontSize = playSubSize; // auto-size leaves the shrunk size behind
            if (!string.IsNullOrEmpty(tag))
            {
                playSub.fontSizeMax = playSubSize;
                playSub.fontSizeMin = playSubSize * 0.5f;
                playSub.enableAutoSizing = true;
            }
            hand.gameObject.SetActive(level <= 2);
            BuildRoad();
            Refresh();
            // Stagger idle hops so PLAY and the tiles never jump at the same moment.
            playHop.Offset(1.2f);
            for (int i = 0; i < tiles.Length; i++) tiles[i].HopOffset(2.4f + i * 1.7f);

            entering = true;
            animT = 0f;
            for (int i = 0; i < slides.Length; i++)
            {
                slides[i].rect.anchoredPosition = slideRest[i] + slides[i].enterFrom;
                slides[i].group.alpha = 0f;
            }
        }

        /// <summary>Leaves in <see cref="exitDuration"/>, started together with the camera glide so both land at once.</summary>
        public void Hide()
        {
            if (!gameObject.activeSelf) return;
            hiding = true;
            entering = false;
            animT = 0f;
            group.blocksRaycasts = false;
        }

        public void Refresh()
        {
            int c = MetaProgress.Coins;
            for (int i = 0; i < 3; i++)
            {
                var u = Order[i];
                bool open = MetaProgress.Unlocked(u, level);
                tiles[i].SetState(MetaProgress.Level(u), Effect(u), MetaProgress.Cost(u), c, open && MetaProgress.CanAfford(u), MetaProgress.Maxed(u),
                    open ? 0 : Unlocks.UpgradeLevel(u));
            }
            if (shopNew) shopNew.SetActive(!MetaProgress.ShopOpened);
            if (shopDot)
                shopDot.SetActive(MetaProgress.ShopOpened && (MetaProgress.HasNew(CosmeticKind.Skin, level) ||
                                                              MetaProgress.HasNew(CosmeticKind.Map, level)));
        }

        static string Effect(MetaUpgrade u) => MetaProgress.NextGain(u);

        void Buy(int i)
        {
            var u = Order[i];
            if (onBuy == null || !onBuy(u))
            {
                Shake.Play(tiles[i].button.body, 14f);
                Haptics.Light();
                return;
            }
            Refresh();
            // Coins leave the counter and land in the tile; the tile celebrates when they arrive.
            var tile = tiles[i];
            flight.Launch(coins.icon, tile.priceAnchor, 6, _ => Haptics.Light(), tile.Bought);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (inputDelay > 0f && !hiding)
            {
                inputDelay -= dt;
                if (inputDelay <= 0f) group.blocksRaycasts = true;
            }
            if (hand.gameObject.activeSelf && !hiding)
            {
                handT += dt;
                float swing = Mathf.Sin(handT * handSpeed);
                hand.anchoredPosition = handRest + new Vector2(swing * handRange, 0f);
                hand.localRotation = handRestRotation * Quaternion.Euler(0f, 0f, swing * -handTilt);
            }

            if (entering)
            {
                animT += dt;
                bool done = true;
                for (int i = 0; i < slides.Length; i++)
                {
                    var s = slides[i];
                    float k = Mathf.Clamp01((animT - s.delay) / enterDuration);
                    if (k < 1f) done = false;
                    s.rect.anchoredPosition = Vector2.LerpUnclamped(slideRest[i] + s.enterFrom, slideRest[i], Ease.OutBack(k, 1.3f));
                    s.group.alpha = Mathf.Clamp01(k * 2f);
                }
                if (done) entering = false;
            }
            else if (hiding)
            {
                animT += dt;
                float k = Mathf.Clamp01(animT / exitDuration);
                float e = k * k; // ease-in: things leave fast at the end, like being pushed off by the camera move
                for (int i = 0; i < slides.Length; i++)
                    slides[i].rect.anchoredPosition = Vector2.Lerp(slideRest[i], slideRest[i] + slides[i].exitTo, e);
                group.alpha = 1f - Ease.InOutQuad(k);
                if (k >= 1f)
                {
                    hiding = false;
                    for (int i = 0; i < slides.Length; i++) slides[i].rect.anchoredPosition = slideRest[i];
                    gameObject.SetActive(false);
                }
            }
        }
    }
}
