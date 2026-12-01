using UnityEngine;

namespace RecruitRush
{
    public enum MetaUpgrade { Squad, Damage, FireRate }

    /// <summary>
    /// Persistent progression bought in the lobby: coins, permanent upgrades, the reward track and shop purchases.
    /// All numbers live here so the economy can be tuned in one place.
    /// </summary>
    public static class MetaProgress
    {
        const string CoinsKey = "rr_coins";
        static readonly string[] LevelKeys = { "rr_meta_squad", "rr_meta_damage", "rr_meta_rate" };

        // Endless but weak: the first SoftCap levels give the full step, after that each level gives a small step and
        // costs grow gently, so there is always something to buy while the run itself (crates, gates, gun tiers)
        // stays what wins. Damage: +4%/lvl to x1.4, then +1%/lvl. Rate: +3% to x1.3, then +0.8%. Squad: +1 per level
        // to +10, then +1 every 3 levels.
        public const int SoftCap = 10;
        static readonly int[] BaseCost = { 50, 80, 80 };
        static readonly float[] CostGrowth = { 1.45f, 1.5f, 1.5f };
        const float LateGrowth = 1.12f;

        /// <summary>Extra starting soldiers per Squad level (before the soft cap).</summary>
        public const int SoldiersPerLevel = 1;
        /// <summary>Damage multiplier gained per Damage level (before the soft cap).</summary>
        public const float DamagePerLevel = 0.04f;
        /// <summary>Fire-rate multiplier gained per Fire Rate level (before the soft cap).</summary>
        public const float RatePerLevel = 0.03f;
        const float LateDamage = 0.01f, LateRate = 0.008f;

        /// <summary>A reward chest every N cleared levels.</summary>
        public const int RewardEvery = 3;

