using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Steps <see cref="Quality"/> down when the game runs slow. It looks only at play time (not menus, loads or app
    /// switches), and wants two slow windows in a row before it steps. After a step it takes two more windows and checks
    /// that the frame rate really rose; if not, the graphics chip is not what holds the phone back, so the step is
    /// taken back and the governor stops until the game is started again.
    /// </summary>
    public class QualityGovernor : MonoBehaviour
    {
        /// <summary>Seconds one measurement takes.</summary>
        const float Window = 4f;
        /// <summary>Seconds not counted after play starts or the level changes: the first frames after a load are slow.</summary>
        const float Settle = 2f;
        /// <summary>Below this a window is slow.</summary>
        const float SlowFps = 40f;
        /// <summary>A step is kept only if it raised the frame rate by at least this factor.</summary>
        const float Gain = 1.08f;
        /// <summary>A frame this long (seconds) is a load or an app switch, not the game's speed.</summary>
        const float Hitch = 0.25f;

        float time, ignore = Settle;
        int frames;
        // Slow windows that lead to a step, and the windows that judge it.
        int slowWindows, probeWindows;
        float slowSum, probeSum, before;
        bool probing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Quality.Apply(); // the saved level, on the first scene
            if (FindAnyObjectByType<QualityGovernor>()) return;
            DontDestroyOnLoad(new GameObject("QualityGovernor", typeof(QualityGovernor)));
        }

        void Update()
        {
            if (!Quality.Adaptive || Quality.Locked) return;
            var gm = GameManager.I;
            if (!gm || gm.Current != GameManager.State.Playing || Time.timeScale < 0.01f)
            {
                time = 0f;
                frames = slowWindows = probeWindows = 0;
                slowSum = probeSum = 0f;
                ignore = Settle;
                probing = false;
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (ignore > 0f)
            {
                ignore -= dt;
                return;
            }
            if (dt > Hitch) return;
            time += dt;
            frames++;
            if (time < Window) return;
            float fps = frames / time;
            time = 0f;
            frames = 0;
            Judge(fps);
        }

        void Judge(float fps)
        {
            if (probing)
            {
                probeSum += fps;
                if (++probeWindows < 2) return;
                float after = probeSum / probeWindows;
                probing = false;
                probeWindows = 0;
                probeSum = 0f;
                if (after < before * Gain)
                {
                    Quality.Set(Quality.Level - 1);
                    Quality.Lock();
                    Debug.Log($"[QUALITY] {before:0} -> {after:0} fps: no gain, back to level {Quality.Level} and stop");
                }
                return;
            }
            if (fps >= SlowFps || Quality.Level >= Quality.MaxLevel)
            {
                slowWindows = 0;
                slowSum = 0f;
                return;
            }
            slowSum += fps;
            if (++slowWindows < 2) return;
            before = slowSum / slowWindows;
            slowWindows = 0;
            slowSum = 0f;
            probing = true;
            ignore = Settle;
            Quality.Set(Quality.Level + 1);
            Debug.Log($"[QUALITY] {before:0} fps: level {Quality.Level}");
        }
    }
}
