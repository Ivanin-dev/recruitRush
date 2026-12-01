using System;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// The material swaps of a map. Remembers what the world was saved with, so every map starts from the camp look
    /// and the camp comes back exactly. Only shared materials are replaced: no asset changes and nothing is copied.
    /// </summary>
    public class MapLook
    {
        readonly (Renderer renderer, Material[] saved)[] world;

        /// <summary>Take it before anything is spawned under <paramref name="root"/>.</summary>
        public MapLook(Transform root) =>
            world = Array.ConvertAll(root.GetComponentsInChildren<Renderer>(true), r => (r, r.sharedMaterials));

        /// <summary>The saved world with these swaps; none = exactly as saved.</summary>
        public void Show(MapDef.MaterialSwap[] swaps)
        {
            foreach (var (renderer, saved) in world)
                if (renderer) renderer.sharedMaterials = Swapped(saved, swaps);
        }

        /// <summary>The same swaps on a freshly spawned object.</summary>
        public static void Paint(GameObject spawned, MapDef.MaterialSwap[] swaps)
        {
            if (swaps == null || swaps.Length == 0) return;
            foreach (var r in spawned.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Swapped(r.sharedMaterials, swaps);
        }

        static Material[] Swapped(Material[] materials, MapDef.MaterialSwap[] swaps)
        {
            if (swaps == null) return materials;
            var result = (Material[])materials.Clone();
            for (int i = 0; i < result.Length; i++)
                foreach (var swap in swaps)
                    if (swap.from && swap.to && materials[i] == swap.from) result[i] = swap.to;
            return result;
        }
    }
}
