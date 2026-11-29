using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Armored personnel carrier: crawls down the middle lane toward a red dashed DROP line painted across it.
    /// Destroy it before it crosses the line and it blows up the pack around it; let it through and it unloads a
    /// squad of troops right in front of you, then backs off.
    /// Readability: the only wheeled vehicle in the lane, red HP bar (vehicle role) with a "x8" troop count.
    /// </summary>
    public class Apc : Target, IPrefabParts
    {
        const float DropAhead = 17f;

        [Header("Prefab parts")]
        [Tooltip("Punches when hit; all its renderers turn to the burnt material on death. Built facing -Z.")]
        [SerializeField] Transform body;
        [Tooltip("Front door the troops pour out of.")]
        [SerializeField] Transform door;
        [SerializeField] Vector3 doorOpenPosition = new(0f, 0.5f, -2.6f);
        [SerializeField] Vector3 doorOpenAngles = new(-80f, 0f, 0f);
        [SerializeField] Transform hpBar;
        [Tooltip("Full width in the prefab; shrinks toward its left end.")]
        [SerializeField] Transform fill;
        [SerializeField] TMPro.TextMeshPro hpText, troopsText;
        [SerializeField] Material burnt;
        [Tooltip("Dashed line across the middle lane: destroy the APC before it gets there.")]
        [SerializeField] GameObject dropLinePrefab;

        float hp, maxHp, troopHp, runSpeed, dropZ, punch;
        int troops;
        bool deployed;
        PlayerSquad squad;
        GameObject dropLine;
        Vector3 bodyScale, fillScale, fillPosition;

        public bool IsWired => body && door && hpBar && fill && hpText && troopsText && burnt && dropLinePrefab;

        void Awake()
        {
            if (body) bodyScale = body.localScale;
            if (fill)
            {
                fillScale = fill.localScale;
                fillPosition = fill.localPosition;
            }
        }

        /// <summary>The hit box (the Target fields shown in the Inspector) is set here by gameplay, not by the prefab.</summary>
        public static Apc Spawn(Transform parent, Vector3 pos, float hp, int troops, float troopHp, float runSpeed, PlayerSquad squad)
        {
            var a = Instantiate(Art.Assets.apc, parent);
            a.name = "Apc";
            a.transform.position = pos;
            a.hp = a.maxHp = hp;
            a.troops = troops;
            a.troopHp = troopHp;
            a.runSpeed = runSpeed;
            a.squad = squad;
            a.halfWidth = 1.25f;
            a.depth = 2.1f;
            a.hitHeight = 1f;
            a.airHeight = 0f;
            a.dropZ = squad.transform.position.z + DropAhead;
            a.troopsText.text = "x" + troops;
            a.UpdateBar();

            a.dropLine = Instantiate(a.dropLinePrefab, parent);
            a.dropLine.name = "DropLine";
            a.dropLine.transform.position = new Vector3(pos.x, 0f, a.dropZ);
            return a;
        }

        void UpdateBar()
        {
            float f = maxHp > 0f ? Mathf.Clamp01(hp / maxHp) : 0f;
            fill.localScale = new Vector3(fillScale.x * f, fillScale.y, fillScale.z);
            fill.localPosition = fillPosition + Vector3.right * (fillScale.x * 0.5f * (f - 1f));
            hpText.text = Mathf.Max(0, Mathf.CeilToInt(hp)).ToString();
        }

        void OnDestroy()
        {
            if (dropLine) Destroy(dropLine);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!Alive || squad == null || !gm || gm.WorldSpeed <= 0f) return;
            float dt = Time.deltaTime;
            if (punch > 0f)
            {
                punch = Mathf.MoveTowards(punch, 0f, dt * 6f);
                body.localScale = bodyScale * (1f + punch * 0.04f);
            }
            Vector3 p = transform.position;
            if (!deployed)
            {
                p.z -= gm.WorldSpeed * 0.5f * dt; // slower than the conveyor: a long window to bring it down
                p.y = Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.04f;
                transform.position = p;
                if (p.z - depth <= dropZ) Deploy(p);
                return;
            }
            // Unloaded: back off and leave.
            p.z += 5f * dt;
            transform.position = p;
            if (p.z > LevelDirector.SpawnZ + 8f) Destroy(gameObject);
        }

        void Deploy(Vector3 p)
        {
            deployed = true;
            if (dropLine) Destroy(dropLine);
            door.localRotation = Quaternion.Euler(doorOpenAngles);
            door.localPosition = doorOpenPosition;
            float half = LevelDirector.CorridorWidth * 0.5f - 0.4f;
            for (int i = 0; i < troops; i++)
            {
                float x = Mathf.Clamp(p.x + Random.Range(-1.6f, 1.6f), -half, half);
                var kind = i % 4 == 3 ? EnemyKind.Runner : EnemyKind.Grunt;
                Enemy.Spawn(transform.parent, new Vector3(x, 0f, p.z - depth - 0.6f - (i / 4) * 0.7f), troopHp, runSpeed, squad, kind);
            }
            Fx.Sparks(p + new Vector3(0f, 0.8f, -depth), Threat.Vehicle, 10);
            Sfx.Boom(0.6f);
        }

        public override void TakeHit(float damage)
        {
            if (!Alive) return;
            // Explosions (barrels, bombers, artillery) hurt it but don't one-shot it.
            hp -= damage >= 500f ? maxHp * 0.25f : damage;
            punch = 1f;
            UpdateBar();
            if (Random.value < 0.25f)
                Fx.Sparks(transform.position + new Vector3(Random.Range(-1f, 1f), Random.Range(0.6f, 1.4f), -depth), new Color(1f, 0.8f, 0.4f), 2);
            if (hp > 0f) return;

            Alive = false;
            var gm = GameManager.I;
            if (gm)
                for (int i = 0; i < 3; i++) gm.OnEnemyKilled(); // a vehicle is worth a few kills (coins)
            if (dropLine) Destroy(dropLine);
            // The troops inside go up with it, and so does whoever walks next to it.
            ExplosiveBarrel.Blast(transform.position, true, 3.2f);
            ExplosionFX.Spawn(transform.position + Vector3.up, 3.4f, true);
            Haptics.Heavy();
            foreach (var r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = burnt;
            hpBar.gameObject.SetActive(false);
            Destroy(gameObject, 1.2f);
        }
    }
}
