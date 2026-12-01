using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Gate rolling down a side corridor. Every bullet raises its value (-5 → +1 → +20...).
    /// When it reaches the squad's line, a squad standing under it gains (or loses) that many soldiers.
    /// Looks: a bright rounded arch. Minus = red with a pulsing contour ("shoot me up"), plus = green; flipping to
    /// plus flashes the contour and pops the arch.
    /// </summary>
    public class ShootableGate : Target, IPrefabParts
    {
        /// <summary>Materials of one state (minus / plus): the arch and the value plate.</summary>
        [System.Serializable]
        public class State
        {
            public ArchView.Skin arch;
            public Material plateFace, plateLip;
            public bool IsWired => arch != null && arch.IsWired && plateFace && plateLip;
        }

        [Header("Prefab parts")]
        [SerializeField] ArchView arch;
        [SerializeField] TMPro.TextMeshPro label;
        [SerializeField] MeshRenderer[] plateFaceParts, plateLipParts;
        [SerializeField] State plus, minus;

        float value, growthStep, cap;
        PlayerSquad squad;
        float punch, hitGlow;
        bool done;

        public int Value => Mathf.FloorToInt(value);
        public ArchView Arch => arch;
        public bool IsWired => arch && arch.IsWired && label && PrefabParts.All(plateFaceParts) && PrefabParts.All(plateLipParts) && plus != null && plus.IsWired && minus != null && minus.IsWired;

        /// <summary>Set for a march gate pair: the gate only counts for a squad on its own side of this X.</summary>
        [System.NonSerialized] public float splitX = float.NaN;

        // Exactly on the split counts for the left gate, so standing on the seam never dodges both.
        public static bool OnSide(float splitX, float gateX, float squadX) => float.IsNaN(splitX) || (squadX <= splitX) == (gateX < splitX);

        public static ShootableGate Spawn(Transform parent, Vector3 pos, float width, float startValue, float growthStep, float cap, PlayerSquad squad)
        {
            var g = Instantiate(Art.Assets.shootableGate, parent);
            g.name = "ShootableGate";
            g.transform.position = pos;
            g.value = startValue;
            g.growthStep = growthStep;
            g.cap = cap;
            g.squad = squad;
            g.halfWidth = width * 0.5f;
            g.depth = 0.1f;
            g.hitHeight = 1.3f;
            g.airHeight = 0f;

            g.arch.Fit(width);
            // The starting state is put on without the flash and pop of a change.
            g.Apply(startValue >= 0 ? ArchStatus.Positive : ArchStatus.Negative, false);
            g.Refresh();
            return g;
        }

        void Apply(ArchStatus status, bool flash)
        {
            var state = status == ArchStatus.Positive ? plus : minus;
            arch.SetStatus(status, state.arch, flash);
            foreach (var r in plateFaceParts) r.sharedMaterial = state.plateFace;
            foreach (var r in plateLipParts) r.sharedMaterial = state.plateLip;
        }

        void Refresh()
        {
            int v = Value;
            label.text = v >= 0 ? "+" + v : v.ToString();
            var status = v >= 0 ? ArchStatus.Positive : ArchStatus.Negative;
            if (status != arch.Status)
            {
                Apply(status, true);
                if (status == ArchStatus.Positive) punch = 2f; // turned good: bigger pop
            }
        }

        public override void TakeHit(float damage)
        {
            if (done || arch.Leaving) return;
            int before = Value;
            value = Mathf.Min(cap, value + damage / growthStep);
            punch = Mathf.Max(punch, 1f);
            hitGlow = 0.35f;
            if (Value != before) Refresh();
        }

        void Update()
        {
            var gm = GameManager.I;
            if (squad == null || !gm) return;
            Vector3 p = transform.position;
            p.z -= gm.LaneSpeed(p) * Time.deltaTime;
            transform.position = p;
            if (punch > 0f)
            {
                punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 6f);
                float s = 1f + Mathf.Min(punch, 2f) * 0.03f;
                arch.Punch(s);
            }
            hitGlow = Mathf.MoveTowards(hitGlow, 0f, Time.deltaTime * 4f);
            arch.Tick(Time.deltaTime, hitGlow);

            Vector3 sp = squad.transform.position;
            if (done)
            {
                if (p.z < sp.z - 8f) Destroy(gameObject); // a missed gate rolls on past the squad before vanishing
                return;
            }
            if (arch.Leaving) // the other gate of the pair was taken
            {
                Alive = false;
                return;
            }
            if (p.z > sp.z) return;
            done = true;
            Alive = false;
            if (Mathf.Abs(sp.x - p.x) < halfWidth + squad.Radius * 0.3f && OnSide(splitX, p.x, sp.x))
            {
                gm.ApplyGate(Value, p);
                arch.Take();
            }
        }
    }
}
