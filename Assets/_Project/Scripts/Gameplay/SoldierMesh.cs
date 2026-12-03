using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// A soldier's body and the rigid parts on its bones (head, gun, skin extras) as one skinned mesh, so a unit is one
    /// draw call instead of one per part. Each part follows its own transform as one more bone, so it moves exactly as
    /// it did on its own. A mesh is built once for each set of source meshes and shared by every unit that wears it.
    /// </summary>
    public static class SoldierMesh
    {
        public struct Merged
        {
            public Mesh mesh;
            /// <summary>Culling box in the root bone's space: the body's, grown to hold the parts.</summary>
            public Bounds bounds;
        }

        static readonly Dictionary<(Mesh, Mesh, Mesh, Mesh, Mesh), Merged> Cache = new();

        /// <summary>How many rigid parts one mesh takes in: head, gun, head extra and back.</summary>
        public const int MaxParts = 4;

        // Domain reload is off in this project, so statics would survive from one Play session into the next.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Cache.Clear();

        /// <summary>The body with these parts baked in; their bones follow the body's, in the given order.</summary>
        public static Merged Get(SkinnedMeshRenderer body, Mesh bodyMesh, Bounds bodyBounds, List<MeshRenderer> parts)
        {
            Mesh Part(int i) => i < parts.Count ? parts[i].GetComponent<MeshFilter>().sharedMesh : null;
            var key = (bodyMesh, Part(0), Part(1), Part(2), Part(3));
            // An entry whose mesh has been destroyed meanwhile is built again.
            if (Cache.TryGetValue(key, out var made) && made.mesh) return made;

            made = new Merged { mesh = Build(bodyMesh, parts), bounds = Grow(body, bodyBounds, parts) };
            Cache[key] = made;
            return made;
        }

        static Mesh Build(Mesh body, List<MeshRenderer> parts)
        {
            var vertices = new List<Vector3>(body.vertices);
            var normals = new List<Vector3>(body.normals);
            var uvs = new List<Vector2>(body.uv);
            var weights = new List<BoneWeight>(body.boneWeights);
            var triangles = new List<int>(body.triangles);
            var bindposes = new List<Matrix4x4>(body.bindposes);

            foreach (var part in parts)
            {
                var mesh = part.GetComponent<MeshFilter>().sharedMesh;
                int first = vertices.Count;
                var weight = new BoneWeight { boneIndex0 = bindposes.Count, weight0 = 1f };
                bindposes.Add(Matrix4x4.identity); // the vertices are already in the part's own space
                vertices.AddRange(mesh.vertices);
                normals.AddRange(mesh.normals);
                uvs.AddRange(mesh.uv);
                for (int i = 0; i < mesh.vertexCount; i++) weights.Add(weight);
                foreach (int t in mesh.triangles) triangles.Add(first + t);
            }

            var result = new Mesh { name = body.name + " (merged)" };
            if (vertices.Count > ushort.MaxValue) result.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            result.SetVertices(vertices);
            result.SetNormals(normals);
            result.SetUVs(0, uvs);
            result.boneWeights = weights.ToArray();
            result.bindposes = bindposes.ToArray();
            result.SetTriangles(triangles, 0);
            return result;
        }

        static Bounds Grow(SkinnedMeshRenderer body, Bounds bounds, List<MeshRenderer> parts)
        {
            var space = body.rootBone ? body.rootBone : body.transform;
            // How far from the root bone a part gets. The box takes that distance in every direction, so it also holds
            // the poses not seen here: an animation swings a part around the body but hardly moves it farther away.
            float reach = 0f;
            // A unit that is still popping in has no size to measure against.
            if (Mathf.Abs(space.lossyScale.x) > 0.01f)
                foreach (var part in parts)
                {
                    var toSpace = space.worldToLocalMatrix * part.transform.localToWorldMatrix;
                    var box = part.GetComponent<MeshFilter>().sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                        reach = Mathf.Max(reach, toSpace.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents,
                            new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))).magnitude);
                }
            bounds.Encapsulate(Vector3.one * reach);
            bounds.Encapsulate(Vector3.one * -reach);
            bounds.Expand(bounds.size.magnitude * 0.1f);
            return bounds;
        }
    }
}
