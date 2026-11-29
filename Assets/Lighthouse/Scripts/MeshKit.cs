using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    /// <summary>
    /// Builds flat-shaded, vertex-coloured low-poly meshes. Every triangle gets its own three
    /// vertices so faces stay crisp. Winding is fixed automatically from an "outward" hint,
    /// so primitives never show up inside-out.
    /// </summary>
    public class MB
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();

        public int Count => v.Count;

        public void Tri(Matrix4x4 m, Vector3 a, Vector3 b, Vector3 d, Color col, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, d - a), outward) < 0f) { var tmp = b; b = d; d = tmp; }
            a = m.MultiplyPoint3x4(a); b = m.MultiplyPoint3x4(b); d = m.MultiplyPoint3x4(d);
            Vector3 nn = Vector3.Cross(b - a, d - a).normalized;
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(d);
            n.Add(nn); n.Add(nn); n.Add(nn);
            c.Add(col); c.Add(col); c.Add(col);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        public Mesh Build(string name = "mesh")
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    public static class Kit
    {
        static Color Vary(Color col, float amount, System.Random r)
        {
            float k = 1f - (float)r.NextDouble() * amount;
            return new Color(col.r * k, col.g * k, col.b * k, 1f);
        }

        static readonly List<Vector3> icoV = new List<Vector3>();
        static readonly List<int> icoF = new List<int>();
        static int icoSub = -1;

        static void BuildIco(int sub)
        {
            if (icoSub == sub) return;
            icoSub = sub;
            icoV.Clear(); icoF.Clear();
            float p = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] b =
            {
                new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0),
                new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p),
                new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1),
            };
            foreach (var x in b) icoV.Add(x.normalized);
            int[] f =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            icoF.AddRange(f);
            for (int s = 0; s < sub; s++)
            {
                var cache = new Dictionary<long, int>();
                var nf = new List<int>();
                for (int i = 0; i < icoF.Count; i += 3)
                {
                    int a = icoF[i], bb = icoF[i + 1], cc = icoF[i + 2];
                    int ab = Mid(a, bb, cache), bc = Mid(bb, cc, cache), ca = Mid(cc, a, cache);
                    nf.AddRange(new[] { a, ab, ca, bb, bc, ab, cc, ca, bc, ab, bc, ca });
                }
                icoF.Clear(); icoF.AddRange(nf);
            }
        }

        static int Mid(int a, int b, Dictionary<long, int> cache)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int i)) return i;
            icoV.Add(((icoV[a] + icoV[b]) * 0.5f).normalized);
            cache[key] = icoV.Count - 1;
            return icoV.Count - 1;
        }

        /// <summary>Low-poly sphere (icosphere). jitter roughens it into rocks, bushes and blobs.</summary>
        public static void Ico(MB mb, Matrix4x4 m, int sub, Color col, float jitter = 0f, float colorVar = 0.12f, int seed = 1)
        {
            BuildIco(sub);
            var r = new System.Random(seed);
            var pts = new Vector3[icoV.Count];
            for (int i = 0; i < pts.Length; i++)
                pts[i] = icoV[i] * (1f + ((float)r.NextDouble() * 2f - 1f) * jitter);
            for (int i = 0; i < icoF.Count; i += 3)
            {
                Vector3 a = pts[icoF[i]], b = pts[icoF[i + 1]], d = pts[icoF[i + 2]];
                mb.Tri(m, a, b, d, Vary(col, colorVar, r), (a + b + d));
            }
        }

        /// <summary>Cone / cylinder / frustum along local +Y from 0 to h.</summary>
        public static void Cone(MB mb, Matrix4x4 m, int sides, float r0, float r1, float h, Color col, float colorVar = 0.1f, int seed = 1, bool caps = true)
        {
            var r = new System.Random(seed);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 b0 = d0 * r0, b1 = d1 * r0, t0 = d0 * r1 + Vector3.up * h, t1 = d1 * r1 + Vector3.up * h;
                Vector3 outw = (d0 + d1);
                Color cc = Vary(col, colorVar, r);
                if (r0 > 0.0001f) mb.Tri(m, b0, b1, t0, cc, outw);
                if (r1 > 0.0001f) mb.Tri(m, b1, t1, t0, cc, outw);
                if (caps)
                {
                    if (r0 > 0.0001f) mb.Tri(m, Vector3.zero, b0, b1, cc, Vector3.down);
                    if (r1 > 0.0001f) mb.Tri(m, Vector3.up * h, t0, t1, cc, Vector3.up);
                }
            }
        }

        /// <summary>Axis-aligned box centred at the origin.</summary>
        public static void Box(MB mb, Matrix4x4 m, Vector3 size, Color col)
        {
            Vector3 e = size * 0.5f;
            Vector3[] p =
            {
                new Vector3(-e.x,-e.y,-e.z), new Vector3(e.x,-e.y,-e.z), new Vector3(e.x,e.y,-e.z), new Vector3(-e.x,e.y,-e.z),
                new Vector3(-e.x,-e.y,e.z), new Vector3(e.x,-e.y,e.z), new Vector3(e.x,e.y,e.z), new Vector3(-e.x,e.y,e.z),
            };
            BoxQ(mb, m, p, col, 0, 1, 2, 3, Vector3.back); BoxQ(mb, m, p, col, 5, 4, 7, 6, Vector3.forward);
            BoxQ(mb, m, p, col, 4, 0, 3, 7, Vector3.left); BoxQ(mb, m, p, col, 1, 5, 6, 2, Vector3.right);
            BoxQ(mb, m, p, col, 3, 2, 6, 7, Vector3.up); BoxQ(mb, m, p, col, 4, 5, 1, 0, Vector3.down);
        }

        static void BoxQ(MB mb, Matrix4x4 m, Vector3[] p, Color col, int a, int b, int c2, int d, Vector3 o)
        {
            mb.Tri(m, p[a], p[b], p[c2], col, o);
            mb.Tri(m, p[a], p[c2], p[d], col, o);
        }

        public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) => Matrix4x4.TRS(p, q, s);
        public static Matrix4x4 TRS(Vector3 p, float yawDeg, float s) => Matrix4x4.TRS(p, Quaternion.Euler(0, yawDeg, 0), Vector3.one * s);

        // ---------- ready-made props ----------

        public static void PineTree(MB mb, Matrix4x4 m, int seed)
        {
            var r = new System.Random(seed);
            float s = 0.85f + (float)r.NextDouble() * 0.5f;
            Cone(mb, m * Matrix4x4.Scale(Vector3.one * s), 6, 0.28f, 0.2f, 1.1f, Pal.H("6E4B2E"), 0.1f, seed);
            Color g = Color.Lerp(Pal.H("2F7D3A"), Pal.H("3E9A45"), (float)r.NextDouble());
            for (int i = 0; i < 3; i++)
            {
                float y = 0.8f + i * 0.85f, rad = 1.5f - i * 0.38f;
                Cone(mb, m * Matrix4x4.TRS(new Vector3(0, y * s, 0), Quaternion.Euler(0, i * 23 + seed % 60, 0), Vector3.one * s), 7, rad, 0f, 1.5f, g, 0.18f, seed + i);
            }
        }

        public static void RoundTree(MB mb, Matrix4x4 m, int seed)
        {
            var r = new System.Random(seed);
            float s = 0.85f + (float)r.NextDouble() * 0.45f;
            Cone(mb, m * Matrix4x4.Scale(Vector3.one * s), 6, 0.25f, 0.18f, 1.8f, Pal.H("7A5232"), 0.1f, seed);
            Color g = Color.Lerp(Pal.H("58A83A"), Pal.H("8CC63F"), (float)r.NextDouble());
            if (r.NextDouble() < 0.18) g = Pal.H("E39A3B"); // a few autumn trees
            Ico(mb, m * Matrix4x4.TRS(new Vector3(0, 2.6f * s, 0), Quaternion.identity, new Vector3(1.5f, 1.3f, 1.5f) * s), 1, g, 0.22f, 0.2f, seed);
            Ico(mb, m * Matrix4x4.TRS(new Vector3(0.7f * s, 2.1f * s, 0.2f * s), Quaternion.identity, Vector3.one * 0.9f * s), 1, g, 0.25f, 0.2f, seed + 5);
            Ico(mb, m * Matrix4x4.TRS(new Vector3(-0.6f * s, 2.2f * s, -0.3f * s), Quaternion.identity, Vector3.one * 0.85f * s), 1, g, 0.25f, 0.2f, seed + 9);
        }

        public static void Rock(MB mb, Matrix4x4 m, int seed, float size)
        {
            var r = new System.Random(seed);
            Color col = Color.Lerp(Pal.H("8A8D91"), Pal.H("A9A59B"), (float)r.NextDouble());
            Ico(mb, m * Matrix4x4.TRS(new Vector3(0, size * 0.35f, 0), Quaternion.Euler(0, seed * 37 % 360, 0), new Vector3(size, size * 0.7f, size * 0.9f)), 1, col, 0.28f, 0.15f, seed);
            if (size > 1f)
                Ico(mb, m * Matrix4x4.TRS(new Vector3(size * 0.8f, size * 0.15f, size * 0.3f), Quaternion.identity, Vector3.one * size * 0.4f), 0, col, 0.2f, 0.15f, seed + 3);
        }

        public static void Bush(MB mb, Matrix4x4 m, int seed, Color? tint = null)
        {
            var r = new System.Random(seed);
            Color g = tint.HasValue ? Color.Lerp(tint.Value * 0.85f, tint.Value * 1.12f, (float)r.NextDouble()) : Color.Lerp(Pal.H("3F8E3A"), Pal.H("5DAA3E"), (float)r.NextDouble());
            g.a = 1f;
            Ico(mb, m * Matrix4x4.TRS(new Vector3(0, 0.45f, 0), Quaternion.identity, new Vector3(1.1f, 0.85f, 1f)), 1, g, 0.25f, 0.2f, seed);
            if (r.NextDouble() < 0.35)
            {
                // a few berries
                for (int i = 0; i < 4; i++)
                {
                    float a = (float)r.NextDouble() * 6.28f;
                    Ico(mb, m * Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.85f, 0.5f + (float)r.NextDouble() * 0.4f, Mathf.Sin(a) * 0.8f), Quaternion.identity, Vector3.one * 0.09f), 0, Pal.H("D7263D"), 0f, 0.1f, seed + i);
                }
            }
        }

        public static void Grass(MB mb, Vector3 p, int seed, Color baseCol)
        {
            var r = new System.Random(seed);
            for (int i = 0; i < 3; i++)
            {
                float a = (float)r.NextDouble() * 6.28f, h = 0.25f + (float)r.NextDouble() * 0.3f, w = 0.06f;
                Vector3 side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * w;
                Vector3 lean = new Vector3((float)r.NextDouble() - 0.5f, 0, (float)r.NextDouble() - 0.5f) * 0.15f;
                Vector3 o = new Vector3(((float)r.NextDouble() - 0.5f) * 0.25f, 0, ((float)r.NextDouble() - 0.5f) * 0.25f);
                Color col = Vary(baseCol, 0.25f, r);
                Vector3 outw = Vector3.Cross(side, Vector3.up);
                mb.Tri(Matrix4x4.identity, p + o - side, p + o + side, p + o + lean + Vector3.up * h, col, outw);
            }
        }

        public static void Flower(MB mb, Vector3 p, int seed)
        {
            var r = new System.Random(seed);
            Color[] petals = { Pal.H("FFFFFF"), Pal.H("FFD54F"), Pal.H("F48FB1"), Pal.H("B39DDB"), Pal.H("FF8A65") };
            Color pc = petals[r.Next(petals.Length)];
            float h = 0.22f + (float)r.NextDouble() * 0.15f;
            Vector3 top = p + Vector3.up * h;
            mb.Tri(Matrix4x4.identity, p + new Vector3(-0.015f, 0, 0), p + new Vector3(0.015f, 0, 0), top, Pal.H("4C8C2B"), Vector3.forward);
            for (int i = 0; i < 5; i++)
            {
                float a0 = i * 1.2566f, a1 = a0 + 0.9f;
                Vector3 e0 = top + new Vector3(Mathf.Cos(a0), 0.15f, Mathf.Sin(a0)) * 0.11f;
                Vector3 e1 = top + new Vector3(Mathf.Cos(a1), 0.15f, Mathf.Sin(a1)) * 0.11f;
                mb.Tri(Matrix4x4.identity, top, e0, e1, pc, Vector3.up);
            }
            Ico(mb, Matrix4x4.TRS(top + Vector3.up * 0.02f, Quaternion.identity, Vector3.one * 0.035f), 0, Pal.H("F9A825"), 0f, 0f, seed);
        }

        public static void Apple(MB mb, Matrix4x4 m, bool golden)
        {
            Color body = golden ? Pal.H("FFC928") : Pal.H("E53935");
            Ico(mb, m * Matrix4x4.Scale(new Vector3(0.42f, 0.38f, 0.42f)), 1, body, 0.04f, 0.12f, golden ? 7 : 3);
            Cone(mb, m * Matrix4x4.TRS(new Vector3(0, 0.3f, 0), Quaternion.Euler(0, 0, 10), Vector3.one), 5, 0.035f, 0.025f, 0.22f, Pal.H("6D4C2F"), 0.05f, 2);
            Vector3 b = new Vector3(0.02f, 0.45f, 0), l1 = new Vector3(0.22f, 0.53f, 0.05f), l2 = new Vector3(0.12f, 0.47f, -0.1f), l3 = new Vector3(0.14f, 0.58f, 0.08f);
            mb.Tri(m, b, l1, l2, Pal.H("4CAF50"), Vector3.up);
            mb.Tri(m, b, l3, l1, Pal.H("66BB6A"), Vector3.up);
        }

        public static void Cloud(MB mb, Matrix4x4 m, int seed)
        {
            var r = new System.Random(seed);
            int n = 4 + r.Next(3);
            for (int i = 0; i < n; i++)
            {
                float x = (i - n * 0.5f) * 1.6f + (float)r.NextDouble();
                float s = 1.4f + (float)r.NextDouble() * 1.4f - Mathf.Abs(i - n * 0.5f) * 0.25f;
                Ico(mb, m * Matrix4x4.TRS(new Vector3(x, (float)r.NextDouble() * 0.6f, (float)r.NextDouble() - 0.5f), Quaternion.identity, new Vector3(s, s * 0.75f, s)), 1, Color.white, 0.12f, 0.06f, seed + i);
            }
        }

        public static Mesh Sphere(int sub, float jitter = 0f, int seed = 1, float colorVar = 0.1f)
        {
            var mb = new MB();
            Ico(mb, Matrix4x4.identity, sub, Color.white, jitter, colorVar, seed);
            return mb.Build("sphere");
        }
    }
}
