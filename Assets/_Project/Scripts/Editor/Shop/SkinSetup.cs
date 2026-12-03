using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace RecruitRush.EditorTools
{
    /// <summary>Stops a build that would ship a skin without its files (a clone before the skins are built).</summary>
    class SkinBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            foreach (var name in new[] { "Guardsman", "Hussar", "Winged" })
            {
                var def = AssetDatabase.LoadAssetAtPath<SkinDef>($"Assets/_Project/Data/Shop/Skin_{name}.asset");
                bool built = def && def.material && def.material.mainTexture && def.soldier.head &&
                             def.commander.head && def.commander.back && def.icon &&
                             (name == "Guardsman" || def.soldier.back);
                if (!built)
                    throw new BuildFailedException(
                        $"[SHOP] The {name} skin is not built: run Recruit Rush/Shop/Skins/Build All Skins.");
            }
        }
    }

    /// <summary>
    /// Builds the shop skins: a repainted copy of the unit atlas, head and back meshes, a material, and the slots of
    /// the player's unit prefabs. Running it again rebuilds the same assets in place.
    /// The atlas copy and the head meshes (they keep the pack's face) derive from the Toony Tiny pack, so everything
    /// built here is git-ignored: a clone has all of a skin or none of it. Run the build once after a fresh clone (it
    /// points the skin's def at the new files; that change of the def is not worth committing).
    /// </summary>
    public static partial class SkinSetup
    {
        const string Root = "Assets/_Project";
        const string Pack = "Assets/ToonyTinyPeople/TT_ww1_demo/models";
        const string PackModel = Pack + "/TT_ww1_demo_british_A.FBX";
        const string PackAtlas = Pack + "/Materials/TT_ww1_demo_texture.tga";
        const string PackMaterial = Pack + "/Materials/TT_WW1_demo_material.mat";
        const string Materials = Root + "/Materials/Skins";
        const string Textures = Root + "/Textures/Skins";
        const string Meshes = Root + "/Meshes/Skins";

        [MenuItem("Recruit Rush/Shop/Skins/Build All Skins")]
        public static void BuildAll()
        {
            BuildGuardsman();
            BuildHussar();
            BuildWinged();
            BuildIcons();
        }

        [MenuItem("Recruit Rush/Shop/Skins/Build Guardsman")]
        public static void BuildGuardsman()
        {
            var def = StartBuild("Skin_Guardsman");
            if (!def) return;
            var parts = Parts();
            var texture = GuardsmanAtlas(parts.body, Textures + "/T_Skin_Guardsman.png");
            var material = SkinMaterial(Materials + "/M_Skin_Guardsman.mat", texture);

            def.material = material;
            def.soldier = new SkinDef.Look { head = Save(GuardsmanHead(parts.head, false), "Guardsman_Soldier_Head") };
            def.commander = new SkinDef.Look
            {
                head = Save(GuardsmanHead(parts.head, true), "Guardsman_Commander_Head"),
                back = Save(Pennant(), "Guardsman_Commander_Back")
            };
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssetIfDirty(def);
            Debug.Log("[SHOP] Guardsman built.");
        }

        /// <summary>The skin's def, with the output folders ready; null while in Play Mode.</summary>
        static SkinDef StartBuild(string defName)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SHOP] Stop Play Mode before building skins.");
                return null;
            }
            var def = AssetDatabase.LoadAssetAtPath<SkinDef>($"{Root}/Data/Shop/{defName}.asset");
            if (!def) throw new Exception(defName + ".asset is missing: run Create Missing Shop Assets");
            PrepareFolders();
            return def;
        }

        static void PrepareFolders()
        {
            EnsureFolder(Materials);
            EnsureFolder(Textures);
            EnsureFolder(Meshes);
            // Nested ignore files keep the pack derivatives out of the public repository. The files that are all ours
            // go with them: a skin with only some of its parts would be sold broken.
            Ignore(Textures, "T_Skin_*.png", "T_Skin_*.png.meta", "Icon_*.png", "Icon_*.png.meta");
            Ignore(Meshes, "*.asset", "*.asset.meta");
            Ignore(Materials, "M_Skin_*.mat", "M_Skin_*.mat.meta");
        }

        // ---- Unit prefabs ----

        [MenuItem("Recruit Rush/Shop/Skins/Wire Unit Prefabs")]
        public static void WireUnitPrefabs()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SHOP] Stop Play Mode before wiring the unit prefabs.");
                return;
            }
            Wire(Root + "/Prefabs/Units/SoldierUnit.prefab", SoldierView.Wears.Soldier);
            Wire(Root + "/Prefabs/Units/CommanderUnit.prefab", SoldierView.Wears.Commander);
        }

        static void Wire(string path, SoldierView.Wears wears)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view = root.GetComponent<SoldierView>();
                SkinnedMeshRenderer body = null;
                MeshFilter head = null;
                var uniform = new List<Renderer>();
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "HeadExtra" || r.name == "BackSlot") continue;
                    uniform.Add(r);
                    if (r is SkinnedMeshRenderer skinned) body = skinned;
                    else if (r.name.StartsWith("Head")) head = r.GetComponent<MeshFilter>();
                }
                if (!view || !body || !head) throw new Exception(path + ": no SoldierView, body or head");

                int spine = Array.FindIndex(body.bones, b => b.name == "Bip001 Spine");
                if (spine < 0) throw new Exception(path + ": no spine bone");
                var packMaterial = AssetDatabase.LoadAssetAtPath<Material>(PackMaterial);
                var headRenderer = head.GetComponent<MeshRenderer>();
                var extra = Slot(head.transform.parent, "HeadExtra", headRenderer, packMaterial);
                // A back mesh is modelled in the body mesh's space; the bind pose maps that space onto the bone.
                var back = Slot(body.bones[spine], "BackSlot", headRenderer, packMaterial);
                var bind = body.sharedMesh.bindposes[spine];
                back.transform.localPosition = bind.GetColumn(3);
                back.transform.localRotation = bind.rotation;
                back.transform.localScale = bind.lossyScale;
                // Two hundred soldiers' back pieces would double their cost in the shadow pass for a shadow that
                // falls inside their own.
                if (wears == SoldierView.Wears.Soldier)
                    back.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

                var so = new SerializedObject(view);
                so.FindProperty("wears").enumValueIndex = (int)wears;
                var list = so.FindProperty("uniform");
                list.arraySize = uniform.Count;
                for (int i = 0; i < uniform.Count; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = uniform[i];
                so.FindProperty("head").objectReferenceValue = head;
                so.FindProperty("headExtra").objectReferenceValue = extra;
                so.FindProperty("back").objectReferenceValue = back;
                so.ApplyModifiedPropertiesWithoutUndo();
                if (!view.IsWired) throw new Exception(path + ": SoldierView is not wired");
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[SHOP] {path} wears the {wears} look ({uniform.Count} uniform renderers).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>An empty, switched-off mesh slot that renders like the head does.</summary>
        static MeshFilter Slot(Transform parent, string name, MeshRenderer like, Material material)
        {
            var t = parent.Find(name);
            if (!t)
            {
                t = new GameObject(name).transform;
                t.SetParent(parent, false);
            }
            t.gameObject.layer = like.gameObject.layer;
            var filter = t.GetComponent<MeshFilter>();
            if (!filter) filter = t.gameObject.AddComponent<MeshFilter>();
            var r = t.GetComponent<MeshRenderer>();
            if (!r) r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = like.shadowCastingMode;
            r.receiveShadows = like.receiveShadows;
            r.lightProbeUsage = like.lightProbeUsage;
            r.reflectionProbeUsage = like.reflectionProbeUsage;
            r.enabled = false;
            return filter;
        }

        static (Mesh head, Mesh body) Parts()
        {
            Mesh head = null, body = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(PackModel))
            {
                if (o is not Mesh m) continue;
                if (m.name == "Head_british_B") head = m;
                else if (m.name == "Body_british_A") body = m;
            }
            if (!head || !body)
                throw new Exception("The Toony Tiny pack model is missing: skins are built from it.");
            return (head, body);
        }

        // ---- Atlas ----

        /// <summary>The pack atlas is 256 px; the copy is twice that, so painted straps keep clean edges.</summary>
        const int Size = 512, Scale = Size / 256;

        // Rectangles of the new geometry's colours, in 256-px atlas units from the top left. No pack mesh the squad
        // wears maps here.
        static readonly RectInt Fur = new(200, 164, 52, 60);
        static readonly RectInt Brass = new(200, 228, 12, 12);
        static readonly RectInt White = new(214, 228, 38, 12);
        static readonly RectInt Plum = new(200, 242, 12, 12);
        static readonly RectInt Pole = new(214, 242, 12, 12);

        static readonly Color32 Tunic = Hex(0x6B2D6E), Cream = Hex(0xE6DCC0), Trim = Hex(0x8D7743);
        static readonly Color32 Pack1 = Hex(0x4C2150), Trousers = Hex(0x2B2433), Leather = Hex(0x1E1A20);
        static readonly Color32 Boot = Hex(0x161317), Gaiter = Hex(0xCFC5AA);

        static Texture2D GuardsmanAtlas(Mesh body, string path)
        {
            var px = LoadAtlas();

            // Tunic tile: back panel x 0..37, front and sides x 37..81. Skin at the collar stays.
            Repaint(px, new RectInt(0, 81, 81, 84), (c, x, y) =>
            {
                if (IsSkin(c)) return c;
                if (x < 37) return Shade(Tunic, c.r >= 135 ? 1f : Lum(c) / 81f);
                if (c.r >= 135) return x >= 72 ? Trim : Cream; // straps and belt; buttons by the right edge
                return Shade(Tunic, Mathf.Min(1.22f, Lum(c) / 81f));
            });
            // One flat swatch per body part, in a column.
            Repaint(px, new RectInt(81, 94, 14, 13), (c, x, y) => IsSkin(c) ? c : Shade(Tunic, 0.92f)); // sleeves
            Repaint(px, new RectInt(81, 107, 14, 13), (c, x, y) => Trousers);
            Repaint(px, new RectInt(81, 120, 14, 13), (c, x, y) => Boot);
            Repaint(px, new RectInt(81, 133, 14, 15), (c, x, y) => Shade(Gaiter, Lum(c) / 100f));
            // Back pack and hip pouches.
            Repaint(px, new RectInt(95, 81, 29, 27), (c, x, y) => c.r < 90 ? c : Shade(Pack1, c.r >= 170 ? 1.12f : 1f));
            Repaint(px, new RectInt(95, 108, 29, 18), (c, x, y) => c.r < 90 ? c : Shade(Leather, Lum(c) / 125f));

            PaintCrossBelts(px, body);

            // Colours of the new meshes. The fur is lighter at the crown and streaked, so the tall black cap keeps
            // its shape against the road.
            Fill(px, new RectInt(196, 160, 60, 96), Hex(0x1A171D));
            Fill(px, Fur, (u, v, x, y) =>
            {
                var c = Color.Lerp(Hex(0x0F0D12), Hex(0x2B2630), Mathf.SmoothStep(0f, 1f, 1f - v));
                // The noise repeats across the width, so the seam of the wrapped cap doesn't show.
                float strand = Noise(u * 34f, v * 7f, 34) - 0.5f;
                return c * (1f + strand * 0.32f);
            });
            Fill(px, Brass, Hex(0x8D7743));
            Fill(px, White, (u, v, x, y) => Color.Lerp(Hex(0xFBF7EA), Hex(0xD8D0BA), v));
            Fill(px, Plum, Tunic);
            Fill(px, Pole, Hex(0x4A372C));
            return SaveAtlas(px, path);
        }

        /// <summary>The pack atlas at twice its size, rows from the top.</summary>
        static Color32[] LoadAtlas()
        {
            var source = ReadTga(PackAtlas, out int w, out int h);
            if (w != 256 || h != 256) throw new Exception("Unexpected pack atlas size " + w + "x" + h);
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                px[y * Size + x] = source[y / Scale * w + x / Scale];
            return px;
        }

        static Texture2D SaveAtlas(Color32[] px, string path)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var flipped = new Color32[px.Length];
            for (int y = 0; y < Size; y++)
                Array.Copy(px, y * Size, flipped, (Size - 1 - y) * Size, Size);
            tex.SetPixels32(flipped);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var packImporter = (TextureImporter)AssetImporter.GetAtPath(PackAtlas);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = packImporter.wrapMode;
            importer.maxTextureSize = Size;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Two cream belts crossing on the back, and a waist belt.</summary>
        static void PaintCrossBelts(Color32[] px, Mesh body)
        {
            // Mesh space: x across, y towards the back, z up.
            Vector2 a = new(-0.22f, 0.99f), b = new(0.18f, 0.6f), c = new(0.22f, 0.99f), d = new(-0.18f, 0.6f);
            PaintTorso(px, body, true, Cream, (at, panel) =>
            {
                var flat = new Vector2(at.x, at.z);
                float inside = 0.042f - Mathf.Min(Distance(flat, a, b), Distance(flat, c, d));
                if (panel) inside = Mathf.Max(inside, 0.0325f - Mathf.Abs(at.z - 0.5525f)); // waist belt
                return inside;
            });
        }

        /// <summary>
        /// Paints on the chest or on the back through the model: every texel of a torso triangle facing that way is
        /// coloured by where it sits on the body, so lines run unbroken over the pack.
        /// </summary>
        /// <param name="inside">How deep inside the painted shape a point is, in mesh units (negative = outside).
        /// The flag is false on the back pack, true on the coat itself.</param>
        static void PaintTorso(Color32[] px, Mesh body, bool back, Color32 colour, Func<Vector3, bool, float> inside)
        {
            var v = body.vertices;
            var uv = body.uv;
            var n = body.normals;
            var tri = body.triangles;
            // How much of each texel the shape covers, so its edges are smooth.
            var cover = new float[Size * Size];
            for (int i = 0; i < tri.Length; i += 3)
            {
                int i0 = tri[i], i1 = tri[i + 1], i2 = tri[i + 2];
                float facing = (n[i0].y + n[i1].y + n[i2].y) / 3f;
                if (back ? facing < 0.4f : facing > -0.1f) continue;
                Vector2 mid = (uv[i0] + uv[i1] + uv[i2]) / 3f;
                float mx = mid.x * 256f, my = (1f - mid.y) * 256f;
                bool panel = (back ? mx < 37f : mx >= 37f && mx < 81f) && my > 81f && my < 165f;
                bool pack = back && mx > 96f && mx < 114f && my > 81f && my < 108f;
                if (!panel && !pack) continue;

                Vector2 P(int k) => new(uv[k].x * Size, (1f - uv[k].y) * Size);
                Vector2 p0 = P(i0), p1 = P(i1), p2 = P(i2);
                float area = Cross(p1 - p0, p2 - p0);
                if (Mathf.Abs(area) < 0.5f) continue;
                int x0 = Mathf.FloorToInt(Mathf.Min(p0.x, p1.x, p2.x)) - 1, x1 = Mathf.CeilToInt(Mathf.Max(p0.x, p1.x, p2.x)) + 1;
                int y0 = Mathf.FloorToInt(Mathf.Min(p0.y, p1.y, p2.y)) - 1, y1 = Mathf.CeilToInt(Mathf.Max(p0.y, p1.y, p2.y)) + 1;
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var q = new Vector2(x + 0.5f, y + 0.5f);
                    float w0 = Cross(p1 - q, p2 - q) / area, w1 = Cross(p2 - q, p0 - q) / area, w2 = 1f - w0 - w1;
                    if (w0 < -0.06f || w1 < -0.06f || w2 < -0.06f || x < 0 || y < 0 || x >= Size || y >= Size) continue;
                    Vector3 at = v[i0] * w0 + v[i1] * w1 + v[i2] * w2;
                    const float edge = 0.012f; // about a texel on the model
                    cover[y * Size + x] = Mathf.Max(cover[y * Size + x], Mathf.Clamp01(inside(at, panel) / edge + 0.5f));
                }
            }
            for (int i = 0; i < cover.Length; i++)
                if (cover[i] > 0f) px[i] = Color32.Lerp(px[i], colour, cover[i]);
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            return Vector2.Distance(p, a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude));
        }

        static void Repaint(Color32[] px, RectInt r, Func<Color32, int, int, Color32> paint)
        {
            for (int y = r.yMin * Scale; y < r.yMax * Scale; y++)
            for (int x = r.xMin * Scale; x < r.xMax * Scale; x++)
                px[y * Size + x] = paint(px[y * Size + x], x / Scale, y / Scale);
        }

        static void Fill(Color32[] px, RectInt r, Color32 c) => Repaint(px, r, (_, _, _) => c);

        /// <summary>Paints a rectangle from its local 0..1 coordinates (v grows downwards) and pixel position.</summary>
        static void Fill(Color32[] px, RectInt r, Func<float, float, int, int, Color> paint)
        {
            for (int y = r.yMin * Scale; y < r.yMax * Scale; y++)
            for (int x = r.xMin * Scale; x < r.xMax * Scale; x++)
            {
                Color c = paint((x / (float)Scale - r.x) / r.width, (y / (float)Scale - r.y) / r.height, x, y);
                c.a = 1f;
                px[y * Size + x] = c;
            }
        }

        /// <summary>Smooth 0..1 value noise that repeats every <paramref name="period"/> cells across.</summary>
        static float Noise(float x, float y, int period)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float tx = Mathf.SmoothStep(0f, 1f, x - x0), ty = Mathf.SmoothStep(0f, 1f, y - y0);
            int a = (x0 % period + period) % period, b = (a + 1) % period;
            return Mathf.Lerp(Mathf.Lerp(Hash(a, y0), Hash(b, y0), tx),
                Mathf.Lerp(Hash(a, y0 + 1), Hash(b, y0 + 1), tx), ty);
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                return (n ^ (n >> 16)) % 1000u / 999f;
            }
        }

        static Color32 Hex(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        static float Lum(Color32 c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
        static bool IsSkin(Color32 c) => c.r > 190 && c.g > 100 && c.b < 150;

        static Color32 Shade(Color32 c, float k) => new((byte)Mathf.Clamp(c.r * k, 0f, 255f),
            (byte)Mathf.Clamp(c.g * k, 0f, 255f), (byte)Mathf.Clamp(c.b * k, 0f, 255f), 255);

        /// <summary>The source TGA itself (24 bit, plain or run-length), so import compression doesn't smear it.</summary>
        static Color32[] ReadTga(string path, out int w, out int h)
        {
            var d = File.ReadAllBytes(path);
            int type = d[2], bytes = d[16] / 8;
            w = d[12] | d[13] << 8;
            h = d[14] | d[15] << 8;
            if (d[1] != 0 || (type != 2 && type != 10) || bytes < 3)
                throw new Exception("Unexpected TGA format in " + path);
            var px = new Color32[w * h];
            int o = 18 + d[0], i = 0;
            Color32 Read()
            {
                var c = new Color32(d[o + 2], d[o + 1], d[o], 255);
                o += bytes;
                return c;
            }
            while (i < px.Length)
            {
                if (type == 2)
                {
                    px[i++] = Read();
                    continue;
                }
                int head = d[o++], count = (head & 127) + 1;
                if ((head & 128) != 0)
                {
                    var c = Read();
                    for (int k = 0; k < count; k++) px[i++] = c;
                }
                else
                    for (int k = 0; k < count; k++) px[i++] = Read();
            }
            if ((d[17] & 32) == 0) // stored bottom row first
                for (int y = 0; y < h / 2; y++)
                for (int x = 0; x < w; x++)
                    (px[y * w + x], px[(h - 1 - y) * w + x]) = (px[(h - 1 - y) * w + x], px[y * w + x]);
            return px;
        }

        static Material SkinMaterial(string path, Texture2D texture)
        {
            var pack = AssetDatabase.LoadAssetAtPath<Material>(PackMaterial);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(pack) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.CopyPropertiesFromMaterial(pack);
            mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        // ---- Meshes ----

        /// <summary>Smooth surfaces collected into one mesh.</summary>
        class Shape
        {
            public readonly List<Vector3> v = new();
            public readonly List<Vector3> n = new();
            public readonly List<Vector2> uv = new();
            public readonly List<int> t = new();

            /// <summary>
            /// A grid of points (rows of equal length) as a smooth sheet. <paramref name="outward"/> says which way
            /// a point's surface should face.
            /// </summary>
            public void Grid(Vector3[][] rows, RectInt cell, Func<Vector3, int, Vector3> outward, bool closed)
            {
                int height = rows.Length, width = rows[0].Length;
                int columns = closed ? width + 1 : width; // a closed ring repeats its first point for the uv seam
                int first = v.Count;
                var normals = new Vector3[height * columns];
                var faces = new List<int>();
                for (int r = 0; r < height; r++)
                for (int c = 0; c < columns; c++)
                {
                    v.Add(rows[r][c % width]);
                    float a = c / (float)(columns - 1), b = r / (float)(height - 1);
                    // Half a texel in from the cell's edges.
                    uv.Add(new Vector2((cell.x + 0.5f + a * (cell.width - 1)) / 256f,
                        1f - (cell.y + 0.5f + (1f - b) * (cell.height - 1)) / 256f));
                }
                void AddFace(int i, int j, int k, int row)
                {
                    Vector3 p = v[first + i], q = v[first + j], s = v[first + k];
                    var normal = Vector3.Cross(q - p, s - p);
                    if (normal.sqrMagnitude < 1e-12f) return;
                    if (Vector3.Dot(normal, outward((p + q + s) / 3f, row)) < 0f)
                    {
                        (j, k) = (k, j);
                        normal = -normal;
                    }
                    faces.Add(i);
                    faces.Add(j);
                    faces.Add(k);
                    normals[i] += normal;
                    normals[j] += normal;
                    normals[k] += normal;
                }
                for (int r = 0; r + 1 < height; r++)
                for (int c = 0; c + 1 < columns; c++)
                {
                    int i = r * columns + c;
                    AddFace(i, i + 1, i + columns + 1, r);
                    AddFace(i, i + columns + 1, i + columns, r);
                }
                if (closed)
                    for (int r = 0; r < height; r++)
                    {
                        var sum = normals[r * columns] + normals[r * columns + width];
                        normals[r * columns] = normals[r * columns + width] = sum;
                    }
                // A row collapsed into one point (a tip) shares one normal.
                for (int r = 0; r < height; r++)
                {
                    var row = rows[r];
                    if (!Array.TrueForAll(row, p => (p - row[0]).sqrMagnitude < 1e-10f)) continue;
                    var sum = Vector3.zero;
                    for (int c = 0; c < columns; c++) sum += normals[r * columns + c];
                    for (int c = 0; c < columns; c++) normals[r * columns + c] = sum;
                }
                foreach (var normal in normals) n.Add(normal.normalized);
                foreach (var i in faces) t.Add(first + i);
            }

            /// <summary>
            /// A round body along a path: radius per point, tips where it is zero. <paramref name="tufts"/> ruffles
            /// the surface, point by point, like feathers.
            /// </summary>
            public void Tube(Vector3[] path, float[] radius, int sides, RectInt cell, float flatten = 1f,
                float tufts = 0f)
            {
                var rows = new Vector3[path.Length][];
                for (int i = 0; i < path.Length; i++)
                {
                    var along = path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)];
                    var turn = Quaternion.FromToRotation(Vector3.forward, along.normalized);
                    rows[i] = new Vector3[sides];
                    for (int s = 0; s < sides; s++)
                    {
                        float a = s * Mathf.PI * 2f / sides;
                        float ruffle = 1f + ((i + s) % 2 == 0 ? tufts : -tufts);
                        rows[i][s] = path[i] +
                                     turn * new Vector3(Mathf.Cos(a) * flatten, Mathf.Sin(a), 0f) * (radius[i] * ruffle);
                    }
                }
                Grid(rows, cell, (p, r) => p - (path[r] + path[r + 1]) * 0.5f, true);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        /// <summary>The pack head without its helmet: the helmet's faces are the ones coloured from the swatches.</summary>
        static Shape Face(Mesh pack)
        {
            var shape = new Shape();
            var v = pack.vertices;
            var n = pack.normals;
            var uv = pack.uv;
            var tri = pack.triangles;
            var map = new Dictionary<int, int>();
            for (int i = 0; i < tri.Length; i += 3)
            {
                Vector2 mid = (uv[tri[i]] + uv[tri[i + 1]] + uv[tri[i + 2]]) / 3f;
                float x = mid.x * 256f, y = (1f - mid.y) * 256f;
                if (x >= 80f && x < 96f && y >= 140f && y < 170f) continue;
                for (int k = 0; k < 3; k++)
                {
                    int old = tri[i + k];
                    if (!map.TryGetValue(old, out int now))
                    {
                        map[old] = now = shape.v.Count;
                        shape.v.Add(v[old]);
                        shape.n.Add(n[old]);
                        shape.uv.Add(uv[old]);
                    }
                    shape.t.Add(now);
                }
            }
            if (shape.t.Count == 0 || shape.t.Count == tri.Length)
                throw new Exception("The pack head no longer splits into face and helmet.");
            return shape;
        }

        const int CapSides = 14;

        /// <summary>Face plus the bearskin cap; the commander's carries a white plume. Head space: z up, -y front.</summary>
        static Mesh GuardsmanHead(Mesh pack, bool commander)
        {
            var shape = Face(pack);
            // Levels of the cap from the rim to the crown: half width, half depth, centre (y), height front and back.
            // Kept low on purpose: a taller cap hides the coat and the crossed belts from the battle camera.
            float[,] levels =
            {
                { 0.268f, 0.305f, 0.021f, 0.062f, -0.100f }, // inner edge, so the rim has thickness
                { 0.314f, 0.350f, 0.021f, 0.070f, -0.095f },
                { 0.339f, 0.375f, 0.028f, 0.129f, -0.010f },
                { 0.344f, 0.378f, 0.037f, 0.225f, 0.159f },
                { 0.360f, 0.391f, 0.050f, 0.351f, 0.318f },
                { 0.357f, 0.384f, 0.061f, 0.459f, 0.444f },
                { 0.311f, 0.337f, 0.068f, 0.547f, 0.540f },
                { 0.202f, 0.220f, 0.076f, 0.607f, 0.604f },
                { 0f, 0f, 0.077f, 0.629f, 0.629f }
            };
            var rows = new Vector3[levels.GetLength(0)][];
            for (int r = 0; r < rows.Length; r++)
            {
                rows[r] = new Vector3[CapSides];
                for (int s = 0; s < CapSides; s++)
                {
                    // Starts at the back, where the seam of the wrapped fur sits.
                    float a = Mathf.PI * 0.5f + s * Mathf.PI * 2f / CapSides;
                    float back = (Mathf.Sin(a) + 1f) * 0.5f;
                    rows[r][s] = new Vector3(Mathf.Cos(a) * levels[r, 0],
                        levels[r, 2] + Mathf.Sin(a) * levels[r, 1],
                        Mathf.Lerp(levels[r, 3], levels[r, 4], Mathf.SmoothStep(0f, 1f, back)));
                }
            }
            // The band between the first two rows is the underside of the rim; the rest faces away from the axis.
            shape.Grid(rows, Fur, (p, r) => r == 0 ? Vector3.back : p - new Vector3(0f, 0.05f, 0.3f), true);

            ChinChain(shape, Brass);

            if (commander)
            {
                // Feather plume rising from the left side of the cap and curling back.
                var radius = new[]
                    { 0.030f, 0.075f, 0.112f, 0.136f, 0.148f, 0.146f, 0.134f, 0.115f, 0.090f, 0.058f, 0f };
                var path = new Vector3[radius.Length];
                for (int i = 0; i < path.Length; i++)
                    path[i] = Bezier(new Vector3(-0.365f, -0.01f, 0.28f), new Vector3(-0.565f, -0.05f, 1.00f),
                        new Vector3(-0.485f, 0.16f, 1.24f), new Vector3(-0.345f, 0.50f, 0.80f), i / (path.Length - 1f));
                shape.Tube(path, radius, 12, White, 0.85f, 0.16f);
                shape.Tube(new[]
                    {
                        new Vector3(-0.340f, -0.01f, 0.18f), new Vector3(-0.390f, -0.012f, 0.25f),
                        new Vector3(-0.405f, -0.014f, 0.32f), new Vector3(-0.410f, -0.016f, 0.35f)
                    },
                    new[] { 0f, 0.058f, 0.046f, 0f }, 8, Brass);
            }
            return shape.ToMesh(commander ? "Guardsman_Commander_Head" : "Guardsman_Soldier_Head");
        }

        /// <summary>Brass chin chain from one side of a cap's rim to the other, below the mouth.</summary>
        static void ChinChain(Shape shape, RectInt cell)
        {
            var half = new[]
            {
                new Vector3(0.296f, -0.085f, 0.030f), new Vector3(0.298f, -0.215f, -0.075f),
                new Vector3(0.225f, -0.318f, -0.150f), new Vector3(0.100f, -0.335f, -0.190f)
            };
            var chain = new List<Vector3>(half) { new(0f, -0.338f, -0.198f) };
            for (int i = half.Length - 1; i >= 0; i--) chain.Add(new Vector3(-half[i].x, half[i].y, half[i].z));
            var thin = new float[chain.Count];
            for (int i = 0; i < thin.Length; i++) thin[i] = 0.017f;
            shape.Tube(chain.ToArray(), thin, 3, cell);
        }

        /// <summary>
        /// The commander's colours: a white swallow-tailed pennant on a staff fixed behind the pack. Body space: z up,
        /// +y towards the back.
        /// </summary>
        static Mesh Pennant()
        {
            var shape = new Shape();
            Vector3 foot = new(0.25f, 0.40f, 0.55f), top = new(0.70f, 0.56f, 2.30f);
            Vector3 Staff(float k) => Bezier(foot, Vector3.Lerp(foot, top, 0.33f) + new Vector3(-0.015f, 0.045f, 0f),
                Vector3.Lerp(foot, top, 0.66f) + new Vector3(-0.01f, 0.035f, 0f), top, k);
            const int n = 8;
            var path = new Vector3[n];
            var radius = new float[n];
            for (int i = 0; i < n; i++)
            {
                path[i] = Staff(i / (n - 1f));
                radius[i] = i == 0 || i == n - 1 ? 0f : Mathf.Lerp(0.030f, 0.020f, i / (n - 1f));
            }
            shape.Tube(path, radius, 7, Pole);
            var up = (top - Staff(0.97f)).normalized;
            shape.Tube(new[] { top - up * 0.05f, top - up * 0.015f, top + up * 0.03f, top + up * 0.075f, top + up * 0.14f },
                new[] { 0f, 0.045f, 0.055f, 0.028f, 0f }, 8, Brass);

            // The cloth: rows from the lower to the upper edge, columns from the staff to the tails, rippling.
            const int columns = 11, rows = 7;
            Vector3 low = Staff(0.74f), high = Staff(0.965f);
            Vector3 Cloth(float along, float across, float side)
            {
                float tail = 1f - Mathf.Abs(across * 2f - 1f); // 1 in the middle of the height
                float length = 0.74f - 0.22f * tail;
                var hoist = Vector3.Lerp(low, high, across);
                float taper = 1f - 0.38f * along;
                float middle = Mathf.Lerp(low.z, high.z, 0.5f);
                var p = hoist + new Vector3(along * length, 0f, 0f);
                p.z = middle + (hoist.z - middle) * taper - 0.10f * along * along;
                p.y = Mathf.Lerp(hoist.y, Staff(0.85f).y, along) + Mathf.Sin(along * 7.2f) * 0.065f * along;
                return p + new Vector3(0f, side * 0.006f, 0f);
            }
            foreach (float side in new[] { 1f, -1f })
            {
                // Three horizontal bands: white, a plum stripe, white.
                var bands = new[] { (from: 0f, to: 0.38f, cell: White), (from: 0.38f, to: 0.62f, cell: Plum),
                    (from: 0.62f, to: 1f, cell: White) };
                foreach (var band in bands)
                {
                    var grid = new Vector3[rows / 2 + 1][];
                    for (int r = 0; r < grid.Length; r++)
                    {
                        grid[r] = new Vector3[columns];
                        for (int c = 0; c < columns; c++)
                            grid[r][c] = Cloth(c / (columns - 1f),
                                Mathf.Lerp(band.from, band.to, r / (grid.Length - 1f)), side);
                    }
                    shape.Grid(grid, band.cell, (_, _) => new Vector3(0f, side, 0f), false);
                }
            }
            return shape.ToMesh("Guardsman_Commander_Back");
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }

        /// <summary>Writes the mesh into its asset, keeping the asset (and everything that points at it) alive.</summary>
        static Mesh Save(Mesh mesh, string name)
        {
            string path = $"{Meshes}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!existing)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            // Set through the mesh API, so what is already on the GPU is replaced too.
            existing.Clear();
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

        static void Ignore(string folder, params string[] patterns)
        {
            string path = folder + "/.gitignore";
            string text = "# Built from the Toony Tiny pack by Recruit Rush/Shop/Skins: not published.\n" +
                          string.Join("\n", patterns) + "\n";
            if (!File.Exists(path) || File.ReadAllText(path) != text) File.WriteAllText(path, text);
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
