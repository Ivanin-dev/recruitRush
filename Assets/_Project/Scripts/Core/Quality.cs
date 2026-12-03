using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace RecruitRush
{
    /// <summary>
    /// How much the game draws. Level 0 is the look as authored and stays on every phone that holds its frame rate.
    /// A phone that cannot steps down one level at a time (<see cref="QualityGovernor"/>); each level takes a little more of
    /// what a weak graphics chip pays for: pixels, bloom, HDR, FXAA and the soldiers' shadows. The level is kept
    /// between runs. In the Editor the render settings are never written (they are project assets): only the
    /// soldiers' shadows follow the level, unless <see cref="WriteInEditor"/> is set (the settings are put back on exit).
    /// </summary>
    public static class Quality
    {
        public struct Step
        {
            /// <summary>Render scale; 0 keeps the one the pipeline asset has.</summary>
            public float renderScale;
            /// <summary>What the step keeps: it can only switch off what the project has on.</summary>
            public bool bloom, hdr, fxaa;
            /// <summary>How many of the squad's outermost soldiers cast a shadow.</summary>
            public int squadShadowCasters;
            /// <summary>How many of the squad's outermost soldiers keep animating; the inner ones hold their pose.</summary>
            public int squadAnimated;
        }

        /// <summary>More than any squad draws: everyone.</summary>
        public const int Everyone = 1000;

        // Level 0 trims only what a picture comparison could not tell apart: with 100 casters of 200 soldiers 0.5% of the
        // pixels differ, by small shadow flecks between the soldiers.
        public static readonly Step[] Steps =
        {
            new Step { renderScale = 0f, bloom = true, hdr = true, fxaa = true, squadShadowCasters = 100, squadAnimated = Everyone },
            new Step { renderScale = 0.7f, bloom = true, hdr = true, fxaa = true, squadShadowCasters = 50, squadAnimated = 100 },
            new Step { renderScale = 0.6f, bloom = false, hdr = true, fxaa = true, squadShadowCasters = 25, squadAnimated = 60 },
            new Step { renderScale = 0.5f, bloom = false, hdr = false, fxaa = false, squadShadowCasters = 0, squadAnimated = 30 }
        };

        const string LevelKey = "rr_quality";

        public static int MaxLevel => Steps.Length - 1;
        public static int Level { get; private set; }
        public static int SquadShadowCasters => Steps[Level].squadShadowCasters;
        public static int SquadAnimated => Steps[Level].squadAnimated;

        /// <summary>The governor may step down. Off in the Editor.</summary>
        public static bool Adaptive { get; set; }
        /// <summary>The governor found that stepping down does not help this phone, and stops.</summary>
        public static bool Locked { get; private set; }
        public static bool WriteInEditor { get; set; }

        public static event Action Changed;

        // What the project has, taken before the first change.
        static bool read;
        static float scaleAuthored;
        static bool hdrAuthored;
        static readonly Dictionary<Bloom, bool> bloomAuthored = new();
        static readonly Dictionary<UniversalAdditionalCameraData, bool> fxaaAuthored = new();
        static readonly List<UniversalAdditionalCameraData> gone = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Restore(); // a run that did not get to put the project's values back (Editor only)
            Level = 0;
            Locked = false;
            Changed = null;
            bloomAuthored.Clear();
            fxaaAuthored.Clear();
            Adaptive = !Application.isEditor;
            WriteInEditor = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            if (Application.isEditor) return;
            // One level up from where the last run ended: a drop caused by a hot or power-saving phone heals itself, and
            // a phone that really needs the level steps down again within seconds.
            int saved = Mathf.Clamp(PlayerPrefs.GetInt(LevelKey, 0), 0, MaxLevel);
            Level = Mathf.Max(0, saved - 1);
            if (Level != saved) PlayerPrefs.SetInt(LevelKey, Level);
            SceneManager.sceneLoaded += (_, _) => Apply();
        }

        public static void Set(int level)
        {
            level = Mathf.Clamp(level, 0, MaxLevel);
            if (level == Level) return;
            Level = level;
            if (!Application.isEditor)
            {
                PlayerPrefs.SetInt(LevelKey, Level);
                PlayerPrefs.Save();
            }
            Apply();
            Changed?.Invoke();
        }

        /// <summary>Stops the governor until the game is started again.</summary>
        public static void Lock() => Locked = true;

        /// <summary>Writes the level's render settings. Called when the level changes and when a scene has loaded.</summary>
        public static void Apply()
        {
            if (Application.isEditor && !WriteInEditor) return;
            var step = Steps[Level];

            var asset = UniversalRenderPipeline.asset;
            if (asset)
            {
                if (!read)
                {
                    read = true;
                    scaleAuthored = asset.renderScale;
                    hdrAuthored = asset.supportsHDR;
                    Application.quitting += Restore;
                }
                float scale = step.renderScale > 0f ? Mathf.Min(step.renderScale, scaleAuthored) : scaleAuthored;
                if (!Mathf.Approximately(asset.renderScale, scale)) asset.renderScale = scale;
                bool hdr = hdrAuthored && step.hdr;
                if (asset.supportsHDR != hdr) asset.supportsHDR = hdr;
            }

            foreach (var volume in UnityEngine.Object.FindObjectsByType<Volume>())
            {
                if (!volume.sharedProfile || !volume.sharedProfile.TryGet(out Bloom bloom)) continue;
                if (!bloomAuthored.TryGetValue(bloom, out bool was)) bloomAuthored[bloom] = was = bloom.active;
                bool on = was && step.bloom;
                if (bloom.active != on) bloom.active = on;
            }

            foreach (var camera in fxaaAuthored.Keys)
                if (!camera) gone.Add(camera);
            foreach (var camera in gone) fxaaAuthored.Remove(camera);
            gone.Clear();
            foreach (var data in UnityEngine.Object.FindObjectsByType<UniversalAdditionalCameraData>())
            {
                // A camera comes fresh from the scene: what it has when first seen is what the project wants.
                if (!fxaaAuthored.TryGetValue(data, out bool was))
                    fxaaAuthored[data] = was = data.antialiasing == AntialiasingMode.FastApproximateAntialiasing;
                if (!was) continue; // some other mode, or none: not ours to touch
                var mode = step.fxaa ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
                if (data.antialiasing != mode) data.antialiasing = mode;
            }
        }

        /// <summary>Gives the project's own values back (the Editor keeps them in assets).</summary>
        static void Restore()
        {
            Application.quitting -= Restore;
            if (!read) return;
            var asset = UniversalRenderPipeline.asset;
            if (asset)
            {
                asset.renderScale = scaleAuthored;
                asset.supportsHDR = hdrAuthored;
            }
            foreach (var (bloom, was) in bloomAuthored)
                if (bloom) bloom.active = was;
            bloomAuthored.Clear();
            read = false;
        }
    }
}
