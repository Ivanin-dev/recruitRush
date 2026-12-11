using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    /// <summary>The map's own pictures, painted from simple shapes in pixel coordinates, origin bottom left.</summary>
    static partial class FrontSetup
    {
        const string ArtFolder = "Assets/_Project/Textures/UI/Front";

        delegate float Shape(Vector2 p);

        static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/{name}.png");

        static void BuildArt()
        {
            Directory.CreateDirectory(ArtFolder);
            Grain();
            Fortress();
            Flag();
            Trees();
            Hill();
            Village();
            River();
        }

        // ---------------- Shapes ----------------

        static Shape Circle(float x, float y, float r) => p => Vector2.Distance(p, new Vector2(x, y)) - r;

        static Shape Box(float x, float y, float w, float h, float round = 6f) => p =>
        {
            var d = new Vector2(Mathf.Abs(p.x - x) - w * 0.5f + round, Mathf.Abs(p.y - y) - h * 0.5f + round);
            return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - round;
        };

        static Shape Capsule(Vector2 a, Vector2 b, float r) => p =>
        {
            Vector2 pa = p - a, ba = b - a;
            return (pa - ba * Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude)).magnitude - r;
        };

        static Shape Join(params Shape[] shapes) => p =>
        {
            float d = float.MaxValue;
            foreach (var s in shapes) d = Mathf.Min(d, s(p));
            return d;
        };

        static Color Rgb(int hex, float alpha = 1f)
        {
            var c = UiTheme.Hex(hex);
            c.a = alpha;
            return c;
        }

        sealed class Canvas2D
        {
            public readonly int w, h;
            public readonly Color[] px;

            public Canvas2D(int w, int h)
            {
                this.w = w;
                this.h = h;
                px = new Color[w * h];
            }

            public void Fill(Shape shape, Color color, float soft = 1f)
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float a = Mathf.Clamp01(0.5f - shape(new Vector2(x + 0.5f, y + 0.5f)) / soft) * color.a;
                        if (a <= 0f) continue;
                        var under = px[y * w + x];
                        float total = a + under.a * (1f - a);
                        var mixed = (color * a + under * under.a * (1f - a)) / total;
                        mixed.a = total;
                        px[y * w + x] = mixed;
                    }
            }

            /// <summary>A chunky block: soft ground shadow, darker lip below, face on top.</summary>
            public void Solid(Shape shape, int face, int lip, float depth = 12f)
            {
                Fill(p => shape(p + new Vector2(-6f, depth + 10f)), Rgb(0x2A1E10, 0.28f), 18f);
                Fill(p => shape(p + new Vector2(0f, depth)), Rgb(lip));
                Fill(shape, Rgb(face));
            }
        }

        static void Save(Canvas2D canvas, string name, bool tiled = false)
        {
            var texture = new Texture2D(canvas.w, canvas.h, TextureFormat.RGBA32, false);
            texture.SetPixels(canvas.px);
            var path = $"{ArtFolder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // ---------------- Pictures ----------------

        // Speckle plus the faint grid of a staff map; both repeat with the tile.
        static void Grain()
        {
            var c = new Canvas2D(256, 256);
            var random = new System.Random(7);
            for (int i = 0; i < c.px.Length; i++)
            {
                float v = (float)random.NextDouble();
                c.px[i] = v > 0.5f ? new Color(1f, 0.97f, 0.88f, (v - 0.5f) * 0.14f)
                    : new Color(0.3f, 0.22f, 0.12f, (0.5f - v) * 0.14f);
            }
            c.Fill(Join(Box(128, 1, 256, 3, 0), Box(1, 128, 3, 256, 0)), Rgb(0x6B5130, 0.22f));
            Save(c, "PaperGrain", true);
        }

        static void Fortress()
        {
            var c = new Canvas2D(512, 448);
            Shape Crown(float x, float y, float w) => Join(
                Box(x - w * 0.36f, y, w * 0.24f, 52), Box(x, y, w * 0.24f, 52), Box(x + w * 0.36f, y, w * 0.24f, 52));
            c.Solid(Join(Box(256, 150, 360, 140), Crown(256, 225, 250)), 0xB9A88C, 0x7E6F58, 22);
            foreach (float x in new[] { 96f, 416f })
                c.Solid(Join(Box(x, 190, 128, 230), Crown(x, 312, 140)), 0xCBBB9E, 0x86765E, 24);
            c.Solid(Join(Box(256, 238, 160, 250), Crown(256, 370, 176)), 0xD6C7AA, 0x8E7D63, 24);
            c.Fill(Join(Box(256, 128, 92, 110, 12), Circle(256, 180, 46)), Rgb(0x4A3322));
            foreach (float x in new[] { 232f, 256f, 280f }) c.Fill(Box(x, 140, 8, 128, 2), Rgb(0x2E1F14));
            foreach (float x in new[] { 96f, 416f }) c.Fill(Box(x, 230, 30, 58, 14), Rgb(0x4A3322));
            c.Fill(Box(256, 300, 44, 70, 20), Rgb(0x4A3322));
            c.Fill(Capsule(new Vector2(256, 380), new Vector2(256, 436), 6), Rgb(0x4A3322));
            c.Solid(Box(296, 418, 76, 44, 8), 0xF23D3D, 0xA8173F, 6);
            Save(c, "Fortress");
        }

        static void Flag()
        {
            var c = new Canvas2D(192, 224);
            c.Solid(Capsule(new Vector2(30, 22), new Vector2(30, 206), 9), 0xE9EEF8, 0x7D87A8, 6);
            // a swallow-tailed banner that waves a little
            Shape banner = p =>
            {
                float wave = Mathf.Sin((p.x - 38f) * 0.045f) * 9f;
                float d = Box(104, 164, 132, 78, 8)(p - new Vector2(0f, wave));
                float tail = (p.x - 170f) + Mathf.Abs(p.y - wave - 164f) * -0.8f + 28f;
                return Mathf.Max(d, tail);
            };
            c.Solid(banner, 0x2A7BFF, 0x2A3FC4, 10);
            c.Fill(Circle(88, 166, 17), Color.white);
            Save(c, "Flag");
        }

        static void Trees()
        {
            var c = new Canvas2D(256, 256);
            foreach (var (x, y, r) in new[] { (90f, 150f, 52f), (172f, 140f, 44f), (128f, 92f, 56f) })
            {
                c.Solid(Circle(x, y, r), 0x93A866, 0x6C8248, 14);
                c.Fill(Circle(x - r * 0.25f, y + r * 0.3f, r * 0.35f), Rgb(0xAFC17C));
            }
            Save(c, "Trees");
        }

        static void Hill()
        {
            var c = new Canvas2D(256, 256);
            Shape Mound(float x, float y, float r) => p => Mathf.Max(Circle(x, y - r * 0.35f, r)(p), y - p.y);
            c.Solid(Mound(168, 96, 78), 0xB7A274, 0x8D7A52, 12);
            c.Solid(Mound(96, 70, 90), 0xC8B385, 0x97835A, 12);
            Save(c, "Hill");
        }

        static void Village()
        {
            var c = new Canvas2D(256, 256);
            foreach (var (x, y, s) in new[] { (84f, 134f, 1f), (178f, 112f, 0.85f), (124f, 62f, 0.8f) })
            {
                c.Solid(Box(x, y, 78 * s, 54 * s), 0xE5D6B8, 0xA48F6B, 10);
                float top = y + 27 * s;
                c.Solid(p => Mathf.Max(top - p.y, (Mathf.Abs(p.x - x) * 0.8f + (p.y - top) - 46 * s) * 0.78f), 0xA9725A,
                    0x7C4F3C, 8);
                c.Fill(Box(x, y - 11 * s, 18 * s, 28 * s, 5), Rgb(0x6E5138));
            }
            Save(c, "Village");
        }

        static void River()
        {
            var c = new Canvas2D(256, 256);
            Vector2[] bend = { new(20, 232), new(96, 196), new(112, 132), new(180, 96), new(236, 30) };
            var banks = new Shape[bend.Length - 1];
            var water = new Shape[bend.Length - 1];
            for (int i = 0; i < banks.Length; i++)
            {
                banks[i] = Capsule(bend[i], bend[i + 1], 22);
                water[i] = Capsule(bend[i], bend[i + 1], 14);
            }
            c.Fill(Join(banks), Rgb(0xB9A77E));
            c.Fill(Join(water), Rgb(0x7FB3B8));
            Save(c, "River");
        }
    }
}
