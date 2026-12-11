using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// Facade over the UI layer. One overlay canvas (1080×1920 reference, match 0.5) with:
    ///   SafeArea → HudView (top bar, buffs, coins) → LobbyView → ResultView → PauseView
    /// plus world-space pieces (SquadBadge, WorldText). Gameplay code talks only to this class.
    /// Styling lives in UiTheme; layout of each screen lives in its view.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        public bool Paused { get; private set; }
        public HudView Hud { get; private set; }

        RectTransform root, safe;
        LobbyView lobby;
        ResultView result;
        ShopView shop; // null when its prefab is missing or incomplete
        PauseView pause;
        FrontView front; // null when its prefab is missing or incomplete
        int coins;

        public TutorialView Tutorial { get; private set; }

        public static GameUI Create()
        {
            var go = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<CanvasFit>();

            if (!FindAnyObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            var ui = go.AddComponent<GameUI>();
            ui.Build();
            return ui;
        }

        void Build()
        {
            root = (RectTransform)transform;
            safe = UiKit.Stretch(transform, "SafeArea");
            safe.gameObject.AddComponent<SafeArea>();

            Hud = HudView.Create(safe, root, OpenPause);
            lobby = LobbyView.Create(safe, root, Hud.Coins, OnPlay, OnBuy, OpenSettings,
                ShopView.CanCreate ? OpenShop : null, FrontView.CanCreate ? OpenFront : null);
            Tutorial = TutorialView.Create(root);
            result = ResultView.Create(safe, root, Hud.Coins);
            shop = ShopView.Create(safe, root, Hud.Coins, CloseShop, () => SetCoins(MetaProgress.Coins, false));
            if (FrontView.CanCreate)
            {
                front = FrontView.Create(root, OnPlay, CloseFront);
                front.transform.SetAsFirstSibling(); // under the safe area: the coin counter stays over the map
            }
            pause = PauseView.Create(safe, ClosePause, () =>
            {
                ClosePause();
                var gm = GameManager.I;
                if (!gm) return;
                if (gm.Current == GameManager.State.Playing) Analytics.LevelRestart(gm.Level);
                gm.Reload();
            });
            Hud.Coins.transform.SetAsLastSibling();
        }

        // ---------------- HUD ----------------

        public void SetLevel(int level) => Hud.SetLevel(level);

        /// <summary>Sets the coin balance; non-instant changes roll and bounce the counter.</summary>
        public void SetCoins(int value, bool instant = true)
        {
            bool up = value > coins;
            coins = value;
            Hud.Coins.Set(value, instant);
            if (!instant && up) Hud.Coins.Bump();
        }

        public void SetStats(PlayerSquad squad) => Hud.SetBuffs(squad);

        public void SetProgress(float t01, bool final) => Hud.SetProgress(t01, final);

        public void ShowBanner(string text, Color color) => Hud.ShowBanner(text, color);

        /// <summary>Upgrade picked up mid-run: callout over the squad + flash the matching buff badge.</summary>
        public void OnUpgrade(PlayerSquad squad, UpgradeType type, int amount)
        {
            var th = UiTheme.Current;
            string text = type switch
            {
                UpgradeType.Soldiers => "+" + amount,
                UpgradeType.Weapon => "GUN UP!",
                UpgradeType.FireRate => "RATE UP!",
                _ => "+DMG!"
            };
            // Every buff is "positive" → green (one color = one role); the weapon tier-up is just bigger.
            Color color = th.green;
            WorldText.Callout(squad.transform.position + Vector3.up * 3.2f, text, color, type == UpgradeType.Weapon ? 1.2f : 1f);
            Hud.PunchBuff(type);
        }

        /// <summary>Gate passed: big +N / -N over the squad (the badge itself pulses via CountChanged).</summary>
        public void OnGate(PlayerSquad squad, int value)
        {
            var th = UiTheme.Current;
            WorldText.Callout(squad.transform.position + Vector3.up * 3.2f, (value > 0 ? "+" : "") + value, value > 0 ? th.green : th.red, 1.15f);
        }

        /// <summary>Gold x2 gate passed: gold "x2" callout over the squad.</summary>
        public void OnMultiplier(PlayerSquad squad, int factor)
        {
            WorldText.Callout(squad.transform.position + Vector3.up * 3.2f, "x" + factor, UiTheme.Current.gold, 1.3f);
        }

        SquadBadge squadBadge;

        public void AttachSquad(PlayerSquad squad) => squadBadge = SquadBadge.Attach(squad);

        /// <summary>World-space UI (squad badge, damage numbers, callouts) hides under modals so nothing shows through.</summary>
        void SetWorldUiVisible(bool on)
        {
            if (squadBadge) squadBadge.gameObject.SetActive(on);
            WorldText.SetVisible(on);
        }

        // ---------------- Lobby ----------------

        Action onPlay;
        Func<MetaUpgrade, bool> onBuy;

        int lobbyLevel;
        string lobbyTag;

        /// <param name="tag">Level scenario caption shown under PLAY (e.g. "HORDE - SPRINT"); null for plain levels.</param>
        public void ShowLobby(int level, Action play, Func<MetaUpgrade, bool> buy, string tag = null)
        {
            onPlay = play;
            onBuy = buy;
            lobbyLevel = level;
            lobbyTag = tag;
            Hud.SetCombatVisible(false);
            lobby.Show(level, tag);
        }

        public void HideLobby()
        {
            if (shop && shop.gameObject.activeSelf) // a run started from under the shop
            {
                shop.Close();
                SetWorldUiVisible(true);
            }
            if (front && front.Visible) // PLAY on the map
            {
                front.Hide();
                SetWorldUiVisible(true);
            }
            lobby.Hide();
            Hud.SetCombatVisible(true);
        }

        public bool LobbyVisible => lobby.Visible;

        // ---------------- Shop ----------------

        public bool ShopVisible => shop && shop.Visible;

        void OpenShop()
        {
            if (Paused || !shop || !lobby.Visible || result.gameObject.activeSelf) return;
            lobby.Hide();
            SetWorldUiVisible(false);
            shop.Show(lobbyLevel);
            Analytics.ShopOpen(lobbyLevel);
        }

        void CloseShop()
        {
            if (!ShopVisible) return;
            shop.Hide();
            lobby.Show(lobbyLevel, lobbyTag, 0.3f);
            SetWorldUiVisible(true);
        }

        /// <summary>Redraws the open shop after coins or purchases changed outside it.</summary>
        public void RefreshShop()
        {
            if (shop) shop.Refresh();
        }

        // ---------------- Campaign map ----------------

        void OpenFront()
        {
            if (Paused || !front || !lobby.Visible || result.gameObject.activeSelf) return;
            lobby.Hide();
            SetWorldUiVisible(false);
            front.Show(lobbyLevel, lobbyTag);
        }

        /// <summary>After a win: the map opens over the fresh lobby and shows the ground gained.</summary>
        public void PresentFront(int level)
        {
            if (!front || !FrontView.TakeAdvance(level)) return;
            lobby.HideNow();
            SetWorldUiVisible(false);
            front.Show(level, lobbyTag, true);
        }

        void CloseFront()
        {
            if (!front || !front.Visible) return;
            front.Hide();
            lobby.Show(lobbyLevel, lobbyTag, 0.3f);
            SetWorldUiVisible(true);
        }

        void OnPlay() => onPlay?.Invoke();

        bool OnBuy(MetaUpgrade u)
        {
            bool ok = onBuy != null && onBuy(u);
            if (ok)
            {
                Sfx.Upgrade();
                Haptics.Medium();
            }
            return ok;
        }

        public void RefreshLobby() => lobby.Refresh();

        /// <summary>First launch only: asks about statistics over whatever is on screen.</summary>
        public void AskConsent()
        {
            if (Analytics.Asked || !Art.Assets.consent) return;
            SetWorldUiVisible(false);
            ConsentView.Create(root, () => SetWorldUiVisible(true));
        }

        // ---------------- Pause ----------------

        void OpenPause()
        {
            if (Paused || result.gameObject.activeSelf) return;
            Paused = true;
            Time.timeScale = 0f;
            Hud.HideBanner();
            SetWorldUiVisible(false);
            Music.Duck(true);
            pause.Show();
        }

        /// <summary>Test hook (autoplay bot): open / close the pause card without the HUD button.</summary>
        public void SetPausedForTest(bool open)
        {
            if (open) OpenPause();
            else ClosePause();
        }

        /// <summary>Lobby gear button: the pause card in settings mode (sound / music / vibration / stats, CLOSE).</summary>
        void OpenSettings()
        {
            if (Paused || result.gameObject.activeSelf) return;
            Paused = true;
            Time.timeScale = 0f;
            SetWorldUiVisible(false);
            pause.Show(true);
        }

        void ClosePause()
        {
            Paused = false;
            Time.timeScale = 1f;
            Music.Duck(false);
            pause.Hide();
            if (!result.gameObject.activeSelf) SetWorldUiVisible(true);
        }

        // ---------------- Result ----------------

        public void ShowResult(ResultInfo info, Action<int> onCollect, Action onDone)
        {
            if (Paused) ClosePause();
            Hud.SetCombatVisible(false);
            Hud.HideBanner();
            SetWorldUiVisible(false);
            result.Show(info, onCollect, onDone);
        }
    }

    /// <summary>
    /// Phones keep match 0.5; screens wider than 9:16 (tablets) match height, so the canvas never gets shorter than
    /// the 1920 reference and the screens keep their vertical room (both give the same scale at exactly 9:16).
    /// </summary>
    public class CanvasFit : MonoBehaviour
    {
        const float PhoneMatch = 0.5f, ReferenceAspect = 1080f / 1920f;
        CanvasScaler scaler;
        int width, height;

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            Apply();
        }

        void Update() => Apply();

        void Apply()
        {
            if (!scaler || (Screen.width == width && Screen.height == height) || Screen.height <= 0) return;
            width = Screen.width;
            height = Screen.height;
            scaler.matchWidthOrHeight = (float)width / height > ReferenceAspect ? 1f : PhoneMatch;
        }
    }

    /// <summary>Keeps HUD out of notches / rounded corners.</summary>
    public class SafeArea : MonoBehaviour
    {
        Rect applied;

        void Update()
        {
            var area = Screen.safeArea;
            if (area == applied || Screen.width <= 0 || Screen.height <= 0) return;
            applied = area;
            var r = (RectTransform)transform;
            r.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            r.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        }
    }
}
