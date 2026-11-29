using UnityEngine;

namespace RecruitRush
{
    /// <summary>Machine-gun nest: rolls down the middle corridor, digs in, and picks off soldiers until destroyed.</summary>
    public class Turret : Target, IPrefabParts
    {
        static readonly Color Tracer = new(1f, 0.3f, 0.2f);

        [Header("Prefab parts")]
        [Tooltip("Turns toward the squad; the barrel points down its local -Z.")]
        [SerializeField] Transform gun;
        [SerializeField] Transform muzzle;
        [SerializeField] TMPro.TextMeshPro hpText;
        [Tooltip("Colour of the explosion debris.")]
        [SerializeField] Color debrisColor = new(0.72f, 0.62f, 0.42f);

        float hp, stopZ, interval, fireTimer;
        PlayerSquad squad;

        public bool IsWired => gun && muzzle && hpText;

        /// <summary>The hit box (the Target fields shown in the Inspector) is set here by gameplay, not by the prefab.</summary>
        public static Turret Spawn(Transform parent, Vector3 pos, float hp, float stopZ, float interval, PlayerSquad squad)
        {
            var t = Instantiate(Art.Assets.turret, parent);
            t.name = "Turret";
            t.transform.position = pos;
            t.hp = hp;
            t.stopZ = stopZ;
            t.interval = interval;
            t.squad = squad;
            t.halfWidth = 1.1f;
            t.depth = 0.7f;
            t.hitHeight = 0.6f;
            t.airHeight = 0f;
            t.hpText.text = Mathf.CeilToInt(hp).ToString();
            return t;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!Alive || squad == null || !gm || gm.WorldSpeed <= 0f) return;
            float dt = Time.deltaTime;
            Vector3 p = transform.position;
            if (p.z > stopZ) p.z = Mathf.Max(stopZ, p.z - gm.WorldSpeed * dt);
            transform.position = p;

            Vector3 dir = squad.transform.position - gun.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) gun.rotation = Quaternion.LookRotation(-dir); // barrel points down local -Z

            if (p.z - squad.transform.position.z > squad.range || squad.Count <= 0) return;
            fireTimer += dt;
            if (fireTimer < interval) return;
            fireTimer = 0f;
            Vector2 off = Random.insideUnitCircle * squad.Radius * 0.6f;
            Vector3 hit = squad.transform.position + new Vector3(off.x, 0.5f, off.y);
            if (gm.Tracers) gm.Tracers.Fire(muzzle.position, hit, Tracer);
            Fx.Muzzle(muzzle.position, Tracer);
            Sfx.Shot(2);
            squad.SetCount(squad.Count - 1, muzzle.position);
        }

        public override void TakeHit(float damage)
        {
            if (!Alive) return;
            hp -= damage;
            hpText.text = Mathf.Max(0, Mathf.CeilToInt(hp)).ToString();
            if (Random.value < 0.25f) Fx.Sparks(transform.position + Vector3.up * 0.5f + Vector3.back * depth, new Color(1f, 0.8f, 0.4f), 2);
            if (hp > 0f) return;
            Alive = false;
            ExplosionFX.Spawn(transform.position + Vector3.up * 0.5f, 2.2f, debrisColor);
            Sfx.Boom(1.4f);
            Haptics.Medium();
            var gm = GameManager.I;
            if (gm) gm.OnEnemyKilled();
            Destroy(gameObject);
        }
    }
}