        public static int Coins
        {
            get => PlayerPrefs.GetInt(CoinsKey, 0);
            set => PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, value));
        }

        /// <summary>Displayed level: levels bought.</summary>
        public static int Level(MetaUpgrade u) => Bought(u);

        static int Bought(MetaUpgrade u) => Mathf.Max(0, PlayerPrefs.GetInt(LevelKeys[(int)u], 0));

        /// <summary>Upgrades open up with progress (see <see cref="Unlocks"/>).</summary>
        public static bool Unlocked(MetaUpgrade u, int level) => level >= Unlocks.UpgradeLevel(u);

        /// <summary>Tracks never max out any more (kept for the UI's MAX state).</summary>
        public static bool Maxed(MetaUpgrade u) => false;

        public static int Cost(MetaUpgrade u) => CostAt(u, Bought(u));

        /// <summary>Price of the level bought after <paramref name="bought"/> purchases (rounded to 5).</summary>
        public static int CostAt(MetaUpgrade u, int bought)
        {
            int early = Mathf.Min(bought, SoftCap), late = Mathf.Max(0, bought - SoftCap);
            float c = BaseCost[(int)u] * Mathf.Pow(CostGrowth[(int)u], early) * Mathf.Pow(LateGrowth, late);
            return Mathf.Min(Mathf.RoundToInt(c / 5f) * 5, 9_999_995);
        }

        /// <summary>How many consecutive levels <paramref name="coins"/> pay for (capped at <paramref name="cap"/>).</summary>
        public static int Affordable(MetaUpgrade u, int coins, int cap = 99)
        {
            int n = 0, bought = Bought(u);
            while (n < cap)
            {
                int c = CostAt(u, bought + n);
                if (coins < c) break;
                coins -= c;
                n++;
            }
            return n;
        }

        public static bool CanAfford(MetaUpgrade u) => Coins >= Cost(u);

        public static bool TryBuy(MetaUpgrade u)
        {
            if (!CanAfford(u)) return false;
            Coins -= Cost(u);
            PlayerPrefs.SetInt(LevelKeys[(int)u], Bought(u) + 1);
            PlayerPrefs.Save();
            return true;
        }

        static float Track(int n, float step, float late) => Mathf.Min(n, SoftCap) * step + Mathf.Max(0, n - SoftCap) * late;

        public static int BonusSoldiers
        {
            get
            {
                int n = Bought(MetaUpgrade.Squad);
                return Mathf.Min(n, SoftCap) * SoldiersPerLevel + Mathf.Max(0, n - SoftCap) / 3;
            }
        }

        public static float DamageMul => 1f + Track(Bought(MetaUpgrade.Damage), DamagePerLevel, LateDamage);
        public static float RateMul => 1f + Track(Bought(MetaUpgrade.FireRate), RatePerLevel, LateRate);

        /// <summary>What buying the next level gives, for the lobby tile ("+4% DMG", "+1 SOLDIER"...).</summary>
        public static string NextGain(MetaUpgrade u)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            bool late = Bought(u) >= SoftCap;
            return u switch
            {
                MetaUpgrade.Squad => late ? "+1 SOLDIER / 3 LV" : "+1 SOLDIER",
                MetaUpgrade.Damage => "+" + ((late ? LateDamage : DamagePerLevel) * 100f).ToString("0.#", inv) + "% DMG",
                _ => "+" + ((late ? LateRate : RatePerLevel) * 100f).ToString("0.#", inv) + "% RATE"
            };
        }

        // ---------------- Reward track ----------------

        /// <summary>Fill of the reward track after clearing <paramref name="level"/> (1 = chest opens).</summary>
        public static float TrackAfter(int level) => level <= 0 ? 0f : ((level - 1) % RewardEvery + 1) / (float)RewardEvery;

        public static float TrackBefore(int level) => TrackAfter(level - 1) >= 1f ? 0f : TrackAfter(level - 1);

        public static bool ChestAt(int level) => level > 0 && level % RewardEvery == 0;

        public static int ChestCoins(int level) => 60 + (level / RewardEvery) * 30;

        // ---------------- Shop (skins and maps) ----------------

        const string OwnedKeyPrefix = "rr_owned_";

        static string EquipKey(CosmeticKind kind) => kind == CosmeticKind.Skin ? "rr_equip_skin" : "rr_equip_map";

        /// <summary>Bought, or the free base item.</summary>
        public static bool Owns(CosmeticDef def) =>
            def && Cosmetics.Catalog &&
            (def == Cosmetics.Catalog.Base(def.Kind) || PlayerPrefs.GetInt(OwnedKeyPrefix + def.id, 0) == 1);

        /// <summary>
        /// The saved choice. An unknown, not owned or unavailable id gives the base item; null only without a
        /// catalog (before <see cref="Cosmetics.Init"/>).
        /// </summary>
        public static CosmeticDef Equipped(CosmeticKind kind)
        {
            var catalog = Cosmetics.Catalog;
            if (!catalog) return null;
            var def = catalog.Find(kind, PlayerPrefs.GetString(EquipKey(kind), ""));
            if (Owns(def))
            {
                if (Cosmetics.IsAvailable(def)) return def;
                Cosmetics.ReportUnavailable(def);
            }
            return catalog.Base(kind);
        }

        /// <param name="level">The player's current level.</param>
        public static CosmeticState StateOf(CosmeticDef def, int level)
        {
            if (!Cosmetics.IsAvailable(def)) return CosmeticState.Unavailable;
            if (def == Equipped(def.Kind)) return CosmeticState.Equipped;
            if (Owns(def)) return CosmeticState.Owned;
            if (level < def.unlockLevel) return CosmeticState.Locked;
            return Coins >= def.price ? CosmeticState.CanBuy : CosmeticState.NotEnough;
        }

        /// <summary>Coins still needed to buy it.</summary>
        public static int Missing(CosmeticDef def) => def ? Mathf.Max(0, def.price - Coins) : 0;

        /// <summary>
        /// Pays, marks it owned, equips it and saves, all before any animation, so quitting right after loses
        /// nothing.
        /// </summary>
        public static bool TryBuy(CosmeticDef def, int level)
        {
            if (StateOf(def, level) != CosmeticState.CanBuy) return false;
            Coins -= def.price;
            PlayerPrefs.SetInt(OwnedKeyPrefix + def.id, 1);
            return Equip(def);
        }

        /// <summary>Wears an owned item and saves.</summary>
        public static bool Equip(CosmeticDef def)
        {
            if (!Cosmetics.IsAvailable(def) || !Owns(def)) return false;
            PlayerPrefs.SetString(EquipKey(def.Kind), def.id);
            PlayerPrefs.Save();
            Cosmetics.OnEquipped(def.Kind);
            return true;
        }

        const string ShopOpenedKey = "rr_shop_opened", SeenKeyPrefix = "rr_seen_";

        public static bool ShopOpened => PlayerPrefs.GetInt(ShopOpenedKey, 0) == 1;

        public static void MarkShopOpened() => PlayerPrefs.SetInt(ShopOpenedKey, 1);

        /// <summary>Opened up by the player's level, not bought and not looked at yet: worth a red dot.</summary>
        public static bool IsNew(CosmeticDef def, int level) =>
            Cosmetics.IsAvailable(def) && !Owns(def) && level >= def.unlockLevel &&
            PlayerPrefs.GetInt(SeenKeyPrefix + def.id, 0) == 0;

        public static bool HasNew(CosmeticKind kind, int level)
        {
            var catalog = Cosmetics.Catalog;
            if (!catalog) return false;
            foreach (var def in catalog.All)
                if (def.Kind == kind && IsNew(def, level)) return true;
            return false;
        }

        /// <summary>The player looked at it in the shop. Ignored while it is still locked, so its dot can come later.</summary>
        public static void MarkSeen(CosmeticDef def, int level)
        {
            if (IsNew(def, level)) PlayerPrefs.SetInt(SeenKeyPrefix + def.id, 1);
        }

#if UNITY_EDITOR
        /// <summary>
        /// Debug menu: forgets every purchase, choice and what the shop has shown. Coins are left alone.
        /// </summary>
        public static void ResetPurchases(ShopCatalog catalog)
        {
            foreach (var def in catalog.All)
            {
                PlayerPrefs.DeleteKey(OwnedKeyPrefix + def.id);
                PlayerPrefs.DeleteKey(SeenKeyPrefix + def.id);
            }
            PlayerPrefs.DeleteKey(ShopOpenedKey);
            PlayerPrefs.DeleteKey(EquipKey(CosmeticKind.Skin));
            PlayerPrefs.DeleteKey(EquipKey(CosmeticKind.Map));
            PlayerPrefs.Save();
        }
#endif
    }

    /// <summary>
    /// Rewarded-video hook for the result screen's x2 button. Plug an ads SDK in by assigning <see cref="Provider"/>.
    /// Without a provider the button only shows in the editor / development builds, where it grants instantly.
    /// </summary>
    public static class RewardedAds
    {
        public interface IProvider
        {
            bool IsReady { get; }
            void Show(System.Action<bool> onFinished);
        }

        public static IProvider Provider;

        public static bool IsReady => Provider != null ? Provider.IsReady : Debug.isDebugBuild;

        public static void Show(System.Action<bool> onFinished)
        {
            if (Provider != null) Provider.Show(onFinished);
            else onFinished?.Invoke(Debug.isDebugBuild);
        }
    }
}
