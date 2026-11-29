using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Right lane: a sturdy crate. Shoot it down before it reaches the squad: mostly big "+N soldiers",
    /// sometimes a weapon / fire-rate / damage upgrade.
    /// Looks: a target block in its role color (blue = soldiers, green = buff) in a light frame, with a glowing top
    /// edge that flares on every hit ("keep shooting") and the HP on a deep indigo plate.
    /// </summary>
    public class UpgradeCrate : Target, IPrefabParts
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Header("Prefab parts")]
        [Tooltip("Punches when hit.")]
        [SerializeField] Transform body;
        [Tooltip("Flares on every hit; its material colour also tints the hit sparks.")]
        [SerializeField] MeshRenderer glowEdge;
        [Tooltip("Text on the front face: the reward on soldier crates, the HP on upgrade crates.")]
        [SerializeField] TMPro.TextMeshPro faceText;
        [Tooltip("Floating tag: the HP on soldier crates, the upgrade name on upgrade crates.")]
        [SerializeField] TagPlate topTag;
        [Tooltip("Soldier crates only: glowing pad under the recruits on the lid.")]
        [SerializeField] Transform riderPad;
        [Tooltip("Colour of the explosion debris.")]
        [SerializeField] Color debrisColor = Color.white;

        UpgradeType type;
        int amount;
        float hp;
        PlayerSquad squad;
        TMPro.TextMeshPro hpText;
        MaterialPropertyBlock mpb;
        Color glowColor;
        float punch;
        Vector3 bodyScale;

        public bool IsWired => body && glowEdge && faceText && topTag && topTag.IsWired;

        void Awake()
        {
            if (body) bodyScale = body.localScale;
        }

        /// <summary>The hit box (the Target fields shown in the Inspector) is set here by gameplay, not by the prefab.</summary>
        public static UpgradeCrate Spawn(Transform parent, Vector3 pos, UpgradeType type, float hp, PlayerSquad squad, int amount = 0)
        {
            bool soldiers = type == UpgradeType.Soldiers;
            var c = Instantiate(soldiers ? Art.Assets.upgradeCrateSoldiers : Art.Assets.upgradeCrateBuff, parent);
            c.name = "UpgradeCrate";
            c.transform.position = pos;
            c.type = type;
            c.amount = amount;
            c.hp = hp;
            c.squad = squad;
            c.halfWidth = 1.15f;
            c.depth = 0.6f;
            c.hitHeight = 0.7f;
            c.airHeight = 0f;
            // Soldier crates carry a few recruits on the lid (glowing pad under them): the reward is visible before it's won.
            if (soldiers) c.SpawnRiders(Mathf.Clamp(amount / 5, 1, 4));
            c.glowColor = c.glowEdge.sharedMaterial.GetColor(BaseColorId);

            // Soldier crates advertise the reward on the face and the HP above; upgrades the other way round.
            string hpValue = Mathf.CeilToInt(hp).ToString(), reward = Upgrades.Label(type, amount);
            c.faceText.text = soldiers ? reward : hpValue;
            c.topTag.Init(soldiers ? hpValue : reward);
            c.hpText = soldiers ? c.topTag.Text : c.faceText;
            return c;
        }

        readonly System.Collections.Generic.List<Transform> riders = new();

        void SpawnRiders(int n)
        {
            if (riderPad)
            {
                Vector3 s = riderPad.localScale;
                riderPad.localScale = new Vector3(0.6f * n + 0.4f, s.y, s.z);
            }
            for (int i = 0; i < n; i++)
            {
                Transform u = UnitFactory.HasModels
                    ? UnitFactory.Model(transform, Art.Assets.playerSoldier, UnitFactory.SoldierHeight, Art.Assets.shooterAnimator) // standing, not running in place
                    : UnitFactory.Soldier(transform, PlayerSquad.UniformColor, PlayerSquad.HelmetColor, out _);
                u.localPosition = new Vector3((i - (n - 1) * 0.5f) * 0.6f, 1.29f, 0f);
                u.localRotation = Quaternion.Euler(0f, 180f, 0f);
                riders.Add(u);
            }
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!Alive || squad == null || !gm) return;
            Vector3 p = transform.position;
            p.z -= gm.LaneSpeed(p) * 0.65f * Time.deltaTime; // heavy: slower than the conveyor, more time to shoot
            transform.position = p;

            if (punch > 0f)
            {
                punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 6f);
                body.localScale = bodyScale * (1f + punch * 0.08f);
                // Hit flare on the glowing edge.
                mpb ??= new MaterialPropertyBlock();
                mpb.SetColor(EmissionId, glowColor * (1.4f + punch * 2.6f));
                glowEdge.SetPropertyBlock(mpb);
            }

            if (p.z - depth < squad.transform.position.z + 0.5f)
            {
                // Reached the squad's line unbroken: the upgrade is lost.
                Alive = false;
                foreach (var r in riders)
                    if (r) DeathFly.Launch(r, Vector3.forward);
                riders.Clear();
                ExplosionFX.Spawn(p + Vector3.up, 1.2f, true);
                Destroy(gameObject);
            }
        }

        public override void TakeHit(float damage)
        {
            if (!Alive) return;
            hp -= damage;
            punch = 1f;
            hpText.text = Mathf.Max(0, Mathf.CeilToInt(hp)).ToString();
            Sfx.CrateHit();
            if (hp > 0f)
            {
                if (Random.value < 0.3f)
                    Fx.Sparks(transform.position + new Vector3(Random.Range(-1f, 1f), Random.Range(0.4f, 1.5f), -depth), glowColor, 2);
                return;
            }
            Alive = false;
            ExplosionFX.Spawn(transform.position + Vector3.up, 2f, debrisColor);
            Sfx.Boom(1.2f);
            Haptics.Medium();
            for (int i = 0; i < riders.Count; i++)
                if (riders[i]) JoinSquad.Run(riders[i], squad, i * 0.06f);
            riders.Clear();
            var gm = GameManager.I;
            if (gm) gm.ApplyUpgrade(type, amount);
            Destroy(gameObject);
        }
    }
}
