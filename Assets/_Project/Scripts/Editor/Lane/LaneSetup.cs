using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    /// <summary>
    /// Builds the right lane objects from code: meshes, a palette texture and its material, and the look inside the two
    /// UpgradeCrate prefabs (prisoner cart for soldiers, strapped loads for upgrades). Running it again rebuilds the
    /// meshes and the palette in place. A prefab that already has its new look is left as it is, so tuning made on it in
    /// the Inspector survives; only lost mesh and material references are given back.
    /// </summary>
    public static partial class LaneSetup
    {
        const string Root = "Assets/_Project";
        const string Meshes = Root + "/Meshes/Lane";
        const string Textures = Root + "/Textures/Lane";
        const string Materials = Root + "/Materials/Objects";
        const string Prefabs = Root + "/Prefabs/Lane";

        const int PaletteGrid = 8, PaletteCell = 4, Stages = 3;
        const float Smoothness = 0.18f;
        static readonly Color RimBlue = new Color32(0x2A, 0x7B, 0xFF, 255);
        static readonly Color RimGreen = new Color32(0x34, 0xC7, 0x59, 255);

        struct Look
        {
            public UpgradeType type;
            public string model;
            public float tagHeight;

            public Look(UpgradeType type, string model, float tagHeight)
            {
                this.type = type;
                this.model = model;
                this.tagHeight = tagHeight;
            }
        }

        static readonly Look[] Soldiers = { new(UpgradeType.Soldiers, "Cage", 2.65f) };

        static readonly Look[] Buffs =
        {
            new(UpgradeType.Weapon, "Gun", 2.2f),
            new(UpgradeType.Damage, "Ammo", 2.75f),
            new(UpgradeType.FireRate, "Power", 2.95f)
        };

        [MenuItem("Recruit Rush/Lane/Build Right Lane Objects")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[LANE] Stop Play Mode before building the lane objects.");
                return;
            }
            foreach (var folder in new[] { Meshes, Textures }) EnsureFolder(folder);

            var models = new LaneModels();
            var colors = new List<string>();
            var meshes = new Dictionary<string, Mesh>();
            foreach (var set in new[] { Soldiers, Buffs })
                foreach (var look in set)
                    for (int stage = 0; stage < Stages; stage++)
                        meshes[look.model + stage] =
                            SaveMesh(models.Build(look.model, stage, colors, PaletteGrid), look.model + stage);
            if (colors.Count > PaletteGrid * PaletteGrid) throw new Exception("The lane palette is full");
            var rim = SaveMesh(models.BuildRim(), "SignRim");

            var palette = SavePalette(colors, Textures + "/T_Lane_Palette.png");
            var painted = PaletteMaterial(Materials + "/M_Lane_Palette.mat", palette);

            Wire("UpgradeCrateSoldiers", Soldiers, meshes, rim, painted, RimBlue, 1.3f);
            Wire("UpgradeCrateBuff", Buffs, meshes, rim, painted, RimGreen, 1.35f);
            AssetDatabase.SaveAssets();
            Debug.Log($"[LANE] Right lane objects built: {meshes.Count + 1} meshes, {colors.Count} colours.");
        }

        /// <summary>Puts the new look into an existing crate prefab, keeping its root, texts and component.</summary>
        static void Wire(string name, Look[] looks, Dictionary<string, Mesh> meshes, Mesh rim, Material painted,
            Color rimColor, float tagScale)
        {
            string path = $"{Prefabs}/{name}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var crate = root.GetComponent<UpgradeCrate>();
                var body = root.transform.Find("Body");
                var glowPart = body ? body.Find("GlowEdge") : null;
                if (!crate || !glowPart) throw new Exception(path + ": UpgradeCrate, Body or Body/GlowEdge is missing");
                var glow = glowPart.GetComponent<MeshRenderer>();
                var glowMesh = glowPart.GetComponent<MeshFilter>();
                var so = new SerializedObject(crate);
                var face = (TMPro.TextMeshPro)so.FindProperty("faceText").objectReferenceValue;
                var tag = (TagPlate)so.FindProperty("topTag").objectReferenceValue;
                if (!face || !tag) throw new Exception(path + ": Face Text or Top Tag is not assigned");
                if (!glow.sharedMaterial)
                    glow.sharedMaterial = RimMaterial($"{Materials}/M_{name}_GlowEdge.mat", rimColor);

                var part = body.Find("Model");
                if (!part)
                {
                    foreach (var old in new[] { "Crate", "Frame", "Base", "HpPlate" })
                        for (var child = body.Find(old); child; child = body.Find(old))
                            UnityEngine.Object.DestroyImmediate(child.gameObject);
                    var pad = root.transform.Find("RiderPad");
                    if (pad) UnityEngine.Object.DestroyImmediate(pad.gameObject);

                    var model = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
                    part = model.transform;
                    part.SetParent(body, false);
                    part.SetAsFirstSibling();

                    glowPart.localPosition = Vector3.zero;
                    glowPart.localRotation = Quaternion.identity;
                    glowPart.localScale = Vector3.one;
                    glowMesh.sharedMesh = rim;
                    RestRim(glow.sharedMaterial, rimColor);

                    // The text lies on the sign's face, a little in front of it.
                    var middle = LaneModels.SignFoot + LaneModels.SignTilt * new Vector3(0f, 0.39f, -0.11f);
                    face.transform.localPosition = middle;
                    face.transform.localRotation = LaneModels.SignTilt;
                    face.rectTransform.sizeDelta = new Vector2(1.5f, 0.74f);
                    tag.transform.localPosition = new Vector3(0f, looks[0].tagHeight, 0f);
                    tag.transform.localScale = Vector3.one * tagScale;
                }

                var filter = part.GetComponent<MeshFilter>();
                var renderer = part.GetComponent<MeshRenderer>();
                if (!filter.sharedMesh) filter.sharedMesh = meshes[looks[0].model + 0];
                if (!renderer.sharedMaterial) renderer.sharedMaterial = painted;
                if (!glowMesh.sharedMesh) glowMesh.sharedMesh = rim;
                so.FindProperty("model").objectReferenceValue = filter;

                var list = so.FindProperty("looks");
                bool rewrite = list.arraySize != looks.Length;
                foreach (var look in looks)
                    if (!rewrite) rewrite = !Lists(list, look.type); // a kind is missing, so another is doubled
                if (rewrite) list.arraySize = looks.Length;
                for (int i = 0; i < looks.Length; i++)
                {
                    var item = list.GetArrayElementAtIndex(i);
                    if (rewrite)
                    {
                        item.FindPropertyRelative("type").intValue = (int)looks[i].type;
                        item.FindPropertyRelative("tagHeight").floatValue = looks[i].tagHeight;
                    }
                    // By the entry's own kind: the entries may have been reordered in the Inspector.
                    var kind = (UpgradeType)item.FindPropertyRelative("type").intValue;
                    string model = Array.Find(looks, l => l.type == kind).model;
                    var stages = item.FindPropertyRelative("stages");
                    stages.arraySize = Stages;
                    for (int s = 0; s < Stages; s++)
                    {
                        var slot = stages.GetArrayElementAtIndex(s);
                        if (rewrite || !slot.objectReferenceValue) slot.objectReferenceValue = meshes[model + s];
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                if (!crate.IsWired) throw new Exception(path + ": the crate is not fully wired after the build");
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool Lists(SerializedProperty list, UpgradeType kind)
        {
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("type").intValue == (int)kind) return true;
            return false;
        }

        /// <summary>The rim material a prefab has lost: the one on disk, or a new one.</summary>
        static Material RimMaterial(string path, Color color)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            RestRim(material, color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>The rim at rest is a plain painted surface; the crate adds emission to it for a moment on every hit.</summary>
        static void RestRim(Material material, Color color)
        {
            material.SetColor("_BaseColor", color);
            material.SetColor("_EmissionColor", Color.black);
            material.EnableKeyword("_EMISSION");
            material.SetFloat("_Smoothness", Smoothness);
            EditorUtility.SetDirty(material);
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{Meshes}/Lane_{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!existing)
            {
                mesh.name = "Lane_" + name;
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            // Set through the mesh API, so what is already on the GPU is replaced too.
            existing.Clear();
            existing.indexFormat = mesh.indexFormat;
            existing.SetVertices(mesh.vertices);
            existing.SetNormals(mesh.normals);
            existing.SetUVs(0, mesh.uv);
            existing.SetTriangles(mesh.triangles, 0);
            existing.RecalculateBounds();
            UnityEngine.Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
            return existing;
        }

        static Texture2D SavePalette(List<string> colors, string path)
        {
            const int size = PaletteGrid * PaletteCell;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int i = y / PaletteCell * PaletteGrid + x / PaletteCell;
                    var colour = Color.black;
                    if (i < colors.Count) ColorUtility.TryParseHtmlString(colors[i], out colour);
                    pixels[y * size + x] = colour;
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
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
            importer.maxTextureSize = size;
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
            if (!material.GetTexture("_BaseMap"))
            {
                material.SetTexture("_BaseMap", palette);
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
