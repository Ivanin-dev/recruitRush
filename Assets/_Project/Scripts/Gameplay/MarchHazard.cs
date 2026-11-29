using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// March hazard across part of the road: a barbed-wire fence (cuts down every soldier who runs through it)
    /// or a minefield (each mine blows up under whoever steps near it). Both are avoidable by steering.
    /// Readability: dark posts + wire with red/white warning boards; mines blink red.
    /// </summary>
    public class MarchHazard : MonoBehaviour, IPrefabParts
    {
        public enum Kind { Wire, Mines }

        [SerializeField] Kind kind;

        [Header("Barbed wire: one of each, copied along the width")]
        [Tooltip("Horizontal wires, stretched to the width.")]
        [SerializeField] Transform[] rails;
        [SerializeField] Transform postTemplate, coilTemplate, boardTemplate, stripeTemplate;

        [Header("Minefield")]
        [Tooltip("One mine with its blinking light as a child named Light.")]
        [SerializeField] Transform mineTemplate;
        [Tooltip("Faint patch under the field, stretched to the width.")]
        [SerializeField] Transform zone;

        float x0, x1;
        bool done;
        PlayerSquad squad;
        readonly List<Transform> mines = new();
        readonly List<GameObject> lights = new();

        public bool IsWired => kind == Kind.Wire
            ? PrefabParts.All(rails) && postTemplate && coilTemplate && boardTemplate && stripeTemplate
            : mineTemplate && mineTemplate.Find("Light") && zone;

        public static MarchHazard Spawn(Transform parent, Kind kind, float x0, float x1, float z, PlayerSquad squad)
        {
            var h = Instantiate(kind == Kind.Wire ? Art.Assets.barbedWire : Art.Assets.mineField, parent);
            h.name = kind == Kind.Wire ? "BarbedWire" : "MineField";
            h.transform.position = new Vector3((x0 + x1) * 0.5f, 0f, z);
            h.x0 = x0;
            h.x1 = x1;
            h.squad = squad;
            float w = x1 - x0, half = w * 0.5f;
            if (kind == Kind.Wire) h.LayOutWire(w, half);
            else h.LayOutMines(w, half);
            return h;
        }

        void LayOutWire(float w, float half)
        {
            int posts = Mathf.Max(2, Mathf.RoundToInt(w / 1.6f) + 1);
            for (int i = posts - 1; i >= 0; i--) Place(postTemplate, i, -half + i * w / (posts - 1));
            foreach (var rail in rails) rail.localScale = new Vector3(w, rail.localScale.y, rail.localScale.z);
            // Crossed coils between posts.
            var coils = new List<float>();
            for (float x = -half + 0.4f; x < half; x += 0.8f) coils.Add(x);
            for (int i = coils.Count - 1; i >= 0; i--) Place(coilTemplate, i, coils[i]);
            if (coils.Count == 0) coilTemplate.gameObject.SetActive(false);
            // Two warning boards.
            for (int i = 1; i >= 0; i--)
            {
                float x = (i - 0.5f) * half;
                Place(boardTemplate, i, x);
                Place(stripeTemplate, i, x);
            }
        }

        /// <summary>
        /// Puts piece <paramref name="n"/> at <paramref name="x"/>: piece 0 is the template itself, the rest are
        /// copies. Callers place piece 0 last, so every copy is made from the untouched template.
        /// </summary>
        void Place(Transform template, int n, float x)
        {
            var t = n == 0 ? template : Instantiate(template, transform);
            t.name = template.name;
            Vector3 p = template.localPosition;
            t.localPosition = new Vector3(x, p.y, p.z);
        }

        void LayOutMines(float w, float half)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(w * 0.9f));
            for (int i = 0; i < n; i++)
            {
                float x = Random.Range(-half + 0.4f, half - 0.4f), z = Random.Range(-1.6f, 1.6f);
                // Copies are made from the template before it is moved as the last mine.
                var m = i < n - 1 ? Instantiate(mineTemplate, transform) : mineTemplate;
                m.name = mineTemplate.name;
                m.localPosition = new Vector3(x, m.localPosition.y, z);
                mines.Add(m);
                lights.Add(m.Find("Light").gameObject);
            }
            zone.localScale = new Vector3(w, zone.localScale.y, zone.localScale.z);
        }

        static bool EnemyOn(Vector3 m)
        {
            foreach (var t in Target.All)
            {
                if (!t.Alive || t.airHeight > 0f || !(t is Enemy || t is EnemyCrowd)) continue;
                Vector3 e = t.transform.position;
                if (Mathf.Abs(e.x - m.x) < t.halfWidth + 0.45f && Mathf.Abs(e.z - m.z) < t.depth + 0.45f) return true;
            }
            return false;
        }

        /// <summary>A mine set off by enemies: kills soldiers around it, shaves a big chunk off a crowd.</summary>
        static void EnemyBlast(Vector3 m, GameManager gm)
        {
            ExplosionFX.Spawn(m + Vector3.up * 0.3f, 1.8f, true);
            Sfx.Boom(1f);
            if (gm.Cam) gm.Cam.Shake(0.12f);
            foreach (var t in Target.All.ToArray())
            {
                if (!t.Alive || !(t is Enemy || t is EnemyCrowd)) continue;
                Vector3 e = t.transform.position;
                if (Mathf.Abs(e.x - m.x) < t.halfWidth + 1.6f && Mathf.Abs(e.z - m.z) < t.depth + 1.6f) t.TakeHit(9999f);
            }
        }

        void Update()
        {
            var gm = GameManager.I;
            if (squad == null || !gm || gm.WorldSpeed <= 0f) return;
            Vector3 p = transform.position;
            p.z -= gm.WorldSpeed * Time.deltaTime;
            transform.position = p;
            Vector3 sp = squad.transform.position;

            if (kind == Kind.Mines)
            {
                for (int i = 0; i < lights.Count; i++)
                    if (lights[i]) lights[i].SetActive(Mathf.Repeat(Time.time * 3f + i * 0.37f, 1f) < 0.5f);
                for (int i = mines.Count - 1; i >= 0; i--)
                {
                    var m = mines[i];
                    if (!m) { mines.RemoveAt(i); continue; }
                    // Enemies overtaking the field step on mines too: lure a crowd across it.
                    if (EnemyOn(m.position))
                    {
                        mines.RemoveAt(i);
                        EnemyBlast(m.position, gm);
                        Destroy(m.gameObject);
                        continue;
                    }
                    if (m.position.z > sp.z) continue;
                    mines.RemoveAt(i);
                    int hit = squad.Count > 0 && !squad.Airborne ? squad.CountNear(m.position, 1.1f) : 0; // jumping clears mines
                    if (hit > 0)
                    {
                        int kills = Mathf.Min(hit, 3);
                        ExplosionFX.Spawn(m.position + Vector3.up * 0.3f, 1.5f, true);
                        Sfx.Boom(0.9f);
                        Haptics.Medium();
                        if (gm.Cam) gm.Cam.Shake(0.15f);
                        if (kills > 0) squad.SetCount(squad.Count - kills, m.position);
                    }
                    Destroy(m.gameObject);
                }
                if (mines.Count == 0 && p.z < sp.z - 3f) Destroy(gameObject);
                return;
            }

            if (!done && p.z <= sp.z)
            {
                done = true;
                if (squad.Count > 0 && !squad.Airborne) // jumping clears the wire
                {
                    // Everyone inside the fence's span gets cut; capped so one fence never wipes a big squad.
                    int hit = squad.CountInBand(x0 + 0.2f, x1 - 0.2f);
                    int kills = Mathf.Min(hit, Mathf.Max(2, Mathf.CeilToInt(squad.Count * 0.4f)));
                    if (kills > 0)
                    {
                        squad.SetCount(squad.Count - kills, new Vector3(Mathf.Clamp(sp.x, x0, x1), 0.5f, p.z));
                        Fx.Sparks(new Vector3(Mathf.Clamp(sp.x, x0, x1), 0.6f, p.z), new Color(1f, 0.4f, 0.3f), 10);
                        Sfx.SoldierLost();
                        gm.UI.OnGate(squad, -kills);
                    }
                }
            }
            if (p.z < sp.z - 6f) Destroy(gameObject);
        }
    }
}
