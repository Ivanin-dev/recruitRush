using System.Collections;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Boss: a gunship hovering over the road. It cycles rocket salvos onto telegraphed circles (step aside), gun runs
    /// down a corridor (switch corridor) and drone drops, brings ground troops every other salvo, and can only be shot
    /// from the top of a ramp jump: ramps roll in every few seconds.
    /// Readability: the only flying silhouette; ramps are gold/black wedges marked RAMP.
    /// </summary>
    public class BossHelicopter : Boss
    {
        const float Altitude = 3.6f;
        static readonly Color Tracer = new(1f, 0.35f, 0.2f);

        [Header("Prefab parts")]
        [Tooltip("The flying part, built facing +Z. Its position and tilt are driven by code (hover height, bob, bank).")]
        [SerializeField] Transform model;
        [SerializeField] Transform rotor, tailRotor, muzzle;

        float rampTimer = 1.5f;
        int salvos;
        bool rampHint;
        float sway;

        public override bool IsWired => base.IsWired && model && rotor && tailRotor && muzzle;

        public static BossHelicopter Create(Transform parent, Vector3 pos, float hp, int kills, float interval, float stopZ, PlayerSquad squad) =>
            Create(Art.Assets.bossHelicopter, parent, pos, hp, kills, interval, stopZ, squad);

        protected override void Build()
        {
            halfWidth = 1.7f;
            depth = 1.4f;
            hitHeight = Altitude; // squad tracers climb up to the gunship
            barHeight = Altitude + 2.4f;
            moveSpeed = 6f;
            attackRange = squad.range + 10f;
            airHeight = 3f; // only a ramp launch gets the squad this high
            model.localPosition = new Vector3(0f, Altitude, 0f);
        }

        protected override void Aim(float dt)
        {
            TickRamps(dt);
            sway += dt;
            rotor.localRotation = Quaternion.Euler(0f, sway * 900f, 0f);
            tailRotor.localRotation = Quaternion.Euler(sway * 1400f, 0f, 0f);
            // Hover bob, and a slow hunt toward the squad's side of the road (so a squad that dodged can still shoot back,
            // and the gunship keeps re-picking corridors).
            model.localPosition = new Vector3(0f, Altitude + Mathf.Sin(sway * 1.7f) * 0.25f, 0f);
            Vector3 p = transform.position;
            float want = Mathf.Clamp(squad.transform.position.x, -4f, 4f) + Mathf.Sin(sway * 0.6f) * 1.2f;
            float nx = Mathf.MoveTowards(p.x, want, (Enraged ? 2f : 1.3f) * dt);
            float bank = Mathf.Clamp((nx - p.x) / Mathf.Max(dt, 1e-4f) * 6f, -12f, 12f);
            model.localRotation = Quaternion.Euler(8f + Mathf.Sin(sway * 1.1f) * 3f, 0f, bank);
            p.x = nx;
            transform.position = p;
        }

        /// <summary>
        /// Rockets only: a salvo of 2 (enraged 3) rockets arcs onto telegraphed circles around the squad. Step out of
        /// them. The gunship can't be hit from the ground (see <see cref="Target.airHeight"/>): ride a ramp.
        /// </summary>
        /// <summary>Cycle: rockets (step aside) → gun run down the squad's corridor (switch corridor) → rockets → drops
        /// two drones (hop to shoot them).</summary>
        protected override IEnumerator Attack() => (attackStep++ % 4) switch
        {
            1 => LaneStrafe(muzzle, Enraged ? 0.85f : 1.1f, killsPerHit),
            3 => DropDrones(),
            _ => Rockets()
        };

        IEnumerator DropDrones()
        {
            float hp = Mathf.Max(10f, squad.Dps * 0.15f);
            for (int i = 0; i < 2; i++)
            {
                var d = Drone.Spawn(transform.parent, transform.position.x + (i == 0 ? -2f : 2f), hp, i == 1, squad);
                d.transform.position = new Vector3(d.transform.position.x, 0f, transform.position.z - 2f);
            }
            Sfx.Boom(0.4f);
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator Rockets()
        {
            int rockets = Enraged ? 3 : 2;
            float sx = squad.transform.position.x;
            for (int i = 0; i < rockets; i++)
            {
                if (!Alive) yield break;
                float x = i == 0 ? sx + Random.Range(-0.5f, 0.5f) : sx + (i % 2 == 1 ? -1f : 1f) * Random.Range(2.6f, 4.2f);
                Vector3 from = muzzle.position + new Vector3(i % 2 == 0 ? 0.9f : -0.9f, 0.2f, 0f);
                Fx.Muzzle(from, Tracer);
                Sfx.Boom(0.35f);
                ArtilleryStrike.SpawnShell(Art.Assets.strikeRocket, transform.parent, from, x, squad, 1.8f, 1.2f, killsPerHit);
                yield return new WaitForSeconds(0.18f);
            }
            // Every other salvo, ground troops come in with it so standing still is never safe.
            if (++salvos % 2 == 0 && GameManager.I && GameManager.I.Director) GameManager.I.Director.SpawnAdds(3);
        }

        /// <summary>Ramps roll in regularly, near the squad's side of the road: the only way to reach the gunship.</summary>
        void TickRamps(float dt)
        {
            rampTimer -= dt;
            if (rampTimer > 0f) return;
            rampTimer = Enraged ? 3f : 3.8f;
            float lim = WorldBuilder.HalfWidth - 2.2f;
            float x = Mathf.Clamp(squad.transform.position.x + Random.Range(-3.5f, 3.5f), -lim, lim);
            JumpRamp.Spawn(transform.parent, x, squad.transform.position.z + 26f, squad);
            var gm = GameManager.I;
            if (!rampHint && gm && gm.Level == Unlocks.Helicopter)
            {
                rampHint = true;
                gm.UI.ShowBanner("RUN OVER THE RAMP TO HIT IT!", UiTheme.Current.gold);
            }
        }

    }
}
