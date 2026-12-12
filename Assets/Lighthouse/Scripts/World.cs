using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    public class Reef
    {
        public Vector2 p;      // x, z
        public float r;
        public Vector2 vel;    // icebergs drift
        public bool iceberg, island, whale;
        public Transform t;
        // whales: swim in a circle and only block boats while surfaced
        public Vector2 orbitC; public float orbitR, orbitW, orbitA, cycle, surface = 1f;
        public bool Solid => !whale || surface > 0.5f;
    }

    public class FogPatch
    {
        public Vector2 p;
        public float r, speed;
        public Transform t;
    }

    /// <summary>
    /// Builds everything you see: the sea, the lighthouse rock, the coast and harbours,
    /// and per night the reefs, icebergs, fog banks and rain. All meshes are procedural.
    /// </summary>
    public class World : MonoBehaviour
    {
        public static Material Lit, Glow, FogMat, GhostMat, LensMat, CloudMat, ParticleMat;
        public GameObject Tower, LampTop, Gallery, Interior;
        public System.Action<Reef> Surfaced;

        /// <summary>Distance scale: the night layouts in Levels.cs are authored small and spread out by this much.</summary>
        public const float S = 3f;
        public const float MinX = -8.6f * S, MaxX = 8.6f * S, MinZ = -2.6f * S, MaxZ = 25.5f * S;
        public static readonly Vector3 Lamp = new Vector3(0f, 9.2f, 0f);
        public static readonly Vector3[] Harbours = { new Vector3(-7.4f * S, 0f, 1.6f * S), new Vector3(7.4f * S, 0f, 1.6f * S) };

        public readonly List<Reef> reefs = new List<Reef>();
        public readonly List<FogPatch> fogs = new List<FogPatch>();

        Transform nightRoot;
        Mesh sea;
        Vector3[] seaBase, seaV;
        Color[] seaC;
        const int SX = 44, SZ = 54;
        const float SX0 = -66f, SZ0 = -66f;
        float waveAmp = 1f, waveTarget = 1f;
        readonly List<Renderer> buoyLights = new List<Renderer>();
        ParticleSystem rain, snow;
        Renderer seaR, farR;
        readonly List<Renderer> rockRs = new List<Renderer>();
        RegionDef region;
        MaterialPropertyBlock mpb;

        public static void InitMaterials()
        {
            if (Lit != null) return;
            var sh = Shader.Find("Lighthouse/LowPoly");
            if (sh == null) sh = Shader.Find("Diffuse");
            Lit = new Material(sh) { enableInstancing = true };
            var g = Shader.Find("Lighthouse/Glow");
            Glow = new Material(g != null ? g : Shader.Find("Sprites/Default"));
            var f = Shader.Find("Lighthouse/Fog");
            FogMat = new Material(f != null ? f : Shader.Find("Sprites/Default"));
            FogMat.color = new Color(1f, 1f, 1f, 0.2f); // fog meshes are opaque grey, the tint sets how see-through
            GhostMat = new Material(FogMat) { color = new Color(0.6f, 1f, 0.75f, 0.55f) };
            var ps = Shader.Find("Lighthouse/Particle");
            ParticleMat = new Material(ps != null ? ps : g);
            LensMat = new Material(FogMat) { color = new Color(1f, 0.95f, 0.8f, 0.35f) };
            CloudMat = new Material(FogMat) { color = new Color(0.2f, 0.23f, 0.3f, 0.6f) };
        }

        public static GameObject MeshObj(string name, Mesh m, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        public void Init()
        {
            InitMaterials();
            mpb = new MaterialPropertyBlock();
            BuildSea();
            BuildLighthouse();
            BuildCoast();
            BuildRain();
            BuildSnow();
            BuildSky();
            BuildClouds();
            BuildMoonPath();
        }

        void BuildSnow()
        {
            var go = new GameObject("Snow");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0, 22f, 20f);
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            snow = go.AddComponent<ParticleSystem>();
            snow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = snow.main;
            main.loop = true;
            main.startLifetime = 9f;
            main.startSpeed = 2.5f;
            main.startSize = 0.18f;
            main.startColor = new Color(0.85f, 0.9f, 1f, 0.6f);
            main.maxParticles = 2500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = snow.emission;
            em.rateOverTime = 250f;
            var sh = snow.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(90f, 90f, 0.1f);
            var noise = snow.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.25f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticleMat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.maxParticleSize = 0.012f; // flakes right in front of the camera stay small
        }

        /// <summary>Weather event: a fog bank rolls in from one side.</summary>
        public void AddFogPatch(System.Random ir)
        {
            float r = (3.2f + (float)ir.NextDouble() * 1.4f) * S;
            bool left = ir.NextDouble() < 0.5;
            var p = new Vector2(left ? MinX - r * 0.5f : MaxX + r * 0.5f, (8f + (float)ir.NextDouble() * 10f) * S);
            fogs.Add(MakeFog(p, r, (0.3f + (float)ir.NextDouble() * 0.15f) * S * (left ? 1f : -1f), fogs.Count + 50));
        }

        FogPatch MakeFog(Vector2 p, float r, float speed, int seed)
        {
            var mb = new MB();
            for (int j = 0; j < 5; j++)
            {
                float a = j * 1.26f;
                Vector3 o = j == 0 ? Vector3.zero : new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * 0.45f;
                Kit.Ico(mb, Kit.TRS(o, Quaternion.identity, new Vector3(r * 0.65f, 1.6f, r * 0.6f)), 1, new Color(0.62f, 0.68f, 0.76f, 0.16f), 0.15f, 0.05f, 300 + seed * 10 + j);
            }
            var go = MeshObj("Fog", mb.Build("fog"), FogMat, nightRoot);
            go.transform.position = new Vector3(p.x, 1.6f, p.y);
            return new FogPatch { p = p, r = r, speed = speed, t = go.transform };
        }

        Transform cloudRoot;
        void BuildClouds()
        {
            cloudRoot = new GameObject("Clouds").transform;
            cloudRoot.SetParent(transform, false);
            var rnd = new System.Random(21);
            var mb = new MB();
            for (int c = 0; c < 16; c++)
            {
                float yaw = (float)rnd.NextDouble() * Mathf.PI * 2f, dist = 170f + (float)rnd.NextDouble() * 90f, h = 40f + (float)rnd.NextDouble() * 55f;
                Vector3 centre = new Vector3(Mathf.Sin(yaw) * dist, h, Mathf.Cos(yaw) * dist);
                int puffs = 4 + rnd.Next(4);
                for (int p = 0; p < puffs; p++)
                {
                    Vector3 o = new Vector3(((float)rnd.NextDouble() - 0.5f) * 50f, ((float)rnd.NextDouble() - 0.5f) * 6f, ((float)rnd.NextDouble() - 0.5f) * 20f);
                    float sz = 10f + (float)rnd.NextDouble() * 14f;
                    Kit.Ico(mb, Kit.TRS(centre + Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0) * o, Quaternion.identity, new Vector3(sz * 1.6f, sz * 0.45f, sz)), 1, Color.white, 0.25f, 0.1f, c * 10 + p);
                }
            }
            MeshObj("CloudLayer", mb.Build("clouds"), CloudMat, cloudRoot);
        }

        // moonlight glitter on the water toward the moon
        Mesh moonPath;
        Color[] mpCol;
        float[] mpSeed;
        void BuildMoonPath()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            var rnd = new System.Random(31);
            Vector3 md = new Vector3(-0.45f, 0f, 0.84f).normalized, side = Vector3.Cross(Vector3.up, md);
            int n = 180;
            mpSeed = new float[n];
            for (int i = 0; i < n; i++)
            {
                float d = Mathf.Lerp(18f, 190f, Mathf.Pow((float)rnd.NextDouble(), 0.7f));
                float lat = ((float)rnd.NextDouble() - 0.5f) * (2f + d * 0.12f);
                Vector3 c = md * d + side * lat + Vector3.up * 0.18f;
                float w = 0.6f + d * 0.02f, l = 0.12f + d * 0.004f;
                int o = v.Count;
                v.Add(c - side * w - md * l); v.Add(c + side * w - md * l); v.Add(c + side * w + md * l); v.Add(c - side * w + md * l);
                t.Add(o); t.Add(o + 2); t.Add(o + 1); t.Add(o); t.Add(o + 3); t.Add(o + 2);
                mpSeed[i] = (float)rnd.NextDouble() * 50f;
            }
            mpCol = new Color[v.Count];
            moonPath = new Mesh { name = "moonpath" };
            moonPath.MarkDynamic();
            moonPath.SetVertices(v);
            moonPath.colors = mpCol;
            moonPath.SetTriangles(t, 0);
            moonPath.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
            MeshObj("MoonPath", moonPath, Glow, transform);
        }

        public float moonBright = 1f;
        readonly List<Transform> surfs = new List<Transform>();

        void BuildSky()
        {
            var sky = new MB();
            var rnd = new System.Random(12);
            for (int i = 0; i < 140; i++)
            {
                float yaw = (float)rnd.NextDouble() * Mathf.PI * 2f, el = Mathf.Lerp(0.04f, 1.2f, (float)rnd.NextDouble());
                Vector3 d = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(yaw) * Mathf.Cos(el));
                float b = 0.25f + 0.6f * (float)rnd.NextDouble();
                Kit.Ico(sky, Kit.TRS(d * 300f, Quaternion.identity, Vector3.one * (0.4f + 0.55f * (float)rnd.NextDouble())), 0, new Color(b, b, b * 1.1f), 0f, 0f, i);
            }
            Vector3 md = new Vector3(-0.45f, 0.32f, 0.84f).normalized * 290f;
            Kit.Ico(sky, Kit.TRS(md, Quaternion.identity, Vector3.one * 13f), 1, new Color(0.95f, 0.92f, 0.8f), 0f, 0f, 500);
            Kit.Ico(sky, Kit.TRS(md, Quaternion.identity, Vector3.one * 23f), 1, new Color(0.12f, 0.12f, 0.14f), 0f, 0f, 501);
            MeshObj("Sky", sky.Build("sky"), Glow, transform);
        }

        // ---------------- static scenery ----------------

        void BuildSea()
        {
            int quads = SX * SZ;
            seaBase = new Vector3[quads * 6];
            seaV = new Vector3[quads * 6];
            seaC = new Color[quads * 6];
            var tris = new int[quads * 6];
            var rnd = new System.Random(5);
            float cw = 3f, ch = 3f;
            int k = 0;
            for (int z = 0; z < SZ; z++)
                for (int x = 0; x < SX; x++)
                {
                    Vector3 a = new Vector3(SX0 + x * cw, 0, SZ0 + z * ch), b = a + new Vector3(cw, 0, 0), c = a + new Vector3(cw, 0, ch), d = a + new Vector3(0, 0, ch);
                    Vector3[] q = (x + z) % 2 == 0 ? new[] { a, d, c, a, c, b } : new[] { a, d, b, b, d, c };
                    for (int i = 0; i < 6; i++)
                    {
                        seaBase[k + i] = q[i];
                        tris[k + i] = k + i;
                    }
                    for (int tri = 0; tri < 2; tri++)
                    {
                        float v = (float)rnd.NextDouble();
                        Color col = Color.Lerp(Pal.H("0E2A47"), Pal.H("16406A"), v);
                        for (int i = 0; i < 3; i++) seaC[k + tri * 3 + i] = col;
                    }
                    k += 6;
                }
            sea = new Mesh { name = "sea" };
            sea.MarkDynamic();
            sea.vertices = seaBase;
            sea.colors = seaC;
            sea.triangles = tris;
            sea.RecalculateNormals();
            sea.bounds = new Bounds(new Vector3(0, 0, 15), new Vector3(136, 6, 166));
            seaR = MeshObj("Sea", sea, Lit, transform).GetComponent<Renderer>();
            // flat sea beyond the waves, out to where the night haze swallows it
            var far = new MB();
            Kit.Box(far, Kit.TRS(new Vector3(0, -0.12f, 0), Quaternion.identity, Vector3.one), new Vector3(900f, 0.02f, 900f), Pal.H("0E2A47"));
            farR = MeshObj("FarSea", far.Build("farsea"), Lit, transform).GetComponent<Renderer>();
        }

        void BuildLighthouse()
        {
            var mb = new MB();
            var id = Matrix4x4.identity;
            // the rock it stands on
            Kit.Ico(mb, Kit.TRS(new Vector3(0, -0.3f, 0), Quaternion.identity, new Vector3(2.1f, 0.9f, 2.0f)), 1, Pal.H("4A4F57"), 0.22f, 0.18f, 3);
            Kit.Ico(mb, Kit.TRS(new Vector3(1.2f, -0.2f, -0.7f), Quaternion.identity, new Vector3(0.9f, 0.6f, 0.8f)), 0, Pal.H("3F444C"), 0.2f, 0.15f, 4);
            Kit.Ico(mb, Kit.TRS(new Vector3(-1.1f, -0.25f, 0.6f), Quaternion.identity, new Vector3(0.8f, 0.5f, 0.9f)), 0, Pal.H("555A61"), 0.2f, 0.15f, 5);
            // keeper's cottage
            Kit.Box(mb, Kit.TRS(new Vector3(-0.95f, 0.65f, -0.55f), Quaternion.Euler(0, 20, 0), Vector3.one), new Vector3(0.8f, 0.55f, 0.6f), Pal.H("D8D2C4"));
            Kit.Cone(mb, Kit.TRS(new Vector3(-0.95f, 0.92f, -0.55f), Quaternion.Euler(0, 65, 0), Vector3.one), 4, 0.62f, 0f, 0.4f, Pal.H("8E3B2F"), 0.05f, 2);
            MeshObj("Rock", mb.Build("rock"), Lit, transform).transform.localScale = Vector3.one * 1.8f;
            // cottage window
            var win = new MB();
            Kit.Box(win, Kit.TRS(new Vector3(-0.83f, 0.62f, -0.88f), Quaternion.Euler(0, 20, 0), Vector3.one), new Vector3(0.18f, 0.16f, 0.04f), Pal.H("FFC861"));
            var winGo = MeshObj("Window", win.Build("win"), Lit, transform);
            winGo.transform.localScale = Vector3.one * 1.8f;
            mpb.SetFloat("_Emission", 1f);
            winGo.GetComponent<Renderer>().SetPropertyBlock(mpb);

            // roof + glowing lamp room seen from outside (hidden in first person: we stand inside)
            LampTop = new GameObject("LampTop");
            LampTop.transform.SetParent(transform, false);
            var roof = new MB();
            Kit.Cone(roof, Kit.TRS(new Vector3(0, 1.3f, 0), Quaternion.identity, Vector3.one), 10, 0.85f, 0.08f, 0.7f, Pal.H("2B2D31"), 0.05f, 21);
            MeshObj("Roof", roof.Build("roof"), Lit, LampTop.transform);
            var lamp = new MB();
            Kit.Cone(lamp, Kit.TRS(new Vector3(0, 0.1f, 0), Quaternion.identity, Vector3.one), 10, 0.6f, 0.6f, 1.1f, Pal.H("FFE7A3"), 0.02f, 22);
            MeshObj("LampRoom", lamp.Build("lamp"), Lit, LampTop.transform).GetComponent<Renderer>().SetPropertyBlock(mpb);

            // the gallery outside the glass
            var gal = new MB();
            Kit.Cone(gal, Kit.TRS(new Vector3(0, -0.1f, 0), Quaternion.identity, Vector3.one), 16, 1.35f, 1.35f, 0.12f, Pal.H("2B2D31"), 0.05f, 40);
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI * 2f / 20f;
                Kit.Box(gal, Kit.TRS(new Vector3(Mathf.Cos(a) * 1.3f, 0.3f, Mathf.Sin(a) * 1.3f), Quaternion.identity, Vector3.one), new Vector3(0.05f, 0.65f, 0.05f), Pal.H("3A3D42"));
            }
            Kit.Cone(gal, Kit.TRS(new Vector3(0, 0.6f, 0), Quaternion.identity, Vector3.one), 20, 1.32f, 1.32f, 0.06f, Pal.H("3A3D42"), 0.05f, 41, false);
            Gallery = MeshObj("Gallery", gal.Build("gallery"), Lit, transform);
            Gallery.SetActive(false); // seen only from outside; in first person it blocked the view

            // the lamp room around you in first person: just the great lens below you
            Interior = new GameObject("Interior");
            Interior.transform.SetParent(transform, false);
            var fr = new MB();
            Color brass = Pal.H("B08A3E"), iron = Pal.H("2B2D31");
            // no window frames or rails: nothing should block the view of the sea
            // the Fresnel lens: brass rings around glowing glass, on a pedestal
            Kit.Cone(fr, Kit.TRS(new Vector3(0, 0.02f, 0), Quaternion.identity, Vector3.one), 8, 0.18f, 0.14f, 0.12f, brass, 0.03f, 54);
            for (int r = 0; r < 5; r++)
                Kit.Cone(fr, Kit.TRS(new Vector3(0, 0.14f + r * 0.12f, 0), Quaternion.identity, Vector3.one), 16, 0.33f, 0.33f, 0.02f, brass, 0.03f, 60 + r, false);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Kit.Box(fr, Kit.TRS(new Vector3(Mathf.Cos(a) * 0.33f, 0.4f, Mathf.Sin(a) * 0.33f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector3.one), new Vector3(0.02f, 0.52f, 0.02f), brass);
            }
            MeshObj("Frames", fr.Build("frames"), Lit, Interior.transform);
            var glass = new MB();
            for (int r = 0; r < 4; r++)
                Kit.Cone(glass, Kit.TRS(new Vector3(0, 0.16f + r * 0.12f, 0), Quaternion.identity, Vector3.one), 16, 0.32f - Mathf.Abs(r - 1.5f) * 0.03f, 0.32f - Mathf.Abs(r - 1.5f) * 0.03f, 0.1f, new Color(1f, 0.92f, 0.7f), 0f, 70 + r, false);
            MeshObj("LensGlass", glass.Build("lensglass"), LensMat, Interior.transform);
            var core = new MB();
            Kit.Ico(core, Kit.TRS(new Vector3(0, 0.4f, 0), Quaternion.identity, Vector3.one * 0.12f), 1, Pal.H("FFF0C0"), 0f, 0f, 1);
            MeshObj("Flame", core.Build("flame"), Lit, Interior.transform).GetComponent<Renderer>().SetPropertyBlock(mpb);
        }

        /// <summary>(Re)builds the striped tower for the chosen paint and Taller Tower level, and puts the top floors on it.</summary>
        public void BuildTower(int level, Color a, Color b)
        {
            if (Tower != null) Destroy(Tower);
            var mb = new MB();
            float top = 8.72f + 3f * level, y = 0.5f, h = (top - 0.5f);
            int segs = 6 + 2 * level;
            for (int i = 0; i < segs; i++)
            {
                float sh = h / segs, r0 = Mathf.Lerp(1.0f + 0.12f * level, 0.68f, i / (float)segs), r1 = Mathf.Lerp(1.0f + 0.12f * level, 0.68f, (i + 1) / (float)segs);
                Kit.Cone(mb, Kit.TRS(new Vector3(0, y, 0), Quaternion.identity, Vector3.one), 10, r0, r1, sh, i % 2 == 0 ? a : b, 0.04f, 10 + i, false);
                y += sh;
            }
            Tower = MeshObj("Tower", mb.Build("tower"), Lit, transform);
            LampTop.transform.localPosition = new Vector3(0, top, 0);
            Gallery.transform.localPosition = new Vector3(0, top, 0);
            Interior.transform.localPosition = new Vector3(0, top, 0);
        }

        void BuildCoast()
        {
            var mb = new MB();
            var lights = new MB();
            var rnd = new System.Random(7);
            // shoreline along the bottom
            for (int i = 0; i < 14; i++)
            {
                float x = -12f + i * 1.85f + (float)rnd.NextDouble() * 0.6f;
                if (Mathf.Abs(x) < 6.2f)
                    Kit.Ico(mb, Kit.TRS(new Vector3(x, -0.4f, -4.4f - (float)rnd.NextDouble()), Quaternion.Euler(0, rnd.Next(360), 0), new Vector3(1.6f, 1.1f, 1.4f)), 1, Pal.H("3A3F46"), 0.25f, 0.15f, 30 + i);
            }
            // the two headlands with the harbour towns
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 7; i++)
                {
                    float z = -5f + i * 1.3f;
                    float x = side * (10.4f + (float)rnd.NextDouble() * 0.7f + (i < 3 ? -1.2f : 0f));
                    Kit.Ico(mb, Kit.TRS(new Vector3(x, -0.2f, z), Quaternion.Euler(0, rnd.Next(360), 0), new Vector3(1.9f, 1.3f, 1.5f)), 1, Pal.H("3D4249"), 0.25f, 0.15f, 50 + i + side * 10);
                }
                for (int h = 0; h < 6; h++)
                {
                    float x = side * (9.2f + (h % 3) * 0.75f), z = -2.8f + (h / 3) * 1.4f + (h % 3) * 0.3f;
                    Color wall = h % 2 == 0 ? Pal.H("B9A487") : Pal.H("8F6E5A");
                    Kit.Box(mb, Kit.TRS(new Vector3(x, 0.75f, z), Quaternion.Euler(0, side * 15, 0), Vector3.one), new Vector3(0.6f, 0.5f, 0.5f), wall);
                    Kit.Cone(mb, Kit.TRS(new Vector3(x, 1.0f, z), Quaternion.Euler(0, 45 + side * 15, 0), Vector3.one), 4, 0.45f, 0f, 0.35f, Pal.H("4A3A35"), 0.05f, 70 + h);
                    Kit.Box(lights, Kit.TRS(new Vector3(x - side * 0.31f, 0.75f, z), Quaternion.Euler(0, side * 15, 0), Vector3.one), new Vector3(0.04f, 0.14f, 0.16f), Pal.H("FFCB6B"));
                }
                // pier
                Kit.Box(mb, Kit.TRS(new Vector3(side * 8.6f, 0.15f, 0.4f), Quaternion.identity, Vector3.one), new Vector3(1.6f, 0.12f, 0.35f), Pal.H("6B4F3A"));
            }
            MeshObj("Coast", mb.Build("coast"), Lit, transform).transform.localScale = Vector3.one * S;
            var tl = MeshObj("TownLights", lights.Build("townlights"), Lit, transform);
            tl.transform.localScale = Vector3.one * S;
            var lr = tl.GetComponent<Renderer>();
            mpb.SetFloat("_Emission", 1f);
            lr.SetPropertyBlock(mpb);

            // harbour buoys: red on the left, green on the right of each mouth
            for (int h = 0; h < 2; h++)
            {
                var hp = Harbours[h];
                for (int b = 0; b < 2; b++)
                {
                    var pos = hp + new Vector3(0, 0, (b == 0 ? -1.1f : 1.1f) * S * 0.8f);
                    var bm = new MB();
                    Color c = b == 0 ? Pal.H("D63A2F") : Pal.H("3BAA4F");
                    Kit.Cone(bm, Matrix4x4.identity, 6, 0.18f, 0.08f, 0.45f, c, 0.05f, 90 + b);
                    var go = MeshObj("Buoy", bm.Build("buoy"), Lit, transform);
                    go.transform.position = pos;
                    go.transform.localScale = Vector3.one * 2.4f;
                    var gl = new MB();
                    Kit.Ico(gl, Kit.TRS(new Vector3(0, 0.5f, 0), Quaternion.identity, Vector3.one * 0.09f), 0, c * 1.6f, 0f, 0f, 1);
                    var light = MeshObj("BuoyLight", gl.Build("buoylight"), Lit, go.transform);
                    var blr = light.GetComponent<Renderer>();
                    blr.SetPropertyBlock(mpb); // mpb still holds _Emission = 1
                    buoyLights.Add(blr);
                }
            }
        }

        void BuildRain()
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0, 24f, 10f);
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            rain = go.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = rain.main;
            main.loop = true;
            main.startLifetime = 1.7f;
            main.startSpeed = 14f;
            main.startSize = 0.07f;
            main.startColor = new Color(0.7f, 0.8f, 1f, 0.35f);
            main.maxParticles = 5000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = rain.emission;
            em.rateOverTime = 2200f;
            var sh = rain.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(80f, 90f, 0.1f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticleMat;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.maxParticleSize = 0.02f;
            r.lengthScale = 4f;
            r.velocityScale = 0.03f;
        }

        // ---------------- per night ----------------

        public void BuildNight(NightDef n)
        {
            if (nightRoot != null) Destroy(nightRoot.gameObject);
            nightRoot = new GameObject("Night").transform;
            nightRoot.SetParent(transform, false);
            reefs.Clear();
            fogs.Clear();
            surfs.Clear();

            reefs.Add(new Reef { p = Vector2.zero, r = 3.4f, island = true });

            for (int i = 0; i < n.reefs.Length; i++)
            {
                var d = n.reefs[i];
                d = new Vector3(d.x * S, d.y * S, d.z * 1.9f); // spread out, rocks a bit bigger
                var mb = new MB();
                var rnd = new System.Random(n.seed * 31 + i);
                Kit.Ico(mb, Kit.TRS(Vector3.zero, Quaternion.Euler(0, rnd.Next(360), 0), new Vector3(d.z, d.z * 0.45f, d.z * 0.9f)), 1, Pal.H("3B4048"), 0.3f, 0.18f, i + 1);
                for (int j = 0; j < 3; j++)
                {
                    float a = (float)rnd.NextDouble() * 6.28f;
                    Kit.Ico(mb, Kit.TRS(new Vector3(Mathf.Cos(a) * d.z * 0.8f, 0, Mathf.Sin(a) * d.z * 0.8f), Quaternion.identity, Vector3.one * d.z * 0.35f), 0, Pal.H("484D55"), 0.25f, 0.15f, i * 7 + j);
                }
                // white surf ring
                var surf = new MB();
                Ring(surf, d.z * 1.08f, 0.22f, new Color(0.8f, 0.9f, 1f, 0.3f));
                var go = MeshObj("Reef", mb.Build("reef"), Lit, nightRoot);
                go.transform.position = new Vector3(d.x, 0, d.y);
                var sf = MeshObj("Surf", surf.Build("surf"), Glow, go.transform).transform;
                sf.localPosition = new Vector3(0, 0.12f, 0);
                surfs.Add(sf);
                reefs.Add(new Reef { p = new Vector2(d.x, d.y), r = d.z, t = go.transform });
            }

            var ir = new System.Random(n.seed + 5);
            for (int i = 0; i < n.icebergs; i++)
            {
                float r = (0.8f + (float)ir.NextDouble() * 0.4f) * 1.9f;
                var p = new Vector2(-6f + (float)ir.NextDouble() * 12f, 6f + i * (13f / Mathf.Max(1, n.icebergs)) + (float)ir.NextDouble() * 2f) * S;
                var mb = new MB();
                Kit.Ico(mb, Kit.TRS(new Vector3(0, 0.15f, 0), Quaternion.identity, new Vector3(r, r * 0.9f, r * 0.85f)), 1, Pal.H("DDEFF7"), 0.35f, 0.12f, 200 + i);
                var go = MeshObj("Iceberg", mb.Build("ice"), Lit, nightRoot);
                go.transform.position = new Vector3(p.x, 0, p.y);
                float sp = (0.3f + (float)ir.NextDouble() * 0.25f) * S * (ir.NextDouble() < 0.5 ? -1f : 1f);
                reefs.Add(new Reef { p = p, r = r, iceberg = true, vel = new Vector2(sp, 0), t = go.transform });
            }

            for (int i = 0; i < n.fog; i++)
            {
                float r = (3.2f + (float)ir.NextDouble() * 1.4f) * S;
                var p = new Vector2(-6f + (float)ir.NextDouble() * 12f, 8f + i * (12f / Mathf.Max(1, n.fog)) + (float)ir.NextDouble() * 3f) * S;
                fogs.Add(MakeFog(p, r, (0.18f + (float)ir.NextDouble() * 0.15f) * S * (i % 2 == 0 ? 1f : -1f), i));
            }

            for (int i = 0; i < n.whales; i++)
            {
                var mb = new MB();
                Kit.Ico(mb, Kit.TRS(Vector3.zero, Quaternion.identity, new Vector3(1.1f, 0.7f, 3.2f)), 1, Pal.H("2D3A4A"), 0.1f, 0.08f, 400 + i);
                Kit.Cone(mb, Kit.TRS(new Vector3(0, 0.1f, -3.4f), Quaternion.Euler(0, 0, 90), Vector3.one), 3, 0.5f, 0f, 1.6f, Pal.H("2D3A4A"), 0.05f, 401 + i);
                var go = MeshObj("Whale", mb.Build("whale"), Lit, nightRoot);
                var c = new Vector2(-4f + (float)ir.NextDouble() * 8f, 9f + i * 5f + (float)ir.NextDouble() * 3f) * S;
                reefs.Add(new Reef { whale = true, r = 2.6f, t = go.transform, orbitC = c, orbitR = (2.5f + (float)ir.NextDouble() * 2f) * S,
                    orbitW = (0.05f + (float)ir.NextDouble() * 0.04f) * (ir.NextDouble() < 0.5 ? 1f : -1f), orbitA = (float)ir.NextDouble() * 6.28f,
                    cycle = (float)ir.NextDouble() * 14f });
            }

            // region colours
            region = n.Region;
            mpb.Clear(); mpb.SetColor("_Color", region.seaTint);
            seaR.SetPropertyBlock(mpb); farR.SetPropertyBlock(mpb);
            mpb.Clear(); mpb.SetColor("_Color", region.rockTint);
            foreach (var r in reefs) if (r.t != null && !r.iceberg && !r.whale) r.t.GetComponent<Renderer>().SetPropertyBlock(mpb);
            FogMat.color = new Color(region.fogTint.r, region.fogTint.g, region.fogTint.b, 0.2f);
            if (region.snow) snow.Play(); else snow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            SetStorm(n.storm);
            BuildTheme(n.theme, nightRoot, n.seed);
        }

        // ---------------- seasonal themes ----------------

        GameObject aurora; Mesh auroraMesh; Color[] auroraCol; Vector3[] auroraBase;
        ParticleSystem skyLanterns;
        string theme;

        void BuildTheme(string th, Transform root, int seed)
        {
            theme = th;
            if (aurora != null) aurora.SetActive(th == "winter");
            if (skyLanterns != null) { if (th == "summer") skyLanterns.Play(); else skyLanterns.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
            if (th == "winter" && aurora == null)
            {
                // northern lights: tall curtains of green and violet light in the northern sky
                var v = new List<Vector3>(); var t = new List<int>();
                int n = 48;
                for (int i = 0; i <= n; i++)
                {
                    float u = i / (float)n, yaw = Mathf.Lerp(-70f, 70f, u) * Mathf.Deg2Rad;
                    float r = 230f + Mathf.Sin(u * 9f) * 25f;
                    var b = new Vector3(Mathf.Sin(yaw) * r, 55f + Mathf.Sin(u * 5f) * 8f, Mathf.Cos(yaw) * r);
                    v.Add(b); v.Add(b + Vector3.up * (45f + Mathf.Sin(u * 13f) * 15f));
                    if (i < n) { int o = i * 2; t.Add(o); t.Add(o + 1); t.Add(o + 3); t.Add(o); t.Add(o + 3); t.Add(o + 2); }
                }
                auroraBase = v.ToArray();
                auroraCol = new Color[v.Count];
                auroraMesh = new Mesh { name = "aurora" };
                auroraMesh.MarkDynamic();
                auroraMesh.SetVertices(v); auroraMesh.colors = auroraCol; auroraMesh.SetTriangles(t, 0);
                auroraMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 600f);
                aurora = MeshObj("Aurora", auroraMesh, Glow, transform);
            }
            if (th == "summer" && skyLanterns == null)
            {
                var go = new GameObject("SkyLanterns");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(0, 2f, 60f);
                go.transform.rotation = Quaternion.Euler(-90, 0, 0);
                skyLanterns = go.AddComponent<ParticleSystem>();
                skyLanterns.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = skyLanterns.main;
                main.loop = true; main.startLifetime = 40f; main.startSpeed = 1.2f; main.startSize = 1.1f;
                main.startColor = new Color(1f, 0.6f, 0.25f, 0.9f); main.maxParticles = 400;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = skyLanterns.emission; em.rateOverTime = 6f;
                var sh = skyLanterns.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(140f, 80f, 1f);
                var noise = skyLanterns.noise; noise.enabled = true; noise.strength = 0.3f; noise.frequency = 0.1f;
                var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = ParticleMat; r.maxParticleSize = 0.03f;
                skyLanterns.Play();
            }
            if (th == "halloween")
            {
                // glowing pumpkins bobbing on the bay
                var rnd = new System.Random(seed);
                var pm = new MB();
                Kit.Ico(pm, Kit.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.6f, 0.45f, 0.6f)), 1, Pal.H("FF8A2A"), 0.05f, 0.05f, 1);
                Kit.Cone(pm, Matrix4x4.Translate(new Vector3(0, 0.4f, 0)), 5, 0.08f, 0.05f, 0.2f, Pal.H("3E6B2A"), 0.02f, 2);
                var mesh = pm.Build("pumpkin");
                for (int i = 0; i < 12; i++)
                {
                    var p = new Vector3((-7f + (float)rnd.NextDouble() * 14f) * S, 0.1f, (3f + (float)rnd.NextDouble() * 18f) * S);
                    var go = MeshObj("Pumpkin", mesh, Lit, root);
                    go.transform.position = p;
                    go.transform.localScale = Vector3.one * 2.2f;
                    mpb.Clear(); mpb.SetFloat("_Emission", 0.85f);
                    go.GetComponent<Renderer>().SetPropertyBlock(mpb);
                }
            }
        }

        void TickTheme(float t)
        {
            if (aurora == null || !aurora.activeSelf) return;
            for (int i = 0; i < auroraCol.Length; i++)
            {
                int col = i / 2; bool top = i % 2 == 1;
                float w = 0.5f + 0.5f * Mathf.Sin(t * 0.4f + col * 0.35f) * Mathf.Sin(t * 0.23f + col * 0.11f);
                Color c = Color.Lerp(new Color(0.2f, 1f, 0.6f), new Color(0.6f, 0.3f, 1f), top ? 0.8f : 0.1f);
                c.a = (top ? 0.0f : 0.55f) * w;
                auroraCol[i] = c;
            }
            auroraMesh.colors = auroraCol;
        }

        GameObject second;
        /// <summary>The partner's lighthouse across the bay (co-op only).</summary>
        /// <param name="standingInIt">The co-op guest stands in this lamp room: hide its lamp and roof, or they fill the whole view.</param>
        public void SetSecondLighthouse(bool on, bool standingInIt = false)
        {
            if (on && second == null)
            {
                second = new GameObject("SecondLighthouse");
                second.transform.SetParent(transform, false);
                var p = GameManager.SecondLighthouse;
                second.transform.position = new Vector3(p.x, 0f, p.y);
                var mb = new MB();
                Kit.Ico(mb, Kit.TRS(new Vector3(0, -0.5f, 0), Quaternion.identity, new Vector3(3.8f, 1.6f, 3.6f)), 1, Pal.H("4A4F57"), 0.22f, 0.18f, 7);
                float y = 0.5f, top = 8.72f;
                for (int i = 0; i < 6; i++)
                {
                    float h = (top - 0.5f) / 6f, r0 = Mathf.Lerp(1.0f, 0.68f, i / 6f), r1 = Mathf.Lerp(1.0f, 0.68f, (i + 1) / 6f);
                    Kit.Cone(mb, Kit.TRS(new Vector3(0, y, 0), Quaternion.identity, Vector3.one), 10, r0, r1, h, i % 2 == 0 ? Pal.H("F2EFE8") : Pal.H("2F6DB0"), 0.04f, 80 + i, false);
                    y += h;
                }
                MeshObj("Tower", mb.Build("tower2"), Lit, second.transform);
                secondTop = new GameObject("Top");
                secondTop.transform.SetParent(second.transform, false);
                var roof = new MB();
                Kit.Cone(roof, Kit.TRS(new Vector3(0, top + 1.3f, 0), Quaternion.identity, Vector3.one), 10, 0.85f, 0.08f, 0.7f, Pal.H("2B2D31"), 0.05f, 90);
                MeshObj("Roof", roof.Build("roof2"), Lit, secondTop.transform);
                var lamp = new MB();
                Kit.Cone(lamp, Kit.TRS(new Vector3(0, top + 0.1f, 0), Quaternion.identity, Vector3.one), 10, 0.6f, 0.6f, 1.1f, Pal.H("D8ECFF"), 0.02f, 91);
                mpb.Clear(); mpb.SetFloat("_Emission", 1f);
                MeshObj("Lamp", lamp.Build("lamp2"), Lit, secondTop.transform).GetComponent<Renderer>().SetPropertyBlock(mpb);
                reefsExtra = new Reef { p = p, r = 3.4f, island = true };
            }
            if (second != null) { second.SetActive(on); secondTop.SetActive(!standingInIt); }
            // and the other way round: the guest looks across at the host's lighthouse, so show its lamp room
            HostTopVisible = on && standingInIt;
            if (reefsExtra != null) { reefs.Remove(reefsExtra); if (on) reefs.Add(reefsExtra); }
        }
        Reef reefsExtra;
        GameObject secondTop;
        /// <summary>The co-op guest looks across at the host's lighthouse, so its lamp room must show.</summary>
        public bool HostTopVisible;

        GameObject works;

        /// <summary>The restored harbour: each finished project adds buildings to both towns.</summary>
        public void BuildHarbourWorks(int level)
        {
            if (works != null) Destroy(works);
            works = null;
            if (level <= 0) return;
            works = new GameObject("HarbourWorks");
            works.transform.SetParent(transform, false);
            works.transform.localScale = Vector3.one * S;
            var mb = new MB();
            var lights = new MB();
            Color wood = Pal.H("7A5A40"), dark = Pal.H("4A3A35"), stone = Pal.H("6E6A66");
            for (int side = -1; side <= 1; side += 2)
            {
                float s = side;
                void House(float x, float z, Vector3 size, Color wall, Color roof, int seed, bool lit)
                {
                    Kit.Box(mb, Kit.TRS(new Vector3(s * x, 0.5f + size.y / 2f, z), Quaternion.Euler(0, s * 12, 0), Vector3.one), size, wall);
                    Kit.Cone(mb, Kit.TRS(new Vector3(s * x, 0.5f + size.y, z), Quaternion.Euler(0, 45 + s * 12, 0), Vector3.one), 4, size.x * 0.78f, 0f, size.y * 0.7f, roof, 0.05f, seed);
                    if (lit)
                        for (int w = -1; w <= 1; w += 2)
                            Kit.Box(lights, Kit.TRS(new Vector3(s * x - s * (size.x / 2f + 0.01f), 0.5f + size.y * 0.5f, z + w * size.z * 0.22f), Quaternion.Euler(0, s * 12, 0), Vector3.one), new Vector3(0.04f, 0.13f, 0.12f), Pal.H("FFCB6B"));
                }
                // 1 jetty: a long new pier on posts
                if (level > 0)
                {
                    Kit.Box(mb, Kit.TRS(new Vector3(s * 8.25f, 0.2f, 1.1f), Quaternion.identity, Vector3.one), new Vector3(0.32f, 0.08f, 1.9f), wood);
                    for (int i = 0; i < 4; i++)
                        Kit.Box(mb, Kit.TRS(new Vector3(s * 8.25f + (i % 2 == 0 ? 0.13f : -0.13f), 0.0f, 0.3f + i * 0.55f), Quaternion.identity, Vector3.one), new Vector3(0.06f, 0.4f, 0.06f), dark);
                }
                // 2 net loft with nets on poles
                if (level > 1)
                {
                    House(9.9f, 0.1f, new Vector3(0.7f, 0.55f, 0.5f), Pal.H("9C7B5C"), dark, 400, false);
                    for (int i = 0; i < 3; i++) Kit.Box(mb, Kit.TRS(new Vector3(s * (9.1f + i * 0.3f), 0.75f, 0.75f), Quaternion.identity, Vector3.one), new Vector3(0.03f, 0.5f, 0.03f), dark);
                    Kit.Box(mb, Kit.TRS(new Vector3(s * 9.4f, 0.85f, 0.75f), Quaternion.identity, Vector3.one), new Vector3(0.62f, 0.25f, 0.01f), Pal.H("5C6E58"));
                }
                // 3 chandlery
                if (level > 2) House(10.7f, -0.6f, new Vector3(0.6f, 0.6f, 0.55f), Pal.H("C9B79A"), Pal.H("3F5566"), 401, true);
                // 4 signal mast with flags and a light
                if (level > 3)
                {
                    Kit.Cone(mb, Kit.TRS(new Vector3(s * 8.9f, 0.5f, -0.5f), Quaternion.identity, Vector3.one), 5, 0.05f, 0.03f, 2.0f, wood, 0.05f, 402);
                    Kit.Box(mb, Kit.TRS(new Vector3(s * 8.9f, 2.1f, -0.5f), Quaternion.identity, Vector3.one), new Vector3(0.7f, 0.03f, 0.03f), wood);
                    Kit.Box(mb, Kit.TRS(new Vector3(s * 8.7f, 1.95f, -0.5f), Quaternion.identity, Vector3.one), new Vector3(0.02f, 0.2f, 0.16f), Pal.H("D63A2F"));
                    Kit.Box(mb, Kit.TRS(new Vector3(s * 9.1f, 1.95f, -0.5f), Quaternion.identity, Vector3.one), new Vector3(0.02f, 0.2f, 0.16f), Pal.H("F2C230"));
                    Kit.Ico(lights, Kit.TRS(new Vector3(s * 8.9f, 2.6f, -0.5f), Quaternion.identity, Vector3.one * 0.09f), 0, Pal.H("FF5A4A"), 0f, 0f, 1);
                }
                // 5 breakwater: a line of stones out past the harbour mouth
                if (level > 4)
                    for (int i = 0; i < 6; i++)
                        Kit.Ico(mb, Kit.TRS(new Vector3(s * (8.6f + i * 0.38f), -0.15f, 2.7f + i * 0.08f), Quaternion.Euler(0, i * 50, 0), new Vector3(0.42f, 0.45f, 0.38f)), 0, stone, 0.2f, 0.12f, 410 + i);
                // 6 tavern: big, warm windows
                if (level > 5) House(8.7f, -1.9f, new Vector3(0.9f, 0.7f, 0.6f), Pal.H("B88A5E"), Pal.H("6B2A22"), 403, true);
                // 7 watch house: a small stone tower
                if (level > 6)
                {
                    Kit.Cone(mb, Kit.TRS(new Vector3(s * 10.2f, 0.5f, -1.5f), Quaternion.identity, Vector3.one), 8, 0.3f, 0.26f, 1.3f, stone, 0.08f, 404);
                    Kit.Cone(mb, Kit.TRS(new Vector3(s * 10.2f, 1.8f, -1.5f), Quaternion.identity, Vector3.one), 8, 0.34f, 0f, 0.4f, dark, 0.05f, 405);
                    Kit.Box(lights, Kit.TRS(new Vector3(s * 10.2f - s * 0.27f, 1.5f, -1.5f), Quaternion.identity, Vector3.one), new Vector3(0.04f, 0.12f, 0.1f), Pal.H("FFCB6B"));
                }
                // 8 harbour lights: lamps along both piers
                if (level > 7)
                    for (int i = 0; i < 5; i++)
                    {
                        float z = 0.3f + i * 0.45f;
                        Kit.Box(mb, Kit.TRS(new Vector3(s * 8.42f, 0.45f, z), Quaternion.identity, Vector3.one), new Vector3(0.03f, 0.45f, 0.03f), dark);
                        Kit.Ico(lights, Kit.TRS(new Vector3(s * 8.42f, 0.7f, z), Quaternion.identity, Vector3.one * 0.07f), 0, Pal.H("FFD98A"), 0f, 0f, 2);
                    }
            }
            MeshObj("Works", mb.Build("works"), Lit, works.transform);
            if (lights.Count > 0)
            {
                var lr = MeshObj("WorksLights", lights.Build("workslights"), Lit, works.transform).GetComponent<Renderer>();
                mpb.Clear(); mpb.SetFloat("_Emission", 1f);
                lr.SetPropertyBlock(mpb);
            }
        }

        public void SetStorm(bool on)
        {
            waveTarget = on ? 2.2f : 1f;
            if (on && !rain.isPlaying) rain.Play();
            if (!on && rain.isPlaying) rain.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        public static void Ring(MB mb, float r, float w, Color c, int seg = 28)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                mb.Tri(Matrix4x4.identity, d0 * (r - w), d0 * (r + w), d1 * (r + w), c, Vector3.up);
                mb.Tri(Matrix4x4.identity, d0 * (r - w), d1 * (r + w), d1 * (r - w), c, Vector3.up);
            }
        }

        public bool InFog(Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            foreach (var f in fogs) if ((q - f.p).sqrMagnitude < f.r * f.r * 0.8f) return true;
            return false;
        }

        public float SeaHeight(float x, float z, float t)
        {
            return (0.16f * Mathf.Sin(x * 0.22f + t * 1.0f) + 0.12f * Mathf.Sin(z * 0.3f - t * 0.85f + x * 0.12f) + 0.07f * Mathf.Sin((x + z) * 0.5f + t * 1.5f)) * waveAmp;
        }

        public void Tick(float dt, float t, bool running)
        {
            waveAmp = Mathf.MoveTowards(waveAmp, waveTarget, dt * 0.5f);
            for (int i = 0; i < seaBase.Length; i++)
            {
                var b = seaBase[i];
                b.y = SeaHeight(b.x, b.z, t);
                seaV[i] = b;
            }
            sea.vertices = seaV;
            sea.RecalculateNormals();

            // glitter, breathing surf, drifting clouds
            if (moonPath != null)
            {
                for (int i = 0; i < mpSeed.Length; i++)
                {
                    float k = Mathf.Max(0f, Mathf.Sin(t * (1.2f + (i % 7) * 0.3f) + mpSeed[i])) ;
                    float a = k * k * 0.5f * moonBright;
                    Color c = new Color(0.8f, 0.85f, 1f, a);
                    mpCol[i * 4] = mpCol[i * 4 + 1] = mpCol[i * 4 + 2] = mpCol[i * 4 + 3] = c;
                }
                moonPath.colors = mpCol;
            }
            for (int i = 0; i < surfs.Count; i++)
            {
                if (surfs[i] == null) continue;
                float k = 1f + 0.07f * Mathf.Sin(t * 1.4f + i * 1.7f);
                surfs[i].localScale = new Vector3(k, 1f, k);
            }
            if (cloudRoot != null) cloudRoot.Rotate(0f, dt * 0.25f, 0f);
            TickTheme(t);

            for (int i = 0; i < buoyLights.Count; i++)
                buoyLights[i].enabled = Mathf.Repeat(t + i * 0.5f, 2f) < 0.6f;

            if (!running) return;
            foreach (var r in reefs)
            {
                if (r.whale)
                {
                    r.orbitA += r.orbitW * dt;
                    r.p = r.orbitC + new Vector2(Mathf.Cos(r.orbitA), Mathf.Sin(r.orbitA)) * r.orbitR;
                    r.cycle += dt;
                    float ph = Mathf.Repeat(r.cycle, 14f);           // 9 s under, 5 s surfaced
                    float want = ph > 9f ? 1f : 0f;
                    bool was = r.Solid;
                    r.surface = Mathf.MoveTowards(r.surface, want, dt * 0.8f);
                    if (!was && r.Solid) Surfaced?.Invoke(r);
                    Vector2 tangent = new Vector2(-Mathf.Sin(r.orbitA), Mathf.Cos(r.orbitA)) * Mathf.Sign(r.orbitW);
                    r.t.position = new Vector3(r.p.x, Mathf.Lerp(-2.4f, 0.1f, r.surface), r.p.y);
                    r.t.rotation = Quaternion.LookRotation(new Vector3(tangent.x, 0, tangent.y));
                    continue;
                }
                if (!r.iceberg) continue;
                r.p += r.vel * dt;
                if (r.p.x < MinX + 1.2f * S && r.vel.x < 0 || r.p.x > MaxX - 1.2f * S && r.vel.x > 0) r.vel.x = -r.vel.x;
                r.t.position = new Vector3(r.p.x, SeaHeight(r.p.x, r.p.y, t) * 0.6f, r.p.y);
                r.t.Rotate(0, dt * 4f, 0);
            }
            foreach (var f in fogs)
            {
                f.p.x += f.speed * dt;
                if (f.p.x > MaxX + f.r * 0.6f) f.p.x = MinX - f.r * 0.6f;
                if (f.p.x < MinX - f.r * 0.6f) f.p.x = MaxX + f.r * 0.6f;
                f.t.position = new Vector3(f.p.x, 1.6f, f.p.y);
            }
        }
    }
}
