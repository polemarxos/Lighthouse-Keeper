using UnityEngine;

namespace Lighthouse
{
    public enum ShipState { Sailing, Locked, Raiding, Wrecked, Arrived, Gone }

    /// <summary>
    /// A ship heading for the harbour. Unlit, the current drags it toward the rocks.
    /// Held in the beam it fills a lock ring; locked, it steers safely around every reef.
    /// A pirate that gets locked heads for the harbour to raid it instead.
    /// </summary>
    public class Ship
    {
        public ShipKind kind;
        public ShipSpec spec;
        public ShipState state;
        public Vector2 pos, dir;
        public float progress, stun, stateT, danger, lockLeft, holdMul = 1f, warnT;
        public bool lit, hidden;
        public int harbour;
        public bool scored;
        public const float ModelScale = 1.7f;
        public float Rad => spec.radius * ModelScale;

        GameObject go, ringGo;
        Transform body;
        Renderer hull, lantern, glow;
        LineRenderer ring;
        const int RingSeg = 32;

        static Mesh[] meshes;
        static Mesh lanternMesh;

        static void BuildMeshes()
        {
            if (meshes != null) return;
            meshes = new Mesh[3];
            for (int k = 0; k < 3; k++)
            {
                var mb = new MB();
                var kind = (ShipKind)k;
                if (kind == ShipKind.Freighter)
                {
                    Kit.Box(mb, Kit.TRS(new Vector3(0, 0.12f, 0), Quaternion.identity, Vector3.one), new Vector3(0.5f, 0.28f, 1.5f), Pal.H("2F3E4F"));
                    Kit.Cone(mb, Kit.TRS(new Vector3(0, 0.12f, 0.75f), Quaternion.Euler(90, 0, 0), new Vector3(1, 1, 1)), 3, 0.25f, 0f, 0.3f, Pal.H("2F3E4F"), 0.02f, 3, true);
                    Color[] cont = { Pal.H("C8553D"), Pal.H("E0A33B"), Pal.H("3D7CC8"), Pal.H("5BA35B") };
                    for (int i = 0; i < 4; i++)
                        Kit.Box(mb, Kit.TRS(new Vector3(0, 0.36f, 0.42f - i * 0.25f), Quaternion.identity, Vector3.one), new Vector3(0.38f, 0.2f, 0.22f), cont[i]);
                    Kit.Box(mb, Kit.TRS(new Vector3(0, 0.45f, -0.6f), Quaternion.identity, Vector3.one), new Vector3(0.4f, 0.4f, 0.25f), Pal.H("ECE6DA"));
                }
                else
                {
                    bool pirate = kind == ShipKind.Pirate;
                    Color hullC = pirate ? Pal.H("2A211C") : Pal.H("B23B2E");
                    Kit.Box(mb, Kit.TRS(new Vector3(0, 0.1f, -0.05f), Quaternion.identity, Vector3.one), new Vector3(0.34f, 0.2f, 0.7f), hullC);
                    Kit.Cone(mb, Kit.TRS(new Vector3(0, 0.1f, 0.3f), Quaternion.Euler(90, 0, 0), Vector3.one), 3, 0.17f, 0f, 0.25f, hullC, 0.02f, 4, true);
                    Kit.Cone(mb, Kit.TRS(new Vector3(0, 0.2f, 0f), Quaternion.identity, Vector3.one), 4, 0.025f, 0.02f, 0.85f, Pal.H("5B4636"), 0.05f, 5, false);
                    Color sail = pirate ? Pal.H("15171A") : Pal.H("EFE9DC");
                    var m = Matrix4x4.identity;
                    mb.Tri(m, new Vector3(0, 0.28f, -0.05f), new Vector3(0, 1.0f, 0.0f), new Vector3(0, 0.3f, -0.4f), sail, Vector3.right);
                    mb.Tri(m, new Vector3(0, 0.3f, 0.05f), new Vector3(0, 0.95f, 0.04f), new Vector3(0, 0.3f, 0.35f), sail * 0.92f, Vector3.right);
                    if (!pirate) Kit.Box(mb, Kit.TRS(new Vector3(0, 0.28f, -0.22f), Quaternion.identity, Vector3.one), new Vector3(0.22f, 0.16f, 0.18f), Pal.H("E8DCC3"));
                }
                meshes[k] = mb.Build("ship" + k);
            }
            var lm = new MB();
            Kit.Ico(lm, Kit.TRS(Vector3.zero, Quaternion.identity, Vector3.one * 0.07f), 0, Pal.H("FFD36B"), 0f, 0f, 1);
            lanternMesh = lm.Build("lantern");
        }

