using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Ramp rolling down the road during the gunship fight: run the squad over it to be launched high enough to shoot
    /// the gunship. Readability: a gold/black wedge with an up arrow.
    /// </summary>
    public class JumpRamp : MonoBehaviour, IPrefabParts
    {
        public static readonly System.Collections.Generic.List<JumpRamp> All = new();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>Half of the ramp's catch width; the prefab is modelled to it.</summary>
        const float HalfWidth = 1.8f;

        PlayerSquad squad;
        bool done;

        public bool IsWired => true;

        public static JumpRamp Spawn(Transform parent, float x, float z, PlayerSquad squad)
        {
            var r = Instantiate(Art.Assets.jumpRamp, parent);
            r.name = "JumpRamp";
            r.transform.position = new Vector3(x, 0f, z);
            r.squad = squad;
            return r;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (squad == null || !gm || gm.WorldSpeed <= 0f) return;
            Vector3 p = transform.position;
            p.z -= gm.WorldSpeed * Time.deltaTime;
            transform.position = p;
            Vector3 sp = squad.transform.position;
            if (!done && p.z <= sp.z)
            {
                done = true;
                if (Mathf.Abs(sp.x - p.x) < HalfWidth + squad.Radius * 0.3f) squad.SuperJump();
            }
            if (p.z < sp.z - 8f) Destroy(gameObject);
        }
    }
}
