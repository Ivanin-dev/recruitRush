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

        public override bool IsWired => base.IsWired && turret && muzzle;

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
        }

        protected override void Aim(float dt)
        {
            Vector3 dir = squad.transform.position - turret.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
                turret.rotation = Quaternion.Slerp(turret.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-5f * dt));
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
                float x = squad.transform.position.x + (i == 0 ? Random.Range(-0.6f, 0.6f) : Random.Range(2.5f, 4f) * (Random.value < 0.5f ? -1f : 1f));
                ArtilleryStrike.SpawnShell(Art.Assets.strikeTankShell, transform.parent, from, x, squad, 2f, 1.15f, killsPerHit + 1);
                yield return new WaitForSeconds(0.25f);
            }
        }

    }
}
