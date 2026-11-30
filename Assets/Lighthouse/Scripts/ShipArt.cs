using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    /// <summary>
    /// Detailed low-poly ship models built in code: lofted hulls with sheer and a waterline,
    /// decks, cabins with windows, masts, rigging, billowing sails, flags and running lights.
    /// Each ship is two meshes: the body (lit) and its lights (emissive), plus a glow anchor.
    /// </summary>
    public static class ShipArt
    {
        public class Art { public Mesh body, lights; public Vector3 glow; public float glowSize = 0.9f; }
        static readonly Dictionary<int, Art> cache = new Dictionary<int, Art>();
        static readonly Matrix4x4 I = Matrix4x4.identity;

        public static Art Get(ShipKind k)
        {
            if (cache.TryGetValue((int)k, out var a)) return a;
            a = Build(k);
            cache[(int)k] = a;
            return a;
        }

        // ---------- building blocks ----------

        /// <summary>A lofted hull along +z (bow) with a rounded bilge, sheer and two-colour waterline.</summary>
        static void Hull(MB mb, float len, float beam, float depth, Color top, Color stripe, Color bottom, Color deck, float bowFrac = 0.35f, float sternW = 0.8f, float sheer = 0.08f)
        {
            const int N = 10;
            float hw = beam * 0.5f;
            var secs = new List<Vector3[]>();
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N;               // 0 stern .. 1 bow
                float z = -len * 0.5f + u * len;
                float wf = u < 0.15f ? Mathf.Lerp(sternW, 1f, u / 0.15f) : u > 1f - bowFrac ? Mathf.Sqrt(Mathf.Max(0f, (1f - u) / bowFrac)) : 1f;
                float w = hw * wf;
                float deckY = depth * 0.62f + sheer * (u * u * 1.4f + (1f - u) * (1f - u) * 0.6f);
                float keelY = -depth * 0.38f * (u > 1f - bowFrac ? Mathf.Lerp(1f, 0.35f, (u - (1f - bowFrac)) / bowFrac) : 1f);
                secs.Add(new[]
                {
                    new Vector3(-w, deckY, z), new Vector3(-w * 1.02f, depth * 0.12f, z), new Vector3(-w * 0.95f, 0f, z),
                    new Vector3(-w * 0.62f, keelY * 0.75f, z), new Vector3(0f, keelY, z),
                    new Vector3(w * 0.62f, keelY * 0.75f, z), new Vector3(w * 0.95f, 0f, z), new Vector3(w * 1.02f, depth * 0.12f, z), new Vector3(w, deckY, z),
                });
            }
            for (int i = 0; i < N; i++)
            {
                var A = secs[i]; var B = secs[i + 1];
                for (int e = 0; e < A.Length - 1; e++)
                {
                    Color c = e == 0 || e == 7 ? top : e == 1 || e == 6 ? stripe : bottom;
                    Vector3 mid = (A[e] + A[e + 1] + B[e] + B[e + 1]) * 0.25f;
                    Vector3 outw = new Vector3(mid.x, mid.y - depth * 0.1f, 0f);
                    if (outw.sqrMagnitude < 1e-6f) outw = Vector3.down;
                    mb.Tri(I, A[e], A[e + 1], B[e + 1], c, outw);
                    mb.Tri(I, A[e], B[e + 1], B[e], c, outw);
                }
                // deck
                mb.Tri(I, A[0], A[8], B[8], deck, Vector3.up);
                mb.Tri(I, A[0], B[8], B[0], deck, Vector3.up);
                // bulwark rail
                Vector3 r = Vector3.up * 0.035f;
                mb.Tri(I, A[0], B[0], B[0] + r, top * 0.85f, Vector3.left);
                mb.Tri(I, A[0], B[0] + r, A[0] + r, top * 0.85f, Vector3.left);
                mb.Tri(I, A[8], B[8], B[8] + r, top * 0.85f, Vector3.right);
                mb.Tri(I, A[8], B[8] + r, A[8] + r, top * 0.85f, Vector3.right);
            }
            // transom
            var S = secs[0];
            for (int e = 1; e < S.Length - 1; e++) mb.Tri(I, S[0], S[e], S[e + 1], e < 2 || e > 6 ? top : bottom, Vector3.back);
        }

        static void Line(MB mb, Vector3 a, Vector3 b, float t, Color c)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            Kit.Box(mb, Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d), new Vector3(t, t, d.magnitude)), Vector3.one, c);
        }

        static void Pole(MB mb, Vector3 baseP, float h, float r0, float r1, Color c, int seed) =>
            Kit.Cone(mb, Matrix4x4.Translate(baseP), 6, r0, r1, h, c, 0.04f, seed, false);

        /// <summary>A sail through four corners (bl, br, tr, tl), bellied along 'belly'. Holes make tattered ghost sails.</summary>
        static void Sail(MB mb, Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Vector3 belly, float amount, Color c, int holeSeed = 0)
        {
            const int G = 4;
            var rnd = new System.Random(holeSeed);
            Vector3 P(int i, int j)
            {
                float u = i / (float)G, v = j / (float)G;
                Vector3 p = Vector3.Lerp(Vector3.Lerp(bl, br, u), Vector3.Lerp(tl, tr, u), v);
                return p + belly * amount * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(Mathf.Lerp(0.25f, 1f, v) * Mathf.PI) ;
            }
            for (int i = 0; i < G; i++)
                for (int j = 0; j < G; j++)
                {
                    if (holeSeed != 0 && rnd.NextDouble() < 0.22) continue;
                    Color cc = c * (0.9f + 0.1f * ((i + j) % 2));
                    cc.a = 1f;
                    mb.Tri(I, P(i, j), P(i + 1, j), P(i + 1, j + 1), cc, belly);
                    mb.Tri(I, P(i, j), P(i + 1, j + 1), P(i, j + 1), cc, belly);
                }
        }

        static void Cabin(MB mb, MB lights, Vector3 c, Vector3 size, Color wall, Color roof, bool litWindows, int windows)
        {
            Kit.Box(mb, Matrix4x4.Translate(c), size, wall);
            Kit.Box(mb, Matrix4x4.Translate(c + Vector3.up * (size.y * 0.5f + 0.015f)), new Vector3(size.x * 1.08f, 0.03f, size.z * 1.08f), roof);
            Color glass = litWindows ? Pal.H("FFD98A") : Pal.H("2B3440");
            var target = litWindows ? lights : mb;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < windows; i++)
                {
                    float z = c.z + (windows == 1 ? 0f : Mathf.Lerp(-size.z * 0.32f, size.z * 0.32f, i / (float)(windows - 1)));
                    Kit.Box(target, Matrix4x4.Translate(new Vector3(c.x + s * (size.x * 0.5f + 0.004f), c.y + size.y * 0.1f, z)), new Vector3(0.012f, size.y * 0.32f, Mathf.Min(0.07f, size.z / (windows + 1) * 0.8f)), glass);
                }
            Kit.Box(target, Matrix4x4.Translate(new Vector3(c.x, c.y + size.y * 0.1f, c.z + size.z * 0.5f + 0.004f)), new Vector3(size.x * 0.7f, size.y * 0.32f, 0.012f), glass);
        }

        static void RunningLights(MB lights, float hw, float y, float z)
        {
            Kit.Ico(lights, Kit.TRS(new Vector3(-hw, y, z), Quaternion.identity, Vector3.one * 0.035f), 0, Pal.H("FF3B30"), 0f, 0f, 1); // port red
            Kit.Ico(lights, Kit.TRS(new Vector3(hw, y, z), Quaternion.identity, Vector3.one * 0.035f), 0, Pal.H("34E06A"), 0f, 0f, 2);  // starboard green
        }

        static void Flag(MB mb, Vector3 top, Color c, Color mark)
        {
            mb.Tri(I, top, top + new Vector3(0, -0.12f, 0), top + new Vector3(0, -0.06f, -0.2f), c, Vector3.right);
            if (mark != c) Kit.Box(mb, Matrix4x4.Translate(top + new Vector3(0.005f, -0.06f, -0.06f)), new Vector3(0.01f, 0.04f, 0.04f), mark);
        }

        // ---------- the ships ----------

        static Art Build(ShipKind k)
        {
            var mb = new MB();
            var lb = new MB();
            var art = new Art();
            Color white = Pal.H("EFE9DC"), wood = Pal.H("8A6A4A"), dark = Pal.H("2A2C30"), rope = Pal.H("4A3A2A"), bottomRed = Pal.H("6E2A22");
            switch (k)
            {
                case ShipKind.Freighter:
                {
                    Hull(mb, 2.3f, 0.56f, 0.34f, Pal.H("24384F"), Pal.H("E8E4DA"), bottomRed, Pal.H("5A5E62"), 0.25f, 0.9f, 0.05f);
                    Color[] cont = { Pal.H("C8553D"), Pal.H("E0A33B"), Pal.H("3D7CC8"), Pal.H("5BA35B"), Pal.H("8A4FA8"), Pal.H("D8D2C4") };
                    var r = new System.Random(5);
                    for (int row = 0; row < 5; row++)
                        for (int st = 0; st < 2; st++)
                            for (int lv = 0; lv < 2; lv++)
                                Kit.Box(mb, Matrix4x4.Translate(new Vector3(st == 0 ? -0.12f : 0.12f, 0.33f + lv * 0.11f, 0.65f - row * 0.24f)), new Vector3(0.22f, 0.1f, 0.22f), cont[r.Next(cont.Length)]);
                    Cabin(mb, lb, new Vector3(0, 0.45f, -0.82f), new Vector3(0.46f, 0.3f, 0.3f), Pal.H("ECE6DA"), dark, true, 3);
                    Cabin(mb, lb, new Vector3(0, 0.68f, -0.85f), new Vector3(0.52f, 0.14f, 0.2f), Pal.H("ECE6DA"), dark, true, 2);
                    Pole(mb, new Vector3(0, 0.6f, -1.0f), 0.3f, 0.07f, 0.06f, Pal.H("C23B2E"), 3);
                    Pole(mb, new Vector3(0, 0.3f, 0.95f), 0.55f, 0.02f, 0.015f, dark, 4);
                    Line(mb, new Vector3(0, 0.85f, 0.95f), new Vector3(0, 0.33f, 1.1f), 0.008f, rope);
                    Line(mb, new Vector3(0, 0.85f, 0.95f), new Vector3(0, 0.82f, -0.85f), 0.008f, rope);
                    RunningLights(lb, 0.29f, 0.32f, 0.4f);
                    Kit.Ico(lb, Kit.TRS(new Vector3(0, 0.88f, 0.95f), Quaternion.identity, Vector3.one * 0.04f), 0, Pal.H("FFF2C0"), 0f, 0f, 3);
                    art.glow = new Vector3(0, 0.6f, -0.82f);
                    break;
                }
                case ShipKind.Liner:
                {
                    Hull(mb, 3.0f, 0.76f, 0.4f, Pal.H("1E2228"), Pal.H("E8E2D6"), bottomRed, Pal.H("B8A88A"), 0.28f, 0.85f, 0.06f);
                    for (int tier = 0; tier < 3; tier++)
                    {
                        float w = 0.66f - tier * 0.1f, l = 2.1f - tier * 0.45f, y = 0.42f + tier * 0.16f;
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, y, -0.15f)), new Vector3(w, 0.15f, l), Pal.H("F2EEE6"));
                        int n = Mathf.RoundToInt(l / 0.12f);
                        for (int i = 0; i < n; i++)
                            for (int s = -1; s <= 1; s += 2)
                                Kit.Box(lb, Matrix4x4.Translate(new Vector3(s * (w * 0.5f + 0.004f), y + 0.01f, -0.15f - l * 0.5f + (i + 0.5f) * l / n)), new Vector3(0.01f, 0.05f, 0.05f), Pal.H("FFD98A"));
                    }
                    for (int i = 0; i < 18; i++)
                        for (int s = -1; s <= 1; s += 2)
                            Kit.Box(lb, Matrix4x4.Translate(new Vector3(s * 0.385f, 0.22f, -1.1f + i * 0.13f)), new Vector3(0.01f, 0.03f, 0.03f), Pal.H("FFE3A8"));
                    for (int i = 0; i < 2; i++)
                    {
                        Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 0.88f, 0.15f - i * 0.6f)), 10, 0.13f, 0.12f, 0.42f, Pal.H("C23B2E"), 0.03f, 7 + i);
                        Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0, 1.3f, 0.15f - i * 0.6f)), 10, 0.12f, 0.12f, 0.09f, Pal.H("1A1A1A"), 0.03f, 9 + i);
                    }
                    Pole(mb, new Vector3(0, 0.35f, 1.15f), 0.75f, 0.02f, 0.015f, dark, 11);
                    Pole(mb, new Vector3(0, 0.88f, -0.95f), 0.5f, 0.02f, 0.015f, dark, 12);
                    Line(mb, new Vector3(0, 1.1f, 1.15f), new Vector3(0, 1.38f, -0.95f), 0.006f, rope);
                    for (int i = 0; i < 9; i++) Kit.Ico(lb, Kit.TRS(Vector3.Lerp(new Vector3(0, 1.1f, 1.15f), new Vector3(0, 1.38f, -0.95f), (i + 0.5f) / 9f), Quaternion.identity, Vector3.one * 0.02f), 0, Pal.H("FFE9B0"), 0f, 0f, i);
                    RunningLights(lb, 0.385f, 0.42f, 0.7f);
                    art.glow = new Vector3(0, 0.6f, -0.1f); art.glowSize = 1.8f;
                    break;
                }
                case ShipKind.Rescue:
                {
                    Hull(mb, 1.05f, 0.38f, 0.26f, Pal.H("E8742A"), Pal.H("1E4FA8"), Pal.H("2A3550"), Pal.H("5A5E62"), 0.4f, 0.85f, 0.07f);
                    Cabin(mb, lb, new Vector3(0, 0.33f, -0.08f), new Vector3(0.3f, 0.22f, 0.4f), Pal.H("F2F0EA"), Pal.H("E8742A"), true, 3);
                    Pole(mb, new Vector3(0, 0.45f, 0.0f), 0.28f, 0.012f, 0.01f, dark, 5);
                    Kit.Ico(lb, Kit.TRS(new Vector3(0, 0.75f, 0.0f), Quaternion.identity, Vector3.one * 0.05f), 0, Pal.H("6FB0FF"), 0f, 0f, 1);
                    Kit.Cone(mb, Matrix4x4.Translate(new Vector3(0.2f, 0.2f, -0.35f)), 8, 0.05f, 0.05f, 0.02f, Pal.H("FFFFFF"), 0.02f, 6); // lifebuoy
                    RunningLights(lb, 0.2f, 0.25f, 0.2f);
                    art.glow = new Vector3(0, 0.75f, 0f);
                    break;
                }
                case ShipKind.Pirate:
                {
                    Color hull = Pal.H("2A211C"), sail = Pal.H("17191C");
                    Hull(mb, 1.45f, 0.44f, 0.3f, hull, Pal.H("6B4A2A"), Pal.H("1A1410"), Pal.H("5A4630"), 0.32f, 0.9f, 0.12f);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.3f, -0.55f)), new Vector3(0.4f, 0.14f, 0.3f), hull);       // stern castle
                    Line(mb, new Vector3(0, 0.28f, 0.68f), new Vector3(0, 0.42f, 1.05f), 0.02f, Pal.H("3A2A1C"));               // bowsprit
                    for (int m = 0; m < 2; m++)
                    {
                        float z = m == 0 ? 0.3f : -0.2f, h = m == 0 ? 1.15f : 1.05f;
                        Pole(mb, new Vector3(0, 0.22f, z), h, 0.025f, 0.018f, Pal.H("3A2A1C"), 20 + m);
                        for (int s = 0; s < 2; s++)
                        {
                            float y0 = 0.4f + s * 0.38f, w = 0.42f - s * 0.08f;
                            Line(mb, new Vector3(-w * 0.55f, y0 + 0.34f, z), new Vector3(w * 0.55f, y0 + 0.34f, z), 0.012f, Pal.H("3A2A1C"));
                            Sail(mb, new Vector3(-w * 0.5f, y0, z), new Vector3(w * 0.5f, y0, z), new Vector3(w * 0.5f, y0 + 0.32f, z), new Vector3(-w * 0.5f, y0 + 0.32f, z), Vector3.forward, 0.07f, sail);
                        }
                        Flag(mb, new Vector3(0, 0.22f + h + 0.12f, z), Pal.H("101010"), Pal.H("F0F0F0"));
                    }
                    Line(mb, new Vector3(0, 1.37f, 0.3f), new Vector3(0, 0.42f, 1.05f), 0.006f, rope);
                    Line(mb, new Vector3(0, 1.27f, -0.2f), new Vector3(0, 0.35f, -0.7f), 0.006f, rope);
                    art.glow = new Vector3(0, 1.2f, 0.3f);
                    break;
                }
                case ShipKind.Ghost:
                {
                    Color pale = new Color(0.78f, 1f, 0.88f), sail = new Color(0.9f, 1f, 0.94f);
                    Hull(mb, 1.6f, 0.46f, 0.34f, pale, pale * 0.9f, pale * 0.8f, pale * 0.85f, 0.3f, 0.95f, 0.16f);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.38f, -0.6f)), new Vector3(0.44f, 0.24f, 0.36f), pale);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.33f, 0.62f)), new Vector3(0.32f, 0.12f, 0.2f), pale);
                    for (int m = 0; m < 3; m++)
                    {
                        float z = 0.42f - m * 0.42f, h = 1.25f - Mathf.Abs(m - 1) * 0.15f;
                        Pole(mb, new Vector3(0, 0.25f, z), h, 0.025f, 0.018f, pale, 30 + m);
                        for (int s = 0; s < 2; s++)
                        {
                            float y0 = 0.45f + s * 0.4f, w = 0.46f - s * 0.1f;
                            Sail(mb, new Vector3(-w * 0.5f, y0, z), new Vector3(w * 0.5f, y0, z), new Vector3(w * 0.5f, y0 + 0.34f, z), new Vector3(-w * 0.5f, y0 + 0.34f, z), Vector3.forward, 0.06f, sail, 77 + m * 10 + s);
                        }
                    }
                    for (int i = 0; i < 3; i++) Kit.Ico(lb, Kit.TRS(new Vector3(0, 0.55f, -0.6f + i * 0.6f), Quaternion.identity, Vector3.one * 0.05f), 0, new Color(0.5f, 1f, 0.7f), 0f, 0f, i);
                    art.glow = new Vector3(0, 0.6f, 0f); art.glowSize = 1.3f;
                    break;
                }
                default: // fishing smack and the leaking boat
                {
                    bool leaky = k == ShipKind.Leaky;
                    Color hull = leaky ? Pal.H("6E5238") : Pal.H("B23B2E");
                    Hull(mb, 1.1f, 0.36f, 0.24f, hull, leaky ? Pal.H("8A7A5A") : Pal.H("F0EAD8"), Pal.H("2E2A26"), wood, 0.38f, 0.8f, 0.1f);
                    Cabin(mb, lb, new Vector3(0, 0.3f, -0.25f), new Vector3(0.24f, 0.18f, 0.24f), leaky ? Pal.H("BFB49A") : Pal.H("E8DCC3"), dark, true, 1);
                    Pole(mb, new Vector3(0, 0.2f, 0.1f), 0.95f, 0.02f, 0.014f, Pal.H("5B4636"), 40);
                    Line(mb, new Vector3(0, 0.36f, 0.1f), new Vector3(0, 0.38f, -0.45f), 0.012f, Pal.H("5B4636")); // boom
                    Line(mb, new Vector3(0, 0.9f, 0.1f), new Vector3(0, 1.08f, -0.28f), 0.01f, Pal.H("5B4636"));   // gaff
                    Color s1 = leaky ? Pal.H("CFC6B0") : white, s2 = leaky ? Pal.H("A8906A") : white;
                    Sail(mb, new Vector3(0, 0.38f, 0.08f), new Vector3(0, 0.39f, -0.43f), new Vector3(0, 1.06f, -0.27f), new Vector3(0, 0.9f, 0.08f), Vector3.right, 0.05f, s1);
                    Sail(mb, new Vector3(0, 0.3f, 0.5f), new Vector3(0, 0.33f, 0.14f), new Vector3(0, 1.1f, 0.11f), new Vector3(0, 1.1f, 0.11f), Vector3.right, 0.04f, s2);
                    if (leaky) Kit.Box(mb, Matrix4x4.Translate(new Vector3(0.005f, 0.65f, -0.15f)), new Vector3(0.012f, 0.16f, 0.14f), Pal.H("7A5A3A")); // patch
                    Line(mb, new Vector3(0, 1.15f, 0.1f), new Vector3(0, 0.3f, 0.55f), 0.006f, rope);
                    Line(mb, new Vector3(0, 1.15f, 0.1f), new Vector3(0, 0.33f, -0.5f), 0.006f, rope);
                    Flag(mb, new Vector3(0, 1.27f, 0.1f), leaky ? Pal.H("A84030") : Pal.H("2F6DB0"), leaky ? Pal.H("A84030") : Pal.H("2F6DB0"));
                    Kit.Ico(lb, Kit.TRS(new Vector3(0, 1.16f, 0.1f), Quaternion.identity, Vector3.one * 0.045f), 0, Pal.H("FFD36B"), 0f, 0f, 1);
                    RunningLights(lb, 0.19f, 0.24f, 0.2f);
                    art.glow = new Vector3(0, 1.16f, 0.1f);
                    break;
                }
            }
            art.body = mb.Build("ship" + (int)k);
            art.lights = lb.Count > 0 ? lb.Build("lights" + (int)k) : null;
            return art;
        }
    }
}
