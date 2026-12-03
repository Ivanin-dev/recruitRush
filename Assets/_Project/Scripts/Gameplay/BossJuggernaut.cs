using System.Collections;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Boss: an armored giant that marches right up to the squad and slams the ground,
    /// sending a shockwave through the crowd.
    /// </summary>
    public class BossJuggernaut : Boss
    {
        const float GiantHeight = 4.2f;

        [Header("Prefab parts")]
        [Tooltip("The giant's model, modelled to 4.2 m. Its animation speed is driven by code.")]
        [SerializeField] SoldierView model;
        [Tooltip("Ring of the ground slam, hidden in the prefab.")]
        [SerializeField] GameObject shockwave;

        Animator animator;
        bool hinted;
        Transform footL, footR;
        bool liftedL, liftedR;
        static readonly Color Dust = new(0.62f, 0.55f, 0.45f);

        public override bool IsWired => base.IsWired && model && model.IsWired && shockwave;

        protected override Transform Visual => model.transform;

        /// <summary>Leans the whole giant from its feet (+ = forward, degrees) and lifts it (meters).</summary>
        float lean, leanLift, fallFrom, fallLift;
        bool falling;

        void Lean(float degrees, float lift)
        {
            lean = degrees;
            leanLift = lift;
            model.transform.localRotation = Quaternion.Euler(degrees, 0f, 0f);
            model.transform.localPosition = Vector3.up * lift;
        }

        public static BossJuggernaut Create(Transform parent, Vector3 pos, float hp, int kills, float interval, float stopZ, PlayerSquad squad) =>
            Create(Art.Assets.bossJuggernaut, parent, pos, hp, kills, interval, stopZ, squad);

        protected override void Build()
        {
            halfWidth = 1.8f;
            depth = 0.9f;
            hitHeight = 2f;
            barHeight = GiantHeight + 1.2f;
            moveSpeed = 4.5f;
            attackRange = 9f; // melee: only once it has marched up close

            model.Desync();
            animator = model.GetComponentInChildren<Animator>();
            if (animator) animator.speed = 0.55f; // heavy, stomping gait
            foreach (var t in model.GetComponentsInChildren<Transform>())
                if (t.name == "Bip001 L Foot") footL = t;
                else if (t.name == "Bip001 R Foot") footR = t;
        }

        /// <summary>Cycle: slam (jump the shockwave) → boulders (step aside) → slam → roar (reinforcements).</summary>
        protected override IEnumerator Attack() => (attackStep++ % 4) switch
        {
            1 => Boulders(),
            3 => Roar(),
            _ => Slam()
        };

        /// <summary>Hurls 2 (enraged 3) boulders onto telegraphed circles around the squad.</summary>
        IEnumerator Boulders()
        {
            int n = Enraged ? 3 : 2;
            float sx = squad.transform.position.x;
            for (int i = 0; i < n && Alive; i++)
            {
                float x = i == 0 ? sx + Random.Range(-0.5f, 0.5f) : sx + (i % 2 == 1 ? -1f : 1f) * Random.Range(2.6f, 4f);
                ArtilleryStrike.SpawnShell(Art.Assets.strikeBoulder, transform.parent,
                    transform.position + new Vector3(i % 2 == 0 ? 1.2f : -1.2f, GiantHeight, 0f), x, squad, 1.8f, 1.35f, killsPerHit);
                Sfx.Boom(0.5f);
                yield return new WaitForSeconds(0.3f);
            }
        }

        /// <summary>Beats its chest and calls in a squad of grunts.</summary>
        IEnumerator Roar()
        {
            var gm = GameManager.I;
            if (gm && gm.Cam) gm.Cam.Shake(0.3f);
            ExplosionFX.Spawn(transform.position + Vector3.up * GiantHeight, 2f, false);
            Sfx.Boom(1.2f);
            if (gm && gm.Director) gm.Director.SpawnAdds(3 + gm.Level / 4);
            // Throws its chest out and its head back, then settles.
            for (float t = 0f; t < 0.4f && Alive; t += Time.deltaTime)
            {
                Lean(-12f * Mathf.Sin(t / 0.4f * Mathf.PI), 0f);
                yield return null;
            }
            if (Alive) Lean(0f, 0f);
        }

        IEnumerator Slam()
        {
            // Wind-up: rears back on its heels, then throws its whole weight forward onto the ground.
            if (animator) animator.speed = 0f;
            const float rear = 0.65f;
            for (float t = 0f; t < 0.4f && Alive; t += Time.deltaTime)
            {
                float k = t / 0.4f;
                if (k < rear)
                {
                    float e = Mathf.SmoothStep(0f, 1f, k / rear);
                    Lean(-16f * e, 0.35f * e);
                }
                else
                {
                    float u = (k - rear) / (1f - rear);
                    Lean(Mathf.Lerp(-16f, 20f, u * u), Mathf.Lerp(0.35f, -0.1f, u * u));
                }
                yield return null;
            }
            if (Alive) Lean(20f, -0.1f);
            if (animator) animator.speed = Enraged ? 0.75f : 0.55f;
            if (!Alive) yield break;

            // Shockwave: a glowing ring spreads from the giant's feet; jump as it reaches the squad and it passes under.
            Vector3 front = transform.position + Vector3.back * (depth + 0.5f); // where its feet are now
            front.y = 0f;
            ExplosionFX.Spawn(front, 2f, true);
            var gm = GameManager.I;
            if (gm && gm.Level <= 2 && !hinted) { hinted = true; gm.UI.ShowBanner("TAP TO JUMP THE SHOCKWAVE!", UiTheme.Current.orange); }
            var ring = Instantiate(shockwave).transform;
            ring.name = "Shockwave";
            ring.position = front + Vector3.up * 0.08f;
            ring.gameObject.SetActive(true);
            float reach = Mathf.Max(2f, front.z - squad.transform.position.z) + 1f;
            const float travel = 0.8f;
            for (float t = 0f; t < travel; t += Time.deltaTime)
            {
                float r = Mathf.Lerp(1f, reach, t / travel) * 2f;
                ring.localScale = new Vector3(r, 0.03f, r);
                if (Alive && t < 0.35f) Lean(Mathf.Lerp(20f, 0f, Mathf.SmoothStep(0f, 1f, t / 0.35f)), Mathf.Lerp(-0.1f, 0f, t / 0.35f));
                yield return null;
            }
            if (Alive) Lean(0f, 0f);
            Destroy(ring.gameObject);
            Vector3 target = squad.transform.position;
            if (squad.Airborne)
            {
                if (Alive) WorldText.Callout(target + Vector3.up * 3.2f, "DODGED!", UiTheme.Current.green, 0.9f);
            }
            else HitSquad(target, killsPerHit, 0.6f);
        }

        bool standing;

        protected override void Update()
        {
            base.Update();
            Stomp();
            // Reached its stop line: stand (firing pose) instead of running in place.
            if (!standing && Alive && animator && transform.position.z <= stopZ + 0.01f && Art.Assets && Art.Assets.shooterAnimator)
            {
                standing = true;
                animator.runtimeAnimatorController = Art.Assets.shooterAnimator;
            }
        }

        protected override void OnEnrage()
        {
            moveSpeed *= 1.3f;
            if (animator) animator.speed = 0.75f;
        }

        /// <summary>Each footfall on the march kicks up dust and nudges the camera: the giant has weight.</summary>
        void Stomp()
        {
            if (!Alive || standing || transform.position.z <= stopZ + 0.01f || !footL || !footR || !GameManager.I || GameManager.I.WorldSpeed <= 0f) return;
            Step(footL, ref liftedL);
            Step(footR, ref liftedR);
        }

        void Step(Transform foot, ref bool lifted)
        {
            float y = foot.position.y - transform.position.y;
            if (y > 0.55f) lifted = true;
            else if (lifted && y < 0.42f)
            {
                lifted = false;
                Fx.Sparks(new Vector3(foot.position.x, 0.1f, foot.position.z), Dust, 4);
                var gm = GameManager.I;
                if (gm && gm.Cam) gm.Cam.Shake(0.07f);
            }
        }

        /// <summary>Dying: the giant topples forward, frozen mid-step.</summary>
        protected override void AgonyPose(float k)
        {
            if (animator) animator.speed = 0f;
            if (!falling)
            {
                falling = true; // falls from whatever pose it died in (mid-slam, mid-roar)
                fallFrom = lean;
                fallLift = leanLift;
            }
            Lean(Mathf.Lerp(fallFrom, 70f, k * k), Mathf.Lerp(fallLift, 0f, k));
        }
    }
}
