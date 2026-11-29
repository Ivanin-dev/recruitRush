using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// The environment: three-lane road between concrete barriers, desert and camp props. The road, walls, dashes
    /// and barriers live in Prefabs/World.prefab (placed in Game.unity); each level scatters the prop prefabs along
    /// both sides in its own arrangement.
    /// </summary>
    public class WorldBuilder : MonoBehaviour, IPrefabParts
    {
        // Wide enough for the march phase (full-width gate pairs, crowds to steer around); defense lanes stay at +-5.9.
        public const float HalfWidth = 10.5f;
        public const float WallsDownY = -1.1f;

        /// <summary>Corridor walls between the lanes: sunk into the road during the march, raised for the defense.</summary>
        public static Transform Walls => instance ? instance.walls : null;

        const float MinZ = -15f, Period = 90f;
        /// <summary>Props start past the roadside barriers (road edge 9 m + barrier + half a tent), never on the road.</summary>
        const float DecorMinX = HalfWidth + 2.4f;

        static WorldBuilder instance;
        static readonly int[] Sides = { -1, 1 };

        [Tooltip("Corridor walls, saved raised; the script lowers them for the march. Leave this root at zero (the " +
                 "script sets its position) and move the pieces inside it. Road edges and lane positions used by " +
                 "gameplay are constants in code.")]
        [SerializeField] Transform walls;

        [Header("Roadside props (placed by code, a different layout each level)")]
        [Tooltip("The child named TopCrate shows on about half of the stacks. For every prop, move its children: " +
                 "the code places the root.")]
        [SerializeField] GameObject crates;
        [SerializeField] GameObject sandbags, barrels, tent, hedgehog;
        [Tooltip("Only used well away from the road.")]
        [SerializeField] GameObject tower;

        public bool IsWired => walls && crates && crates.transform.Find("TopCrate") && sandbags && barrels && tent && hedgehog && tower;

        void Awake() => instance = this;

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>Scatters the props; the same seed always gives the same layout.</summary>
        public static void Decorate(System.Random rng)
        {
            if (!instance)
            {
                Debug.LogError("[WORLD] The World prefab is missing from the scene.");
                return;
            }
            for (float z = MinZ; z < MinZ + Period; z += Range(rng, 3f, 6f))
                foreach (int s in Sides)
                    if (rng.NextDouble() < 0.8)
                        instance.Prop(new Vector3(s * Range(rng, DecorMinX, 17f), 0f, z), rng);
        }

        void Prop(Vector3 pos, System.Random rng)
        {
            GameObject prefab;
            switch (rng.Next(6))
            {
                case 0: prefab = crates; break;
                case 1: prefab = sandbags; break;
                case 2: prefab = barrels; break;
                case 3: prefab = tent; break;
                case 4: prefab = hedgehog; break;
                default:
                    if (Mathf.Abs(pos.x) <= DecorMinX + 1f) return;
                    prefab = tower;
                    break;
            }
            var prop = Instantiate(prefab, pos, prefab.transform.rotation, transform);
            prop.name = "Decor";
            if (prefab != crates) return;
            var top = prop.transform.Find("TopCrate");
            bool stacked = rng.NextDouble() < 0.5;
            if (top) top.gameObject.SetActive(stacked);
        }

        static float Range(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    }
}
