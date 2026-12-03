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
        // Body language: nose pitch (+ = nose down, degrees) and bank, eased so the gunship feels heavy.
        float noseDown, bank, kick, kickVel;
        // Pose at the first frame of the death throes: the fall starts from it, with no jump.
        Vector3 agonyFrom;
        Quaternion agonyTurn;
        bool falling;

        public override bool IsWired => base.IsWired && model && rotor && tailRotor && muzzle;

        protected override Transform Visual => model;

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
            noseDown = 18f; // arrives nose down, flying in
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
            float wantBank = Mathf.Clamp((nx - p.x) / Mathf.Max(dt, 1e-4f) * 9f, -16f, 16f);
            bank = Mathf.Lerp(bank, wantBank, 1f - Mathf.Exp(-3f * dt)); // leans into a side step a beat late
            // Flying in toward its line it dips the nose; once on station it levels to the old hover tilt.
            float wantNose = p.z > stopZ + 0.05f ? 18f : 8f;
            noseDown = Mathf.Lerp(noseDown, wantNose, 1f - Mathf.Exp(-2.5f * dt));
            float sdt = Mathf.Min(dt, 1f / 30f); // keeps the stiff spring stable on a long frame
            kickVel += (-kick * 90f - kickVel * 8f) * sdt;
            kick += kickVel * sdt;
            model.localRotation = Quaternion.Euler(noseDown + Mathf.Sin(sway * 1.1f) * 3f - kick, 0f, bank);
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
                kickVel += 45f; // each rocket kicks the nose up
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

        /// <summary>Dying: the gunship loses its tail rotor's grip, spins and drops toward the road.</summary>
        protected override void AgonyPose(float k)
        {
            if (!falling)
            {
                falling = true;
                agonyFrom = model.localPosition;
                agonyTurn = model.localRotation;
            }
            model.localPosition = agonyFrom + Vector3.down * (k * k * 2.2f);
            model.localRotation = Quaternion.Euler(0f, k * k * 540f, 0f) * agonyTurn * Quaternion.Euler(k * 14f, 0f, k * 25f);
            rotor.localRotation = Quaternion.Euler(0f, (sway + k) * 900f, 0f);
        }
    }
}
