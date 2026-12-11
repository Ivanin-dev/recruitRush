using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>The player's crowd at the bottom of the screen: steers sideways, auto-fires forward.</summary>
    public class PlayerSquad : MonoBehaviour
    {
        class Unit
        {
            public Transform root;
            public SoldierView view;
            public float phase;
            /// <summary>Still running in from <see cref="SpawnFrom"/> (moves at running speed, not snapped to its slot).</summary>
            public bool runIn;
            /// <summary>Current lift of this soldier (the jump wave gives each rank its own).</summary>
            public float lift;
        }

        /// <summary>When set, newly spawned soldiers start here and run to their slot (lobby squad purchase).</summary>
        public Vector3? SpawnFrom { get; set; }
        const float RunInSpeed = 8.5f;

        public float baseSpacing = 0.42f;
        public int maxVisible = 200;
        public float roadHalfWidth = 4.5f;
        public float range = 34f;

        /// <summary>The commander fires faster and harder than a soldier, so a lone start is playable.</summary>
        public const float CommanderDamageMul = 3f, CommanderRateMul = 2f;
        /// <summary>How far to either side of its line a soldier will engage a target (meters).</summary>
        public const float AimSector = 1.6f;

        public int Count { get; private set; }
        public int Tier { get; private set; }
        public float FireRateMul { get; private set; } = 1f;
        public float DamageMul { get; private set; } = 1f;
        public bool Firing { get; set; }
        public int VisibleCount => units.Count;
        public float TargetX => targetX;
        public event System.Action<int> CountChanged;
        public event System.Action StatsChanged;

        readonly List<Unit> units = new();
        Transform unitsRoot;
        /// <summary>Parent of the soldier models (a sibling of the squad, so the crowd isn't dragged by its transform).</summary>
        public Transform UnitsRoot => unitsRoot;
        Tracers tracers;
        float targetX, shotAcc, commanderAcc;

        float Spacing => Formation.Spacing(units.Count, baseSpacing);
        public float Radius => Formation.Radius(units.Count, Spacing);

        public void Init(int count, Tracers tracerPool)
        {
            tracers = tracerPool;
            unitsRoot = new GameObject("PlayerUnits").transform;
            unitsRoot.SetParent(transform.parent, false);

            SetCount(count, transform.position);
        }

        // ---- Jumping: tap to hop (clears barriers, shockwaves, mines, wire; reaches drones). Ramps launch a super jump
        // high enough to shoot the gunship.
        public const float JumpDuration = 0.75f, JumpPeak = 1.9f, SuperDuration = 1.8f, SuperPeak = 5f;
        float jumpT = -1f, jumpDur, jumpPeak;
        /// <summary>
        /// Seconds the wave takes to run from the front rank to the rear rank. It matches the time the road's beams
        /// need to sweep the formation's depth, so a beam meets every rank while that rank is already in the air:
        /// the window to tap stays the same for a small squad and a big one.
        /// </summary>
        float waveLen;

        /// <summary>Lift of the squad's middle (used for targeting and the badge).</summary>
        public float JumpHeight { get; private set; }
        /// <summary>High enough to clear ground hazards.</summary>
        public bool Airborne => JumpHeight > 0.5f;
        /// <summary>From take-off until the rear rank has landed; another jump is ignored meanwhile.</summary>
        public bool Jumping => jumpT >= 0f;

        /// <summary>
        /// The jump rolls through the squad as a wave: the front rank leaves the ground first, the rear rank last.
        /// <paramref name="frontness"/> is 0 for the front rank and 1 for the rear.
        /// </summary>
        float LiftFor(float frontness)
        {
            if (jumpT < 0f) return 0f;
            float k = (jumpT - frontness * waveLen) / jumpDur;
            return k <= 0f || k >= 1f ? 0f : Mathf.Sin(k * Mathf.PI) * jumpPeak;
        }

        /// <summary>True if a soldier still on the ground stands in the beam's sweep from z = <paramref name="zLow"/> to <paramref name="zHigh"/>.</summary>
        public bool GroundedBetween(float zLow, float zHigh)
        {
            foreach (var u in units)
            {
                if (u.lift >= 0.5f || !u.root) continue;
                float z = u.root.position.z;
                if (z >= zLow && z <= zHigh) return true;
            }
            return false;
        }

        public void Jump()
        {
            if (jumpT >= 0f || Count <= 0) return;
            StartJump(JumpDuration, JumpPeak);
        }

        public void SuperJump()
        {
            if (Count <= 0) return;
            StartJump(SuperDuration, SuperPeak);
            Fx.Sparks(transform.position + Vector3.up * 0.3f, UiTheme.Current.gold, 16);
        }

        void StartJump(float dur, float peak)
        {
            jumpT = 0f;
            jumpDur = dur;
            jumpPeak = peak;
            // Beam speed: the road's scroll speed (the beams come down it at that speed).
            float beamSpeed = Mathf.Max(1f, GameManager.I ? GameManager.I.WorldSpeed : 9f);
            waveLen = Mathf.Max(0.1f, 2f * Radius / beamSpeed);
            Sfx.Pickup();
            Haptics.Light();
        }

        void TickJump(float dt)
        {
            if (jumpT < 0f) return;
            jumpT += dt;
            if (jumpT >= jumpDur + waveLen) // the rear rank has landed too
            {
                jumpT = -1f;
                JumpHeight = 0f;
                Fx.Sparks(transform.position + Vector3.up * 0.1f, new Color(0.85f, 0.8f, 0.7f), 6); // landing dust
                return;
            }
            JumpHeight = LiftFor(0.5f);
        }

        public void Steer(float dx) => targetX += dx;
        public void SetTargetX(float x) => targetX = x;
        public void Add(int n) => SetCount(Count + n, transform.position);

        public void SetCount(int n, Vector3 hitFrom)
        {
            n = Mathf.Max(0, n);
            Count = n;
            int want = Mathf.Min(n, maxVisible);
            while (units.Count < want) SpawnUnit();
            while (units.Count > want) KillUnit(units.Count - 1, hitFrom);
            ApplyQuality();
            CountChanged?.Invoke(n);
        }

        int appliedCount = -1, appliedLevel = -1;

        void OnEnable() => Quality.Changed += ApplyQuality;

        void OnDisable() => Quality.Changed -= ApplyQuality;

        /// <summary>
        /// Only the outer ranks of the crowd cast a shadow (<see cref="Quality.SquadShadowCasters"/> of them: the inner
        /// soldiers' shadows fall on their neighbours) and only the outer ranks animate (<see cref="Quality.SquadAnimated"/>).
        /// The soldiers are laid out in a spiral, so the last in the list stand on the rim; the commander (the first)
        /// always casts and animates.
        /// </summary>
        void ApplyQuality()
        {
            // SetCount runs often, mostly with the same visible units: only a new head count or level changes anything.
            if (units.Count == appliedCount && Quality.Level == appliedLevel) return;
            appliedCount = units.Count;
            appliedLevel = Quality.Level;
            int firstCaster = Mathf.Max(1, units.Count - Quality.SquadShadowCasters);
            int firstAnimated = Mathf.Max(1, units.Count - Quality.SquadAnimated);
            for (int i = 0; i < units.Count; i++)
            {
                var view = units[i].view;
                if (!view) continue;
                view.CastShadows(i == 0 || i >= firstCaster);
                view.Animate(i == 0 || i >= firstAnimated);
            }
        }

        /// <summary>
        /// How many soldiers stand inside an area (by the visible units, scaled up to the real head count when the
        /// crowd is bigger than what is drawn). Area hazards use it so damage matches what the player sees.
        /// </summary>
        public int CountInside(System.Func<Vector3, bool> inside)
        {
            if (units.Count == 0) return 0;
            int n = 0;
            foreach (var u in units)
                if (u.root && inside(u.root.position)) n++;
            return Mathf.RoundToInt(n * (Count / (float)units.Count));
        }

        public int CountNear(Vector3 center, float radius)
        {
            float r2 = (radius + 0.15f) * (radius + 0.15f);
            return CountInside(p => { float dx = p.x - center.x, dz = p.z - center.z; return dx * dx + dz * dz < r2; });
        }

        public int CountInBand(float minX, float maxX) => CountInside(p => p.x > minX - 0.15f && p.x < maxX + 0.15f);

        /// <summary>Total damage per second the squad puts out (soldiers + commander), used to size enemy waves.</summary>
        public float Dps
        {
            get
            {
                if (Count <= 0) return 0f;
                float perBullet = Weapons.Damage[Tier] * DamageMul;
                float soldiers = Mathf.Max(0, Count - 1) * Weapons.FireRate * FireRateMul * perBullet;
                float commander = Weapons.FireRate * CommanderRateMul * FireRateMul * perBullet * CommanderDamageMul;
                return soldiers + commander;
            }
        }

        /// <summary>Permanent (meta) multipliers, applied before the run starts.</summary>
        public void SetBaseMultipliers(float damage, float fireRate)
        {
            DamageMul = damage;
            FireRateMul = fireRate;
            StatsChanged?.Invoke();
        }

        public void AddDamage(float amount)
        {
            DamageMul += amount;
            StatsChanged?.Invoke();
        }

        public void AddFireRate(float amount)
        {
            FireRateMul += amount;
            StatsChanged?.Invoke();
        }

        public void Upgrade(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Weapon:
                    if (Tier < Weapons.MaxTier)
                    {
                        Tier++;
                        foreach (var u in units) Pop.Play(u.root, 0.7f);
                    }
                    else FireRateMul += Upgrades.FireRateStep;
                    break;
                case UpgradeType.FireRate: FireRateMul += Upgrades.FireRateStep; break;
                case UpgradeType.Damage: DamageMul += Upgrades.DamageStep; break;
            }
            StatsChanged?.Invoke();
        }

        void SpawnUnit()
        {
            // Unit 0 is the commander (its own prefab: bigger, with a marker), always the last to fall.
            bool commander = units.Count == 0;
            // The squad holds its ground and fires; only the world's contents come at it.
            var root = SoldierView.Spawn(commander ? Art.Assets.commanderUnit : Art.Assets.soldierUnit, unitsRoot);
            bool runIn = SpawnFrom.HasValue;
            root.position = runIn
                ? SpawnFrom.Value + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1f, 1f))
                : transform.position + Formation.Slot(units.Count, Spacing) * 0.3f;
            var u = new Unit { root = root, view = root.GetComponent<SoldierView>(), phase = Random.value * 10f, runIn = runIn };
            units.Add(u);
            Pop.Play(root, 0f);
        }

        void KillUnit(int index, Vector3 hitFrom)
        {
            var u = units[index];
            units.RemoveAt(index);
            u.root.SetParent(null, true);
            DeathFly.Launch(u.root, u.root.position - hitFrom);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 p = transform.position;
            TickJump(dt);
            float limit = Mathf.Max(0f, roadHalfWidth - Radius);
            targetX = Mathf.Clamp(targetX, -limit, limit);
            p.x = Mathf.Lerp(p.x, targetX, 1f - Mathf.Exp(-14f * dt));
            transform.position = p;

            float follow = 1f - Mathf.Exp(-12f * dt);
            float time = Time.time;
            float spacing = Spacing;
            float depth = Radius;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                Vector3 slot = Formation.Slot(i, spacing);
                Vector3 target = p + slot;
                // Front rank (largest +z, toward the enemies) = 0, rear rank = 1.
                float lift = LiftFor(Mathf.Clamp01(Mathf.InverseLerp(depth, -depth, slot.z)));
                u.lift = lift;
                Vector3 cur = u.root.position;
                cur.y = 0f;
                Vector3 np;
                float bob;
                if (u.runIn)
                {
                    np = Vector3.MoveTowards(cur, target, RunInSpeed * dt);
                    bob = Mathf.Abs(Mathf.Sin(time * 14f + u.phase)) * 0.12f; // running hop
                    if ((np - target).sqrMagnitude < 0.04f) u.runIn = false;
                }
                else
                {
                    np = Vector3.Lerp(cur, target, follow);
                    bob = 0f; // stands and fires
                }
                u.root.SetPositionAndRotation(new Vector3(np.x, bob + lift, np.z), Quaternion.identity);
            }

            if (Firing) Shoot(dt);
        }

        void Shoot(float dt)
        {
            if (units.Count == 0 || tracers == null) return;
            Color color = Weapons.TracerColor[Tier];
            Vector3 muzzleLocal = Weapons.GunPos[Tier] + new Vector3(0f, 0f, Weapons.GunScale[Tier].z * 0.5f);
            float baseDamage = Weapons.Damage[Tier] * DamageMul;

            // Commander's own stream.
            commanderAcc += Weapons.FireRate * CommanderRateMul * FireRateMul * dt;
            while (commanderAcc >= 1f)
            {
                commanderAcc -= 1f;
                FireOne(units[0].root.TransformPoint(muzzleLocal), baseDamage * CommanderDamageMul, color, true, true);
            }

            // Rank and file (the commander is not counted twice).
            int soldiers = units.Count - 1;
            if (soldiers <= 0) return;
            shotAcc += soldiers * Weapons.FireRate * FireRateMul * dt;
            int shots = Mathf.FloorToInt(shotAcc);
            shotAcc -= shots;
            shots = Mathf.Min(shots, 40);
            if (shots > 0) Sfx.Shot(Tier);

            // Soldiers beyond the visible cap still contribute damage.
            float damage = baseDamage * ((Count - 1) / (float)soldiers);
            for (int s = 0; s < shots; s++)
            {
                var u = units[Random.Range(1, units.Count)];
                FireOne(u.root.TransformPoint(muzzleLocal), damage, color, s < 12);
            }
        }

        void FireOne(Vector3 muzzle, float damage, Color color, bool flash, bool heavy = false)
        {
            if (flash) Fx.Muzzle(muzzle, color);
            var target = Target.FindInSector(muzzle.x, muzzle.z, range, AimSector, JumpHeight);
            Vector3 end;
            if (target)
            {
                // Aim at the nearest point of the target's body, so diagonal tracers visibly connect.
                float tx = Mathf.Clamp(muzzle.x, target.transform.position.x - target.halfWidth, target.transform.position.x + target.halfWidth);
                end = new Vector3(tx, target.hitHeight, target.FrontZ);
                target.TakeHit(damage);
                WorldText.Damage(target, damage, heavy);
            }
            else end = muzzle + Vector3.forward * range;
            tracers.Fire(muzzle, end, color);
        }
    }
}
