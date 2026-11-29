using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// March phase: an enemy crowd with a head count, closing in on the squad. Bullets thin it out (every
    /// <c>hpPer</c> damage drops one soldier); whatever reaches the squad clashes with it one-for-one until a side
    /// runs out. It drifts toward the squad, so steering past it only half works.
    /// Readability: a packed red block of soldiers with a red count plate (the squad's own badge is blue).
    /// </summary>
    public class EnemyCrowd : Target, IPrefabParts
    {
        const float Spacing = 0.5f, Drift = 3.4f, ClashTick = 0.05f;

        [Header("Prefab parts")]
        [Tooltip("Head count plate. The soldiers themselves are the Trooper Unit prefab.")]
        [SerializeField] TagPlate countTag;

        int count;
        float hpPer, acc, clashTimer, phase;
        bool fighting;
        PlayerSquad squad;
        readonly List<Transform> units = new();
        TMPro.TextMeshPro label;

        public int Count => count;
        public bool IsWired => countTag && countTag.IsWired;

        /// <summary>The hit box (the Target fields shown in the Inspector) is set here by gameplay, not by the prefab.</summary>
        public static EnemyCrowd Spawn(Transform parent, Vector3 pos, int count, float hpPer, PlayerSquad squad)
        {
            var c = Instantiate(Art.Assets.enemyCrowd, parent);
            c.name = "EnemyCrowd";
            c.transform.position = pos;
            c.count = Mathf.Max(1, count);
            c.hpPer = Mathf.Max(0.5f, hpPer);
            c.squad = squad;
            c.phase = Random.value * 10f;

            int visible = Mathf.Min(c.count, 30);
            for (int i = 0; i < visible; i++)
            {
                var u = SoldierView.Spawn(Art.Assets.trooperUnit, c.transform);
                u.localPosition = Formation.Slot(i, Spacing);
                u.localRotation = Quaternion.Euler(0f, 180f, 0f);
                c.units.Add(u);
            }
            float r = Formation.Radius(visible, Spacing);
            c.halfWidth = r;
            c.depth = r * 0.8f;
            c.hitHeight = 0.5f;
            c.airHeight = 0f;
            c.countTag.Init(c.count.ToString());
            c.label = c.countTag.Text;
            return c;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!Alive || squad == null || !gm || gm.WorldSpeed <= 0f) return;
            float dt = Time.deltaTime;
            Vector3 p = transform.position;
            Vector3 sp = squad.transform.position;

            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (!u) continue;
                Vector3 lp = u.localPosition;
                lp.y = Mathf.Abs(Mathf.Sin(Time.time * 11f + phase + i)) * 0.07f;
                u.localPosition = lp;
            }

            if (fighting)
            {
                // One-for-one, faster for big fights so a 60-on-60 clash still resolves in about a second.
                clashTimer -= dt;
                if (clashTimer > 0f) return;
                clashTimer = ClashTick;
                int k = Mathf.Max(1, Mathf.Min(count, squad.Count) / 12);
                k = Mathf.Min(k, count, squad.Count);
                if (k <= 0) { Finish(); return; }
                squad.SetCount(squad.Count - k, p);
                for (int i = 0; i < k; i++) RemoveOne(false);
                Fx.Sparks(Vector3.Lerp(p, sp, 0.5f) + Vector3.up * 0.5f, new Color(1f, 0.35f, 0.25f), 3);
                if (count <= 0 || squad.Count <= 0) Finish();
                return;
            }

            p.z -= (gm.WorldSpeed + 1.2f) * dt;
            // Hunts the squad all the way in (playtest: from the far side it used to just walk past).
            if (p.z - sp.z > 0.5f) p.x = Mathf.MoveTowards(p.x, sp.x, Drift * dt);
            transform.position = p;

            float dx = Mathf.Abs(sp.x - p.x);
            if (squad.Count > 0 && p.z - depth <= sp.z + squad.Radius * 0.6f && dx < halfWidth + squad.Radius * 0.8f)
            {
                fighting = true;
                clashTimer = 0f;
                Sfx.Boom(0.6f);
                Haptics.Medium();
                if (gm.Cam) gm.Cam.Shake(0.15f);
            }
            else if (p.z < sp.z - 8f) Destroy(gameObject); // stepped around it
        }

        void Finish()
        {
            Alive = false;
            Destroy(gameObject, 0.05f);
        }

        void RemoveOne(bool shot)
        {
            if (count <= 0) return;
            count--;
            label.text = count.ToString();
            if (units.Count > count && units.Count > 0)
            {
                var u = units[units.Count - 1];
                units.RemoveAt(units.Count - 1);
                if (u)
                {
                    u.SetParent(null, true);
                    if (shot) GroundSplat.Spawn(u.position);
                    DeathFly.Launch(u, shot ? Vector3.forward : Vector3.forward + Random.insideUnitSphere);
                }
            }
            if (shot)
            {
                var gm = GameManager.I;
                if (gm) gm.OnEnemyKilled();
            }
        }

        public override void TakeHit(float damage)
        {
            if (!Alive) return;
            acc += damage >= 500f ? hpPer * Mathf.Max(3, count * 0.4f) : damage;
            while (acc >= hpPer && count > 0)
            {
                acc -= hpPer;
                RemoveOne(true);
            }
            if (Random.value < 0.2f) Fx.Sparks(transform.position + Vector3.up * 0.5f + Vector3.back * depth, new Color(1f, 0.55f, 0.4f), 2);
            if (count <= 0) Finish();
        }
    }
}
