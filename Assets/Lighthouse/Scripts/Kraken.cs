using UnityEngine;

namespace Lighthouse
{
    /// <summary>
    /// Tentacles rise around a boat and hold it fast. Keep the beam on them until the ring fills
    /// and they let go. If the time runs out the boat is dragged under.
    /// </summary>
    public class Kraken
    {
        public Ship target;
        public Vector2 pos;
        public float banish, timeLeft, t;
        public readonly float gripTime;
        public bool lit;
        public int phase;          // 0 rising, 1 holding, 2 letting go, 3 dragging under, 4 done
        float endT;

        public float Rad => target != null ? target.Rad + 2.4f : 3f;

        const int Arms = 6;
        const float H = 3.6f;
        GameObject go, ringGo;
        Transform[] arms = new Transform[Arms];
        float[] armPhase = new float[Arms], armYaw = new float[Arms];
        LineRenderer ring;
        static Mesh armMesh;
        const int RingSeg = 40;

        static void BuildMesh()
        {
            if (armMesh != null) return;
            var mb = new MB();
            Color skin = Pal.H("6B2F5E"), belly = Pal.H("D99AB0");
            const int N = 9;
            Vector3 P(float u) => new Vector3(Mathf.Sin(u * 2.3f) * 1.2f, u * H * (1f - 0.12f * u), 0f);
            float Rr(float u) => Mathf.Lerp(0.42f, 0.05f, u);
            for (int i = 0; i < N; i++)
            {
                float u0 = i / (float)N, u1 = (i + 1) / (float)N;
                Vector3 a = P(u0), b = P(u1), d = b - a;
                var m = Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, d), Vector3.one);
                Kit.Cone(mb, m, 6, Rr(u0), Rr(u1), d.magnitude, skin, 0.08f, 200 + i, i == 0);
                if (i % 2 == 1 && i < N - 1)
                {
                    // suckers on the inner (curling) side
                    Vector3 c = (a + b) * 0.5f + new Vector3(Rr(u0) * 0.85f, 0, 0);
                    Kit.Ico(mb, Kit.TRS(c, Quaternion.identity, Vector3.one * Rr(u0) * 0.35f), 0, belly, 0f, 0.05f, 300 + i);
                }
            }
            armMesh = mb.Build("kraken_arm");
        }

        public Kraken(Ship s, Transform parent, float grip, System.Random rnd)
        {
            BuildMesh();
            target = s;
            pos = s.pos;
            gripTime = grip;
            timeLeft = grip;
            go = new GameObject("Kraken");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, 0f, pos.y);
            float r0 = s.Rad + 1.1f;
            for (int i = 0; i < Arms; i++)
            {
                float a = (i + (float)rnd.NextDouble() * 0.5f) * Mathf.PI * 2f / Arms;
                var arm = World.MeshObj("Arm", armMesh, World.Lit, go.transform).transform;
                arm.localPosition = new Vector3(Mathf.Cos(a) * r0, -H - 1f, Mathf.Sin(a) * r0);
                // the curl (local +x) points in toward the boat
                armYaw[i] = 180f - a * Mathf.Rad2Deg;
                arm.localRotation = Quaternion.Euler(0f, armYaw[i], 0f);
                arm.localScale = Vector3.one * (0.85f + (float)rnd.NextDouble() * 0.35f);
                arms[i] = arm;
                armPhase[i] = (float)rnd.NextDouble() * 6f;
            }

            ringGo = new GameObject("KrakenRing");
            ringGo.transform.SetParent(parent, false);
            ring = ringGo.AddComponent<LineRenderer>();
            ring.sharedMaterial = World.Glow;
            ring.useWorldSpace = false;
            ring.widthMultiplier = 0.4f;
            ring.numCapVertices = 2;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.positionCount = 0;
        }

        /// <summary>Returns 1 when driven off, 2 when the boat is dragged under, else 0.</summary>
        public int Step(float dt, float lockMul)
        {
            t += dt;
            switch (phase)
            {
                case 0:
                    if (target == null || !target.Active) { phase = 2; endT = 0f; return 0; }
                    target.gripped = true;
                    if (t > 1.3f) phase = 1;
                    break;
                case 1:
                    if (target == null || !target.Active) { phase = 2; endT = 0f; return 0; }
                    target.gripped = true;
                    if (lit) banish += dt * lockMul / 2.2f;
                    else banish = Mathf.Max(0f, banish - dt * 0.2f);
                    timeLeft -= dt * (lit ? 0.5f : 1f); // the light makes them hesitate
                    if (banish >= 1f) { phase = 2; endT = 0f; target.gripped = false; return 1; }
                    if (timeLeft <= 0f) { phase = 3; endT = 0f; return 2; }
                    break;
                case 2:
                case 3:
                    endT += dt;
                    if (endT > 1.6f) phase = 4;
                    break;
            }
            return 0;
        }

        public bool Done => phase == 4;

        public void Visual(float time)
        {
            if (go == null) return;
            float rise = phase == 0 ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 1.3f))
                       : phase == 1 ? 1f
                       : 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(endT / 1.4f));
            float frantic = phase == 1 ? 1f + 2f * banish : 1f;
            for (int i = 0; i < Arms; i++)
            {
                var a = arms[i];
                var p = a.localPosition;
                p.y = Mathf.Lerp(-H - 1f, -0.5f, rise) + Mathf.Sin(time * 1.3f + armPhase[i]) * 0.15f;
                a.localPosition = p;
                float sway = Mathf.Sin(time * 1.6f * frantic + armPhase[i]) * (10f + 8f * banish);
                if (phase == 3) sway += 25f * Mathf.Clamp01(endT); // wrapping over the boat as it goes down
                a.localRotation = Quaternion.Euler(0f, armYaw[i], sway);
            }

            // ring: purple fills with the light; flashes red when time is nearly up
            if (phase == 1 || phase == 0)
            {
                ringGo.transform.position = new Vector3(pos.x, 0.25f, pos.y);
                int n = Mathf.Max(2, Mathf.CeilToInt(RingSeg * Mathf.Max(0.02f, banish)) + 1);
                ring.positionCount = n;
                float r = Rad;
                for (int i = 0; i < n; i++)
                {
                    float a = (i / (float)RingSeg) * Mathf.PI * 2f + Mathf.PI * 0.5f;
                    ring.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
                }
                bool urgent = timeLeft < 2.5f && Mathf.Repeat(time * 4f, 1f) < 0.5f;
                Color c = urgent ? Pal.H("FF4A3A") : Color.Lerp(Pal.H("B05AE0"), Pal.H("F0C0FF"), banish);
                ring.startColor = ring.endColor = c;
            }
            else ring.positionCount = 0;
        }

        public void Destroy()
        {
            if (target != null) target.gripped = false;
            if (go != null) Object.Destroy(go);
            if (ringGo != null) Object.Destroy(ringGo);
            go = null; ringGo = null;
        }
    }
}
