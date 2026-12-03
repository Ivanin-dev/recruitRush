using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Low hazard beam across the whole road: tap to jump when it reaches the squad, or lose a chunk of the squad.
    /// Readability: the only orange/black striped object on the road, with a JUMP plate in the middle.
    /// </summary>
    public class JumpBarrier : MonoBehaviour, IPrefabParts
    {
        public static readonly List<JumpBarrier> All = new();

        [Tooltip("Colour of the sparks when the squad runs into the beam.")]
        [SerializeField] Color sparkColor = new(1f, 0.55f, 0.08f);

        PlayerSquad squad;
        bool done;

        public bool IsWired => true;

        /// <summary>The prefab spans the whole road (WorldBuilder.HalfWidth * 2).</summary>
        public static JumpBarrier Spawn(Transform parent, float z, PlayerSquad squad)
        {
            var b = Instantiate(Art.Assets.jumpBarrier, parent);
            b.name = "JumpBarrier";
            b.transform.position = new Vector3(0f, 0f, z);
            b.squad = squad;
            return b;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public float DistanceAhead => squad ? transform.position.z - squad.transform.position.z : 999f;

        void Update()
        {
            var gm = GameManager.I;
            if (squad == null || !gm || gm.WorldSpeed <= 0f) return;
            Vector3 p = transform.position;
            float prevZ = p.z;
            p.z -= gm.WorldSpeed * Time.deltaTime;
            transform.position = p;
            Vector3 sp = squad.transform.position;
            if (!done && squad.Count > 0)
            {
                // The beam sweeps the formation from its front rank back: any soldier still on the ground in its path is hit.
                if (squad.GroundedBetween(p.z, prevZ))
                {
                    done = true;
                    // A flat 30 plus a fifth of the squad: it hurts a small squad and a big one alike.
                    int kills = Mathf.Min(squad.Count, 30 + Mathf.CeilToInt(squad.Count * 0.2f));
                    squad.SetCount(squad.Count - kills, new Vector3(sp.x, 0.4f, p.z));
                    Fx.Sparks(new Vector3(sp.x, 0.5f, p.z), sparkColor, 12);
                    Sfx.Boom(0.7f);
                    Haptics.Medium();
                    gm.UI.OnGate(squad, -kills);
                }
                else if (p.z <= sp.z - squad.Radius - 0.25f) // swept past the rear rank without touching anyone
                {
                    done = true;
                    WorldText.Callout(sp + Vector3.up * 3.2f, "NICE!", UiTheme.Current.green, 0.9f);
                }
            }
            if (p.z < sp.z - 8f) Destroy(gameObject);
        }
    }
}
