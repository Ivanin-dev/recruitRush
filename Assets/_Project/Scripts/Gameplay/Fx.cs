using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Shared particle effects: one world-space ParticleSystem per effect type, fed with Emit()
    /// so hundreds of hits per second cost no GameObjects. The look lives in Prefabs/Fx.prefab (placed in
    /// Game.unity); this component only decides when and how many particles to emit, and their tint.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        static Fx instance;
        [SerializeField] ParticleSystem sparks, fire, smoke, flash;

        /// <summary>All four particle systems are assigned.</summary>
        public bool IsWired => sparks && fire && smoke && flash;

        void Awake()
        {
            instance = this;
            if (!IsWired) Debug.LogError("[FX] Assign all four particle systems on the Fx component.", this);
            Prepare(sparks);
            Prepare(fire);
            Prepare(smoke);
            Prepare(flash);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        static void Prepare(ParticleSystem ps)
        {
            if (!ps) return;
            // Fed by Emit() only: emission may be switched on in the editor to preview a look.
            var emission = ps.emission;
            emission.enabled = false;
            ps.Play();
        }

        static void Emit(ParticleSystem ps, Vector3 pos, int count, Color color)
        {
            if (!ps || count <= 0) return;
            var ep = new ParticleSystem.EmitParams { position = pos, applyShapeToPosition = true, startColor = color };
            ps.Emit(ep, count);
        }

        // ---- Public effects ----

        public static void Sparks(Vector3 pos, Color color, int count = 5)
        {
            if (instance) Emit(instance.sparks, pos, count, color);
        }

        public static void Muzzle(Vector3 pos, Color color)
        {
            if (instance) Emit(instance.flash, pos, 1, color);
        }

        public static void Collect(Vector3 pos)
        {
            if (instance) Emit(instance.sparks, pos, 6, new Color(0.6f, 0.85f, 1f));
        }

        public static void Explosion(Vector3 pos, float size)
        {
            if (!instance) return;
            Emit(instance.fire, pos, Mathf.CeilToInt(5 * size), Color.white);
            Emit(instance.smoke, pos + Vector3.up * 0.3f, Mathf.CeilToInt(3 * size), Color.white);
            Emit(instance.sparks, pos, Mathf.CeilToInt(6 * size), new Color(1f, 0.75f, 0.35f));
        }
    }
}
