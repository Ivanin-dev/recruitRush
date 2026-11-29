using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// The warning on the road before a boss gun run: a stripe with two bright edges along one corridor, and a fill
    /// sweeping from the boss to the squad as the timer. Colours and thickness come from the prefab; the script sizes
    /// it to the corridor and the distance.
    /// </summary>
    public class StrafeMark : MonoBehaviour, IPrefabParts
    {
        [Tooltip("Position across and along the road and the length are set by code; height and edge width are yours.")]
        [SerializeField] Transform stripe, edgeLeft, edgeRight, fill;

        float laneWidth, far, length;

        public bool IsWired => stripe && edgeLeft && edgeRight && fill;

        /// <param name="z0">End near the squad.</param>
        /// <param name="z1">End at the boss.</param>
        public static StrafeMark Spawn(float lane, float laneWidth, float z0, float z1)
        {
            var m = Instantiate(Art.Assets.strafeMark);
            m.name = "StrafeMark";
            m.transform.position = new Vector3(lane, 0f, 0f);
            m.laneWidth = laneWidth;
            m.far = z1;
            m.length = z1 - z0;
            float mid = (z0 + z1) * 0.5f, edge = laneWidth * 0.5f - 0.15f;
            Place(m.stripe, 0f, mid, laneWidth - 0.3f, m.length);
            Place(m.edgeLeft, -edge, mid, m.edgeLeft.localScale.x, m.length);
            Place(m.edgeRight, edge, mid, m.edgeRight.localScale.x, m.length);
            m.Progress(0f);
            return m;
        }

        /// <summary>Sweeps the fill: 0 = at the boss, 1 = reached the squad.</summary>
        public void Progress(float k)
        {
            float l = length * k;
            Place(fill, 0f, far - l * 0.5f, laneWidth - 0.6f, Mathf.Max(0.01f, l));
        }

        static void Place(Transform t, float x, float z, float width, float depth)
        {
            t.localPosition = new Vector3(x, t.localPosition.y, z);
            t.localScale = new Vector3(width, t.localScale.y, depth);
        }
    }
}
