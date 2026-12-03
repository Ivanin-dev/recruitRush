using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Shared boss logic: HP bar, batched damage numbers, approach to a stop line, attack timer, death.
    /// The look is a prefab per boss; subclasses set the numbers and implement <see cref="Attack"/>.
    /// </summary>
    /// <remarks>The Target fields shown in the Inspector (hit box) are set by each boss's code.</remarks>
    public abstract class Boss : Target, IPrefabParts
    {
        static readonly Color DamageColor = new(1f, 0.9f, 0.4f);

        public float MaxHp { get; private set; }
        public float Hp { get; private set; }
        public bool Dead => !Alive;
        public event System.Action Died;

        protected PlayerSquad squad;
        protected int killsPerHit;
        protected float interval, stopZ, moveSpeed = 2f, attackRange = 40f, barHeight = 4.2f;
        protected readonly List<Renderer> renderers = new();

        [Header("Boss prefab parts")]
        [Tooltip("Its height above the boss is set by code.")]
        [SerializeField] Transform hpBar;
        [Tooltip("Full width in the prefab; shrinks toward its left end.")]
        [SerializeField] Transform hpFill;
        [SerializeField] TMPro.TextMeshPro hpText;
        [Tooltip("Bar material from half health on (levels with boss rage).")]
        [SerializeField] Material enragedBar;
        [Tooltip("White blink of the death throes.")]
        [SerializeField] Material blink;

        float fireTimer, pendingDamage, popTimer;
        Vector3 fillScale, fillPosition;

        public virtual bool IsWired => hpBar && hpFill && hpText && enragedBar && blink;

        protected static T Create<T>(T prefab, Transform parent, Vector3 pos, float hp, int kills, float interval, float stopZ,
            PlayerSquad squad) where T : Boss
        {
            var b = Instantiate(prefab, parent);
            b.name = typeof(T).Name;
            b.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 180f, 0f));
            b.MaxHp = b.Hp = hp;
            b.killsPerHit = kills;
            b.interval = interval;
            b.stopZ = stopZ;
            b.squad = squad;
            b.Build();
            b.GetComponentsInChildren(b.renderers);
            b.renderers.RemoveAll(r => r.transform.IsChildOf(b.hpBar)); // the bar neither blinks nor moves the blast center
            b.InitHpBar();
            return b;
        }

        /// <summary>Sets the hit box and movement numbers of a freshly spawned boss.</summary>
        protected abstract void Build();
        protected abstract IEnumerator Attack();
        protected virtual void Aim(float dt) { }

        /// <summary>The part that flinches when hit (squashes for a moment); null: no flinch.</summary>
        protected virtual Transform Visual => null;
        /// <summary>Death throes, k from 0 to 1 over the agony: how the wreck moves before the big blast.</summary>
        protected virtual void AgonyPose(float k) { }
        /// <summary>The big blast has gone off: the wreck pops out over the next 0.4 s.</summary>
        protected virtual void OnFinale() { }

        // Hit flinch: a short squash, at most every FlinchGap seconds, so steady fire doesn't turn into a jitter.
        const float FlinchTime = 0.12f, FlinchGap = 0.22f;
        float flinch = -1f, flinchReady;
        Vector3 visualScale;

        void Flinch(float dt)
        {
            var v = Visual;
            if (!v || flinch < 0f) return;
            flinch += dt;
            float k = Mathf.Clamp01(flinch / FlinchTime);
            float squash = Mathf.Sin(k * Mathf.PI) * 0.06f;
            v.localScale = new Vector3(visualScale.x * (1f + squash * 0.5f), visualScale.y * (1f - squash), visualScale.z * (1f + squash * 0.5f));
            if (k >= 1f) flinch = -1f;
        }

        void InitHpBar()
        {
            hpBar.localPosition = new Vector3(0f, barHeight, 0f);
            fillScale = hpFill.localScale;
            fillPosition = hpFill.localPosition;
            UpdateBar();
        }

        void UpdateBar()
        {
            float f = MaxHp > 0f ? Hp / MaxHp : 0f;
            hpFill.localScale = new Vector3(fillScale.x * f, fillScale.y, fillScale.z);
            hpFill.localPosition = fillPosition + Vector3.right * (fillScale.x * 0.5f * (f - 1f));
            hpText.text = Mathf.CeilToInt(Hp).ToString();
        }

        public override void TakeHit(float damage)
        {
            if (!Alive) return;
            Hp = Mathf.Max(0f, Hp - damage);
            pendingDamage += damage;
            UpdateBar();
            if (Visual && Time.time >= flinchReady)
            {
                if (flinch < 0f) visualScale = Visual.localScale;
                flinch = 0f;
                flinchReady = Time.time + FlinchGap;
            }
            if (Random.value < 0.15f)
                Fx.Sparks(transform.position + new Vector3(Random.Range(-halfWidth, halfWidth) * 0.7f, Random.Range(0.8f, hitHeight * 1.5f), -depth),
                    new Color(1f, 0.8f, 0.4f), 3);
            if (Hp <= 0f) Die();
            else if (!Enraged && Hp <= MaxHp * 0.5f && GameManager.I && GameManager.I.Level >= Unlocks.BossRage) Enrage();
        }

        public bool Enraged { get; private set; }

        /// <summary>
        /// Half HP: the boss attacks faster, calls in a pack of reinforcements and its bar turns orange.
        /// Subclasses add their own twist in <see cref="OnEnrage"/>.
        /// </summary>
        void Enrage()
        {
            Enraged = true;
            interval *= 0.65f;
            hpFill.GetComponent<MeshRenderer>().sharedMaterial = enragedBar;
            ExplosionFX.Spawn(transform.position + Vector3.up * 2f, 2.5f, false);
            Sfx.Boom(1.5f);
            Haptics.Heavy();
            var gm = GameManager.I;
            if (gm)
            {
                if (gm.Cam) gm.Cam.Shake(0.35f);
                if (gm.Level == Unlocks.BossRage) gm.UI.ShowBanner("BOSS ENRAGED!", UiTheme.Current.orange);
                if (gm.Director) gm.Director.SpawnAdds(4 + gm.Level / 3);
            }
            OnEnrage();
        }

        protected virtual void OnEnrage() { }

        protected virtual void Update()
        {
            // Damage numbers, batched so the screen shows a readable "-179" instead of a blur.
            popTimer += Time.deltaTime;
            if (pendingDamage >= 1f && popTimer >= 0.3f)
            {
                FloatingText.Spawn(transform, new Vector3(Random.Range(-1.2f, 1.2f), barHeight - 1f, 0f), "-" + Mathf.RoundToInt(pendingDamage), DamageColor);
                pendingDamage = 0f;
                popTimer = 0f;
            }

            if (Alive) Flinch(Time.deltaTime); // also while the world is stopped, so no squash is left frozen
            var gm = GameManager.I;
            if (!Alive || squad == null || !gm || gm.WorldSpeed <= 0f) return;
            float dt = Time.deltaTime;
            Vector3 p = transform.position;
            if (p.z > stopZ) p.z = Mathf.Max(stopZ, p.z - moveSpeed * dt);
            transform.position = p;
            Aim(dt);

            if (p.z - squad.transform.position.z > attackRange || squad.Count <= 0) return;
            if (attacking) return;
            if (restTimer > 0f) { restTimer -= dt; return; }
            fireTimer += dt;
            if (fireTimer < interval) return;
            fireTimer = 0f;
            StartCoroutine(RunAttack());
        }

        /// <summary>Attacks never come back to back: at least <see cref="AttackGap"/> seconds after one ends.</summary>
        const float AttackGap = 1f;
        float restTimer;
        bool attacking;

        IEnumerator RunAttack()
        {
            attacking = true;
            yield return StartCoroutine(Attack());
            attacking = false;
            restTimer = AttackGap;
        }

        /// <summary>Which attack comes next: bosses cycle through their moves instead of spamming one.</summary>
        protected int attackStep;

        static float LaneCenter(float x) =>
            x < -2.95f ? LevelDirector.LeftX : x > 2.95f ? LevelDirector.RightX : LevelDirector.MidX;

        /// <summary>
        /// Gun run down the corridor the squad stands in: a steady red stripe whose bright fill sweeps from the boss to
        /// the squad (the timer), then a rake of tracers. Soldiers still inside the corridor are hit: move to another one.
        /// </summary>
        protected IEnumerator LaneStrafe(Transform muzzle, float warn, int kills)
        {
            var danger = new Color(1f, 0.16f, 0.12f);
            var tracer = new Color(1f, 0.35f, 0.2f);
            float lane = LaneCenter(squad.transform.position.x);
            float laneW = LevelDirector.LaneWidth(lane), half = laneW * 0.5f;
            float z0 = squad.transform.position.z - 3f, z1 = transform.position.z - depth;
            var mark = StrafeMark.Spawn(lane, laneW, z0, z1);
            for (float t = 0f; t < warn && Alive; t += Time.deltaTime)
            {
                mark.Progress(t / warn);
                yield return null;
            }
            Destroy(mark.gameObject);
            if (!Alive) yield break;

            Sfx.Shot(3);
            var gm = GameManager.I;
            const float rake = 0.45f;
            for (float t = 0f; t < rake; t += 0.04f)
            {
                float z = Mathf.Lerp(z1, z0, t / rake);
                Vector3 hit = new Vector3(lane + Random.Range(-half, half) * 0.8f, 0.1f, z);
                if (gm && gm.Tracers) gm.Tracers.Fire(muzzle.position, hit, tracer);
                Fx.Muzzle(muzzle.position, tracer);
                if (Random.value < 0.5f) Fx.Sparks(hit, tracer, 2);
                yield return new WaitForSeconds(0.04f);
            }
            if (!Alive) yield break;
            int hitCount = Mathf.Min(squad.CountInBand(lane - half, lane + half), kills);
            if (hitCount > 0) HitSquad(new Vector3(lane, 0.3f, squad.transform.position.z), hitCount, 0.35f);
        }

        /// <summary>Applies an attack's casualties (if the boss is still alive when it lands).</summary>
        protected void HitSquad(Vector3 at, int kills, float shake)
        {
            ExplosionFX.Spawn(at, 2.4f, true);
            Sfx.Boom(2f);
            Haptics.Heavy();
            var gm = GameManager.I;
            if (gm && gm.Cam) gm.Cam.Shake(shake);
            if (Alive && squad.Count > 0) squad.SetCount(squad.Count - kills, at);
        }

        protected virtual void Die()
        {
            Alive = false;
            if (flinch >= 0f && Visual) Visual.localScale = visualScale; // a flinch cut short leaves no squash behind
            flinch = -1f;
            hpBar.gameObject.SetActive(false);
            StartCoroutine(DeathSequence());
            Died?.Invoke();
        }

        Vector3 BodyCenter()
        {
            var b = new Bounds(transform.position + Vector3.up * hitHeight, Vector3.zero);
            foreach (var r in renderers)
                if (r) b.Encapsulate(r.bounds);
            return b.center;
        }

        /// <summary>
        /// Same finale for every boss: a short agony (shudder, white blinks, small blasts), then one big gold-sparked
        /// explosion and the wreck pops out of existence (swell, spin, shrink) while debris flies.
        /// </summary>
        protected virtual IEnumerator DeathSequence()
        {
            var originals = new Material[renderers.Count];
            for (int i = 0; i < renderers.Count; i++) originals[i] = renderers[i] ? renderers[i].sharedMaterial : null;
            void Blink(bool on)
            {
                for (int i = 0; i < renderers.Count; i++)
                    if (renderers[i]) renderers[i].sharedMaterial = on ? blink : originals[i];
            }

            // 1) Agony.
            Vector3 home = transform.position;
            float size = Mathf.Max(1.5f, halfWidth);
            const float agony = 0.75f;
            int blasts = 0;
            for (float t = 0f; t < agony; t += Time.deltaTime)
            {
                transform.position = home + Random.insideUnitSphere * 0.12f;
                AgonyPose(t / agony);
                Blink(Mathf.Repeat(t * 12f, 1f) < 0.35f);
                if (t > blasts * 0.18f)
                {
                    blasts++;
                    ExplosionFX.Spawn(BodyCenter() + Random.insideUnitSphere * size, 1.4f, false);
                    Fx.Sparks(BodyCenter(), new Color(1f, 0.8f, 0.4f), 6);
                    Sfx.Boom(0.6f);
                }
                yield return null;
            }
            transform.position = home;
            Blink(false);

            // 2) Finale.
            Vector3 c = BodyCenter();
            ExplosionFX.Spawn(c, 4.5f, true);
            ExplosionFX.Spawn(c + Vector3.up * 0.8f, 3f, UiTheme.Current.gold);
            Fx.Sparks(c, UiTheme.Current.gold, 40);
            Sfx.Boom(3f);
            Haptics.Heavy();
            var gm = GameManager.I;
            if (gm && gm.Cam) gm.Cam.Shake(0.8f);
            OnFinale();

            // 3) Pop: swell, then spin and shrink to nothing.
            Vector3 s0 = transform.localScale;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                float k = t / 0.4f;
                float s = k < 0.25f ? Mathf.Lerp(1f, 1.18f, k / 0.25f) : Mathf.Lerp(1.18f, 0f, (k - 0.25f) / 0.75f);
                transform.localScale = s0 * s;
                transform.Rotate(0f, 720f * Time.deltaTime, 0f, Space.World);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
