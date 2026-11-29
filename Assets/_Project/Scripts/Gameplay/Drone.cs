using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Hovering drone: out of reach from the ground, it holds a spot (or strafes left-right) and picks off a soldier
    /// every few seconds. Tap-jump to shoot it down. Readability: dark quad-copter with a blinking red eye, up high.
    /// </summary>
    public class Drone : Target, IPrefabParts
    {
        public static int LiveCount;
        const float Altitude = 2.7f, FireEvery = 2.4f, Life = 20f;
        static readonly Color Tracer = new(1f, 0.3f, 0.2f);

        [Header("Prefab parts")]
        [Tooltip("The flying part: bobs at the hover height.")]
        [SerializeField] Transform model;
        [Tooltip("Blinks.")]
        [SerializeField] Transform eye;
        [SerializeField] Transform[] rotors;

        float hp, hoverZ, baseX, fireT, age, phase;
        bool strafe, leaving;
        PlayerSquad squad;

        public bool IsWired => model && eye && PrefabParts.All(rotors);

        /// <summary>The hit box (the Target fields shown in the Inspector) is set here by gameplay, not by the prefab.</summary>
        public static Drone Spawn(Transform parent, float x, float hp, bool strafe, PlayerSquad squad)
        {
            var d = Instantiate(Art.Assets.drone, parent);
            d.name = "Drone";
            d.transform.position = new Vector3(x, 0f, LevelDirector.SpawnZ);
            d.hp = hp;
            d.strafe = strafe;
            d.baseX = x;
            d.squad = squad;
            d.hoverZ = squad.transform.position.z + Random.Range(13f, 20f);
            d.fireT = Random.Range(0.8f, 1.6f);
            d.phase = Random.value * 10f;
            d.halfWidth = 0.7f;
            d.depth = 0.4f;
            d.hitHeight = Altitude;
            d.airHeight = 1.2f; // a normal tap-jump reaches it
            d.model.localPosition = new Vector3(0f, Altitude, 0f);
            LiveCount++;
            return d;
        }

        void OnDestroy() => LiveCount--;

        void Update()
        {
            var gm = GameManager.I;
            if (!Alive || squad == null || !gm || gm.WorldSpeed <= 0f) return;
            float dt = Time.deltaTime;
            age += dt;
            foreach (var r in rotors) r.Rotate(0f, 1500f * dt, 0f, Space.Self);
            eye.gameObject.SetActive(Mathf.Repeat(Time.time * 2.5f + phase, 1f) < 0.6f);
            model.localPosition = new Vector3(0f, Altitude + Mathf.Sin(Time.time * 3f + phase) * 0.12f, 0f);

            Vector3 p = transform.position;
            if (leaving)
            {
                p.z += 8f * dt;
                model.localPosition += Vector3.up * (age - Life) * 3f;
                transform.position = p;
                if (age > Life + 2f) Destroy(gameObject);
                return;
            }
            p.z = Mathf.MoveTowards(p.z, hoverZ, 9f * dt);
            if (strafe) p.x = Mathf.Clamp(baseX + Mathf.Sin(age * 1.2f + phase) * 4f, -WorldBuilder.HalfWidth + 1f, WorldBuilder.HalfWidth - 1f);
            transform.position = p;
            if (age > Life) { leaving = true; return; }

            if (p.z - hoverZ > 0.5f || squad.Count <= 0) return;
            fireT -= dt;
            if (fireT > 0f) return;
            fireT = FireEvery;
            Vector3 muzzle = model.position + Vector3.down * 0.15f;
            Vector2 off = Random.insideUnitCircle * squad.Radius * 0.5f;
            Vector3 hit = squad.transform.position + new Vector3(off.x, 0.5f + squad.JumpHeight, off.y);
            if (gm.Tracers) gm.Tracers.Fire(muzzle, hit, Tracer);
            Fx.Muzzle(muzzle, Tracer);
            squad.SetCount(squad.Count - 1, muzzle);
        }

        public override void TakeHit(float damage)
        {
            if (!Alive) return;
            hp -= damage;
            if (Random.value < 0.3f) Fx.Sparks(model.position, new Color(1f, 0.8f, 0.4f), 2);
            if (hp > 0f) return;
            Alive = false;
            ExplosionFX.Spawn(model.position, 1.4f, true);
            Sfx.Boom(0.8f);
            var gm = GameManager.I;
            if (gm) gm.OnEnemyKilled();
            model.SetParent(null, true);
            DeathFly.Launch(model, Vector3.forward);
            Destroy(gameObject);
        }
    }
}
