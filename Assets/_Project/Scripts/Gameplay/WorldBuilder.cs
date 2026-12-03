using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace RecruitRush
{
    /// <summary>
    /// The environment: three-lane road between concrete barriers, ground and roadside decor. The road, walls, dashes
    /// and barriers live in Prefabs/World.prefab (placed in Game.unity); each level lays the decor out along both
    /// sides in its own variation: large buildings right behind the barriers, small props and rocks mixed between
    /// them. The prefab holds the field camp; the map in <see cref="Cosmetics.Map"/> may replace its ground materials
    /// and decor, also while the level is shown.
    /// </summary>
    public class WorldBuilder : MonoBehaviour, IPrefabParts
    {
        // Wide enough for the march phase (full-width gate pairs, crowds to steer around); defense lanes stay at +-5.9.
        public const float HalfWidth = 10.5f;
        public const float WallsDownY = -1.1f;

        /// <summary>Corridor walls between the lanes: sunk into the road during the march, raised for the defense.</summary>
        public static Transform Walls => instance ? instance.walls : null;

        /// <summary>One kind of small roadside prop.</summary>
        [Serializable]
        public class Prop
        {
            public GameObject prefab;
            [Tooltip("How many times it goes into one shuffled round of props: higher means more often.")]
            [Min(1)] public int copies = 1;
            [Tooltip("Random size range, as a multiple of the prefab's own scale.")]
            public Vector2 scale = Vector2.one;
        }

        // How close to the road's centre the nearest edge of an object may come (road edge + barrier). The combat
        // camera on a tall phone sees only |x| < 12 at z 25 and < 20 at z 68, so everything hugs the barriers.
        const float TowerMinX = HalfWidth + 0.8f, BarracksMinX = HalfWidth + 0.65f, PropMinX = HalfWidth + 0.7f;
        const float PropsFromZ = -12f, PropsToZ = 100f;
        const float BuildingJitter = 1.5f;
        // How far two footprints may reach into each other on a spaced map: the boxes are loose around round shapes.
        const float Touch = 0.12f;
        /// <summary>Where else to try an object whose spot is taken: along the road first, then farther from it.</summary>
        static readonly (float along, float outward)[] Nudges =
        {
            (0f, 0f), (0.8f, 0f), (-0.8f, 0f), (0f, 0.8f), (1.6f, 0f), (-1.6f, 0f), (0.8f, 0.8f), (-0.8f, 0.8f),
            (0f, 1.8f), (0f, 3f)
        };

        /// <summary>
        /// Large buildings of every map: side (-1 left, 1 right), distance along the road, turn. They run the whole
        /// length of the road with wide gaps for the small props, and a building on one side faces a gap on the other,
        /// so buildings and props stay mixed at every distance.
        /// </summary>
        static readonly (bool tower, int side, float z, float yaw)[] Layout =
        {
            (true, -1, 2f, 12f), (false, -1, 24f, 4f), (true, -1, 44f, 20f), (false, -1, 64f, -5f),
            (true, -1, 84f, -15f), (false, -1, 104f, 5f),
            (true, 1, -9f, 10f), (false, 1, 12f, -6f), (true, 1, 33f, -18f), (false, 1, 54f, -4f),
            (true, 1, 74f, 30f), (false, 1, 94f, 6f)
        };

        static WorldBuilder instance;
        static readonly int[] Sides = { -1, 1 };

        [Tooltip("Corridor walls, saved raised; the script lowers them for the march. Leave this root at zero (the " +
                 "script sets its position) and move the pieces inside it. Road edges and lane positions used by " +
                 "gameplay are constants in code.")]
        [SerializeField] Transform walls;

        [Header("Roadside camp (placed by code, a different variation each level)")]
        [Tooltip("For every roadside prefab, move its children: the code places the root and slides it so that its " +
                 "nearest edge stays behind the barrier.")]
        [SerializeField] GameObject campTower;
        [SerializeField] GameObject campBarracks;
        [Tooltip("Small props mixed between the buildings, right behind the barriers.")]
        [SerializeField] Prop[] props;
        [Tooltip("Rocks scattered farther out, behind the camp.")]
        [SerializeField] GameObject[] farRocks;

        readonly List<GameObject> decor = new();
        // Ground already built on (corners of each footprint), on a map that brings its own small props: those keep
        // apart. The camp keeps the layout it was approved with.
        readonly List<Vector2[]> occupied = new();
        bool spaced;
        MapLook look;
        int shownLevel; // 0 until the first Decorate

        public bool IsWired => walls && campTower && campBarracks && props is { Length: > 0 } &&
                               Array.TrueForAll(props, p => p != null && p.prefab) && PrefabParts.All(farRocks);

        /// <summary>
        /// False when a small prop or rock has lost its mesh or material. They come from two Asset Store packs that
        /// are not in the repository; without them the camp buildings still show and these stay invisible.
        /// </summary>
        public bool HasPackModels => IsWired && Array.TrueForAll(props, p => Complete(p.prefab)) &&
                                     Array.TrueForAll(farRocks, Complete);

        static bool Complete(GameObject prefab) =>
            Array.TrueForAll(prefab.GetComponentsInChildren<MeshFilter>(true), f => f.sharedMesh) &&
            Array.TrueForAll(prefab.GetComponentsInChildren<MeshRenderer>(true), r => PrefabParts.All(r.sharedMaterials));

        void Awake()
        {
            instance = this;
            // The road is a couple of hundred cubes: drawn as one mesh per material. The corridor walls move, so they
            // merge among themselves. Done before MapLook takes the world, so a map paints the merged meshes.
            if (walls) MeshMerge.Under(walls);
            MeshMerge.Under(transform, walls);
            look = new MapLook(transform);
        }

        // The map may not be chosen yet when the scene wakes up: Build reads it, this only follows later switches.
        void OnEnable() => Cosmetics.MapChanged += Build;

        void OnDisable() => Cosmetics.MapChanged -= Build;

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>Lays out the roadside; a level always gets the same layout.</summary>
        public static void Decorate(int level)
        {
            if (!instance)
            {
                Debug.LogError("[WORLD] The World prefab is missing from the scene.");
                return;
            }
            if (!instance.IsWired)
            {
                Debug.LogError("[WORLD] Assign the camp prefabs, props and far rocks on the World prefab.", instance);
                return;
            }
            instance.shownLevel = level;
            instance.Build();
        }

        /// <summary>Takes away what was laid out before and lays out the current map; its empty fields mean camp.</summary>
        void Build()
        {
            if (shownLevel == 0) return;
            foreach (var go in decor) Remove(go);
            decor.Clear();
            occupied.Clear();

            var map = Cosmetics.Map;
            var swaps = map ? map.materials : null;
            look.Show(swaps);
            var kinds = Filled(map ? map.props : null, props, p => p != null && p.prefab);
            spaced = kinds != props;

            var rng = new Random(shownLevel * 7919 + 1);
            // Every other level swaps the sides. By parity: the first draws of close seeds come out in long runs.
            var taken = Buildings(rng, shownLevel % 2 == 0, map && map.tower ? map.tower : campTower,
                map && map.barracks ? map.barracks : campBarracks);
            Props(rng, taken, kinds);
            FarRocks(rng, taken, Filled(map ? map.farRocks : null, farRocks, r => r));
            foreach (var go in decor) MapLook.Paint(go, swaps);
        }

        /// <summary>The map's list without its empty slots, or the camp's one if nothing is left.</summary>
        static T[] Filled<T>(T[] fromMap, T[] camp, Predicate<T> filled)
        {
            var own = fromMap == null ? Array.Empty<T>() : Array.FindAll(fromMap, filled);
            return own.Length > 0 ? own : camp;
        }

        /// <summary>Places the large buildings; returns the ground each one occupies (along the road and outwards).</summary>
        List<(int side, float from, float to, float outer)> Buildings(Random rng, bool mirrored, GameObject tower,
            GameObject barracks)
        {
            var taken = new List<(int side, float from, float to, float outer)>();
            foreach (var b in Layout)
            {
                int side = mirrored ? -b.side : b.side;
                var bounds = Place(b.tower ? tower : barracks, side, b.tower ? TowerMinX : BarracksMinX,
                    b.z + Range(rng, -BuildingJitter, BuildingJitter), 1f, mirrored ? -b.yaw : b.yaw);
                if (spaced) occupied.Add(Footprint(decor[^1])); // buildings stand where the layout puts them
                taken.Add((side, bounds.min.z, bounds.max.z, side < 0 ? -bounds.min.x : bounds.max.x));
            }
            return taken;
        }

        /// <summary>Fills the gaps between the buildings, dealing props from a shuffled deck so they stay mixed.</summary>
        void Props(Random rng, List<(int side, float from, float to, float outer)> taken, Prop[] kinds)
        {
            var deck = new List<Prop>();

            void Drop(int side, float x, float z)
            {
                if (deck.Count == 0)
                {
                    foreach (var p in kinds)
                        for (int i = 0; i < Mathf.Max(1, p.copies); i++) deck.Add(p);
                }
                int pick = rng.Next(deck.Count);
                var next = deck[pick];
                deck.RemoveAt(pick);
                Place(next.prefab, side, x, z, Range(rng, next.scale.x, next.scale.y), Range(rng, 0f, 360f));
                Settle(side);
            }

            bool Taken(int side, float z) => taken.Exists(t => t.side == side && z > t.from - 1.2f && z < t.to + 1.2f);

            foreach (int side in Sides)
                for (float z = PropsFromZ + Range(rng, 0f, 2f); z < PropsToZ; z += Range(rng, 2.6f, 3.8f))
                {
                    if (Taken(side, z)) continue;
                    float x = Range(rng, PropMinX, PropMinX + 1.2f);
                    Drop(side, x, z);
                    if (rng.NextDouble() >= 0.6) continue;
                    // A companion a bit farther out, unless its own spot is by a building.
                    float nextZ = z + Range(rng, -1.2f, 1.2f);
                    if (!Taken(side, nextZ)) Drop(side, x + Range(rng, 1.5f, 2.6f), nextZ);
                }
        }

        void FarRocks(Random rng, List<(int side, float from, float to, float outer)> taken, GameObject[] rocks)
        {
            for (float z = 52f; z < 108f; z += Range(rng, 5f, 8f))
            {
                int side = Sides[rng.Next(2)];
                float x = Range(rng, 15.4f, 17.5f);
                foreach (var t in taken) // behind a building, never inside it
                    if (t.side == side && z > t.from - 2.5f && z < t.to + 2.5f) x = Mathf.Max(x, t.outer);
                Place(rocks[rng.Next(rocks.Length)], side, x, z, Range(rng, 0.4f, 0.75f), Range(rng, 0f, 360f));
                Settle(side);
            }
        }

        /// <summary>
        /// On a spaced map, moves the object just placed until it stands on free ground, never closer to the road,
        /// and takes it away if there is none near. Draws nothing from the layout's random numbers.
        /// </summary>
        void Settle(int side)
        {
            if (!spaced) return;
            var go = decor[^1];
            var home = go.transform.position;
            foreach (var (along, outward) in Nudges)
            {
                go.transform.position = home + new Vector3(side * outward, 0f, along);
                var ground = Footprint(go);
                if (occupied.Exists(other => Overlap(ground, other))) continue;
                occupied.Add(ground);
                return;
            }
            decor.RemoveAt(decor.Count - 1);
            Remove(go);
        }

        static void Remove(GameObject go)
        {
            if (!go) return;
            go.SetActive(false); // Destroy only takes effect at the end of the frame
            Destroy(go);
        }

        /// <summary>The four ground corners of the box around an object's meshes, turned with the object.</summary>
        static Vector2[] Footprint(GameObject go)
        {
            var root = go.transform;
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = -min;
            foreach (var part in go.GetComponentsInChildren<MeshFilter>())
            {
                if (!part.sharedMesh) continue;
                var toRoot = root.worldToLocalMatrix * part.transform.localToWorldMatrix;
                var box = part.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = toRoot.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents,
                        new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    min = Vector2.Min(min, new Vector2(corner.x, corner.z));
                    max = Vector2.Max(max, new Vector2(corner.x, corner.z));
                }
            }
            if (min.x > max.x) min = max = Vector2.zero;

            Vector2 World(float x, float z)
            {
                var p = root.TransformPoint(new Vector3(x, 0f, z));
                return new Vector2(p.x, p.z);
            }
            return new[] { World(min.x, min.y), World(max.x, min.y), World(max.x, max.y), World(min.x, max.y) };
        }

        static bool Overlap(Vector2[] a, Vector2[] b) => !Apart(a, b) && !Apart(b, a);

        /// <summary>Whether a side of <paramref name="a"/> separates the two rectangles.</summary>
        static bool Apart(Vector2[] a, Vector2[] b)
        {
            for (int i = 0; i < 2; i++)
            {
                var axis = (a[i + 1] - a[i]).normalized;
                float aMin = float.MaxValue, aMax = float.MinValue, bMin = float.MaxValue, bMax = float.MinValue;
                for (int k = 0; k < 4; k++)
                {
                    float p = Vector2.Dot(a[k], axis), q = Vector2.Dot(b[k], axis);
                    aMin = Mathf.Min(aMin, p);
                    aMax = Mathf.Max(aMax, p);
                    bMin = Mathf.Min(bMin, q);
                    bMax = Mathf.Max(bMax, q);
                }
                if (aMax - bMin < Touch || bMax - aMin < Touch) return true;
            }
            return false;
        }

        /// <summary>
        /// Instantiates a prop on one side of the road, its nearest edge <paramref name="minX"/> from the centre
        /// whatever its shape, size and turn. Returns its bounds.
        /// </summary>
        Bounds Place(GameObject prefab, int side, float minX, float z, float scale, float yaw)
        {
            var go = Instantiate(prefab, new Vector3(0f, 0f, z),
                Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation, transform);
            go.name = "Decor";
            go.transform.localScale = prefab.transform.localScale * scale;
            decor.Add(go);

            var parts = go.GetComponentsInChildren<Renderer>();
            var bounds = parts.Length > 0 ? parts[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            for (int i = 1; i < parts.Length; i++) bounds.Encapsulate(parts[i].bounds);

            var shift = new Vector3(side * minX - (side < 0 ? bounds.max.x : bounds.min.x), 0f, 0f);
            go.transform.position += shift;
            bounds.center += shift;
            return bounds;
        }

        static float Range(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    }
}
