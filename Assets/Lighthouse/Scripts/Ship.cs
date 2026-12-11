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
        /// <summary>Overall sailing speed: boats sail slower so there is time to spot them far out.</summary>
        public const float SpeedK = 0.6f;
        public float Rad => spec.radius * ModelScale * bossScale;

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
        TrailRenderer wake;
        const int RingSeg = 32;

        static Mesh glowMesh, sailorMesh;
        public int nameIdx = -1;
        public int id;
        static int nextId = 1;
        public bool boss;        // the Ghost Galleon
        float bossScale = 1f;

        static void BuildMeshes()
        {
            if (glowMesh != null) return;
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
            id = nextId++;
            kind = k;
            spec = ShipSpec.Of(k);
            pos = p;
            harbour = harbourIndex;
            var h = World.Harbours[harbour];
            dir = (new Vector2(h.x, h.z) - pos).normalized;

            go = new GameObject(spec.name);
            go.transform.SetParent(parent, false);
            bool ghost = k == ShipKind.Ghost;
            var art = ShipArt.Get(k);
            body = World.MeshObj("Body", art.body, ghost ? World.GhostMat : World.Lit, go.transform).transform;
            hull = body.GetComponent<Renderer>();
            if (art.lights != null)
            {
                var l = World.MeshObj("Lights", art.lights, World.Lit, body);
                lantern = l.GetComponent<Renderer>();
                mpb.Clear();
                mpb.SetFloat("_Emission", 1f);
                lantern.SetPropertyBlock(mpb);
                // soft additive halo so lights read from far away in first person
                var g = World.MeshObj("Glow", glowMesh, World.Glow, body);
                g.transform.localPosition = art.glow;
                g.transform.localScale = Vector3.one * art.glowSize;
                glow = g.GetComponent<Renderer>();
            }

            // foam wake behind the stern
            if (!ghost)
            {
                var wg = new GameObject("Wake");
                wg.transform.SetParent(go.transform, false);
                wg.transform.localPosition = new Vector3(0, 0.02f, art.body.bounds.min.z * 0.9f);
                wake = wg.AddComponent<TrailRenderer>();
                wake.sharedMaterial = World.Glow;
                wake.time = 3.5f;
                wake.minVertexDistance = 0.4f;
                wake.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 3.5f));
                wake.widthMultiplier = 0.35f * art.body.bounds.size.x * ModelScale;
                var grad = new Gradient();
                grad.SetKeys(new[] { new GradientColorKey(new Color(0.85f, 0.92f, 1f), 0f), new GradientColorKey(new Color(0.6f, 0.75f, 0.9f), 1f) },
                             new[] { new GradientAlphaKey(0.32f, 0f), new GradientAlphaKey(0f, 1f) });
                wake.colorGradient = grad;
                wake.alignment = LineAlignment.TransformZ;
                wg.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                wake.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                wake.receiveShadows = false;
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

        /// <summary>Turns this ghost into the Ghost Galleon boss: huge, slow to banish, circles the bay.</summary>
        public void MakeBoss()
        {
            boss = true;
            bossScale = 3.2f;
            spec = new ShipSpec { name = "Ghost Galleon", speed = 0.5f, lockTime = 14f, radius = 0.6f, hold = 99f, reward = 400, friendly = false };
            pos = new Vector2(0f, 48f);
            dir = Vector2.right;
        }

        public void GiveSailor(Vector2 at, Transform parent)
        {
            hasSailor = true; picked = false; sailor = at; sailorT = 60f;
            sailorGo = World.MeshObj("Sailor", sailorMesh, World.Lit, parent);
            var g = World.MeshObj("SailorGlow", glowMesh, World.Glow, sailorGo.transform);
            g.transform.localScale = Vector3.one * 1.1f;
            g.transform.localPosition = new Vector3(0, 0.4f, 0);
        }

        /// <summary>Held by kraken tentacles: the boat can't move until the beam drives them off.</summary>
        public bool gripped;
        public void ForceWreck()
        {
            if (!Active) return;
            gripped = false;
            state = ShipState.Wrecked; stateT = 0f; progress = 0f;
            DropSailor();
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
            if (gripped) return 0; // held fast by the kraken
            if (kind == ShipKind.Ghost) return StepGhost(dt, lockMul);

            curse = Mathf.Max(0f, curse - dt);
            if (curse > 0f) drift *= 2.2f;
            float speed = spec.speed * World.S * SpeedK;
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
                // the foghorn: everyone holds still and locked rings stop emptying
                if (stun > 0f) { stun -= dt; danger = 0f; return 0; }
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
            if (pos.x < World.MinX - 24f || pos.x > World.MaxX + 24f || pos.y > World.MaxZ + 32f || pos.y < World.MinZ - 6f) { state = ShipState.Gone; DropSailor(); return 4; }
            return 0;
        }

        int StepGhost(float dt, float lockMul)
        {
            float speed = spec.speed * World.S * SpeedK;
            if (boss)
            {
                // circles the bay; the beam wears it down slowly, and it heals in the dark
                if (lit) progress += dt * lockMul / spec.lockTime;
                else progress = Mathf.Max(0f, progress - dt * 0.015f);
                if (progress >= 1f) { state = ShipState.Wrecked; stateT = 0f; return 7; }
                float ang = Mathf.Atan2(pos.y, pos.x) - dt * 0.05f;
                Vector2 np = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 48f;
                dir = (np - pos).sqrMagnitude > 1e-6f ? (np - pos).normalized : dir;
                pos = np;
                return 0;
            }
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
            if (gripped) { roll += Mathf.Sin(t * 9f) * 9f; pitch += Mathf.Sin(t * 7f) * 5f; y -= 0.2f; }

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
            go.transform.localScale = Vector3.one * Mathf.Max(0.01f, scale) * ModelScale * bossScale;

            if (kind == ShipKind.Ghost)
            {
                // ghosts only show in the light, with a faint shimmer now and then
                bool shimmer = boss || Mathf.PerlinNoise(t * 0.7f, pos.x * 0.1f) > 0.72f;
                hidden = !lit && !shimmer && state == ShipState.Sailing;
            }
            else hidden = fogHides && !lit && state == ShipState.Sailing;
            hull.enabled = !hidden;
            if (lantern != null) lantern.enabled = !hidden && state != ShipState.Wrecked;
            if (glow != null) glow.enabled = lantern != null && lantern.enabled;
            if (wake != null) wake.emitting = !hidden && (state == ShipState.Sailing && stun <= 0f || state == ShipState.Locked || state == ShipState.Raiding);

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
            else if (state == ShipState.Sailing && progress > 0.01f && kind == ShipKind.Pirate) { c = new Color(1f, 0.22f, 0.15f, 0.75f + 0.25f * Mathf.Sin(t * 14f)); fill = progress; } // warning: it is spotting the harbour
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

        /// <summary>Co-op guest: no simulation, just let animations (sinking, arriving) run.</summary>
        public void TickVisualOnly(float dt) => stateT += dt;

        public void SetLightTint(Color c, MaterialPropertyBlock mpb)
        {
            if (lantern == null) return;
            mpb.Clear(); mpb.SetFloat("_Emission", 1f); mpb.SetColor("_Color", c);
            lantern.SetPropertyBlock(mpb);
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
