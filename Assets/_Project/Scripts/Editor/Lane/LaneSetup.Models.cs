using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    public static partial class LaneSetup
    {
        /// <summary>
        /// The right lane objects: a prisoner cart and three upgrade loads on pallets, each in three damage stages.
        /// Origin on the ground in the middle, the front (towards the squad) is -z. The hit box is gameplay's
        /// (2.3 wide, 1.2 deep) and does not follow the shapes.
        /// </summary>
        sealed partial class LaneModels
        {
            public static readonly Vector3 SignFoot = new(0f, 0.08f, -1.22f);
            public static readonly Quaternion SignTilt = Quaternion.Euler(45f, 0f, 0f);

            /// <summary>The mesh of one model at one damage stage; its colours are added to the shared palette list.</summary>
            public Mesh Build(string model, int stage, List<string> colors, int grid)
            {
                tris.Clear();
                surf = 0;
                switch (model)
                {
                    case "Cage": Cage(stage); break;
                    case "Gun": MachineGun(stage); break;
                    case "Ammo": Bullets(stage); break;
                    case "Power": Generator(stage); break;
                    default: throw new System.ArgumentException("Unknown lane model " + model);
                }
                return Bake($"Lane_{model}{stage}", colors, grid);
            }

            /// <summary>The sign's rim, one shape for all objects; its colour comes from its material.</summary>
            public Mesh BuildRim()
            {
                tris.Clear();
                surf = 0;
                SignRim();
                return Bake("Lane_SignRim", new List<string>(), 1);
            }

            string iron = "#454C57", iron2 = "#66707D", wood = "#7A5736", wood2 = "#9C7547", rubber = "#2F2A28", hub = "#8A8F96";
            string shell = "#BC8A34", brass = "#D3A63F", copper = "#B9673B", gunmetal = "#59606C", gunmetal2 = "#363A44", steel = "#8E97A6", olive = "#616E3E";
            string blue = "#2A7BFF", blue2 = "#12409C", green = "#34C759", green2 = "#146B2E", bolt = "#FFCB2E", bolt2 = "#F59B16";

            void Ball(string col, Vector3 at, float r) => Lathe(col, at, Quaternion.identity, 10, 50f, 0f, -r, r * 0.72f, -r * 0.7f, r, 0f, r * 0.72f, r * 0.7f, 0f, r);

            void Wheel(float x, float z)
            {
                var q = Quaternion.Euler(0, 0, 90);
                Torus(rubber, V(x, 0.34f, z), q, 0.22f, 0.12f, 18, 10);
                Lathe(hub, V(x, 0.34f, z), Quaternion.Euler(0, 0, x < 0 ? 90 : -90), 12, 40f, 0.17f, -0.07f, 0.17f, 0.07f, 0.09f, 0.1f, 0.07f, 0.17f, 0f, 0.18f);
            }

            // The front sign, leaning back so the camera reads it: a bright rim (a mesh of its own, it flares on hits) and a deep
            // face for white digits.
            void SignRim() => SoftBox(blue, SignFoot, V(1.76f, 0.78f, 0.12f), SignTilt, 0.05f, 7f, 0f, 24);
            void Sign(string face)
            {
                var q = SignTilt;
                Vector3 foot = SignFoot;
                SoftBox(face, foot + q * V(0, 0.08f, -0.05f), V(1.58f, 0.62f, 0.06f), q, 0.025f, 7f, 0f, 24);
                foreach (var x in new[] { -0.55f, 0.55f }) Tube(iron, new[] { V(x, 0.32f, -0.55f), foot + q * V(x, 0.4f, 0.02f) }, 0.07f, 0.07f, 7);
            }

            // Chunky prisoner cart: bowed iron cage with an open top, so the soldiers' heads and shoulders stay in view.
            // stage 0 = whole, 1 = lock broken, two front bars burst out and the front rail sagging, 2 = the front is gone and its posts splayed.
            void Cage(int stage)
            {
                SoftBox(iron, V(0, 0.34f, 0), V(2.46f, 0.12f, 1.42f), Quaternion.identity, 0.05f, 7f, 0f, 24);
                SoftBox(wood, V(0, 0.44f, 0), V(2.3f, 0.14f, 1.28f), Quaternion.identity, 0.05f, 8f, 0f, 24);
                for (int i = -2; i <= 2; i++) SoftBox(wood2, V(i * 0.44f, 0.555f, 0), V(0.38f, 0.05f, 1.18f), Quaternion.identity, 0.02f, 8f, 0f, 12);
                foreach (var x in new[] { -1.24f, 1.24f }) foreach (var z in new[] { -0.46f, 0.46f }) Wheel(x, z);

                const float topY = 1.34f, tx = 1.06f, tz = 0.58f, bx = 1.13f, bz = 0.63f;
                Vector3 Top(float sx, float sz) => stage == 2 && sz < 0 ? V(sx * (tx + 0.42f), topY - 0.3f, -tz - 0.22f) : V(sx * tx, topY, sz * tz);
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var sz in new[] { -1f, 1f })
                    {
                        var end = Top(sx, sz);
                        float flare = stage == 2 && sz < 0 ? 0.36f : 0.17f;
                        Tube(iron, Bez(V(sx * bx, 0.5f, sz * bz), V(sx * (bx + flare), 1.0f, sz * (bz + 0.1f)), end, 9), 0.11f, 0.095f, 9);
                        Ball(blue, end + V(0, 0.08f, 0), 0.14f);
                    }
                // top rail, slightly arched
                Tube(iron2, Bez(V(-tx, topY, tz), V(0, topY + 0.14f, tz + 0.04f), V(tx, topY, tz), 12), 0.08f, 0.08f, 9);
                foreach (var sx in new[] { -1f, 1f })
                {
                    Vector3 f = Top(sx, -1f), k = Top(sx, 1f);
                    Tube(iron2, Bez(f, (f + k) * 0.5f + V(sx * 0.07f, 0.14f, 0), k, 8), 0.075f, 0.075f, 9);
                }
                if (stage == 0) Tube(iron2, Bez(Top(-1, -1), V(0, topY + 0.14f, -tz - 0.04f), Top(1, -1), 12), 0.08f, 0.08f, 9);
                if (stage == 1) Tube(iron2, Bez(V(-tx - 0.16f, topY - 0.66f, -tz - 0.42f), V(-0.1f, topY - 0.08f, -tz - 0.26f), Top(1, -1), 12), 0.08f, 0.08f, 9);
                // back and side bars
                foreach (var x in new[] { -0.55f, 0f, 0.55f }) Tube(iron, Bez(V(x, 0.52f, bz), V(x, 0.95f, bz + 0.16f), V(x, topY + 0.07f, tz + 0.02f), 7), 0.055f, 0.055f, 7);
                foreach (var sx in new[] { -1f, 1f })
                    if (stage < 2) Tube(iron, Bez(V(sx * bx, 0.52f, 0), V(sx * (bx + 0.2f), 0.95f, 0), V(sx * (tx + 0.05f), topY + 0.06f, 0), 7), 0.055f, 0.055f, 7);
                    else Tube(iron, Bez(V(sx * bx, 0.52f, 0), V(sx * (bx + 0.3f), 0.75f, -0.05f), V(sx * (bx + 0.55f), 0.8f, -0.16f), 7), 0.055f, 0.045f, 7);
                // front bars
                float[] front = { -0.64f, -0.22f, 0.22f, 0.64f };
                for (int i = 0; i < front.Length; i++)
                {
                    float x = front[i];
                    bool burst = stage == 2 || (stage == 1 && i < 2);
                    if (!burst) { Tube(iron, Bez(V(x, 0.52f, -bz), V(x, 0.95f, -bz - 0.17f), V(x, topY + 0.07f, -tz - 0.02f), 7), 0.058f, 0.058f, 7); continue; }
                    if (stage == 2) { Tube(iron, new[] { V(x, 0.52f, -bz), V(x + (x < 0 ? -0.06f : 0.06f), 0.72f, -bz - 0.08f) }, 0.058f, 0.045f, 7); continue; }
                    Tube(iron, Bez(V(x, 0.52f, -bz), V(x - 0.15f, 0.95f, -bz - 0.28f), V(x - 0.42f, 0.78f, -bz - 0.55f), 7), 0.058f, 0.04f, 7);
                }
                // padlock
                if (stage == 0)
                {
                    Torus(iron2, V(0, 1.02f, -bz - 0.21f), Quaternion.Euler(90, 0, 0), 0.15f, 0.045f, 14, 8);
                    SoftBox(brass, V(0, 0.64f, -bz - 0.22f), V(0.48f, 0.38f, 0.2f), Quaternion.identity, 0.08f, 4f, 0f, 16);
                    Ball(gunmetal2, V(0, 0.83f, -bz - 0.33f), 0.065f);
                }
                else if (stage == 1)
                {
                    int m = Mark();
                    SoftBox(brass, V(0, 0, 0), V(0.44f, 0.34f, 0.18f), Quaternion.identity, 0.07f, 4f, 0f, 16);
                    Torus(iron2, V(0.1f, 0.38f, 0), Quaternion.Euler(90, 0, 0), 0.14f, 0.045f, 14, 8);
                    Ball(gunmetal2, V(0, 0.19f, -0.11f), 0.065f);
                    Pose(m, Quaternion.Euler(70, 28, 24), V(1.3f, 0, -1.14f));
                }
                // blue pennant: these are our people
                Tube(iron2, new[] { V(tx, topY, tz), V(tx + 0.03f, topY + 0.78f, tz) }, 0.035f, 0.03f, 6);
                Vector3 a = V(tx + 0.04f, topY + 0.78f, tz), b = V(tx + 0.04f, topY + 0.34f, tz), c = V(tx + 0.66f, topY + 0.54f, tz - 0.08f);
                surf++; Tri(blue, a, b, c, V(0, 0, -1), 0f); Tri(blue, a, c, b, V(0, 0, 1), 0f);
                Sign(blue2);
            }

            void Pallet()
            {
                foreach (var z in new[] { -0.5f, 0f, 0.5f }) SoftBox(wood, V(0, 0.01f, z), V(2.3f, 0.16f, 0.22f), Quaternion.identity, 0.03f, 8f, 0f, 12, true);
                for (int i = -2; i <= 2; i++) SoftBox(wood2, V(i * 0.47f, 0.17f, 0), V(0.43f, 0.1f, 1.34f), Quaternion.identity, 0.025f, 8f, 0f, 12, true);
                Sign(green2);
            }

            // Flat webbing along a path; `across` is the direction of its width.
            void Ribbon(string col, Vector3[] p, Vector3 across, float wide = 0.17f, float thick = 0.055f)
            {
                var rings = new List<Vector3[]>();
                for (int i = 0; i < p.Length; i++)
                {
                    var d = (p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                    rings.Add(Ring(p[i], across, Vector3.Cross(d, across).normalized, wide * 0.5f, thick * 0.5f, 10, 5f));
                }
                Loft(col, rings, 50f);
            }
            // A torn end lying out sideways from the pallet edge, clear of the front sign.
            void Flap(float x, float edge, float fromY)
            {
                float s = Mathf.Sign(x), z = edge * 0.64f;
                Ribbon(green, Bez(V(x, fromY, z), V(x + s * 0.42f, fromY + 0.45f, z * 1.2f), V(x + s * 0.72f, 0.05f, z * 1.45f), 10), Vector3.forward);
            }
            // Two straps over the load; each snaps at its own stage.
            void Straps(int stage, float x0, float top0, float x1, float top1, float lean)
            {
                for (int i = 0; i < 2; i++)
                {
                    float x = i == 0 ? x0 : x1, top = i == 0 ? top0 : top1;
                    if (stage <= i)
                    {
                        var path = new List<Vector3>(Bez(V(x, 0.24f, -0.66f), V(x, top + 0.04f, lean - 0.52f), V(x, top, lean), 9));
                        var rear = Bez(V(x, top, lean), V(x, top + 0.04f, lean + 0.52f), V(x, 0.24f, 0.66f), 9);
                        for (int j = 1; j < rear.Length; j++) path.Add(rear[j]);
                        Ribbon(green, path.ToArray(), Vector3.right);
                        SoftBox(brass, V(x, 0.2f, -0.69f), V(0.27f, 0.18f, 0.13f), Quaternion.identity, 0.04f, 5f, 0f, 12);
                    }
                    else { Flap(x, -1f, 0.26f); Flap(x, 1f, 0.26f); }
                }
            }

            // Rotary machine gun: a bundle of barrels in two clamps, a fat drum behind and a belt of brass rounds; muzzles up and to the side.
            void MachineGun(int stage)
            {
                Pallet();
                foreach (var x in new[] { -0.4f, 0.32f }) SoftBox(wood, V(x, 0.24f, 0.04f), V(0.3f, x < 0 ? 0.34f : 0.44f, 0.82f), Quaternion.identity, 0.08f, 5f, 0f, 16);
                int m = Mark();
                var along = Quaternion.Euler(0, 0, -90);
                // drum
                Lathe(gunmetal, V(-0.82f, 0, 0), along, 22, 40f, 0f, 0f, 0.27f, 0f, 0.36f, 0.09f, 0.36f, 0.56f, 0.29f, 0.64f, 0f, 0.64f);
                foreach (var x in new[] { -0.68f, -0.34f }) Torus(olive, V(x, 0, 0), along, 0.36f, 0.05f, 22, 8);
                Ball(brass, V(-0.86f, 0, 0), 0.12f);
                // six barrels round a spindle
                Tube(gunmetal2, new[] { V(-0.2f, 0, 0), V(1.12f, 0, 0) }, 0.09f, 0.09f, 10);
                for (int i = 0; i < 6; i++)
                {
                    float t = (i + 0.5f) / 6f * Mathf.PI * 2f;
                    Vector3 o = V(0, Mathf.Cos(t) * 0.19f, Mathf.Sin(t) * 0.19f);
                    Lathe(steel, o + V(-0.2f, 0, 0), along, 12, 40f, 0.082f, 0f, 0.082f, 1.36f, 0.098f, 1.38f, 0.098f, 1.46f, 0.05f, 1.46f);
                    Lathe(gunmetal2, o + V(1.255f, 0, 0), along, 12, 40f, 0.05f, 0f, 0f, 0.002f);
                }
                foreach (var x in new[] { 0.14f, 0.92f }) Lathe(gunmetal2, V(x, 0, 0), along, 22, 40f, 0f, 0f, 0.28f, 0f, 0.31f, 0.03f, 0.31f, 0.1f, 0.28f, 0.13f, 0f, 0.13f);
                // carry handle
                Tube(wood, Bez(V(-0.74f, 0.3f, 0), V(-0.5f, 0.72f, 0), V(-0.2f, 0.3f, 0), 10), 0.075f, 0.075f, 9);
                // belt of rounds hanging out of the drum on the camera side
                var feed = Bez(V(-0.5f, 0.12f, -0.37f), V(-0.12f, 0.12f, -0.66f), V(0.16f, -0.42f, -0.5f), 6);
                for (int i = 0; i < feed.Length; i++)
                {
                    var q = Quaternion.Euler(-35, 0, -20 - i * 7);
                    Lathe(brass, feed[i] - q * V(0, 0.14f, 0), q, 10, 40f, 0f, 0f, 0.07f, 0f, 0.07f, 0.19f, 0.05f, 0.23f, 0f, 0.23f);
                    Lathe(copper, feed[i] - q * V(0, 0.14f, 0) + q * V(0, 0.22f, 0), q, 10, 50f, 0.048f, 0f, 0.03f, 0.07f, 0f, 0.1f);
                }
                Move(m, Matrix4x4.TRS(V(-0.04f, 0.94f, 0.02f), Quaternion.Euler(-8, 16, 14), Vector3.one * 1.04f));
                Straps(stage, -0.78f, 1.2f, 0.5f, 1.4f, 0.02f);
            }

            void Cartridge(Vector3 at, Quaternion q, float s)
            {
                Lathe(shell, at, q, 20, 40f, 0f, 0f, 0.36f * s, 0f, 0.36f * s, 0.08f * s, 0.30f * s, 0.11f * s, 0.30f * s, 0.15f * s, 0.34f * s, 0.18f * s, 0.34f * s, 0.9f * s, 0.27f * s, 1.02f * s, 0.27f * s, 1.12f * s, 0f, 1.12f * s);
                Lathe(copper, at + q * V(0, 1.1f * s, 0), q, 20, 50f, 0.265f * s, 0f, 0.26f * s, 0.12f * s, 0.2f * s, 0.34f * s, 0.1f * s, 0.52f * s, 0f, 0.58f * s);
            }
            // A taut belt around the standing cartridges (x, z of the centre in x, y; radius in z).
            void Belt(float y)
            {
                Vector3[] round = { new Vector3(0f, 0.05f, 0.40f), new Vector3(-0.66f, 0.12f, 0.28f), new Vector3(0.65f, 0.15f, 0.265f) };
                var path = new Vector3[49];
                for (int i = 0; i <= 48; i++)
                {
                    float t = i / 48f * Mathf.PI * 2f; var d = V(Mathf.Cos(t), 0, Mathf.Sin(t));
                    float best = float.MinValue;
                    foreach (var r in round)
                    {
                        var p = V(r.x, y, r.y) + d * (r.z + 0.025f);
                        if (Vector3.Dot(p, d) > best) { best = Vector3.Dot(p, d); path[i] = p; }
                    }
                }
                Ribbon(green, path, Vector3.up, 0.15f, 0.055f);
                SoftBox(brass, V(0, y - 0.11f, -0.39f), V(0.26f, 0.22f, 0.12f), Quaternion.identity, 0.04f, 5f, 0f, 12);
            }
            void Bullets(int stage)
            {
                Pallet();
                bool loose = stage == 2;
                Cartridge(V(0, 0.25f, 0.05f), loose ? Quaternion.Euler(10, 0, -5) : Quaternion.identity, 1.17f);
                Cartridge(V(loose ? -0.74f : -0.66f, loose ? 0.31f : 0.25f, 0.12f), Quaternion.Euler(0, 0, loose ? 20 : 0), 0.82f);
                Cartridge(V(loose ? 0.74f : 0.65f, loose ? 0.31f : 0.25f, 0.15f), Quaternion.Euler(loose ? -12 : 0, 0, loose ? -22 : 0), 0.77f);
                if (stage == 0) Belt(0.82f);
                if (stage == 1) { Flap(-0.9f, -1f, 0.3f); Flap(0.9f, 1f, 0.3f); }
                if (stage < 2) Belt(0.5f); else { Flap(-0.8f, -1f, 0.26f); Flap(0.8f, -1f, 0.26f); Flap(-0.8f, 1f, 0.26f); Flap(0.8f, 1f, 0.26f); }
            }

            // Extruded lightning bolt, standing, facing -z.
            void Bolt(Vector3 at, float s, float depth)
            {
                Vector2[] p = { new Vector2(0.08f, 1.5f), new Vector2(-0.52f, 0.62f), new Vector2(-0.1f, 0.62f), new Vector2(-0.3f, 0f), new Vector2(0.54f, 0.94f), new Vector2(0.12f, 0.94f), new Vector2(0.46f, 1.5f) };
                int[] t = { 0, 1, 2, 0, 2, 5, 0, 5, 6, 2, 3, 4, 2, 4, 5 };
                surf++;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 F(int n, float z) => at + V(p[t[n]].x * s, p[t[n]].y * s, z);
                    Tri(bolt, F(i, -depth), F(i + 1, -depth), F(i + 2, -depth), V(0, 0, -1), 0f);
                    Tri(bolt2, F(i, depth), F(i + 1, depth), F(i + 2, depth), V(0, 0, 1), 0f);
                }
                for (int i = 0; i < p.Length; i++)
                {
                    Vector2 a = p[i], b = p[(i + 1) % p.Length], e = b - a;
                    var outward = V(e.y, -e.x, 0f); // the outline runs counter-clockwise
                    Vector3 a0 = at + V(a.x * s, a.y * s, -depth), b0 = at + V(b.x * s, b.y * s, -depth), a1 = a0 + V(0, 0, depth * 2f), b1 = b0 + V(0, 0, depth * 2f);
                    surf++; Tri(bolt2, a0, b0, b1, outward, 0f); Tri(bolt2, a0, b1, a1, outward, 0f);
                }
            }
            void Generator(int stage)
            {
                Pallet();
                foreach (var x in new[] { -0.6f, 0.6f }) SoftBox(gunmetal2, V(x, 0.24f, 0.03f), V(0.34f, 0.18f, 0.86f), Quaternion.identity, 0.05f, 5f, 0f, 14);
                SoftBox(olive, V(0, 0.4f, 0.03f), V(1.8f, 0.56f, 0.92f), Quaternion.identity, 0.16f, 5f, 0f, 28);
                foreach (var x in new[] { -0.56f, 0.56f })
                {
                    int coil = Mark();
                    Lathe(gunmetal2, V(x, 0.76f, 0.2f), Quaternion.identity, 14, 40f, 0.13f, 0f, 0.13f, 0.48f, 0.08f, 0.55f, 0f, 0.57f);
                    for (int i = 0; i < 3; i++) Torus(copper, V(x, 0.9f + i * 0.14f, 0.2f), Quaternion.identity, 0.19f, 0.048f, 18, 8);
                    Ball(steel, V(x, 1.36f, 0.2f), 0.12f);
                    Move(coil, Matrix4x4.Translate(V(0, 0.15f, 0)));
                    if (stage > (x < 0 ? 0 : 1))
                    {
                        var pivot = V(x, 0.92f, 0.2f);
                        Move(coil, Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, x < 0 ? 42 : -42)) * Matrix4x4.Translate(-pivot));
                    }
                }
                int m = Mark();
                Bolt(Vector3.zero, 0.98f, 0.16f);
                Move(m, Matrix4x4.TRS(V(stage == 2 ? 0.1f : -0.01f, 0.9f, -0.12f), Quaternion.Euler(14, 0, stage == 2 ? -20 : 0), Vector3.one));
                Straps(stage, -0.8f, 1.01f, 0.8f, 1.01f, 0.02f);
            }
        }
    }
}
