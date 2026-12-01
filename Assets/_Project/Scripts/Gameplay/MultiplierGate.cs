using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Gold "x2" arch in a side corridor, paired with a growing +N gate in the other one: the player picks a lane.
    /// Not a target (bullets fly through it). Doubling is capped so a huge squad does not snowball out of control.
    /// </summary>
    public class MultiplierGate : MonoBehaviour, IPrefabParts
    {
        public const int MaxGain = 60;

        [Header("Prefab parts")]
        [SerializeField] ArchView arch;
        [SerializeField] TMPro.TextMeshPro label;

        int factor;
        bool divide;
        float halfWidth;
        [System.NonSerialized] public float splitX = float.NaN;
        PlayerSquad squad;
        bool done;

        public bool IsWired => arch && arch.IsWired && label;
        public ArchView Arch => arch;

        /// <param name="divide">Red "/N" gate (march only): divides the squad instead.</param>
        public static MultiplierGate Spawn(Transform parent, Vector3 pos, float width, int factor, PlayerSquad squad, bool divide = false)
        {
            var g = Instantiate(divide ? Art.Assets.divideGate : Art.Assets.multiplierGate, parent);
            g.name = "MultiplierGate";
            g.transform.position = pos;
            g.factor = factor;
            g.divide = divide;
            g.halfWidth = width * 0.5f;
            g.squad = squad;
            g.arch.Fit(width);
            g.label.text = (divide ? "/" : "x") + factor;
            return g;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (squad == null || !gm) return;
            Vector3 p = transform.position;
            p.z -= gm.LaneSpeed(p) * Time.deltaTime;
            transform.position = p;
            // A slow shimmer so the gold arch reads as "bonus" next to the plain green gate.
            arch.Tick(Time.deltaTime, (Mathf.Sin(Time.time * 4f) * 0.5f + 0.5f) * 0.35f);

            Vector3 sp = squad.transform.position;
            if (done)
            {
                if (p.z < sp.z - 8f) Destroy(gameObject);
                return;
            }
            if (arch.Leaving || p.z > sp.z) return; // Leaving here: the other gate of the pair was taken
            done = true;
            if (Mathf.Abs(sp.x - p.x) < halfWidth + squad.Radius * 0.3f && ShootableGate.OnSide(splitX, p.x, sp.x))
            {
                if (divide) gm.ApplyDivide(factor, p);
                else gm.ApplyMultiplier(factor, p);
                arch.Take();
            }
        }
    }
}