        public Ship(ShipKind k, Vector2 p, int harbourIndex, Transform parent, MaterialPropertyBlock mpb)
        {
            BuildMeshes();
            kind = k;
            spec = ShipSpec.Of(k);
            pos = p;
            harbour = harbourIndex;
            var h = World.Harbours[harbour];
            dir = (new Vector2(h.x, h.z) - pos).normalized;

            go = new GameObject(spec.name);
            go.transform.SetParent(parent, false);
            body = World.MeshObj("Body", meshes[(int)k], World.Lit, go.transform).transform;
            hull = body.GetComponent<Renderer>();
            if (k != ShipKind.Pirate)
            {
                var l = World.MeshObj("Lantern", lanternMesh, World.Lit, body);
                l.transform.localPosition = k == ShipKind.Freighter ? new Vector3(0, 0.72f, -0.6f) : new Vector3(0, 1.02f, 0f);
                lantern = l.GetComponent<Renderer>();
                mpb.Clear();
                mpb.SetFloat("_Emission", 1f);
                lantern.SetPropertyBlock(mpb);
                // soft additive halo so lanterns read from far away in first person
                var gm = new MB();
                Kit.Ico(gm, Matrix4x4.identity, 1, new Color(0.5f, 0.38f, 0.16f), 0f, 0f, 1);
                var g = World.MeshObj("Glow", gm.Build("lglow"), World.Glow, l.transform);
                g.transform.localScale = Vector3.one * 0.9f;
                glow = g.GetComponent<Renderer>();
            }

            ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(parent, false);
            ring = ringGo.AddComponent<LineRenderer>();
            ring.sharedMaterial = World.Glow;
            ring.useWorldSpace = false;
            ring.widthMultiplier = 0.35f;
            ring.numCapVertices = 2;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.positionCount = 0;
        }

        public bool Active => state == ShipState.Sailing || state == ShipState.Locked || state == ShipState.Raiding;
        public Vector3 World3 => new Vector3(pos.x, 0, pos.y);
        Vector2 HarbourP => new Vector2(World.Harbours[harbour].x, World.Harbours[harbour].z);

