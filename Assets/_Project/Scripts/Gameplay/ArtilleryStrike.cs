using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// A telegraphed blast on the road (artillery round or grenade). A danger circle rides the conveyor toward the
    /// squad's line; its inner disc fills up as a timer and the rim blinks in the last moments. The round lands right
    /// when the circle reaches the line: soldiers standing in the circle are lost (capped, and never the commander
    /// alone); enemies caught in it die too.
    /// Readability: artillery = big RED circle with a cross-hair, the shell drops from the sky;
    ///              grenade   = small ORANGE circle without cross-hair, the grenade arcs from the thrower;
    ///              helicopter fire uses a long lane stripe instead.
    /// </summary>
    public class ArtilleryStrike : MonoBehaviour, IPrefabParts
    {
        const float ArtilleryRadius = 2.1f, GrenadeRadius = 1.3f;
        const float ShellDrop = 0.4f;

        [Header("Prefab parts (circle sizes are set from the strike radius)")]
        [Tooltip("Blinks just before the impact.")]
        [SerializeField] Transform rim;
        [SerializeField] Transform disc;
        [Tooltip("Inner disc that fills up as a timer.")]
        [SerializeField] Transform fill;
        [Tooltip("Cross-hair bars, artillery only.")]
        [SerializeField] Transform barX, barZ;
        [Tooltip("The falling or thrown round (inactive in the prefab).")]
        [SerializeField] Transform shell;
        [Tooltip("Colour of the impact sparks.")]
        [SerializeField] Color sparkColor = Color.white;

        PlayerSquad squad;
        float time, telegraph, radius, killShare;
        int killCap;
        bool grenade;
        Vector3 throwFrom;

        public bool IsWired => rim && disc && fill && shell;

        /// <summary>Artillery round landing at <paramref name="x"/> on the squad's line after <paramref name="telegraph"/> s.</summary>
        public static ArtilleryStrike Spawn(Transform parent, float x, PlayerSquad squad, float telegraph = 1.9f)
        {
            var a = Create(Art.Assets.strikeArtillery, "ArtilleryStrike", parent, x, squad, telegraph, ArtilleryRadius);
            a.killShare = 0.35f;
            a.killCap = int.MaxValue;
            return a;
        }

        /// <summary>Grenade thrown from <paramref name="from"/>: smaller, orange, fewer casualties.</summary>
        public static ArtilleryStrike SpawnGrenade(Transform parent, Vector3 from, float x, PlayerSquad squad)
        {
            var gm = GameManager.I;
            int cap = 3 + (gm && gm.Config != null ? gm.Config.level / 4 : 0);
            return SpawnShell(Art.Assets.strikeGrenade, parent, from, x, squad, GrenadeRadius, 1.25f, cap);
        }

        /// <summary>
        /// A round lobbed from <paramref name="from"/> onto a telegraphed circle (no cross-hair): grenades, tank shells,
        /// gunship rockets, boulders. The prefab sets the colours and the round. Step out of the circle before it lands.
        /// </summary>
        public static ArtilleryStrike SpawnShell(ArtilleryStrike prefab, Transform parent, Vector3 from, float x, PlayerSquad squad,
            float radius, float telegraph, int killCap)
        {
            var a = Create(prefab, "GrenadeStrike", parent, x, squad, telegraph, radius);
            a.grenade = true;
            a.throwFrom = from;
            a.killShare = 0.3f;
            a.killCap = killCap;
            // The thrown round flies on its own, outside the moving circle.
            a.shell.SetParent(null, true);
            a.shell.position = from;
            a.shell.gameObject.SetActive(true);
            return a;
        }

        static ArtilleryStrike Create(ArtilleryStrike prefab, string name, Transform parent, float x, PlayerSquad squad, float telegraph, float radius)
        {
            var gm = GameManager.I;
            float speed = gm ? Mathf.Max(1f, gm.WorldSpeed) : 6f;
            float limit = WorldBuilder.HalfWidth - radius * 0.6f;
            var a = Instantiate(prefab, parent);
            a.name = name;
            // Spawn ahead so the conveyor brings the circle onto the squad's line exactly at impact.
            a.transform.position = new Vector3(Mathf.Clamp(x, -limit, limit), 0f, squad.transform.position.z + speed * telegraph);
            a.squad = squad;
            a.telegraph = telegraph;
            a.radius = radius;

            float d = radius * 2f;
            Resize(a.rim, d + 0.3f, d + 0.3f);
            Resize(a.disc, d, d);
            if (a.barX) Resize(a.barX, d * 0.9f, a.barX.localScale.z);
            if (a.barZ) Resize(a.barZ, a.barZ.localScale.x, d * 0.9f);
            return a;
        }

        static void Resize(Transform t, float x, float z) => t.localScale = new Vector3(x, t.localScale.y, z);

        void OnDestroy()
        {
            if (grenade && shell) Destroy(shell.gameObject); // the thrown grenade lives outside the circle
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm || squad == null) return;
            if (gm.Current != GameManager.State.Playing) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            time += dt;
            Vector3 p = transform.position;
            p.z -= gm.WorldSpeed * dt;
            transform.position = p;

            float k = Mathf.Clamp01(time / telegraph);
            float s = radius * 2f * k;
            Resize(fill, s, s);
            if (telegraph - time < 0.5f) rim.gameObject.SetActive(Mathf.Repeat(time * 10f, 1f) < 0.6f);

            if (grenade)
            {
                // Lob from the thrower onto the moving circle.
                Vector3 g = Vector3.Lerp(throwFrom, p + Vector3.up * 0.15f, k);
                g.y += Mathf.Sin(k * Mathf.PI) * 4f;
                shell.position = g;
                shell.Rotate(600f * dt, 0f, 0f, Space.Self);
            }
            else if (time >= telegraph - ShellDrop)
            {
                shell.gameObject.SetActive(true);
                float f = Mathf.Clamp01((telegraph - time) / ShellDrop);
                shell.localPosition = new Vector3(0f, 0.3f + f * 14f, 0f);
            }
            if (time >= telegraph) Impact(gm, p);
        }

        void Impact(GameManager gm, Vector3 p)
        {
            ExplosionFX.Spawn(p + Vector3.up * 0.4f, grenade ? 1.8f : 2.8f, true);
            Fx.Sparks(p + Vector3.up * 0.3f, sparkColor, grenade ? 8 : 12);
            Sfx.Boom(grenade ? 1f : 1.6f);
            Haptics.Medium();
            if (gm.Cam) gm.Cam.Shake(grenade ? 0.18f : 0.3f);

            foreach (var t in Target.All.ToArray())
                if (t is Enemy && t.Alive && (t.transform.position - p).sqrMagnitude < radius * radius)
                    t.TakeHit(9999f);

            if (squad.Count > 0)
            {
                int hit = squad.CountNear(p, radius);
                // Cap: a direct hit hurts but never wipes a big squad, and the commander alone always survives.
                int cap = Mathf.Min(killCap, Mathf.Max(2, Mathf.CeilToInt(squad.Count * killShare)));
                int kills = Mathf.Min(hit, cap);
                if (kills > 0) squad.SetCount(squad.Count - kills, p);
            }
            Destroy(gameObject);
        }
    }
}
