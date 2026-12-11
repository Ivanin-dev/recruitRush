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
        // Each slot's prefab is <field name with a capital letter>.prefab somewhere under Prefabs/ (ProjectSetup fills empty slots so).
        public Pickup pickup;
        public Pickup pickupBonus;
        public UpgradeCrate upgradeCrateSoldiers;
        public UpgradeCrate upgradeCrateBuff;
        public ShootableGate shootableGate;
        public MultiplierGate multiplierGate;
        public MultiplierGate divideGate;
        public JumpBarrier jumpBarrier;
        public JumpRamp jumpRamp;
        public Drone drone;
        public MarchHazard barbedWire;
        public MarchHazard mineField;
        public Turret turret;
        public Apc apc;
        public RecruitGroup recruitGroup;
        public ArtilleryStrike strikeArtillery;
        public ArtilleryStrike strikeGrenade;
        public ArtilleryStrike strikeTankShell;
        public ArtilleryStrike strikeBoulder;
        public ArtilleryStrike strikeRocket;
        public Enemy enemyGrunt;
        public Enemy enemyRunner;
        public Enemy enemyHeavy;
        public Enemy enemyRifleman;
        public Enemy enemyKamikaze;
        public Enemy enemyShield;
        public Enemy enemyGrenadier;
        public EnemyCrowd enemyCrowd;
        public SoldierView soldierUnit;
        public SoldierView commanderUnit;
        public SoldierView trooperUnit;
        public BossJuggernaut bossJuggernaut;
        public BossTank bossTank;
        public BossHelicopter bossHelicopter;
        public StrafeMark strafeMark;
        public HudView hud;
        public PauseView pause;
        public ResultView result;
        public LobbyView lobby;
        public SquadBadge squadBadge;
        public WorldText worldText;
        public ShopView shop;
        public ShopStage shopStage;
        public TutorialView tutorial;
        public ConsentView consent;
        public FrontView front;

        [Header("Soldier animation (the models are set in the unit prefabs)")]
        public RuntimeAnimatorController shooterAnimator;   // stands and fires

        [Header("Music")]
        [Tooltip("Loops, from Audio/Music. An empty slot keeps the previous theme playing.")]
        public AudioClip lobbyMusic;
        public AudioClip runMusic;
        public AudioClip bossMusic;
        public AudioClip winStinger;
        public AudioClip loseStinger;

        [Header("Shop")]
        [Tooltip("Skins and maps on sale (Data/Shop).")]
        public ShopCatalog catalog;
    }
}
