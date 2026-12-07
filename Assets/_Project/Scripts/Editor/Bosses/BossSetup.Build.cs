using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    public static partial class BossSetup
    {
        const string Root = "Assets/_Project";
        const string Meshes = Root + "/Meshes/Bosses";
        const string Textures = Root + "/Textures/Bosses";
        const string Materials = Root + "/Materials/Objects";
        const string Prefabs = Root + "/Prefabs/Bosses";

        // The giant's lenses and crest, measured on its head mesh (prefab space, model facing +Z).
        static readonly Vector3 EyeLeft = new(-0.3f, 3.06f, 1.0f), EyeRight = new(0.3f, 3.06f, 1.0f);
        const float EyeRadius = 0.17f;

        /// <summary>
        /// Saves the boss meshes, palette and material, and puts them into the three boss prefabs in place of the old
        /// box parts. Running it again rebuilds the meshes and the palette in place; a prefab already rebuilt only gets
        /// lost references back.
        /// </summary>
        [MenuItem("Recruit Rush/Bosses/Build Boss Looks")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[BOSS] Stop Play Mode before building the boss looks.");
                return;
            }
            foreach (var folder in new[] { Meshes, Textures }) EnsureFolder(folder);

            string giantPath = $"{Prefabs}/BossJuggernaut.prefab";
            var giant = PrefabUtility.LoadPrefabContents(giantPath);
            Parts parts = null;
            var saved = new Dictionary<string, Mesh>();
            Material painted;
            try
            {
                MeasureGiant(giant, out var chest, out float chestWidth, out float chestHeight, out var helmetTop);
                parts = BuildParts(chest, chestWidth, chestHeight, helmetTop, EyeLeft, EyeRight, EyeRadius);
                var palette = SavePalette(parts.colors, Textures + "/T_Boss_Palette.png");
                painted = PaletteMaterial(Materials + "/M_Boss_Palette.mat", palette);
                foreach (var kv in parts.meshes)
                    if (!kv.Key.StartsWith("Boss_Giant")) saved[kv.Key] = SaveMesh(kv.Value, kv.Key);
                WireGiant(giant, giantPath, parts, painted);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(giant);
                // The in-memory pieces that were not saved: the giant's (baked into its armour mesh), palette and material.
                if (parts != null)
                {
                    foreach (var kv in parts.meshes)
                        if (kv.Key.StartsWith("Boss_Giant")) UnityEngine.Object.DestroyImmediate(kv.Value);
                    UnityEngine.Object.DestroyImmediate(parts.palette);
                    UnityEngine.Object.DestroyImmediate(parts.painted);
                }
            }
            WireTank(saved, painted);
            WireHelicopter(saved, painted);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BOSS] Boss looks built: {saved.Count + 1} meshes, {parts.colors.Count} colours.");
        }

        /// <summary>Breastplate box from the body mesh in its rest pose, and the top of the helmet.</summary>
        static void MeasureGiant(GameObject giant, out Vector3 chest, out float width, out float height, out Vector3 helmetTop)
        {
            chest = default;
            width = height = 0f;
            helmetTop = new Vector3(0f, 4.2f, -0.05f);
            foreach (var smr in giant.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.name.StartsWith("Body")) continue;
                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                float x0 = 9f, x1 = -9f, y0 = 9f, y1 = -9f, front = -9f;
                foreach (var local in baked.vertices)
                {
                    var v = smr.transform.TransformPoint(local);
                    if (v.y <= 1.55f || v.y >= 2.35f || Mathf.Abs(v.x) >= 0.7f) continue;
                    x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x);
                    y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
                    front = Mathf.Max(front, v.z);
                }
                UnityEngine.Object.DestroyImmediate(baked);
                chest = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, front - 0.12f);
                width = (x1 - x0) * 0.95f;
                height = (y1 - y0) * 0.9f;
            }
            if (width <= 0f) throw new Exception("BossJuggernaut: the body mesh (Body*) was not found to fit the armour on");
            foreach (var filter in giant.GetComponentsInChildren<MeshFilter>(true))
                if (filter.name.StartsWith("Head") && filter.sharedMesh)
                {
                    // Highest point in prefab space: the head bone's axes are turned, so its own up is not the world's.
                    float top = float.MinValue;
                    foreach (var v in filter.sharedMesh.vertices) top = Mathf.Max(top, filter.transform.TransformPoint(v).y);
                    helmetTop = new Vector3(0f, top, -0.05f);
                }
        }

        // ---------- Prefabs ----------

        static void WireTank(Dictionary<string, Mesh> meshes, Material painted)
        {
            Edit("BossTank", root =>
            {
                var tank = root.GetComponent<BossTank>();
                var turret = root.transform.Find("Turret");
                if (!turret) turret = root.transform.Find("Body/Turret");
                if (!tank || !turret) throw new Exception("BossTank: component or Turret is missing");
                foreach (var old in new[] { "TrackL", "TrackR", "Hull", "Front" }) Remove(root.transform, old);
                foreach (var old in new[] { "TurretBody", "Hatch" }) Remove(turret, old);
                // The old barrel was a stretched cylinder on its own transform: the new one is made fresh.
                var oldBarrel = turret.Find("Barrel");
                if (oldBarrel && oldBarrel.TryGetComponent(out MeshFilter oldMesh) && oldMesh.sharedMesh != null &&
                    oldMesh.sharedMesh.name != "Boss_TankBarrel")
                    UnityEngine.Object.DestroyImmediate(oldBarrel.gameObject);

                var body = Child(root.transform, "Body", Vector3.zero);
                body.SetSiblingIndex(0);
                turret.SetParent(body, false);
                Model(Child(body, "Hull", Vector3.zero), meshes["Boss_TankBody"], painted);
                Model(Child(turret, "Shell", Vector3.zero), meshes["Boss_TankTurret"], painted);
                var barrel = Child(turret, "Barrel", new Vector3(0f, 0.42f, 1.2f));
                Model(barrel, meshes["Boss_TankBarrel"], painted);

                var so = new SerializedObject(tank);
                so.FindProperty("body").objectReferenceValue = body;
                so.FindProperty("barrel").objectReferenceValue = barrel;
                so.ApplyModifiedPropertiesWithoutUndo();
                return tank.IsWired;
            });
        }

        static void WireHelicopter(Dictionary<string, Mesh> meshes, Material painted)
        {
            Edit("BossHelicopter", root =>
            {
                var heli = root.GetComponent<BossHelicopter>();
                var ship = root.transform.Find("Gunship");
                var rotor = ship ? ship.Find("Rotor") : null;
                var tail = ship ? ship.Find("TailRotor") : null;
                if (!heli || !rotor || !tail) throw new Exception("BossHelicopter: component, Gunship, Rotor or TailRotor is missing");
                foreach (var old in new[] { "Cabin", "Nose", "Glass", "Stripe", "Tail", "Fin", "Skid", "Pod", "Mast" })
                    Remove(ship, old);
                foreach (var old in new[] { "BladeA", "BladeB" }) Remove(rotor, old);
                Remove(tail, "TailBlade");

                Model(Child(ship, "Body", Vector3.zero), meshes["Boss_HeliBody"], painted);
                rotor.localPosition = new Vector3(0f, 1.0f, 0f);
                Model(Child(rotor, "Blades", Vector3.zero), meshes["Boss_HeliRotor"], painted);
                tail.localPosition = new Vector3(0.14f, 0.6f, -4.15f);
                Model(Child(tail, "Blades", Vector3.zero), meshes["Boss_HeliTailRotor"], painted);
                return heli.IsWired;
            });
        }

        /// <summary>
        /// The armour as one skinned mesh on the giant's bones (shoulder guards on the upper arms, breastplate on the
        /// spine, crest and lenses on the head), so it moves with the animation and costs one renderer.
        /// </summary>
        static void WireGiant(GameObject root, string path, Parts parts, Material painted)
        {
            var giant = root.GetComponent<BossJuggernaut>();
            var model = root.transform.Find("Soldier/Model");
            if (!giant || !model) throw new Exception("BossJuggernaut: component or Soldier/Model is missing");
            Transform Bone(string name)
            {
                foreach (var t in model.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
                throw new Exception("BossJuggernaut: bone " + name + " is missing");
            }
            var bones = new[] { Bone("Bip001 L UpperArm"), Bone("Bip001 R UpperArm"), Bone("Bip001 Spine"), Bone("Bip001 Head") };
            var visor = root.transform.Find("Soldier/Visor");
            var glow = visor ? visor.GetComponent<MeshRenderer>().sharedMaterial
                : AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Units/M_BossJuggernaut_Visor.mat");
            if (!glow)
            {
                var found = AssetDatabase.FindAssets("M_BossJuggernaut_Visor t:Material");
                if (found.Length > 0) glow = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(found[0]));
            }
            if (!glow) throw new Exception("BossJuggernaut: the visor material (M_BossJuggernaut_Visor) is missing");

            var armor = model.Find("Armor");
            if (!armor)
            {
                armor = new GameObject("Armor", typeof(SkinnedMeshRenderer)).transform;
                armor.SetParent(model, false);
            }
            // Pieces in prefab space (the model stands at the origin in the prefab), the bone each one rides and its submesh.
            var pieces = new (string mesh, int bone, int sub)[]
            {
                ("Boss_GiantPauldronL", 0, 0), ("Boss_GiantPauldronR", 1, 0), ("Boss_GiantBreastplate", 2, 0),
                ("Boss_GiantCrest", 3, 0), ("Boss_GiantEyes", 3, 1)
            };
            var toArmor = armor.worldToLocalMatrix;
            var verts = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var subs = new[] { new List<int>(), new List<int>() };
            foreach (var piece in pieces)
            {
                var m = parts.meshes[piece.mesh];
                int first = verts.Count;
                foreach (var v in m.vertices) verts.Add(toArmor.MultiplyPoint3x4(v));
                foreach (var n in m.normals) normals.Add(toArmor.MultiplyVector(n).normalized);
                uvs.AddRange(m.uv);
                for (int i = 0; i < m.vertexCount; i++) weights.Add(new BoneWeight { boneIndex0 = piece.bone, weight0 = 1f });
                foreach (int t in m.triangles) subs[piece.sub].Add(first + t);
            }
            var mesh = new Mesh { name = "Boss_GiantArmor" };
            mesh.SetVertices(verts); mesh.SetNormals(normals); mesh.SetUVs(0, uvs);
            mesh.boneWeights = weights.ToArray();
            var binds = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) binds[i] = bones[i].worldToLocalMatrix * armor.localToWorldMatrix;
            mesh.bindposes = binds;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(subs[0], 0);
            mesh.SetTriangles(subs[1], 1);
            mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, "Boss_GiantArmor");

            var skin = armor.GetComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.bones = bones;
            skin.rootBone = bones[2];
            skin.sharedMaterials = new[] { painted, glow };
            // Culling box in the spine's space, padded so a swung arm's guard stays inside it.
            var box = new Bounds(bones[2].InverseTransformPoint(armor.TransformPoint(verts[0])), Vector3.zero);
            foreach (var v in verts) box.Encapsulate(bones[2].InverseTransformPoint(armor.TransformPoint(v)));
            box.Expand(box.size.magnitude * 0.3f);
            skin.localBounds = box;

            if (visor) UnityEngine.Object.DestroyImmediate(visor.gameObject);
            if (!giant.IsWired) throw new Exception(path + ": the giant is not fully wired after the build");
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }

        static void Edit(string name, Func<GameObject, bool> change)
        {
            string path = $"{Prefabs}/{name}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (!change(root)) throw new Exception(path + ": the boss is not fully wired after the build");
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Removes every direct child with that name (the old box parts).</summary>
        static void Remove(Transform parent, string name)
        {
            for (var child = parent.Find(name); child; child = parent.Find(name))
                UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        /// <summary>The named child, made if missing.</summary>
        static Transform Child(Transform parent, string name, Vector3 at)
        {
            var t = parent.Find(name);
            if (!t)
            {
                t = new GameObject(name).transform;
                t.SetParent(parent, false);
                t.localPosition = at;
            }
            return t;
        }

        static void Model(Transform t, Mesh mesh, Material material)
        {
            if (!t.TryGetComponent(out MeshFilter filter)) filter = t.gameObject.AddComponent<MeshFilter>();
            if (!t.TryGetComponent(out MeshRenderer renderer)) renderer = t.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh = mesh;
            renderer.sharedMaterial = material;
        }

        // ---------- Assets ----------

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{Meshes}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!existing)
            {
                mesh.name = name;
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            // Set through the mesh API, so what is already on the GPU is replaced too.
            existing.Clear();
            existing.indexFormat = mesh.indexFormat;
            existing.SetVertices(mesh.vertices);
            existing.SetNormals(mesh.normals);
            existing.SetUVs(0, mesh.uv);
            existing.boneWeights = mesh.boneWeights;
            existing.bindposes = mesh.bindposes;
            existing.subMeshCount = mesh.subMeshCount;
            for (int i = 0; i < mesh.subMeshCount; i++) existing.SetTriangles(mesh.GetTriangles(i), i);
            existing.RecalculateBounds();
            UnityEngine.Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
            return existing;
        }

        static Texture2D SavePalette(List<string> colors, string path)
        {
            var texture = PaletteTexture(colors);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = PaletteGrid * PaletteCell;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material PaletteMaterial(string path, Texture2D palette)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Smoothness", Smoothness);
                material.SetFloat("_Metallic", 0f);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", palette);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
