using System.Collections;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>Boss: a tank that rolls down the middle lane, stops at range and shells the squad.</summary>
    public class BossTank : Boss
    {
        [Header("Prefab parts")]
        [Tooltip("Turns toward the squad.")]
        [SerializeField] Transform turret;
        [SerializeField] Transform muzzle;
        [Tooltip("Hull and turret: rocks on the move, on braking and on every shot (driven by code).")]
        [SerializeField] Transform body;
        [Tooltip("Slides back on a shot and returns (driven by code).")]
        [SerializeField] Transform barrel;

        public override bool IsWired => base.IsWired && turret && muzzle && body && barrel;

        protected override Transform Visual => body;

        // Hull pitch (degrees, + = nose up) and barrel recoil (meters back) as damped springs.
        float pitch, pitchVel, recoil, recoilVel, rumble;
        bool driving;
        Vector3 barrelHome;

        public static BossTank Create(Transform parent, Vector3 pos, float hp, int kills, float interval, float stopZ, PlayerSquad squad) =>
            Create(Art.Assets.bossTank, parent, pos, hp, kills, interval, stopZ, squad);

        protected override void Build()
        {
            halfWidth = 2.2f;
            depth = 2.6f;
            hitHeight = 1.2f;
            barHeight = 4.2f;
            attackRange = squad.range + 10f;
            moveSpeed = 3f;
            barrelHome = barrel.localPosition;
            driving = true;
        }

        protected override void Aim(float dt)
        {
            Vector3 dir = squad.transform.position - turret.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
                turret.rotation = Quaternion.Slerp(turret.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-5f * dt));
            Rock(dt);
        }

        /// <summary>Drive bob while rolling, a nose dip when it brakes at its line, the kick of each shot settling.</summary>
        void Rock(float dt)
        {
            bool moving = transform.position.z > stopZ + 0.01f;
            if (driving && !moving) pitchVel -= 30f; // brakes: the nose dips, then rocks back
            driving = moving;

            float sdt = Mathf.Min(dt, 1f / 30f); // a long frame (GC, back from an ad) would blow the stiff springs up
            pitchVel += (-pitch * 120f - pitchVel * 9f) * sdt;
            pitch += pitchVel * sdt;
            recoilVel += (-recoil * 160f - recoilVel * 14f) * sdt;
            recoil += recoilVel * sdt;
            rumble += dt * (moving ? 9f : 0f);
            float bob = moving ? Mathf.Sin(rumble) : 0f;
            body.localPosition = new Vector3(0f, bob * 0.03f, 0f);
            body.localRotation = Quaternion.Euler(-(pitch + bob * 0.6f), 0f, 0f);
            barrel.localPosition = barrelHome + Vector3.back * Mathf.Max(0f, recoil);
        }

        /// <summary>A shot: the barrel slides back and the hull rears up, then rocks forward and settles.</summary>
        void Kick(float strength)
        {
            recoil = 0.55f * strength;
            recoilVel = 0f;
            pitchVel += 70f * strength;
        }

        /// <summary>
        /// Shells arc onto a telegraphed circle where the squad stands (enraged: a second one beside it): step aside.
        /// </summary>
        /// <summary>Cycle: shells (step aside) → MG run down the squad's corridor (switch corridor) → shells → a minefield
        /// shot onto the road with a few grunts behind it (step around or hop it; grunts that walk over it blow up).</summary>
        protected override IEnumerator Attack() => (attackStep++ % 4) switch
        {
            1 => LaneStrafe(muzzle, Enraged ? 0.85f : 1.1f, killsPerHit + 1),
            3 => Minefield(),
            _ => Shells()
        };

        IEnumerator Minefield()
        {
            ExplosionFX.Spawn(muzzle.position, 1.2f, false);
            Sfx.Boom(0.6f);
            Kick(1.2f);
            float half = WorldBuilder.HalfWidth - 0.4f, w = half * 2f * 0.45f;
            float x0 = Mathf.Clamp(squad.transform.position.x - w * 0.5f, -half, half - w);
            MarchHazard.Spawn(transform.parent, MarchHazard.Kind.Mines, x0, x0 + w, transform.position.z - depth - 2f, squad);
            var gm = GameManager.I;
            if (gm && gm.Director) gm.Director.SpawnAdds(3);
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator Shells()
        {
            int shots = Enraged ? 2 : 1;
            for (int i = 0; i < shots; i++)
            {
                Vector3 from = muzzle.position;
                ExplosionFX.Spawn(from, 0.9f, false);
                Sfx.Boom(0.4f);
                Kick(1f);
                float x = squad.transform.position.x + (i == 0 ? Random.Range(-0.6f, 0.6f) : Random.Range(2.5f, 4f) * (Random.value < 0.5f ? -1f : 1f));
                ArtilleryStrike.SpawnShell(Art.Assets.strikeTankShell, transform.parent, from, x, squad, 2f, 1.15f, killsPerHit + 1);
                yield return new WaitForSeconds(0.25f);
            }
        }

        /// <summary>Dying: the hull sags to one side; a barrel caught in recoil slides home.</summary>
        protected override void AgonyPose(float k)
        {
            body.localRotation = Quaternion.Euler(-pitch, 0f, Mathf.Sin(k * Mathf.PI * 0.5f) * 6f);
            barrel.localPosition = Vector3.MoveTowards(barrel.localPosition, barrelHome, 2f * Time.deltaTime);
        }

        /// <summary>The big blast throws the turret up, spinning, while the wreck pops.</summary>
        protected override void OnFinale() => StartCoroutine(BlowTurret());

        IEnumerator BlowTurret()
        {
            Vector3 from = turret.localPosition;
            for (float t = 0f; t < 0.4f && turret; t += Time.deltaTime)
            {
                turret.localPosition = from + Vector3.up * (t * 9f - t * t * 10f);
                turret.Rotate(-600f * Time.deltaTime, 300f * Time.deltaTime, 0f, Space.Self);
                yield return null;
            }
        }
    }
}
