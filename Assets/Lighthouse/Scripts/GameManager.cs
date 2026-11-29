using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    /// <summary>
    /// The whole game: night flow, beam control, ships, scoring, and every screen (IMGUI).
    /// Created automatically by Boot, so any scene works.
    /// </summary>
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        enum State { Title, Nights, Shop, Settings, Intro, Playing, Paused, Dawn, Failed }
        State state = State.Title;

        World world;
        Camera cam;
        Light moon, spot;
        Transform beamT, halo;
        Mesh beamMesh;
        MeshRenderer beamR;
        float beamBuiltFor = -1f;
        float beamYaw;               // degrees, 0 = straight up the screen (+z)
        float beamPower = 1f;        // what the player actually sees (0..1)
        MaterialPropertyBlock mpb;

        // night state
        int night;
        NightDef def;
        readonly List<Ship> ships = new List<Ship>();
        List<ShipKind> order;
        int spawned, saved, strikes, earned, pirateSunk;
        float spawnT, playT, energy = 1f, hornCD, stormT, flashT, shakeT, crankSpin, endT;
        bool narrow;
        System.Random rnd;
        Transform shipRoot;
        LineRenderer hornRing;
        float hornRingT = -1f;
        int lastStars, lastReward;

        class Popup { public string text; public Vector3 pos; public float t; public Color col; }
        readonly List<Popup> popups = new List<Popup>();

        // input
        int steerFinger = -1;
        bool mouseSteer;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.pixelLightCount = 4;
            QualitySettings.shadows = ShadowQuality.Disable;
            Input.multiTouchEnabled = true;
            mpb = new MaterialPropertyBlock();

            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);
            cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Pal.H("060B16");
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f, 0.13f, 0.22f);
            RenderSettings.fog = false;

            moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.65f, 1f);
            moon.intensity = 0.35f;
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            gameObject.AddComponent<Sfx>();
            world = new GameObject("World").AddComponent<World>();
            world.Init();
            BuildBeam();
            shipRoot = new GameObject("Ships").transform;

            var hr = new GameObject("HornRing");
            hornRing = hr.AddComponent<LineRenderer>();
            hornRing.sharedMaterial = World.Glow;
            hornRing.useWorldSpace = true;
            hornRing.loop = true;
            hornRing.widthMultiplier = 0.15f;
            hornRing.positionCount = 0;

            night = FirstUnfinished();
            def = Levels.Nights[night];
            world.BuildNight(def);
            FitCamera();
        }

        static int FirstUnfinished()
        {
            for (int i = 0; i < Levels.Nights.Length; i++) if (Save.Stars(i) < 0) return i;
            return Levels.Nights.Length - 1;
        }

        // ---------------- camera ----------------

        int fitW, fitH;
        void FitCamera()
        {
            fitW = Screen.width; fitH = Screen.height;
            cam.transform.position = new Vector3(0f, 26f, -9.5f);
            cam.transform.LookAt(new Vector3(0f, 0f, 10.8f));
            Vector3[] pts =
            {
                new Vector3(World.MinX, 0, -0.5f), new Vector3(World.MaxX, 0, -0.5f),
                new Vector3(World.MinX, 0, World.MaxZ), new Vector3(World.MaxX, 0, World.MaxZ),
                new Vector3(0, 0, World.MinZ), new Vector3(0, 0, World.MaxZ + 0.5f),
            };
            for (float fov = 25f; fov <= 110f; fov += 0.5f)
            {
                cam.fieldOfView = fov;
                bool ok = true;
                foreach (var p in pts)
                {
                    var v = cam.WorldToViewportPoint(p);
                    if (v.x < 0.01f || v.x > 0.99f || v.y < 0.10f || v.y > 0.88f) { ok = false; break; }
                }
                if (ok) break;
            }
        }

        // ---------------- the beam ----------------

        void BuildBeam()
        {
            beamT = new GameObject("Beam").transform;
            beamT.position = World.Lamp;
            beamMesh = new Mesh { name = "beam" };
            beamMesh.MarkDynamic();
            beamR = World.MeshObj("BeamCone", beamMesh, World.Glow, beamT).GetComponent<MeshRenderer>();

            var spotGo = new GameObject("Spot");
            spotGo.transform.SetParent(beamT, false);
            spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.93f, 0.75f);
            spot.range = 40f;
            spot.shadows = LightShadows.None;
            spot.renderMode = LightRenderMode.ForcePixel;

            var hm = new MB();
            Kit.Ico(hm, Matrix4x4.identity, 1, new Color(0.38f, 0.3f, 0.16f), 0f, 0f, 1); // additive: dim colour = soft glow
            halo = World.MeshObj("Halo", hm.Build("halo"), World.Glow, null).transform;
            halo.position = World.Lamp;
        }

        float BaseHalf => 10f + 1.5f * Save.Level(Upgrade.Lens);
        float HalfAngle => def != null && def.lens ? (narrow ? BaseHalf * 0.6f : BaseHalf * 1.45f) : BaseHalf;
        float LockMul => (1f + 0.15f * Save.Level(Upgrade.Lamp)) * (def != null && def.lens ? (narrow ? 1.6f : 0.75f) : 1f) * Mathf.Lerp(0.5f, 1f, beamPower);
        float TurnSpeed => 115f + 30f * Save.Level(Upgrade.Gears);

        void RebuildBeam(float half)
        {
            if (Mathf.Abs(half - beamBuiltFor) < 0.01f) return;
            beamBuiltFor = half;
            const int seg = 16;
            const float L = 34f;
            float drop = World.Lamp.y - 0.25f;
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            void Layer(float h, float a0)
            {
                int o = v.Count;
                v.Add(Vector3.zero); c.Add(new Color(1f, 0.92f, 0.7f, a0));
                for (int i = 0; i <= seg; i++)
                {
                    float u = i / (float)seg * 2f - 1f;
                    float a = u * h * Mathf.Deg2Rad;
                    v.Add(new Vector3(Mathf.Sin(a) * L, -drop, Mathf.Cos(a) * L));
                    c.Add(new Color(1f, 0.92f, 0.7f, a0 * 0.12f * (1f - u * u)));
                }
                for (int i = 0; i < seg; i++) { t.Add(o); t.Add(o + 1 + i); t.Add(o + 2 + i); }
            }
            Layer(half, 0.32f);
            Layer(half * 0.45f, 0.28f);
            beamMesh.Clear();
            beamMesh.SetVertices(v);
            beamMesh.SetColors(c);
            beamMesh.SetTriangles(t, 0);
            beamMesh.RecalculateBounds();
        }

        void UpdateBeam(float dt, bool interactive)
        {
            float half = HalfAngle;
            RebuildBeam(half);

            if (interactive)
            {
                if (TryAim(out float target)) beamYaw = Mathf.MoveTowardsAngle(beamYaw, target, TurnSpeed * dt);
                float kb = 0f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) kb -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) kb += 1f;
                beamYaw += kb * TurnSpeed * dt;
            }
            else beamYaw += dt * 22f; // menus: the lamp just turns

            // power: clockwork + storm flicker
            float power = 1f;
            if (state == State.Playing && def.clockwork)
                power = energy <= 0f ? 0f : Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(energy / 0.35f));
            if (def != null && def.storm && Mathf.PerlinNoise(Time.time * 5f, 0.3f) > 0.78f) power *= 0.25f;
            beamPower = Mathf.MoveTowards(beamPower, power, dt * 6f);

            beamT.rotation = Quaternion.Euler(0f, beamYaw, 0f);
            spot.transform.localRotation = Quaternion.Euler(Mathf.Atan2(World.Lamp.y, 11f) * Mathf.Rad2Deg, 0f, 0f);
            spot.spotAngle = Mathf.Clamp(half * 2.6f, 12f, 90f);
            spot.intensity = 6f * beamPower;
            beamR.enabled = beamPower > 0.02f;
            halo.localScale = Vector3.one * (0.9f + 0.5f * beamPower + 0.05f * Mathf.Sin(Time.time * 9f));
        }

        Vector2 BeamDir => new Vector2(Mathf.Sin(beamYaw * Mathf.Deg2Rad), Mathf.Cos(beamYaw * Mathf.Deg2Rad));

        bool InBeam(Ship s)
        {
            if (beamPower < 0.2f) return false;
            float d = s.pos.magnitude;
            if (d < 0.5f) return false;
            float ang = Vector2.Angle(BeamDir, s.pos);
            return ang < HalfAngle + Mathf.Atan2(s.spec.radius, d) * Mathf.Rad2Deg;
        }

        // ---------------- input ----------------

        bool ScreenToSea(Vector2 screen, out Vector3 p)
        {
            var ray = cam.ScreenPointToRay(screen);
            p = Vector3.zero;
            if (Mathf.Abs(ray.direction.y) < 0.001f) return false;
            float t = -ray.origin.y / ray.direction.y;
            if (t < 0) return false;
            p = ray.origin + ray.direction * t;
            return true;
        }

        bool TryAim(out float yaw)
        {
            yaw = beamYaw;
            Vector2 sp;
            if (steerFinger >= 0)
            {
                bool found = false; sp = Vector2.zero;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var tc = Input.GetTouch(i);
                    if (tc.fingerId == steerFinger) { sp = tc.position; found = true; break; }
                }
                if (!found) return false;
            }
            else if (mouseSteer && Input.touchCount == 0 && Input.GetMouseButton(0)) sp = Input.mousePosition;
            else return false;

            if (!ScreenToSea(sp, out var w)) return false;
            if (w.x * w.x + w.z * w.z < 0.6f) return false;
            yaw = Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg;
            return true;
        }

        /// <summary>HUD buttons work on touch-down with any finger, so you can crank while steering.</summary>
        void HandlePlayInput()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var tc = Input.GetTouch(i);
                Vector2 g = new Vector2(tc.position.x, Screen.height - tc.position.y);
                if (tc.phase == TouchPhase.Began)
                {
                    if (!HudPress(g) && steerFinger < 0) steerFinger = tc.fingerId;
                }
                else if ((tc.phase == TouchPhase.Ended || tc.phase == TouchPhase.Canceled) && tc.fingerId == steerFinger) steerFinger = -1;
            }
            if (Input.touchCount == 0)
            {
                steerFinger = -1;
                if (Input.GetMouseButtonDown(0))
                {
                    Vector2 g = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                    mouseSteer = !HudPress(g);
                }
                if (!Input.GetMouseButton(0)) mouseSteer = false;
            }
            if (Input.GetKeyDown(KeyCode.Space)) Crank();
            if (Input.GetKeyDown(KeyCode.Tab)) ToggleLens();
            if (Input.GetKeyDown(KeyCode.H)) Horn();
        }

        bool HudPress(Vector2 g)
        {
            if (PauseRect().Contains(g)) { Pause(); return true; }
            if (def.clockwork && CrankRect().Contains(g)) { Crank(); return true; }
            if (def.lens && LensRect().Contains(g)) { ToggleLens(); return true; }
            if (HornOwned && HornRect().Contains(g)) { Horn(); return true; }
            return false;
        }

        bool HornOwned => Save.Level(Upgrade.Foghorn) > 0;
        float HornCooldown => 18f - 4f * (Save.Level(Upgrade.Foghorn) - 1);

        void Crank()
        {
            energy = Mathf.Min(1f, energy + 0.11f + 0.02f * Save.Level(Upgrade.Spring));
            crankSpin += 60f;
            Sfx.I.Play("crank", 0.7f, 0.9f + Random.value * 0.25f);
        }

        void ToggleLens()
        {
            narrow = !narrow;
            Sfx.I.Play("ui", 0.6f, narrow ? 1.3f : 0.9f);
        }

        void Horn()
        {
            if (hornCD > 0f) return;
            hornCD = HornCooldown;
            hornRingT = 0f;
            Sfx.I.Play("horn", 0.9f);
            foreach (var s in ships)
                if (s.state == ShipState.Sailing && s.pos.magnitude < 11f) s.stun = 3f;
        }

        void Pause()
        {
            if (state != State.Playing) return;
            state = State.Paused;
            Sfx.I.Play("ui", 0.5f);
        }

        // ---------------- night flow ----------------

        void LoadNight(int i)
        {
            night = Mathf.Clamp(i, 0, Levels.Nights.Length - 1);
            def = Levels.Nights[night];
            foreach (var s in ships) s.Destroy();
            ships.Clear();
            popups.Clear();
            world.BuildNight(def);
            order = def.Order();
            rnd = new System.Random(def.seed * 7 + 1);
            spawned = saved = strikes = earned = pirateSunk = 0;
            spawnT = 1.5f; playT = 0f; energy = 1f; hornCD = 0f; endT = 0f;
            stormT = 4f + Random.value * 4f; flashT = 0f;
            narrow = false;
            beamYaw = 0f;
            Sfx.I.storm = def.storm;
            state = State.Intro;
        }

        void SpawnShip()
        {
            var kind = order[spawned++];
            Vector2 p;
            if (rnd.NextDouble() < 0.7) p = new Vector2(-6.5f + (float)rnd.NextDouble() * 13f, World.MaxZ - 0.2f);
            else p = new Vector2(rnd.NextDouble() < 0.5 ? World.MinX + 0.2f : World.MaxX - 0.2f, 13f + (float)rnd.NextDouble() * 9f);
            int h = p.x < -0.5f ? 0 : p.x > 0.5f ? 1 : rnd.Next(2);
            ships.Add(new Ship(kind, p, h, shipRoot, mpb));
        }

        void Pop(string text, Vector2 at, Color col)
        {
            popups.Add(new Popup { text = text, pos = new Vector3(at.x, 1.2f, at.y), t = 0f, col = col });
        }

        void UpdatePlaying(float dt)
        {
            HandlePlayInput();
            playT += dt;
            hornCD = Mathf.Max(0f, hornCD - dt);

            if (def.clockwork)
            {
                float drain = (def.storm ? 0.055f : 0.03f) * (1f - 0.15f * Save.Level(Upgrade.Spring));
                energy = Mathf.Max(0f, energy - drain * dt);
            }

            if (spawned < order.Count)
            {
                spawnT -= dt;
                if (spawnT <= 0f)
                {
                    SpawnShip();
                    spawnT = def.interval * (0.8f + (float)rnd.NextDouble() * 0.4f);
                }
            }

            float lm = LockMul;
            for (int i = 0; i < ships.Count; i++)
            {
                var s = ships[i];
                s.lit = s.Active && InBeam(s);
                int ev = s.Step(dt, world, lm, def.drift);
                switch (ev)
                {
                    case 1:
                        if (s.kind == ShipKind.Pirate)
                        {
                            Pop("PIRATES SPOTTED THE HARBOUR!", s.pos, Pal.H("FF6E5A"));
                            Sfx.I.Play("raid", 0.6f);
                        }
                        else
                        {
                            Pop("LOCKED", s.pos, Pal.H("8CFF9E"));
                            Sfx.I.Play("chime", 0.6f, 1f, s.pos.x / 9f);
                        }
                        break;
                    case 2:
                        if (s.kind == ShipKind.Pirate)
                        {
                            earned += s.spec.reward; pirateSunk++;
                            Pop("PIRATES SUNK +" + s.spec.reward, s.pos, Pal.H("FFD36B"));
                            Sfx.I.Play("crash", 0.6f, 1.1f, s.pos.x / 9f);
                        }
                        else
                        {
                            strikes++;
                            Pop("WRECKED!", s.pos, Pal.H("FF5A4A"));
                            Sfx.I.Play("crash", 1f, 1f, s.pos.x / 9f);
                            Haptics.Buzz();
                            shakeT = 0.4f;
                        }
                        break;
                    case 3:
                        if (s.kind == ShipKind.Pirate)
                        {
                            strikes++;
                            earned = Mathf.Max(0, earned - 20);
                            Pop("HARBOUR RAIDED! -20", s.pos, Pal.H("FF5A4A"));
                            Sfx.I.Play("raid", 1f);
                            Haptics.Buzz();
                            shakeT = 0.3f;
                        }
                        else
                        {
                            saved++;
                            earned += s.spec.reward;
                            Pop("SAFE +" + s.spec.reward, s.pos, Pal.H("FFD36B"));
                            Sfx.I.Play("bell", 0.55f, 1f, s.pos.x / 9f);
                        }
                        break;
                    case 4:
                        Pop(s.kind == ShipKind.Pirate ? "The pirates slipped away" : "Lost at sea", s.pos, new Color(0.8f, 0.85f, 0.95f));
                        break;
                }
            }

            if (def.storm)
            {
                stormT -= dt;
                if (stormT <= 0f)
                {
                    stormT = 6f + Random.value * 8f;
                    flashT = 0.45f;
                    Sfx.I.Play("thunder", 0.55f + Random.value * 0.3f, 0.85f + Random.value * 0.3f);
                }
            }

            if (strikes >= 3) { EndNight(false); return; }

            bool anyActive = false;
            foreach (var s in ships) if (s.Active || s.state == ShipState.Wrecked) { anyActive = true; break; }
            if (spawned >= order.Count && !anyActive)
            {
                endT += dt;
                if (endT > 1f) EndNight(true);
            }
        }

        void EndNight(bool won)
        {
            if (won)
            {
                lastStars = strikes == 0 ? 3 : strikes == 1 ? 2 : 1;
                lastReward = earned + lastStars * 15;
                Save.SubmitStars(night, lastStars);
                Save.Coins += lastReward;
                Sfx.I.Play("dawn", 0.8f);
                state = State.Dawn;
            }
            else
            {
                lastStars = 0;
                lastReward = earned / 2;
                Save.Coins += lastReward;
                Sfx.I.Play("fail", 0.8f);
                state = State.Failed;
            }
            Sfx.I.storm = false;
            steerFinger = -1;
        }

        // ---------------- frame ----------------

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (Screen.width != fitW || Screen.height != fitH) FitCamera();

            if (Input.GetKeyDown(KeyCode.Escape)) Back();

            bool playing = state == State.Playing;
            if (playing) UpdatePlaying(dt);
            UpdateBeam(dt, playing);
            world.Tick(dt, Time.time, playing);

            bool foggy = def != null && def.fog > 0;
            for (int i = ships.Count - 1; i >= 0; i--)
            {
                var s = ships[i];
                s.Visual(world, Time.time, foggy && world.InFog(s.World3));
                if (s.state == ShipState.Gone) { s.Destroy(); ships.RemoveAt(i); }
            }

            for (int i = popups.Count - 1; i >= 0; i--)
            {
                popups[i].t += dt;
                popups[i].pos.y += dt * 1.2f;
                if (popups[i].t > 1.6f) popups.RemoveAt(i);
            }

            // dawn glow on the win screen, lightning in storms
            float dawnK = state == State.Dawn ? 1f : 0f;
            float flash = 0f;
            if (flashT > 0f)
            {
                flashT -= dt;
                flash = (flashT > 0.35f || (flashT > 0.12f && flashT < 0.22f)) ? 1f : 0f;
            }
            Color bg = Color.Lerp(Pal.H("060B16"), Pal.H("3A3050"), dawnK);
            cam.backgroundColor = Color.Lerp(cam.backgroundColor, bg, dt * 1.2f);
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, Color.Lerp(new Color(0.10f, 0.13f, 0.22f), new Color(0.45f, 0.36f, 0.38f), dawnK), dt * 1.2f);
            moon.intensity = Mathf.Lerp(0.35f, 0.9f, dawnK) + flash * 2.2f;
            moon.color = Color.Lerp(new Color(0.55f, 0.65f, 1f), new Color(1f, 0.72f, 0.55f), dawnK);

            if (shakeT > 0f)
            {
                shakeT -= dt;
                cam.transform.position = new Vector3(0f, 26f, -9.5f) + Random.insideUnitSphere * 0.25f * shakeT;
            }
            else if (fitW == Screen.width) cam.transform.position = new Vector3(0f, 26f, -9.5f);

            if (hornRingT >= 0f)
            {
                hornRingT += dt;
                float r = hornRingT * 9f;
                hornRing.positionCount = 40;
                for (int i = 0; i < 40; i++)
                {
                    float a = i / 40f * Mathf.PI * 2f;
                    hornRing.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0.3f, Mathf.Sin(a) * r));
                }
                hornRing.startColor = hornRing.endColor = new Color(0.7f, 0.85f, 1f, Mathf.Clamp01(1f - hornRingT / 1.2f) * 0.8f);
                if (hornRingT > 1.2f) { hornRingT = -1f; hornRing.positionCount = 0; }
            }
        }

        void Back()
        {
            switch (state)
            {
                case State.Playing: Pause(); break;
                case State.Paused: state = State.Playing; break;
                case State.Nights: case State.Shop: case State.Settings: state = State.Title; break;
                case State.Intro: case State.Dawn: case State.Failed: GoMenu(); break;
                case State.Title: Application.Quit(); break;
            }
        }

        void GoMenu()
        {
            foreach (var s in ships) s.Destroy();
            ships.Clear();
            popups.Clear();
            Sfx.I.storm = false;
            state = State.Title;
        }
    }
}
