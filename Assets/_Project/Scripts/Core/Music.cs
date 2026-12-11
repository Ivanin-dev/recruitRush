using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Looping themes with crossfades plus one-shot result stingers. Survives the scene reload between runs, so the
    /// lobby theme is not cut and restarted. A theme with no clip assigned leaves the current one playing.
    /// </summary>
    public class Music : MonoBehaviour
    {
        const float Level = 0.55f, StingerLevel = 0.8f, DuckLevel = 0.35f, FadeTime = 0.8f, DuckTime = 0.25f;

        static Music instance;

        readonly AudioSource[] loops = new AudioSource[2];
        readonly float[] weight = new float[2];
        AudioSource stinger;
        GameAssets assets;
        int current = -1;
        float duck = 1f;
        bool ducked;

        public static bool Muted { get; set; }

        public static void Init(GameAssets assets)
        {
            if (!instance)
            {
                var go = new GameObject("Music");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<Music>();
                for (int i = 0; i < instance.loops.Length; i++) instance.loops[i] = instance.NewSource(true);
                instance.stinger = instance.NewSource(false);
                AudioSettings.OnAudioConfigurationChanged += instance.Resume;
            }
            instance.assets = assets;
            instance.ducked = false;
        }

        void OnDestroy() => AudioSettings.OnAudioConfigurationChanged -= Resume;

        // Plugging in headphones restarts the audio system and leaves every source stopped.
        void Resume(bool deviceWasChanged)
        {
            if (current >= 0 && !loops[current].isPlaying) loops[current].Play();
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.priority = 0; // never stolen by the burst of gunshot voices
            s.volume = 0f;
            return s;
        }

        public static void Lobby() { if (instance) instance.Play(instance.assets.lobbyMusic); }
        public static void Run() { if (instance) instance.Play(instance.assets.runMusic); }
        public static void Boss() { if (instance) instance.Play(instance.assets.bossMusic); }
        public static void Win() { if (instance) instance.End(instance.assets.winStinger); }
        public static void Lose() { if (instance) instance.End(instance.assets.loseStinger); }
        public static void Duck(bool on) { if (instance) instance.ducked = on; }

        void Play(AudioClip clip)
        {
            stinger.Stop();
            if (!clip || (current >= 0 && loops[current].clip == clip)) return;
            current = current == 0 ? 1 : 0;
            var s = loops[current];
            if (s.clip != clip || !s.isPlaying)
            {
                s.clip = clip;
                weight[current] = 0f;
                s.volume = 0f;
                s.Play();
            }
        }

        void End(AudioClip clip)
        {
            current = -1;
            if (!clip) return;
            stinger.clip = clip;
            stinger.volume = StingerLevel;
            stinger.mute = Muted;
            stinger.Play();
        }

        void Update()
        {
            // Unscaled: the pause card stops time. Clamped so a long hitch does not skip the whole fade.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            duck = Mathf.MoveTowards(duck, ducked ? DuckLevel : 1f, dt / DuckTime);
            stinger.mute = Muted;
            for (int i = 0; i < loops.Length; i++)
            {
                var s = loops[i];
                weight[i] = Mathf.MoveTowards(weight[i], i == current ? 1f : 0f, dt / FadeTime);
                s.volume = weight[i] * Level * duck;
                s.mute = Muted;
                if (i != current && weight[i] <= 0f && s.isPlaying) s.Stop();
            }
        }
    }
}
