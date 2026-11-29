using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// March phase: a cluster of friendly recruits waiting on the road ("+N" on a blue plate). Run into them to add
    /// them to the squad. Drawn in the squad's own colors so "ours" reads instantly.
    /// </summary>
    public class RecruitGroup : MonoBehaviour, IPrefabParts
    {
        [Header("Prefab parts")]
        [Tooltip("Glowing disc under the group; scaled to the size of the formation.")]
        [SerializeField] Transform pad;
        [SerializeField] TagPlate valueTag;

        int value;
        float radius;
        bool taken;
        PlayerSquad squad;

        public bool IsWired => pad && valueTag && valueTag.IsWired;

        public static RecruitGroup Spawn(Transform parent, Vector3 pos, int value, PlayerSquad squad)
        {
            var g = Instantiate(Art.Assets.recruitGroup, parent);
            g.name = "Recruits";
            g.transform.position = pos;
            g.value = value;
            g.squad = squad;
            int visible = Mathf.Clamp(value, 1, 12);
            for (int i = 0; i < visible; i++)
            {
                Transform u;
                if (UnitFactory.HasModels) u = UnitFactory.Model(g.transform, Art.Assets.playerSoldier, UnitFactory.SoldierHeight, Art.Assets.shooterAnimator);
                else u = UnitFactory.Soldier(g.transform, PlayerSquad.UniformColor, PlayerSquad.HelmetColor, out _);
                u.localPosition = Formation.Slot(i, 0.45f);
                u.localRotation = Quaternion.Euler(0f, 180f, 0f); // waving at the squad
            }
            g.radius = Formation.Radius(visible, 0.45f);
            float d = g.radius * 2f + 0.8f;
            g.pad.localScale = new Vector3(d, g.pad.localScale.y, d);
            g.valueTag.Init("+" + value);
            return g;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (taken || squad == null || !gm || gm.WorldSpeed <= 0f) return;
            Vector3 p = transform.position;
            p.z -= gm.WorldSpeed * Time.deltaTime;
            transform.position = p;
            Vector3 sp = squad.transform.position;
            if (squad.Count > 0 && Mathf.Abs(p.z - sp.z) < squad.Radius * 0.8f + radius && Mathf.Abs(p.x - sp.x) < squad.Radius + radius + 0.2f)
            {
                taken = true;
                squad.Add(value);
                gm.UI.OnGate(squad, value);
                Fx.Collect(p + Vector3.up * 0.8f);
                Sfx.Pickup();
                Destroy(gameObject);
            }
            else if (p.z < sp.z - 6f) Destroy(gameObject);
        }
    }
}
