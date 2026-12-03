using System.Collections;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Left lane: a "+1" recruit that joins the squad on contact. Looks: a blue (own squad) arch across the whole corridor over a glowing
    /// pad; bigger bundles are gold (bonus).
    /// </summary>
    public class Pickup : MonoBehaviour, IPrefabParts
    {
        [SerializeField] TMPro.TextMeshPro label;

        int value;
        PlayerSquad squad;
        bool taken;

        public bool IsWired => label;

        public static Pickup Spawn(Transform parent, Vector3 pos, int value, PlayerSquad squad)
        {
            var p = Instantiate(value > 1 ? Art.Assets.pickupBonus : Art.Assets.pickup, parent);
            p.name = "Pickup";
            p.transform.position = pos;
            p.value = value;
            p.squad = squad;
            p.label.text = "+" + value;
            MeshMerge.Under(p.transform);
            return p;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm || squad == null || taken) return;
            Vector3 p = transform.position;
            p.z -= gm.LaneSpeed(p) * Time.deltaTime;
            transform.position = p;

            Vector3 sp = squad.transform.position;
            if (squad.Count > 0 && Mathf.Abs(p.z - sp.z) < squad.Radius * 0.5f + 0.3f &&
                Mathf.Abs(p.x - sp.x) < LevelDirector.SideWidth * 0.5f + squad.Radius * 0.3f) // anywhere under the arch
            {
                taken = true;
                squad.Add(value);
                Fx.Collect(p + Vector3.up * 0.8f);
                Sfx.Pickup();
                StartCoroutine(Collect());
            }
            else if (p.z < sp.z - 6f) Destroy(gameObject);
        }

        /// <summary>Flies into the middle of the squad while shrinking, so the +1 line visibly feeds the crowd.</summary>
        IEnumerator Collect()
        {
            Vector3 s = transform.localScale, from = transform.position;
            const float dur = 0.22f;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = t / dur;
                Vector3 to = squad ? squad.transform.position : from;
                Vector3 p = Vector3.Lerp(from, to, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 0.8f;
                transform.position = p;
                transform.localScale = s * (1f - k * 0.85f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
