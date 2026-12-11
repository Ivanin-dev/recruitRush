using System;
using System.Linq;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UnityConsent;

namespace RecruitRush
{
    /// <summary>
    /// The only door to Unity Analytics. Nothing leaves the device until <see cref="SetConsent"/>(true): the SDK
    /// ignores events without it. Every event and its parameters must also exist in the dashboard's Event Manager,
    /// or it is rejected there: keep Docs/ANALYTICS.md in step with the calls.
    /// </summary>
    public static class Analytics
    {
        const string ConsentKey = "rr_stats";
        static bool started, ready;

        /// <summary>The player has answered the question, either way.</summary>
        public static bool Asked => PlayerPrefs.HasKey(ConsentKey);
        public static bool Allowed => PlayerPrefs.GetInt(ConsentKey, 0) == 1;

        // Domain Reload is off: statics would carry a dead "ready" into the next Play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => started = ready = false;

        /// <summary>Does nothing until the player has said yes: no service is even contacted before that.</summary>
        public static async void Init()
        {
            if (started || !Allowed) return;
            started = true;
            Apply(true); // our own record of the answer, not only the SDK's
            try
            {
                await UnityServices.InitializeAsync();
                ready = true;
            }
            catch (Exception e)
            {
                // Offline or not set up: the game plays on without statistics.
                Debug.LogWarning("[ANALYTICS] off: " + e.Message);
            }
        }

        /// <summary>The player's answer: the first-launch card and the STATS toggle.</summary>
        public static void SetConsent(bool granted)
        {
            PlayerPrefs.SetInt(ConsentKey, granted ? 1 : 0);
            PlayerPrefs.Save();
            Apply(granted);
            Init();
        }

        static void Apply(bool granted)
        {
            Safely(() =>
            {
                var state = EndUserConsent.GetConsentState();
                state.AnalyticsIntent = granted ? ConsentStatus.Granted : ConsentStatus.Denied;
                EndUserConsent.SetConsentState(state);
            });
        }

        public static void LevelStart(int level, int fails) =>
            Record("levelStart", ("levelNumber", level), ("failsInRow", fails));

        public static void LevelWin(int level, float seconds, int squad) =>
            Record("levelWin", ("levelNumber", level), ("durationSec", Mathf.RoundToInt(seconds)), ("squadSize", squad));

        /// <param name="stage">march, defense, final or boss.</param>
        /// <param name="percent">How far into that stage: of the march, of the waves, or of the boss's health taken.</param>
        public static void LevelLose(int level, float seconds, string stage, float percent) =>
            Record("levelLose", ("levelNumber", level), ("durationSec", Mathf.RoundToInt(seconds)),
                ("stage", stage), ("progressPercent", Mathf.RoundToInt(percent)));

        public static void LevelRestart(int level) => Record("levelRestart", ("levelNumber", level));

        public static void TutorialStep(string lesson, bool byPlayer) =>
            Record("tutorialStep", ("lesson", lesson), ("byPlayer", byPlayer));

        public static void ShopOpen(int level) => Record("shopOpen", ("levelNumber", level));

        public static void ShopBuy(string itemId, int price) => Record("shopBuy", ("itemId", itemId), ("price", price));

        public static void UpgradeBuy(string upgrade, int rank) =>
            Record("upgradeBuy", ("upgradeName", upgrade), ("upgradeRank", rank));

        public static void AdButton(string placement) => Record("adButton", ("placement", placement));

        public static void AdResult(string placement, bool watched) =>
            Record("adResult", ("placement", placement), ("watched", watched));

        static void Record(string name, params (string key, object value)[] data)
        {
            if (Debug.isDebugBuild)
                Debug.Log($"[ANALYTICS] {name} {string.Join(" ", data.Select(d => d.key + "=" + d.value))}");
            if (!ready) return;
            Safely(() =>
            {
                var e = new CustomEvent(name);
                foreach (var (key, value) in data) e.Add(key, value);
                AnalyticsService.Instance.RecordEvent(e);
            });
        }

        /// <summary>Events are reported in the middle of winning, losing and buying: they must never break those.</summary>
        static void Safely(Action action)
        {
            try { action(); }
            catch (Exception e) { Debug.LogWarning("[ANALYTICS] " + e.Message); }
        }
    }
}
