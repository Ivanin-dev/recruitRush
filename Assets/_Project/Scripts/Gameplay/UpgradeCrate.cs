using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Right lane: a sturdy target. Shoot it down before it reaches the squad: mostly big "+N soldiers",
    /// sometimes a weapon / fire-rate / damage upgrade.
    /// Looks: soldiers are prisoners in an iron cage cart, an upgrade is the thing itself strapped to a pallet. Both
    /// come apart in three stages as the HP drops. A sign in front carries a number inside a rim in the role color
    /// (blue = soldiers, green = buff) that flares on every hit ("keep shooting"); a plate floats above.
    /// </summary>
    public class UpgradeCrate : Target, IPrefabParts
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>How one kind of upgrade looks.</summary>
        [System.Serializable]
        public struct Look
        {
            public UpgradeType type;
            [Tooltip("Whole, damaged (below 2/3 of the HP), nearly broken (below 1/3).")]
            public Mesh[] stages;
            [Tooltip("Height of the floating plate over this object.")]
            public float tagHeight;
        }

        [Header("Prefab parts")]
        [Tooltip("Punches when hit.")]
        [SerializeField] Transform body;
        [Tooltip("Shows the mesh of the current damage stage.")]
        [SerializeField] MeshFilter model;
        [Tooltip("One entry on the soldier cage; weapon, damage and fire rate on the upgrade object.")]
        [SerializeField] Look[] looks;
        [Tooltip("Rim of the front sign. Flares on every hit; its material colour also tints the hit sparks.")]
        [SerializeField] MeshRenderer glowEdge;
        [Tooltip("Text on the front sign: the reward on the soldier cage, the HP on upgrades.")]
        [SerializeField] TMPro.TextMeshPro faceText;
        [Tooltip("Floating tag: the HP on the soldier cage, the upgrade name on upgrades.")]
        [SerializeField] TagPlate topTag;
        [Tooltip("Colour of the explosion debris.")]
        [SerializeField] Color debrisColor = Color.white;

        [Header("Prisoners (soldier cage only)")]
        [Tooltip("Widest gap between two prisoners.")]
        [SerializeField] float riderSpacing = 0.62f;
        [Tooltip("Width the prisoners share: more of them stand closer.")]
        [SerializeField] float riderRow = 2.1f;
        [Tooltip("Height of the cage floor.")]
        [SerializeField] float riderFloor = 0.58f;
        [SerializeField] float riderScale = 1.12f;

        UpgradeType type;
        int amount;
        float hp, maxHp;
        int stage;
        Look look;
        PlayerSquad squad;
        TMPro.TextMeshPro hpText;
        MaterialPropertyBlock mpb;
        Color glowColor;
        float punch;
        Vector3 bodyScale;

        public bool IsWired => body && model && model.TryGetComponent(out MeshRenderer skin) && skin.sharedMaterial &&
                               glowEdge && glowEdge.sharedMaterial && faceText && topTag && topTag.IsWired && LooksComplete;

        bool LooksComplete
        {
            get
            {
                if (looks == null || looks.Length == 0) return false;
                foreach (var l in looks)
                    if (l.stages is not { Length: 3 } || !l.stages[0] || !l.stages[1] || !l.stages[2]) return false;
                // The cage has its one look; the upgrade object needs all three, or one would pass for another.
                return Has(UpgradeType.Soldiers) ||
                       (Has(UpgradeType.Weapon) && Has(UpgradeType.Damage) && Has(UpgradeType.FireRate));
            }
        }

        bool Has(UpgradeType kind)
        {
            foreach (var l in looks)
                if (l.type == kind) return true;
            return false;
        }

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
            c.hp = c.maxHp = hp;
            c.squad = squad;
            c.halfWidth = 1.15f;
            c.depth = 0.6f;
            c.hitHeight = 0.7f;
            c.airHeight = 0f;
            c.look = c.looks[0];
            foreach (var l in c.looks)
                if (l.type == type) c.look = l;
            c.model.sharedMesh = c.look.stages[0];
            Vector3 tagAt = c.topTag.transform.localPosition;
            tagAt.y = c.look.tagHeight;
            c.topTag.transform.localPosition = tagAt;
            // A few prisoners stand in the cage: the reward is visible before it's won. Never a lonely one.
            if (soldiers) c.SpawnRiders(Mathf.Clamp(amount / 4 + 1, 2, 4));
            c.glowColor = c.glowEdge.sharedMaterial.GetColor(BaseColorId);

            // The soldier cage advertises the reward on the sign and the HP above; upgrades the other way round.
            string hpValue = Mathf.CeilToInt(hp).ToString(), reward = Upgrades.Label(type, amount);
            c.faceText.text = soldiers ? reward : hpValue;
            c.topTag.Init(soldiers ? hpValue : reward);
            c.hpText = soldiers ? c.topTag.Text : c.faceText;
            return c;
        }

        readonly System.Collections.Generic.List<Transform> riders = new();

        void SpawnRiders(int n)
        {
            float gap = Mathf.Min(riderSpacing, riderRow / n);
            for (int i = 0; i < n; i++)
            {
                var u = SoldierView.Spawn(Art.Assets.soldierUnit, transform); // standing, not running in place
                float side = i - (n - 1) * 0.5f;
                u.localPosition = new Vector3(side * gap, riderFloor, i % 2 == 0 ? 0.12f : -0.1f);
                u.localRotation = Quaternion.Euler(0f, 180f + side * 12f, 0f);
                u.localScale *= riderScale;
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
                // Hit flare on the sign's rim; it rests unlit.
                mpb ??= new MaterialPropertyBlock();
                mpb.SetColor(EmissionId, glowColor * (Mathf.Min(punch, 1f) * 1.8f));
                glowEdge.SetPropertyBlock(mpb);
            }

            if (p.z - depth < squad.transform.position.z + 0.5f)
            {
                // Reached the squad's line unbroken: the upgrade is lost.
                Alive = false;
                foreach (var r in riders)
                {
                    if (!r) continue;
                    r.SetParent(null, true); // or they would vanish with the cage instead of being thrown out
                    DeathFly.Launch(r, Vector3.forward);
                }
                riders.Clear();
                ExplosionFX.Spawn(p + Vector3.up, 1.2f, true);
                Destroy(gameObject);
            }
        }

        /// <summary>Swaps in the next damage stage once the HP crosses 2/3 and 1/3, with a bigger kick than a plain hit.</summary>
        void ShowDamage()
        {
            int next = hp > maxHp * 2f / 3f ? 0 : hp > maxHp / 3f ? 1 : 2;
            if (next <= stage) return;
            stage = next;
            model.sharedMesh = look.stages[stage];
            punch = 1.7f;
            Fx.Sparks(transform.position + new Vector3(0f, 0.9f, -depth), glowColor, 8);
            Sfx.Clank();
        }

        public override void TakeHit(float damage)
        {
            if (!Alive) return;
            hp -= damage;
            punch = Mathf.Max(punch, 1f); // keeps the bigger kick of a stage that has just broken
            hpText.text = Mathf.Max(0, Mathf.CeilToInt(hp)).ToString();
            Sfx.CrateHit();
            if (hp > 0f)
            {
                ShowDamage();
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
