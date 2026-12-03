using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Red barrel carried along with an enemy group: shoot it to blow up every enemy nearby.
    /// The look (body, glowing band, warning mark) lives in Prefabs/Lane/ExplosiveBarrel.prefab, referenced by GameAssets.
    /// </summary>
    public class ExplosiveBarrel : Target, IPrefabParts
    {
        const float BlastRadius = 2.6f;
        const int RamCost = 4;

        float hp, speed;
        PlayerSquad squad;

        public bool IsWired => true;

        /// <summary>The hit box (the Target fields shown in the Inspector) is set here by gameplay, not by the prefab.</summary>
        public static ExplosiveBarrel Spawn(Transform parent, Vector3 pos, float hp, float runSpeed, PlayerSquad squad)
        {
            var b = Instantiate(Art.Assets.explosiveBarrel, parent);
            b.name = "ExplosiveBarrel";
            b.transform.position = pos;
            b.hp = hp;
            b.speed = runSpeed;
            b.squad = squad;
            b.halfWidth = 0.45f;
            b.depth = 0.35f;
            b.hitHeight = 0.5f;
            b.airHeight = 0f;
            return b;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!Alive || squad == null || !gm || gm.WorldSpeed <= 0f) return;
            Vector3 p = transform.position;
            p.z -= (gm.WorldSpeed + speed) * Time.deltaTime;
            transform.position = p;

            Vector3 sp = squad.transform.position;
            if (squad.Count > 0 && p.z - sp.z < squad.Radius * 0.7f && Mathf.Abs(sp.x - p.x) < squad.Radius + 0.3f)
            {
                // Rammed into the squad: it blows up on us instead.
                Alive = false;
                squad.SetCount(squad.Count - RamCost, p);
                Boom(p, false);
                Destroy(gameObject);
            }
            else if (p.z < sp.z - 2f) Destroy(gameObject);
        }

        public override void TakeHit(float damage)
        {
            if (!Alive) return;
            hp -= damage;
            if (hp > 0f) return;
            Alive = false;
            Boom(transform.position, true);
            Destroy(gameObject);
        }

        static void Boom(Vector3 pos, bool hurtEnemies) => Blast(pos, hurtEnemies, BlastRadius);

        /// <summary>Explosion FX + shake; with <paramref name="hurtEnemies"/> it kills every enemy within the radius.</summary>
        public static void Blast(Vector3 pos, bool hurtEnemies, float radius)
        {
            ExplosionFX.Spawn(pos + Vector3.up * 0.5f, 3f * radius / 2.6f, true);
            Sfx.Boom(1.8f);
            Haptics.Medium();
            var gm = GameManager.I;
            if (gm && gm.Cam) gm.Cam.Shake(0.25f);
            if (!hurtEnemies) return;
            foreach (var t in Target.All.ToArray())
                if (t is Enemy && t.Alive && (t.transform.position - pos).sqrMagnitude < radius * radius)
                    t.TakeHit(9999f);
        }
    }
}
