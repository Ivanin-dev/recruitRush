using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace RecruitRush
{
    /// <summary>
    /// Joins the still parts of an object that look alike (same material, shadows and layer) into one mesh each, so
    /// they cost one draw call instead of one per part. The prefab stays as it is: the originals are only switched
    /// off. Use it on parts that never move, change material or hide by themselves afterwards; the whole root may.
    /// Identical sets of parts share one mesh.
    /// </summary>
    public static class MeshMerge
    {
        static readonly Dictionary<string, Mesh> Cache = new();

        // Domain reload is off in this project, so statics would survive from one Play session into the next.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Cache.Clear();

        /// <summary>
        /// Merges every shown part under <paramref name="root"/>, except those under <paramref name="skip"/>. Texts and
        /// parts whose mesh the game may not read stay as they are.
        /// </summary>
        public static void Under(Transform root, Transform skip = null)
        {
            var groups = new Dictionary<(Material, ShadowCastingMode, bool, int), List<MeshRenderer>>();
            foreach (var part in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (skip && part.transform.IsChildOf(skip)) continue;
                if (!Fits(part)) continue;
                var key = (part.sharedMaterial, part.shadowCastingMode, part.receiveShadows, part.gameObject.layer);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<MeshRenderer>();
                list.Add(part);
            }
            foreach (var parts in groups.Values)
                if (parts.Count > 1) Join(root, parts);
        }

        static bool Fits(MeshRenderer part)
        {
            if (!part.enabled || !part.sharedMaterial || part.sharedMaterials.Length != 1) return false;
            if (!part.TryGetComponent(out MeshFilter filter) || part.TryGetComponent(out TMPro.TMP_Text _)) return false;
            var mesh = filter.sharedMesh;
            // A mirrored part would come out inside out.
            return mesh && mesh.isReadable && mesh.subMeshCount == 1 && part.transform.localToWorldMatrix.determinant >= 0f;
        }

        static void Join(Transform root, List<MeshRenderer> parts)
        {
            var toRoot = root.worldToLocalMatrix;
            var pieces = new CombineInstance[parts.Count];
            var key = new StringBuilder();
            long vertices = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                var mesh = parts[i].GetComponent<MeshFilter>().sharedMesh;
                var place = toRoot * parts[i].transform.localToWorldMatrix;
                pieces[i] = new CombineInstance { mesh = mesh, transform = place };
                vertices += mesh.vertexCount;
                key.Append(mesh.GetHashCode());
                for (int m = 0; m < 12; m++) key.Append(',').Append(Mathf.RoundToInt(place[m % 3, m / 3] * 1000f));
                key.Append(';');
            }

            var id = key.ToString();
            // An entry whose mesh has been destroyed meanwhile is built again.
            if (!Cache.TryGetValue(id, out var joined) || !joined)
            {
                joined = new Mesh { name = parts[0].sharedMaterial.name + " (merged)" };
                if (vertices > ushort.MaxValue) joined.indexFormat = IndexFormat.UInt32;
                joined.CombineMeshes(pieces, true, true);
                Cache[id] = joined;
            }

            var first = parts[0];
            var go = new GameObject("Merged", typeof(MeshFilter), typeof(MeshRenderer));
            go.layer = first.gameObject.layer;
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = joined;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = first.sharedMaterial;
            renderer.shadowCastingMode = first.shadowCastingMode;
            renderer.receiveShadows = first.receiveShadows;
            renderer.lightProbeUsage = first.lightProbeUsage;
            renderer.reflectionProbeUsage = first.reflectionProbeUsage;
            foreach (var part in parts) part.enabled = false;
        }
    }
}
