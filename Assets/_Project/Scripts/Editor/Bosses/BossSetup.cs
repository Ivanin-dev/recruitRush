using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    /// <summary>
    /// Builds the bosses' looks from code: rounded meshes for the tank and the gunship (in place of their box builds),
    /// and armour pieces for the giant, all painted from one palette texture.
    /// </summary>
    public static partial class BossSetup
    {
        const int PaletteGrid = 8, PaletteCell = 4;
        const float Smoothness = 0.18f;

        /// <summary>Every boss part, built in memory (nothing is saved): for drafts and for the build.</summary>
        public sealed class Parts
        {
            public readonly Dictionary<string, Mesh> meshes = new();
            public readonly List<string> colors = new();
            public Texture2D palette;
            public Material painted;
        }

        /// <summary>
        /// Builds all parts. <paramref name="chestCentre"/>, <paramref name="chestWidth"/> and
        /// <paramref name="chestHeight"/> place the giant's breastplate, the rest its crest and glowing lenses: all measured from
        /// its meshes.
        /// </summary>
        public static Parts BuildParts(Vector3 chestCentre, float chestWidth, float chestHeight, Vector3 helmetTop,
            Vector3 eyeLeft, Vector3 eyeRight, float eyeRadius)
        {
            var m = new BossModels();
            var p = new Parts();
            void Add(Mesh mesh) => p.meshes[mesh.name] = mesh;
            Add(m.TankBody(p.colors, PaletteGrid));
            Add(m.TankTurret(p.colors, PaletteGrid));
            Add(m.TankBarrel(p.colors, PaletteGrid));
            Add(m.HeliBody(p.colors, PaletteGrid));
            Add(m.HeliRotor(p.colors, PaletteGrid));
            Add(m.HeliTailRotor(p.colors, PaletteGrid));
            Add(m.Pauldron(-1, p.colors, PaletteGrid));
            Add(m.Pauldron(1, p.colors, PaletteGrid));
            Add(m.Breastplate(chestCentre, chestWidth, chestHeight, p.colors, PaletteGrid));
            Add(m.Crest(helmetTop, p.colors, PaletteGrid));
            Add(m.Eyes(eyeLeft, eyeRight, eyeRadius));
            if (p.colors.Count > PaletteGrid * PaletteGrid) throw new System.Exception("The boss palette is full");
            p.palette = PaletteTexture(p.colors);
            p.painted = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            p.painted.SetTexture("_BaseMap", p.palette);
            p.painted.SetColor("_BaseColor", Color.white);
            p.painted.SetFloat("_Smoothness", Smoothness);
            p.painted.SetFloat("_Metallic", 0f);
            return p;
        }

        static Texture2D PaletteTexture(List<string> colors)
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
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
