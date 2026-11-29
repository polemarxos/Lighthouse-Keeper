using UnityEngine;

namespace Lighthouse
{
    public enum ShipState { Sailing, Locked, Raiding, Wrecked, Arrived, Gone }

    /// <summary>
    /// A ship heading for the harbour. Unlit, the current drags it toward the rocks.
    /// Held in the beam it fills a lock ring; locked, it steers safely around every reef,
    /// but the lock fades in the dark. Pirates that get locked raid the harbour instead.
    /// Rescue boats first fetch a sailor from the water. Ghost ships hunt the living and
    /// are banished by holding the beam on them.
    /// </summary>
    public class Ship
    {
        public ShipKind kind;
        public ShipSpec spec;
        public ShipState state;
        public Vector2 pos, dir;
        public float progress, stun, stateT, danger, lockLeft, holdMul = 1f, warnT, curse;
        public bool lit, hidden;
        public int harbour;
        public const float ModelScale = 1.7f;
        public float Rad => spec.radius * ModelScale;

        // rescue
        public bool hasSailor, picked;
        public Vector2 sailor;
        public float sailorT;
        // ghosts
        public Ship chase;

        GameObject go, ringGo, sailorGo;
        Transform body;
        Renderer hull, lantern, glow;
        LineRenderer ring;
        const int RingSeg = 32;

        static Mesh[] meshes, lights;
        static Mesh lanternMesh, glowMesh, sailorMesh;

