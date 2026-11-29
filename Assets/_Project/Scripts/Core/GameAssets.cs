using UnityEngine;

namespace RecruitRush
{
    /// <summary>Material templates referenced from the scene so their shader variants ship in builds.</summary>
    [CreateAssetMenu(menuName = "Recruit Rush/Game Assets")]
    public class GameAssets : ScriptableObject
    {
        public Material lit;
        public Material glow;
        // Particles in game use M_ParticleGlow / M_ParticleSmoke on Prefabs/Fx.prefab, not these two.
        [Tooltip("Not used at runtime. Particle look: Prefabs/Fx.prefab and M_ParticleGlow.")]
        public Material fxGlow;
        [Tooltip("Template for translucent world meshes. Smoke particle look: M_ParticleSmoke.")]
        public Material fxSmoke;

        [Header("Text")]
        public TMPro.TMP_FontAsset font;
        [Tooltip("Font material with a dark outline, so numbers read over any background.")]
        public Material fontOutline;
        [Tooltip("HUD font material: outline + hard drop shadow (OUTLINE_ON + UNDERLAY_ON kept on an asset so the variant ships).")]
        public Material fontHud;

        [Header("Object prefabs")]
        public Barricade barricade;
        public ExplosiveBarrel explosiveBarrel;

        [Header("Unit models (optional: falls back to primitives when empty)")]
        public GameObject playerSoldier;
        public GameObject enemySoldier;
        public GameObject heavySoldier;
        public RuntimeAnimatorController soldierAnimator;   // enemies: run loop
        public RuntimeAnimatorController shooterAnimator;   // player squad: stands and fires
    }
}
