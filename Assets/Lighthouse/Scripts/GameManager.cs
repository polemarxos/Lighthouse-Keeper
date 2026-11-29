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
            cam.farClipPlane = 400f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f, 0.13f, 0.22f);
            // night haze: the sea fades into the sky, so there is no hard edge to the world
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 165f;
            RenderSettings.fogColor = Pal.H("060B16");

            moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.65f, 1f);
            moon.intensity = 0.35f;
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            gameObject.AddComponent<Sfx>();
            world = new GameObject("World").AddComponent<World>();
            world.Init();
            world.LampTop.SetActive(false); // first person: we stand in the lamp room
            BuildBeam();
            halo.gameObject.SetActive(false); // we are standing inside the lamp room
            shipRoot = new GameObject("Ships").transform;

            var hr = new GameObject("HornRing");
            hornRing = hr.AddComponent<LineRenderer>();
            hornRing.sharedMaterial = World.Glow;
            hornRing.useWorldSpace = true;
            hornRing.loop = true;
            hornRing.widthMultiplier = 0.4f;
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
        public static readonly Vector3 Eye = new Vector3(0f, 9.75f, 0f);
        float lookPitch = 12f, targetYaw;

        /// <summary>First person from the lamp room: about 50 degrees across, whatever the screen shape.</summary>
        void FitCamera()
        {
            fitW = Screen.width; fitH = Screen.height;
            float aspect = Mathf.Max(0.3f, (float)Screen.width / Mathf.Max(1, Screen.height));
            float v = 2f * Mathf.Atan(Mathf.Tan(25f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
            cam.fieldOfView = Mathf.Clamp(v, 45f, 80f);
        }

        void PlaceCamera(float dt)
        {
            Vector3 shake = Vector3.zero;
            if (shakeT > 0f) { shakeT -= dt; shake = Random.insideUnitSphere * 0.12f * shakeT; }
            cam.transform.position = Eye + shake;
            cam.transform.rotation = Quaternion.Euler(lookPitch, beamYaw, 0f);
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
            spot.range = 160f;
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
        float TurnSpeed => 150f + 35f * Save.Level(Upgrade.Gears);

        void RebuildBeam(float half)
        {
            if (Mathf.Abs(half - beamBuiltFor) < 0.01f) return;
            beamBuiltFor = half;
            const int seg = 16;
            const float L = 34f * World.S * 1.15f;
            float drop = World.Lamp.y - 0.25f;
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            void Layer(float h, float a0)
            {
                int o = v.Count;
                v.Add(Vector3.zero); c.Add(new Color(1f, 0.92f, 0.7f, a0 * 0.05f));
                const float mid = 0.28f;
                for (int ring = 0; ring < 2; ring++)
                {
                    float len = ring == 0 ? L * mid : L;
                    float y = ring == 0 ? -drop * mid : -drop;
                    for (int i = 0; i <= seg; i++)
                    {
                        float u = i / (float)seg * 2f - 1f;
                        float a = u * h * Mathf.Deg2Rad;
                        v.Add(new Vector3(Mathf.Sin(a) * len, y, Mathf.Cos(a) * len));
                        c.Add(new Color(1f, 0.92f, 0.7f, a0 * (ring == 0 ? 0.55f : 0.1f) * (1f - u * u)));
                    }
                }
                int r0 = o + 1, r1 = o + 2 + seg;
                for (int i = 0; i < seg; i++)
                {
                    t.Add(o); t.Add(r0 + i); t.Add(r0 + i + 1);
                    t.Add(r0 + i); t.Add(r1 + i); t.Add(r1 + i + 1);
                    t.Add(r0 + i); t.Add(r1 + i + 1); t.Add(r0 + i + 1);
                }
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
                if (TryDrag(out Vector2 d))
                {
                    targetYaw += d.x / Mathf.Max(1, Screen.width) * 110f;
                    lookPitch = Mathf.Clamp(lookPitch - d.y / Mathf.Max(1, Screen.height) * 70f, 3f, 60f);
                }
                float kb = 0f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) kb -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) kb += 1f;
                targetYaw += kb * TurnSpeed * dt;
                // the heavy lens turns at most TurnSpeed (Smooth Gears upgrade)
                beamYaw = Mathf.MoveTowardsAngle(beamYaw, targetYaw, TurnSpeed * dt);
                targetYaw = beamYaw + Mathf.Clamp(Mathf.DeltaAngle(beamYaw, targetYaw), -120f, 120f);
            }
            else
            {
                beamYaw += dt * 14f; // menus: the lamp slowly turns
                targetYaw = beamYaw;
                lookPitch = Mathf.MoveTowards(lookPitch, 11f, dt * 10f);
            }

            // power: clockwork + storm flicker
            float power = 1f;
            if (state == State.Playing && def.clockwork)
                power = energy <= 0f ? 0f : Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(energy / 0.35f));
            if (def != null && def.storm && Mathf.PerlinNoise(Time.time * 5f, 0.3f) > 0.78f) power *= 0.25f;
            beamPower = Mathf.MoveTowards(beamPower, power, dt * 6f);

            beamT.rotation = Quaternion.Euler(0f, beamYaw, 0f);
            spot.transform.localRotation = Quaternion.Euler(Mathf.Clamp(lookPitch + 3f, 6f, 45f), 0f, 0f); // the light pool follows your gaze
            spot.spotAngle = Mathf.Clamp(half * 2.6f, 12f, 90f);
            spot.intensity = 9f * beamPower;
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
            return ang < HalfAngle + Mathf.Atan2(s.Rad, d) * Mathf.Rad2Deg;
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

        Vector2 lastMouse;

        /// <summary>How far the looking finger moved this frame, in pixels.</summary>
        bool TryDrag(out Vector2 d)
        {
            d = Vector2.zero;
            if (steerFinger >= 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var tc = Input.GetTouch(i);
                    if (tc.fingerId == steerFinger && tc.phase == TouchPhase.Moved) { d = tc.deltaPosition; return true; }
                }
                return false;
            }
            if (mouseSteer && Input.touchCount == 0 && Input.GetMouseButton(0))
            {
                Vector2 m = Input.mousePosition;
                d = m - lastMouse;
                lastMouse = m;
                return true;
            }
            return false;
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
                    lastMouse = Input.mousePosition;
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
                if (s.state == ShipState.Sailing && s.pos.magnitude < 11f * World.S) s.stun = 3f;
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
            beamYaw = 0f; targetYaw = 0f; lookPitch = 12f;
            Sfx.I.storm = def.storm;
            state = State.Intro;
        }

        void SpawnShip()
        {
            var kind = order[spawned++];
            Vector2 p;
            if (rnd.NextDouble() < 0.7) p = new Vector2((-6.5f + (float)rnd.NextDouble() * 13f) * World.S, World.MaxZ - 0.5f);
            else p = new Vector2(rnd.NextDouble() < 0.5 ? World.MinX + 0.5f : World.MaxX - 0.5f, (13f + (float)rnd.NextDouble() * 9f) * World.S);
            int h = p.x < -1.5f ? 0 : p.x > 1.5f ? 1 : rnd.Next(2);
            var ship = new Ship(kind, p, h, shipRoot, mpb) { holdMul = 1f + 0.1f * Save.Level(Upgrade.Lamp) };
            ships.Add(ship);
            // a distant bell tells you where a new boat appeared
            if (kind != ShipKind.Pirate) Sfx.I.Play("bell", 0.28f, 0.7f, Pan(p));
        }

        /// <summary>Stereo pan for something at sea, relative to where you are looking.</summary>
        float Pan(Vector2 p)
        {
            float yaw = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg;
            return Mathf.Clamp(Mathf.DeltaAngle(beamYaw, yaw) / 90f, -1f, 1f);
        }

        void Pop(string text, Vector2 at, Color col)
        {
            popups.Add(new Popup { text = text, pos = new Vector3(at.x, 2.5f, at.y), t = 0f, col = col });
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
                // distress horn when an unlit boat is about to hit the rocks
                s.warnT -= dt;
                if (s.state == ShipState.Sailing && s.kind != ShipKind.Pirate && s.danger > 0.55f && s.warnT <= 0f)
                {
                    s.warnT = 4f;
                    Sfx.I.Play("toot", 0.5f, 1f, Pan(s.pos));
                }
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
                            Sfx.I.Play("chime", 0.6f, 1f, Pan(s.pos));
                        }
                        break;
                    case 2:
                        if (s.kind == ShipKind.Pirate)
                        {
                            earned += s.spec.reward; pirateSunk++;
                            Pop("PIRATES SUNK +" + s.spec.reward, s.pos, Pal.H("FFD36B"));
                            Sfx.I.Play("crash", 0.6f, 1.1f, Pan(s.pos));
                        }
                        else
                        {
                            strikes++;
                            Pop("WRECKED!", s.pos, Pal.H("FF5A4A"));
                            Sfx.I.Play("crash", 1f, 1f, Pan(s.pos));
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
                            Sfx.I.Play("bell", 0.55f, 1f, Pan(s.pos));
                        }
                        break;
                    case 5:
                        Pop("LOST THE LIGHT", s.pos, Pal.H("FFB060"));
                        Sfx.I.Play("toot", 0.4f, 0.8f, Pan(s.pos));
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
                popups[i].pos.y += dt * 2.5f;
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

            PlaceCamera(dt);
            RenderSettings.fogColor = cam.backgroundColor;

            if (hornRingT >= 0f)
            {
                hornRingT += dt;
                float r = hornRingT * 9f * World.S;
                hornRing.positionCount = 40;
                for (int i = 0; i < 40; i++)
                {
                    float a = i / 40f * Mathf.PI * 2f;
                    hornRing.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0.5f, Mathf.Sin(a) * r));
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