        static void BuildMeshes()
        {
            if (meshes != null) return;
            int n = System.Enum.GetValues(typeof(ShipKind)).Length;
            meshes = new Mesh[n];
            lights = new Mesh[n];
            for (int k = 0; k < n; k++)
            {
                var mb = new MB();
                var lb = new MB();
                var kind = (ShipKind)k;
                var id = Matrix4x4.identity;
                switch (kind)
                {
                    case ShipKind.Freighter:
                        Kit.Box(mb, Kit.TRS(new Vector3(0, 0.12f, 0), Quaternion.identity, Vector3.one), new Vector3(0.5f, 0.28f, 1.5f), Pal.H("2F3E4F"));
                        Kit.Cone(mb, Kit.TRS(new Vector3(0, 0.12f, 0.75f), Quaternion.Euler(90, 0, 0), Vector3.one), 3, 0.25f, 0f, 0.3f, Pal.H("2F3E4F"), 0.02f, 3, true);
                        Color[] cont = { Pal.H("C8553D"), Pal.H("E0A33B"), Pal.H("3D7CC8"), Pal.H("5BA35B") };
                        for (int i = 0; i < 4; i++)
                            Kit.Box(mb, Kit.TRS(new Vector3(0, 0.36f, 0.42f - i * 0.25f), Quaternion.identity, Vector3.one), new Vector3(0.38f, 0.2f, 0.22f), cont[i]);
                        Kit.Box(mb, Kit.TRS(new Vector3(0, 0.45f, -0.6f), Quaternion.identity, Vector3.one), new Vector3(0.4f, 0.4f, 0.25f), Pal.H("ECE6DA"));
                        Kit.Ico(lb, Kit.TRS(new Vector3(0, 0.72f, -0.6f), Quaternion.identity, Vector3.one * 0.07f), 0, Pal.H("FFD36B"), 0f, 0f, 1);
                        break;
                    case ShipKind.Liner:
                        Kit.Box(mb, Kit.TRS(new Vector3(0, 0.15f, 0), Quaternion.identity, Vector3.one), new Vector3(0.7f, 0.32f, 2.4f), Pal.H("1E2228"));
                        Kit.Cone(mb, Kit.TRS(new Vector3(0, 0.15f, 1.2f), Quaternion.Euler(90, 0, 0), Vector3.one), 3, 0.35f, 0f, 0.45f, Pal.H("1E2228"), 0.02f, 3, true);
                        Kit.Box(mb, Kit.TRS(new Vector3(0, 0.48f, -0.1f), Quaternion.identity, Vector3.one), new Vector3(0.62f, 0.34f, 1.9f), Pal.H("F2EEE6"));
                        Kit.Box(mb, Kit.TRS(new Vector3(0, 0.78f, -0.2f), Quaternion.identity, Vector3.one), new Vector3(0.5f, 0.26f, 1.3f), Pal.H("E8E2D6"));
                        for (int i = 0; i < 2; i++)
                        {
                            Kit.Cone(mb, Kit.TRS(new Vector3(0, 0.9f, 0.2f - i * 0.6f), Quaternion.identity, Vector3.one), 8, 0.12f, 0.12f, 0.45f, Pal.H("C23B2E"), 0.03f, 7 + i);
                            Kit.Cone(mb, Kit.TRS(new Vector3(0, 1.35f, 0.2f - i * 0.6f), Quaternion.identity, Vector3.one), 8, 0.12f, 0.12f, 0.1f, Pal.H("1A1A1A"), 0.03f, 9 + i);
                        }
                        for (int i = 0; i < 9; i++)
                            for (int s = -1; s <= 1; s += 2)
                            {
                                Kit.Box(lb, Kit.TRS(new Vector3(s * 0.315f, 0.5f, 0.75f - i * 0.2f), Quaternion.identity, Vector3.one), new Vector3(0.02f, 0.07f, 0.09f), Pal.H("FFD98A"));
                                if (i % 2 == 0) Kit.Box(lb, Kit.TRS(new Vector3(s * 0.255f, 0.8f, 0.35f - i * 0.12f), Quaternion.identity, Vector3.one), new Vector3(0.02f, 0.06f, 0.08f), Pal.H("FFD98A"));
                            }
                        break;
                    case ShipKind.Rescue:
                        Kit.Box(mb, Kit.TRS(new Vector3(0, 0.12f, -0.05f), Quaternion.identity, Vector3.one), new Vector3(0.36f, 0.22f, 0.8f), Pal.H("E8742A"));
                        Kit.Cone(mb, Kit.TRS(new Vector3(0, 0.12f, 0.35f), Quaternion.Euler(90, 0, 0), Vector3.one), 3, 0.18f, 0f, 0.25f, Pal.H("E8742A"), 0.02f, 4, true);
                        Kit.Box(mb, Kit.TRS(new Vector3(0, 0.34f, -0.12f), Quaternion.identity, Vector3.one), new Vector3(0.28f, 0.24f, 0.32f), Pal.H("F2F0EA"));
                        Kit.Box(mb, Kit.TRS(new Vector3(0, 0.12f, -0.05f), Quaternion.identity, Vector3.one), new Vector3(0.38f, 0.04f, 0.82f), Pal.H("1E4FA8"));
                        Kit.Ico(lb, Kit.TRS(new Vector3(0, 0.55f, -0.12f), Quaternion.identity, Vector3.one * 0.07f), 0, Pal.H("7FB8FF"), 0f, 0f, 1);
                        break;
                    default: // sloops: fishing, pirate, leaky, ghost
                        bool pirate = kind == ShipKind.Pirate, ghost = kind == ShipKind.Ghost, leaky = kind == ShipKind.Leaky;
                        Color hullC = ghost ? new Color(0.75f, 1f, 0.85f) : pirate ? Pal.H("2A211C") : leaky ? Pal.H("6E5238") : Pal.H("B23B2E");
                        Kit.Box(mb, Kit.TRS(new Vector3(0, 0.1f, -0.05f), Quaternion.identity, Vector3.one), new Vector3(0.34f, 0.2f, 0.7f), hullC);
                        Kit.Cone(mb, Kit.TRS(new Vector3(0, 0.1f, 0.3f), Quaternion.Euler(90, 0, 0), Vector3.one), 3, 0.17f, 0f, 0.25f, hullC, 0.02f, 4, true);
                        Kit.Cone(mb, Kit.TRS(new Vector3(0, 0.2f, 0f), Quaternion.identity, Vector3.one), 4, 0.025f, 0.02f, 0.85f, ghost ? hullC : Pal.H("5B4636"), 0.05f, 5, false);
                        Color sail = ghost ? new Color(0.85f, 1f, 0.9f) : pirate ? Pal.H("15171A") : leaky ? Pal.H("CFC6B0") : Pal.H("EFE9DC");
                        mb.Tri(id, new Vector3(0, 0.28f, -0.05f), new Vector3(0, 1.0f, 0.0f), new Vector3(0, 0.3f, -0.4f), sail, Vector3.right);
                        mb.Tri(id, new Vector3(0, 0.3f, 0.05f), new Vector3(0, 0.95f, 0.04f), new Vector3(0, 0.3f, 0.35f), sail * 0.92f, Vector3.right);
                        if (!pirate && !ghost) Kit.Box(mb, Kit.TRS(new Vector3(0, 0.28f, -0.22f), Quaternion.identity, Vector3.one), new Vector3(0.22f, 0.16f, 0.18f), Pal.H("E8DCC3"));
                        if (!pirate) Kit.Ico(lb, Kit.TRS(new Vector3(0, 1.02f, 0f), Quaternion.identity, Vector3.one * 0.07f), 0, ghost ? new Color(0.5f, 1f, 0.7f) : Pal.H("FFD36B"), 0f, 0f, 1);
                        break;
                }
                meshes[k] = mb.Build("ship" + k);
                lights[k] = lb.Count > 0 ? lb.Build("lights" + k) : null;
            }
            var gm = new MB();
            Kit.Ico(gm, Matrix4x4.identity, 1, new Color(0.5f, 0.38f, 0.16f), 0f, 0f, 1);
            glowMesh = gm.Build("lglow");
            var sm = new MB();
            Kit.Ico(sm, Kit.TRS(new Vector3(0, 0.1f, 0), Quaternion.identity, new Vector3(0.5f, 0.25f, 0.5f)), 1, Pal.H("FF7A1A"), 0f, 0.05f, 3);
            Kit.Ico(sm, Kit.TRS(new Vector3(0, 0.35f, 0), Quaternion.identity, Vector3.one * 0.16f), 0, Pal.H("E8C7A0"), 0f, 0.05f, 4);
            sailorMesh = sm.Build("sailor");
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
            bool ghost = k == ShipKind.Ghost;
            body = World.MeshObj("Body", meshes[(int)k], ghost ? World.GhostMat : World.Lit, go.transform).transform;
            hull = body.GetComponent<Renderer>();
            if (lights[(int)k] != null)
            {
                var l = World.MeshObj("Lights", lights[(int)k], World.Lit, body);
                lantern = l.GetComponent<Renderer>();
                mpb.Clear();
                mpb.SetFloat("_Emission", 1f);
                lantern.SetPropertyBlock(mpb);
                // soft additive halo so lanterns read from far away in first person
                var g = World.MeshObj("Glow", glowMesh, World.Glow, body);
                g.transform.localPosition = k == ShipKind.Liner ? new Vector3(0, 0.6f, 0) : k == ShipKind.Freighter ? new Vector3(0, 0.72f, -0.6f) : k == ShipKind.Rescue ? new Vector3(0, 0.55f, -0.12f) : new Vector3(0, 1.02f, 0f);
                g.transform.localScale = Vector3.one * (k == ShipKind.Liner ? 1.6f : 0.9f);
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

        public void GiveSailor(Vector2 at, Transform parent)
        {
            hasSailor = true; picked = false; sailor = at; sailorT = 60f;
            sailorGo = World.MeshObj("Sailor", sailorMesh, World.Lit, parent);
            var g = World.MeshObj("SailorGlow", glowMesh, World.Glow, sailorGo.transform);
            g.transform.localScale = Vector3.one * 1.1f;
            g.transform.localPosition = new Vector3(0, 0.4f, 0);
        }

        public bool Active => state == ShipState.Sailing || state == ShipState.Locked || state == ShipState.Raiding;
        public bool Friendly => spec.friendly;
        public Vector3 World3 => new Vector3(pos.x, 0, pos.y);
        Vector2 HarbourP => new Vector2(World.Harbours[harbour].x, World.Harbours[harbour].z);
        Vector2 Target => kind == ShipKind.Rescue && hasSailor && !picked ? sailor : HarbourP;

        static Vector2 Turn(Vector2 from, Vector2 to, float maxRad)
        {
            float a = Mathf.Atan2(from.y, from.x), b = Mathf.Atan2(to.y, to.x);
            float d = Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            a += Mathf.Clamp(d, -maxRad, maxRad);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>
        /// Returns an event: 0 none, 1 locked, 2 wrecked, 3 arrived, 4 lost at sea, 5 lock faded,
        /// 6 sailor picked up, 7 ghost banished, 8 ghost struck its prey, 9 sailor lost.
        /// </summary>
        public int Step(float dt, World w, float lockMul, float drift, Vector2 gust)
        {
            stateT += dt;
            if (!Active) return 0;
            if (kind == ShipKind.Ghost) return StepGhost(dt, lockMul);

            curse = Mathf.Max(0f, curse - dt);
            if (curse > 0f) drift *= 2.2f;
            float speed = spec.speed * World.S;
            Vector2 toH = Target - pos;
            float distH = toH.magnitude;

            if (hasSailor && !picked)
            {
                sailorT -= dt;
                if (sailorT <= 0f) { hasSailor = false; DropSailor(); return 9; }
                if ((sailor - pos).magnitude < 2.8f) { picked = true; DropSailor(); return 6; }
            }

            if (state == ShipState.Sailing)
            {
                if (stun > 0f) { stun -= dt; speed = 0f; }

                // the current pulls the ship toward the nearest rock in front of it
                Vector2 want = toH / Mathf.Max(0.01f, distH);
                Reef near = null; float nd = 999f;
                danger = 0f;
                foreach (var r in w.reefs)
                {
                    if (!r.Solid) continue;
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
                    pos += gust * dt;
                }

                pos += dir * speed * dt;

                foreach (var r in w.reefs)
                    if (r.Solid && (r.p - pos).magnitude < r.r + Rad)
                    {
                        state = ShipState.Wrecked; stateT = 0f; progress = 0f;
                        DropSailor();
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
                    else lockLeft -= dt * (curse > 0f ? 3f : 1f);
                    if (lockLeft <= 0f)
                    {
                        state = ShipState.Sailing; stateT = 0f; progress = 0.35f;
                        return 5;
                    }
                }
                // guided: seek the target, slide around every rock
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

            if (Target == HarbourP && distH < 2.4f) { state = ShipState.Arrived; stateT = 0f; return 3; }
            if (pos.x < World.MinX - 6f || pos.x > World.MaxX + 6f || pos.y > World.MaxZ + 6f || pos.y < World.MinZ - 6f) { state = ShipState.Gone; DropSailor(); return 4; }
            return 0;
        }

        int StepGhost(float dt, float lockMul)
        {
            float speed = spec.speed * World.S;
            Vector2 goal = chase != null && chase.Active ? chase.pos : Vector2.zero;
            Vector2 to = goal - pos;
            if (lit)
            {
                progress += dt * lockMul / spec.lockTime;
                speed *= 0.35f;
            }
            else progress = Mathf.Max(0f, progress - dt * 0.25f);
            if (progress >= 1f) { state = ShipState.Wrecked; stateT = 0f; return 7; }

            dir = Turn(dir, to.normalized, 70f * Mathf.Deg2Rad * dt);
            pos += dir * speed * dt;
            if (chase != null && chase.Active && to.magnitude < 3f)
            {
                chase.curse = 9f;
                if (chase.state == ShipState.Locked) { chase.state = ShipState.Sailing; chase.progress = 0f; }
                state = ShipState.Gone;
                return 8;
            }
            if ((chase == null || !chase.Active) && pos.magnitude < 6f) { state = ShipState.Gone; return 4; }
            return 0;
        }

        void DropSailor()
        {
            if (sailorGo != null) Object.Destroy(sailorGo);
            sailorGo = null;
        }

        public void Visual(World w, float t, bool fogHides)
        {
            if (go == null) return;
            float y = w.SeaHeight(pos.x, pos.y, t);
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            float roll = Mathf.Sin(t * 1.7f + pos.x) * 4f, pitch = Mathf.Sin(t * 1.3f + pos.y) * 3f;
            float scale = 1f;
            if (kind == ShipKind.Leaky) { roll += 10f; y -= 0.12f; }
            if (kind == ShipKind.Ghost) y += 0.3f + Mathf.Sin(t * 2f + pos.x) * 0.2f;

            if (state == ShipState.Wrecked)
            {
                float k = Mathf.Clamp01(stateT / 2.6f);
                if (kind == ShipKind.Ghost) { scale = 1f - k; y += k * 2f; }
                else
                {
                    roll = Mathf.Lerp(roll, 55f, Mathf.Clamp01(stateT * 1.5f));
                    pitch = Mathf.Lerp(pitch, -25f, k);
                    y -= k * 1.2f;
                }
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
            float ks = kind == ShipKind.Freighter ? 1.15f : 1f;
            go.transform.localScale = Vector3.one * Mathf.Max(0.01f, scale) * ModelScale * ks;

            if (kind == ShipKind.Ghost)
            {
                // ghosts only show in the light, with a faint shimmer now and then
                bool shimmer = Mathf.PerlinNoise(t * 0.7f, pos.x * 0.1f) > 0.72f;
                hidden = !lit && !shimmer && state == ShipState.Sailing;
            }
            else hidden = fogHides && !lit && state == ShipState.Sailing;
            hull.enabled = !hidden;
            if (lantern != null) lantern.enabled = !hidden && state != ShipState.Wrecked;
            if (glow != null) glow.enabled = lantern != null && lantern.enabled;

            if (sailorGo != null)
            {
                sailorGo.transform.position = new Vector3(sailor.x, w.SeaHeight(sailor.x, sailor.y, t), sailor.y);
                sailorGo.transform.localScale = Vector3.one * (1.6f + 0.15f * Mathf.Sin(t * 5f));
            }

            // lock / danger ring
            ringGo.transform.position = new Vector3(pos.x, y + 0.25f, pos.y);
            float rr = Rad + 0.8f;
            Color c; float fill;
            if (kind == ShipKind.Ghost && state == ShipState.Sailing && progress > 0.01f) { c = new Color(0.6f, 1f, 0.75f, 0.9f); fill = progress; }
            else if (kind == ShipKind.Ghost) { ring.positionCount = 0; return; }
            else if (state == ShipState.Sailing && progress > 0.01f) { c = new Color(1f, 0.85f, 0.35f, 0.95f); fill = progress; }
            else if (state == ShipState.Sailing && danger > 0f && !hidden) { c = new Color(1f, 0.25f, 0.2f, (0.35f + 0.5f * Mathf.Abs(Mathf.Sin(t * 8f))) * danger); fill = 1f; }
            else if (state == ShipState.Locked)
            {
                float k = Mathf.Clamp01(lockLeft / (spec.hold * holdMul));
                bool blink = k < 0.35f && Mathf.Repeat(t, 0.4f) < 0.2f;
                c = Color.Lerp(new Color(1f, 0.55f, 0.2f, 0.95f), new Color(0.4f, 1f, 0.55f, 0.9f), k * 1.6f);
                if (curse > 0f) c = Color.Lerp(c, new Color(0.5f, 1f, 0.8f, 0.9f), 0.5f);
                if (blink) c.a = 0.25f;
                fill = Mathf.Max(0.02f, k);
            }
            else if (state == ShipState.Raiding) { c = new Color(1f, 0.2f, 0.15f, 0.45f + 0.35f * Mathf.Sin(t * 6f)); fill = 1f; }
            else { ring.positionCount = 0; return; }
            int n = Mathf.Max(2, Mathf.CeilToInt(RingSeg * fill) + 1);
            ring.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * 0.5f - (i / (float)RingSeg) * Mathf.PI * 2f;
                if (i == n - 1 && fill < 1f) a = Mathf.PI * 0.5f - fill * Mathf.PI * 2f;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr));
            }
            ring.startColor = ring.endColor = c;
        }

        public void Destroy()
        {
            if (go != null) Object.Destroy(go);
            if (ringGo != null) Object.Destroy(ringGo);
            DropSailor();
            go = null; ringGo = null;
        }
    }
}