        static Vector2 Turn(Vector2 from, Vector2 to, float maxRad)
        {
            float a = Mathf.Atan2(from.y, from.x), b = Mathf.Atan2(to.y, to.x);
            float d = Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            a += Mathf.Clamp(d, -maxRad, maxRad);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>Returns an event: 0 none, 1 locked, 2 wrecked, 3 arrived, 4 lost at sea, 5 lock faded.</summary>
        public int Step(float dt, World w, float lockMul, float drift)
        {
            stateT += dt;
            if (!Active) return 0;

            float speed = spec.speed * World.S;
            Vector2 toH = HarbourP - pos;
            float distH = toH.magnitude;

            if (state == ShipState.Sailing)
            {
                if (stun > 0f) { stun -= dt; speed = 0f; }

                // the current pulls the ship toward the nearest rock in front of it
                Vector2 want = toH / Mathf.Max(0.01f, distH);
                Reef near = null; float nd = 999f;
                danger = 0f;
                foreach (var r in w.reefs)
                {
                    Vector2 d = r.p - pos;
                    float dist = d.magnitude - r.r;
                    if (dist < nd && Vector2.Dot(d.normalized, dir) > 0.1f && dist < 7f * World.S) { nd = dist; near = r; }
                    if (dist < 5f) danger = Mathf.Max(danger, 1f - dist / 5f);
                }
                if (near != null) want = (want + (near.p - pos).normalized * drift * 1.7f * (1f - nd / (7f * World.S))).normalized;

                if (lit)
                {
                    progress += dt * lockMul / spec.lockTime;
                    speed *= 0.55f;
                    danger = 0f;
                }
                else
                {
                    progress = Mathf.Max(0f, progress - dt * 0.35f);
                    dir = Turn(dir, want, 24f * Mathf.Deg2Rad * dt);
                }

                pos += dir * speed * dt;

                foreach (var r in w.reefs)
                    if ((r.p - pos).magnitude < r.r + Rad)
                    {
                        state = ShipState.Wrecked; stateT = 0f; progress = 0f;
                        return 2;
                    }

                if (progress >= 1f)
                {
                    progress = 1f;
                    state = kind == ShipKind.Pirate ? ShipState.Raiding : ShipState.Locked;
                    stateT = 0f;
                    lockLeft = spec.hold * holdMul;
                    return 1;
                }
            }
            else
            {
                // a locked boat needs the light now and then, or it loses its way again
                if (state == ShipState.Locked)
                {
                    if (lit) lockLeft = spec.hold * holdMul;
                    else lockLeft -= dt;
                    if (lockLeft <= 0f)
                    {
                        state = ShipState.Sailing; stateT = 0f; progress = 0.35f;
                        return 5;
                    }
                }
                // guided: seek the harbour, slide around every rock
                Vector2 want = toH / Mathf.Max(0.01f, distH);
                Vector2 avoid = Vector2.zero;
                foreach (var r in w.reefs)
                {
                    Vector2 d = pos - r.p;
                    float m = d.magnitude, clear = r.r + Rad + 1.6f * World.S;
                    if (m < clear && m > 0.001f)
                    {
                        Vector2 n = d / m;
                        Vector2 tan = new Vector2(-n.y, n.x);
                        if (Vector2.Dot(tan, want) < 0) tan = -tan;
                        float k = 1f - m / clear;
                        avoid += (n * 1.2f + tan * 1.6f) * k;
                    }
                }
                Vector2 goal = (want + avoid).normalized;
                dir = Turn(dir, goal, 150f * Mathf.Deg2Rad * dt);
                speed *= state == ShipState.Raiding ? 1.45f : 1.15f;
                pos += dir * speed * dt;
                foreach (var r in w.reefs)
                {
                    Vector2 d = pos - r.p;
                    float min = r.r + Rad + 0.05f;
                    if (d.magnitude < min) pos = r.p + d.normalized * min;
                }
                danger = 0f;
            }

            if (distH < 2.4f) { state = ShipState.Arrived; stateT = 0f; return 3; }
            if (pos.x < World.MinX - 6f || pos.x > World.MaxX + 6f || pos.y > World.MaxZ + 6f || pos.y < World.MinZ - 6f) { state = ShipState.Gone; return 4; }
            return 0;
        }

        public void Visual(World w, float t, bool fogHides)
        {
            if (go == null) return;
            float y = w.SeaHeight(pos.x, pos.y, t);
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            float roll = Mathf.Sin(t * 1.7f + pos.x) * 4f, pitch = Mathf.Sin(t * 1.3f + pos.y) * 3f;
            float scale = 1f;

            if (state == ShipState.Wrecked)
            {
                float k = Mathf.Clamp01(stateT / 2.6f);
                roll = Mathf.Lerp(roll, 55f, Mathf.Clamp01(stateT * 1.5f));
                pitch = Mathf.Lerp(pitch, -25f, k);
                y -= k * 1.2f;
                if (k >= 1f) { Destroy(); state = ShipState.Gone; return; }
            }
            else if (state == ShipState.Arrived)
            {
                float k = Mathf.Clamp01(stateT / 1.2f);
                var hp = World.Harbours[harbour];
                pos += new Vector2(Mathf.Sign(hp.x), 0) * Time.deltaTime * 1.2f * World.S;
                scale = 1f - k;
                if (k >= 1f) { Destroy(); state = ShipState.Gone; return; }
            }
            else if (state == ShipState.Gone) { Destroy(); return; }

            go.transform.position = new Vector3(pos.x, y, pos.y);
            go.transform.rotation = Quaternion.Euler(pitch, yaw, roll);
            go.transform.localScale = Vector3.one * Mathf.Max(0.01f, scale) * ModelScale * (kind == ShipKind.Freighter ? 1.15f : 1f);

            hidden = fogHides && !lit && state == ShipState.Sailing;
            hull.enabled = !hidden;
            if (lantern != null) lantern.enabled = !hidden && state != ShipState.Wrecked;
            if (glow != null) glow.enabled = lantern.enabled;

            // lock / danger ring
            ringGo.transform.position = new Vector3(pos.x, y + 0.25f, pos.y);
            float rr = Rad + 0.8f;
            Color c; float fill;
            if (state == ShipState.Sailing && progress > 0.01f) { c = new Color(1f, 0.85f, 0.35f, 0.95f); fill = progress; }
            else if (state == ShipState.Sailing && danger > 0f && !hidden) { c = new Color(1f, 0.25f, 0.2f, (0.35f + 0.5f * Mathf.Abs(Mathf.Sin(t * 8f))) * danger); fill = 1f; }
            else if (state == ShipState.Locked)
            {
                float k = Mathf.Clamp01(lockLeft / (spec.hold * holdMul));
                bool blink = k < 0.35f && Mathf.Repeat(t, 0.4f) < 0.2f;
                c = Color.Lerp(new Color(1f, 0.55f, 0.2f, 0.95f), new Color(0.4f, 1f, 0.55f, 0.9f), k * 1.6f);
                if (blink) c.a = 0.25f;
                fill = Mathf.Max(0.02f, k);
            }
            else if (state == ShipState.Raiding) { c = new Color(1f, 0.2f, 0.15f, 0.45f + 0.35f * Mathf.Sin(t * 6f)); fill = 1f; }
            else { ring.positionCount = 0; return; }
            int n = Mathf.Max(2, Mathf.CeilToInt(RingSeg * fill) + 1);
            ring.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * 0.5f - (i / (float)RingSeg) * Mathf.PI * 2f * (fill >= 1f ? 1f : 1f);
                if (i == n - 1 && fill < 1f) a = Mathf.PI * 0.5f - fill * Mathf.PI * 2f;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr));
            }
            ring.startColor = ring.endColor = c;
        }

        public void Destroy()
        {
            if (go != null) Object.Destroy(go);
            if (ringGo != null) Object.Destroy(ringGo);
            go = null; ringGo = null;
        }
    }
}
