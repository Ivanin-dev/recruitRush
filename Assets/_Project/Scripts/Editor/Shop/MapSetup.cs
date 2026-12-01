using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    /// <summary>
    /// Builds the Airfield map from code: meshes, a palette and a dry grass texture, two materials, the decor prefabs,
    /// the card picture and the empty fields of Map_Airfield. Everything is our own work and committed. Running it
    /// again rebuilds meshes, textures (with their import settings) and the card picture in place; prefabs, materials
    /// and filled def fields are kept, so tuning made on them in the Inspector survives. An emptied def field is
    /// filled again.
    /// </summary>
    public static partial class MapSetup
    {
        const string Root = "Assets/_Project";
        const string Materials = Root + "/Materials/World/Airfield";
        const string Textures = Root + "/Textures/Airfield";
        const string Meshes = Root + "/Meshes/Airfield";
        const string Prefabs = Root + "/Prefabs/Decor/Airfield";
        const string DefPath = Root + "/Data/Shop/Map_Airfield.asset";
        const string CampGround = Root + "/Materials/World/M_World_Sand.mat";
        const string GameScene = Root + "/Scenes/Game.unity";

        const int PaletteGrid = 8, PaletteCell = 4, GrassSize = 256;
        static readonly Color32 GrassBase = new(0x77, 0x71, 0x4F, 255);
        // One texture tile is 12 m on the 120 x 240 m ground.
        static readonly Vector2 GrassTiling = new(10f, 20f);

        [MenuItem("Recruit Rush/Shop/Maps/Build Airfield")]
        public static void BuildAirfield()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SHOP] Stop Play Mode before building the airfield.");
                return;
            }
            var def = AssetDatabase.LoadAssetAtPath<MapDef>(DefPath);
            var sand = AssetDatabase.LoadAssetAtPath<Material>(CampGround);
            if (!def || !sand) throw new Exception($"{DefPath} or {CampGround} is missing");
            foreach (var folder in new[] { Materials, Textures, Meshes, Prefabs }) EnsureFolder(folder);

            var models = new AirfieldModels();
            var colors = new List<string>();
            var meshes = new Mesh[AirfieldModels.Names.Length];
            for (int i = 0; i < meshes.Length; i++)
                meshes[i] = SaveMesh(models.Build(i, colors, PaletteGrid), AirfieldModels.Names[i]);
            if (colors.Count > PaletteGrid * PaletteGrid) throw new Exception("The airfield palette is full");

            var palette = SaveTexture(Palette(colors), Textures + "/T_Airfield_Palette.png", importer =>
            {
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 32;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            });
            var grassTexture = SaveTexture(Grass(), Textures + "/T_Airfield_Grass.png", importer =>
            {
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.maxTextureSize = GrassSize;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
            });
            var painted = SaveMaterial(Materials + "/M_Airfield_Props.mat", palette, Vector2.one, 0.08f);
            var grass = SaveMaterial(Materials + "/M_Airfield_Grass.mat", grassTexture, GrassTiling, 0.04f);

            var prefabs = new Dictionary<string, GameObject>();
            for (int i = 0; i < meshes.Length; i++)
                prefabs[AirfieldModels.Names[i]] = SavePrefab(AirfieldModels.Names[i], meshes[i], painted);

            if (def.materials == null || def.materials.Length == 0)
                def.materials = new[] { new MapDef.MaterialSwap { from = sand, to = grass } };
            if (!def.tower) def.tower = prefabs["Windsock"];
            if (!def.barracks) def.barracks = prefabs["Hangar"];
            if (def.props == null || def.props.Length == 0)
            {
                WorldBuilder.Prop Kind(string name, int copies, float from, float to) =>
                    new() { prefab = prefabs[name], copies = copies, scale = new Vector2(from, to) };
                def.props = new[]
                {
                    Kind("SingleBarrel", 3, 0.95f, 1.1f), Kind("BarrelGroup", 2, 0.9f, 1.05f),
                    Kind("BarrelStack", 1, 0.9f, 1.05f), Kind("SandbagArc", 2, 0.85f, 1.05f),
                    Kind("CrateStack", 2, 0.9f, 1.1f), Kind("Tarp", 2, 0.8f, 1f), Kind("Wheels", 2, 0.95f, 1.15f),
                    Kind("Propeller", 1, 0.95f, 1.1f), Kind("TailWreck", 1, 0.85f, 0.95f),
                    Kind("WingWreck", 1, 0.8f, 0.9f), Kind("Tuft", 3, 0.8f, 1.3f)
                };
            }
            if (def.farRocks == null || def.farRocks.Length == 0)
                def.farRocks = new[] { prefabs["Tuft"], prefabs["Stones"] };
            // The picture takes its ambient light from the open scene, so it is only drawn with the game's.
            const string iconPath = Textures + "/Icon_map_airfield.png";
            var icon = EditorSceneManager.GetActiveScene().path == GameScene
                ? SaveIcon(Diorama(def.barracks, def.tower, grass), iconPath)
                : AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            if (!icon) Debug.LogWarning($"[SHOP] Open {GameScene} and build again to draw the airfield card picture.");
            if (!def.icon) def.icon = icon;
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssetIfDirty(def);
            Debug.Log($"[SHOP] Airfield built: {meshes.Length} models, {colors.Count} colours.");
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{Meshes}/Air_{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!existing)
            {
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

        static Texture2D SaveTexture(byte[] png, string path, Action<TextureImporter> settings)
        {
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.npotScale = TextureImporterNPOTScale.None;
            settings(importer);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material SaveMaterial(string path, Texture2D texture, Vector2 tiling, float smoothness)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
            {
                if (!material.GetTexture("_BaseMap")) // the texture was deleted and drawn anew
                {
                    material.SetTexture("_BaseMap", texture);
                    EditorUtility.SetDirty(material);
                    AssetDatabase.SaveAssetIfDirty(material);
                }
                return material;
            }
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        /// <summary>The code places the root; the visible mesh is a child, as in the other roadside prefabs.</summary>
        static GameObject SavePrefab(string name, Mesh mesh, Material material)
        {
            string path = $"{Prefabs}/DecorAir{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return Repair(path, mesh, material);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("DecorAir" + name);
                EditorSceneManager.MoveGameObjectToScene(root, scene);
                var child = new GameObject("Mesh");
                EditorSceneManager.MoveGameObjectToScene(child, scene);
                child.transform.SetParent(root.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                child.AddComponent<MeshRenderer>().sharedMaterial = material;
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>Gives a kept prefab back a mesh or material that was deleted and built anew.</summary>
        static GameObject Repair(string path, Mesh mesh, Material material)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool lost = false;
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    if (!filter.sharedMesh)
                    {
                        filter.sharedMesh = mesh;
                        lost = true;
                    }
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    if (!renderer.sharedMaterial)
                    {
                        renderer.sharedMaterial = material;
                        lost = true;
                    }
                if (lost) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static byte[] Palette(List<string> colors)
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
            return Png(pixels, size);
        }

        /// <summary>Dry grass: soft irregular patches and short blades over the ground colour, tileable.</summary>
        static byte[] Grass()
        {
            const int n = GrassSize;
            Color basic = GrassBase;
            Color dry = Color.Lerp(basic, new Color32(0xAE, 0x9F, 0x70, 255), 0.42f);
            Color deep = Color.Lerp(basic, new Color32(0x58, 0x55, 0x33, 255), 0.36f);
            var pixels = new Color[n * n];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = basic;
            var random = new System.Random(3);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            void Blend(int x, int y, Color colour, float weight)
            {
                int i = (y % n + n) % n * n + (x % n + n) % n;
                pixels[i] = Color.Lerp(pixels[i], colour, weight);
            }

            for (int s = 0; s < 150; s++)
            {
                int cx = random.Next(n), cy = random.Next(n);
                float rx = Next(7f, 30f), ry = rx * Next(0.45f, 0.9f), turn = Next(0f, 3.14f);
                float p1 = Next(0f, 6.3f), p2 = Next(0f, 6.3f), alpha = Next(0.22f, 0.55f);
                var colour = random.NextDouble() < 0.5 ? dry : deep;
                int reach = (int)(rx * 1.5f) + 1;
                for (int y = -reach; y <= reach; y++)
                    for (int x = -reach; x <= reach; x++)
                    {
                        float u = x * Mathf.Cos(turn) + y * Mathf.Sin(turn), v = -x * Mathf.Sin(turn) + y * Mathf.Cos(turn);
                        float a = Mathf.Atan2(v / ry, u / rx);
                        float distance = Mathf.Sqrt(u * u / (rx * rx) + v * v / (ry * ry)) *
                                         (1f + 0.22f * Mathf.Sin(3f * a + p1) + 0.14f * Mathf.Sin(7f * a + p2));
                        float w = Mathf.Clamp01((1f - distance) / 0.4f);
                        if (w > 0f) Blend(cx + x, cy + y, colour, w * alpha);
                    }
            }
            for (int s = 0; s < 2600; s++)
            {
                int x = random.Next(n), y = random.Next(n), length = random.Next(2, 6);
                float lean = Next(-0.6f, 0.6f), alpha = Next(0.2f, 0.5f);
                var colour = random.NextDouble() < 0.5 ? dry : deep;
                for (int k = 0; k < length; k++) Blend(x + Mathf.RoundToInt(k * lean), y + k, colour, alpha);
            }
            var packed = Array.ConvertAll(pixels, c => (Color32)c);
            return Png(packed, n);
        }

        static byte[] Png(Color32[] pixels, int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            var png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            return png;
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
