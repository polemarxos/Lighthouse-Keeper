using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    /// <summary>
    /// The whole game: night flow for the campaign, Endless and Daily, beam control, ships,
    /// scoring and keeper life. Screens live in GameManager.UI, weather in GameManager.Weather,
    /// the online leaderboard in GameManager.Ranks. Created automatically by Boot.
    /// </summary>
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        enum State { Title, Nights, Shop, Settings, Logbook, Ranks, Intro, Playing, Paused, Dawn, Failed, Ending, Bosses, Events, Coop }
        State state = State.Title;

        World world;
        Camera cam;
        Light moon, spot;
        Transform beamT, halo;
        Mesh beamMesh;
        MeshRenderer beamR;
        float beamBuiltFor = -1f, beamBuiltD = -1f;
        Material beamMat;
        float beamYaw;               // degrees, 0 = +z
        float beamPower = 1f;        // what the player actually sees (0..1)
        MaterialPropertyBlock mpb;

        // night state
        int night;
        NightDef def;
        readonly List<Ship> ships = new List<Ship>();
        List<ShipKind> order;
        int spawned, saved, strikes, earned, pirateSunk, ghostsBanished, rescued;
        float spawnT, playT, energy = 1f, hornCD, stormT, flashT, shakeT, crankSpin, endT;
        bool narrow, noOil;
        int lampCondAtStart = 100;
        System.Random rnd;
        Transform shipRoot;
        LineRenderer hornRing;
        float hornRingT = -1f;
        int lastStars, lastReward, lastScore, wearDone;
        bool lastBest;

        Mode CurMode => def != null ? def.mode : Mode.Campaign;
        /// <summary>Daily and Weekly: the same night for everyone, no upgrades-wear, modifiers or oil.</summary>
        bool IsFair => CurMode == Mode.Daily || CurMode == Mode.Weekly;
        float LampCap => Mathf.Lerp(0.55f, 1f, lampCondAtStart / 100f) * (noOil ? 0.6f : 1f);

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

            glassBlur = cam.gameObject.AddComponent<GlassBlur>();
            loginDay = Save.ClaimLogin(out loginCoins, out loginOil);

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
            world.BuildHarbourWorks(Harbour.Level);
            world.LampTop.SetActive(false); // first person: we stand in the lamp room
            RefreshLook();
            world.Surfaced = r => { if (state == State.Playing) { Pop("WHALE!", r.p, Pal.H("9FD8FF")); Sfx.I.Play("whale", 0.6f, 1f, Pan(r.p)); Stats.Add("whales"); Tip("whale", "WHALES: when one surfaces it wrecks any boat in its way. When it dives the water is clear."); } };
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
            nightsTab = Levels.RegionOf(night);
            def = Levels.Nights[night];
            world.BuildNight(def);
            FitCamera();
        }

        /// <summary>Tower height and paint follow the upgrades and the chosen style.</summary>
        void RefreshLook()
        {
            var t = Style.Tower;
            world.BuildTower(Save.Level(Upgrade.Tower), t.a, t.b);
            beamBuiltD = -1f;
        }

        static int FirstUnfinished()
        {
            for (int i = 0; i < Levels.Nights.Length; i++) if (Save.Stars(i) < 0) return i;
            return Levels.Nights.Length - 1;
        }

        // ---------------- camera ----------------

        int fitW, fitH;
        /// <summary>Eye height: the Taller Tower upgrade adds 3 m per level.</summary>
        static float EyeY => 9.75f + 3f * Save.Level(Upgrade.Tower);
        static float LampY => EyeY - 0.55f;
        float lookPitch = 12f, targetYaw;

        /// <summary>First person from the lamp room: about 50 degrees across, whatever the screen shape.</summary>
        void FitCamera()
        {
            fitW = Screen.width; fitH = Screen.height;
            float aspect = Mathf.Max(0.3f, (float)Screen.width / Mathf.Max(1, Screen.height));
            float v = 2f * Mathf.Atan(Mathf.Tan(25f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
            baseFov = Mathf.Clamp(v, 45f, 80f);
            cam.fieldOfView = baseFov;
        }

        float baseFov = 60f;
        bool zoomOn, shutterHeld;
        GlassBlur glassBlur;
        int loginDay, loginCoins, loginOil;
        float ZoomK => zoomOn && (state == State.Playing || state == State.Paused) ? 0.4f : 1f;

        /// <summary>0 = in the lamp room, 1 = out at sea looking back at the lighthouse (menus, dawn).</summary>
        float outK = 1f;
        bool InsideView => state == State.Playing || state == State.Paused;

        void PlaceCamera(float dt)
        {
            Vector3 shake = Vector3.zero;
            if (shakeT > 0f) { shakeT -= dt; shake = Random.insideUnitSphere * 0.12f * shakeT; }
            outK = Mathf.MoveTowards(outK, InsideView ? 0f : 1f, dt * 0.8f);
            float k = Mathf.SmoothStep(0f, 1f, outK);
            Vector3 eye = new Vector3(MyOrigin.x, EyeY, MyOrigin.y) + shake;
            var eyeRot = Quaternion.Euler(lookPitch, beamYaw, 0f);
            if (k <= 0.001f)
            {
                cam.transform.position = eye;
                cam.transform.rotation = eyeRot;
            }
            else
            {
                // a slow drift around the seaward side of your lighthouse, so its paint shows
                float a = (18f + Mathf.Sin(Time.time * 0.06f) * 28f) * Mathf.Deg2Rad;
                Vector3 look = new Vector3(0f, EyeY * 0.6f, 0f);
                float dist = 34f + EyeY * 0.8f;
                Vector3 orbit = new Vector3(Mathf.Sin(a) * dist, 5.5f + EyeY * 0.2f, Mathf.Cos(a) * dist);
                var orbitRot = Quaternion.LookRotation(look - orbit);
                cam.transform.position = Vector3.Lerp(eye, orbit, k);
                cam.transform.rotation = Quaternion.Slerp(eyeRot, orbitRot, k);
            }
            // outside: show the lamp room, gallery and glow; inside they would fill the view
            bool outside = outK > 0.35f;
            world.LampTop.SetActive(outside || world.HostTopVisible);
            world.Gallery.SetActive(outside);
            halo.gameObject.SetActive(outside);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov * ZoomK, dt * 10f);
        }

        // ---------------- the beam ----------------

        void BuildBeam()
        {
            beamT = new GameObject("Beam").transform;
            beamT.position = World.Lamp;
            beamMesh = new Mesh { name = "beam" };
            beamMesh.MarkDynamic();
            beamMat = new Material(World.Glow);
            beamR = World.MeshObj("BeamCone", beamMesh, beamMat, beamT).GetComponent<MeshRenderer>();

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

        float BaseHalf => (5.5f + 1.0f * Save.Level(Upgrade.Lens)) * (Modifier.Is("narrow") && state != State.Title ? 0.7f : 1f);
        float HalfAngle => def != null && def.lens ? (narrow ? BaseHalf * 0.6f : BaseHalf * 1.4f) : BaseHalf;
        /// <summary>Where the centre of the beam meets the sea: set by how far up or down you look.</summary>
        float AimDist => Mathf.Clamp(EyeY / Mathf.Tan(Mathf.Max(2f, lookPitch) * Mathf.Deg2Rad), 8f, 200f);
        float BandNear => AimDist * 0.5f;
        float BandFar => AimDist * 1.4f;
        float LockMul => (1f + 0.15f * Save.Level(Upgrade.Lamp)) * (def != null && def.lens ? (narrow ? 1.6f : 0.75f) : 1f) * Mathf.Lerp(0.5f, 1f, beamPower);
        float TurnSpeed => 150f + 35f * Save.Level(Upgrade.Gears);

        void RebuildBeam(float half, float D)
        {
            if (Mathf.Abs(half - beamBuiltFor) < 0.01f && Mathf.Abs(D - beamBuiltD) < D * 0.03f) return;
            beamBuiltFor = half; beamBuiltD = D;
            const int seg = 16;
            float far = D * 1.4f, lampY = LampY;
            float[] lens = { D * 0.5f, D, far };
            float[] alpha = { 0.45f, 0.62f, 0.06f };
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            void Layer(float h, float a0)
            {
                int o = v.Count;
                v.Add(Vector3.zero); c.Add(new Color(1f, 1f, 1f, a0 * 0.03f));
                for (int ring = 0; ring < 3; ring++)
                {
                    float len = lens[ring], y = -lampY * 0.97f * len / far;
                    for (int i = 0; i <= seg; i++)
                    {
                        float u = i / (float)seg * 2f - 1f;
                        float a = u * h * Mathf.Deg2Rad;
                        v.Add(new Vector3(Mathf.Sin(a) * len, y, Mathf.Cos(a) * len));
                        c.Add(new Color(1f, 1f, 1f, a0 * alpha[ring] * (1f - u * u)));
                    }
                }
                int r0 = o + 1;
                for (int i = 0; i < seg; i++) { t.Add(o); t.Add(r0 + i); t.Add(r0 + i + 1); }
                for (int ring = 0; ring < 2; ring++)
                {
                    int ra = o + 1 + ring * (seg + 1), rb = ra + seg + 1;
                    for (int i = 0; i < seg; i++)
                    {
                        t.Add(ra + i); t.Add(rb + i); t.Add(rb + i + 1);
                        t.Add(ra + i); t.Add(rb + i + 1); t.Add(ra + i + 1);
                    }
                }
            }
            Layer(half, 0.36f);
            Layer(half * 0.45f, 0.3f);
            beamMesh.Clear();
            beamMesh.SetVertices(v);
            beamMesh.SetColors(c);
            beamMesh.SetTriangles(t, 0);
            beamMesh.RecalculateBounds();
        }

        void UpdateBeam(float dt, bool interactive)
        {
            float half = HalfAngle;
            RebuildBeam(half, AimDist);

            if (interactive)
            {
                if (TryDrag(out Vector2 d))
                {
                    targetYaw += d.x / Mathf.Max(1, Screen.width) * 110f * ZoomK;
                    lookPitch = Mathf.Clamp(lookPitch - d.y / Mathf.Max(1, Screen.height) * 70f * ZoomK, 2.5f, 50f);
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
            if (state == State.Playing) power *= LampCap * ChoreFactor;
            if (StormNow && Mathf.PerlinNoise(Time.time * 5f, 0.3f) > 0.78f) power *= 0.25f;
            if (state == State.Playing && lampCondAtStart < 40 && Mathf.PerlinNoise(Time.time * 3f, 7.7f) > 0.8f) power *= 0.4f; // worn lamp sputters
            shutterHeld = state == State.Playing && HeldIn(ShutterRect(), KeyCode.S);
            if (shutterHeld) power = 0f;
            beamPower = Mathf.MoveTowards(beamPower, power, dt * (shutterHeld ? 16f : 6f));

            beamT.position = new Vector3(MyOrigin.x, LampY, MyOrigin.y);
            beamT.rotation = Quaternion.Euler(0f, beamYaw, 0f);
            spot.transform.localRotation = Quaternion.Euler(Mathf.Atan2(LampY, AimDist) * Mathf.Rad2Deg, 0f, 0f); // the light pool sits where you look
            var bc = Style.Beam.a;
            beamMat.color = new Color(bc.r, bc.g, bc.b, Mathf.Clamp01(beamPower * 1.1f));
            spot.color = bc;
            spot.range = AimDist * 2.2f + 20f;
            spot.spotAngle = Mathf.Clamp(half * 2.6f, 12f, 90f);
            spot.intensity = 9f * beamPower;
            beamR.enabled = beamPower > 0.02f;
            halo.localScale = Vector3.one * (0.9f + 0.5f * beamPower + 0.05f * Mathf.Sin(Time.time * 9f));
        }

        Vector2 BeamDir => new Vector2(Mathf.Sin(beamYaw * Mathf.Deg2Rad), Mathf.Cos(beamYaw * Mathf.Deg2Rad));

        bool InBeam(Ship s) => InBeam(s.pos, s.Rad);

        /// <summary>Lit = inside the beam's angle AND inside the band of sea you are looking at.</summary>
        bool InBeam(Vector2 p, float rad)
        {
            if (beamPower < 0.2f) return false;
            p -= MyOrigin;
            float d = p.magnitude;
            if (d < 0.5f || d < BandNear - rad || d > BandFar + rad) return false;
            float ang = Vector2.Angle(BeamDir, p);
            return ang < HalfAngle + Mathf.Atan2(rad, d) * Mathf.Rad2Deg;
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
            if (Input.GetKeyDown(KeyCode.F)) FireFlare();
            if (Input.GetKeyDown(KeyCode.C)) ChorePress();
        }

        bool HudPress(Vector2 g)
        {
            if (PauseRect().Contains(g)) { Pause(); return true; }
            if (ZoomRect().Contains(g)) { zoomOn = !zoomOn; Sfx.I.Play("ui", 0.4f, zoomOn ? 1.2f : 0.9f); return true; }
            if (ShutterRect().Contains(g)) { Sfx.I.Play("crank", 0.5f, 0.6f); return true; }
            if (def.clockwork && CrankRect().Contains(g)) { Crank(); return true; }
            if (flaresLeft > 0 && FlareRect().Contains(g)) { FireFlare(); return true; }
            if (ChoreNeeded != null && ChoreRect().Contains(g)) { ChorePress(); return true; }
            if (def.lens && LensRect().Contains(g)) { ToggleLens(); return true; }
            if (HornOwned && HornRect().Contains(g)) { Horn(); return true; }
            return false;
        }

        bool HornOwned => Save.Level(Upgrade.Foghorn) > 0 && !IsGuest;
        float HornRange => 80f + 15f * (Save.Level(Upgrade.Foghorn) - 1);
        float HornCooldown => Mathf.Max(5f, 18f - 3f * (Save.Level(Upgrade.Foghorn) - 1));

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
            // every boat in the bay stops for 3 s; locked boats' rings stop emptying too
            foreach (var s in ships)
                if (s.Active && s.kind != ShipKind.Ghost && s.pos.magnitude < HornRange) s.stun = 3f;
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
            nightsTab = Levels.RegionOf(night);
            Load(Levels.Nights[night]);
        }

        void Load(NightDef d)
        {
            def = d.Clone();
            ApplyModifiers();
            foreach (var s in ships) s.Destroy();
            ships.Clear();
            popups.Clear();
            world.BuildNight(def);
            order = def.mode == Mode.Endless ? new List<ShipKind>() : def.Order();
            rnd = new System.Random(def.seed * 7 + 1);
            spawned = saved = strikes = earned = pirateSunk = ghostsBanished = rescued = 0;
            spawnT = 1.5f; playT = 0f; energy = 1f; hornCD = 0f; endT = 0f;
            stormT = 4f + Random.value * 4f; flashT = 0f;
            narrow = false; noOil = false;
            beamYaw = 0f; targetYaw = 0f; lookPitch = 12f;
            ResetWeather();
            ResetExtras();
            ResetTracks();
            world.SetSecondLighthouse(def.mode == Mode.Coop, IsGuest);
            Sfx.I.storm = def.storm;
            state = State.Intro;
        }

        /// <summary>LIGHT THE LAMP: burn a barrel of oil (not in the Daily) and go.</summary>
        void BeginNight()
        {
            lampCondAtStart = IsFair || CurMode == Mode.Tutorial ? 100 : Save.LampCond;
            if (!IsFair && CurMode != Mode.Tutorial)
            {
                if (Save.Oil > 0) { Save.Oil -= 1; noOil = false; }
                else noOil = true;
            }
            state = State.Playing;
            Sfx.I.Play("chime", 0.6f, 0.8f);
            BeginExtras();
            if (noOil) Banner("NO OIL: THE LAMP BURNS DIM");
        }

        ShipKind EndlessKind()
        {
            float m = playT / 60f; // minutes survived
            var pool = new List<ShipKind> { ShipKind.Fishing, ShipKind.Fishing, ShipKind.Fishing, ShipKind.Freighter };
            if (m > 1f) { pool.Add(ShipKind.Pirate); pool.Add(ShipKind.Freighter); }
            if (m > 2f) { pool.Add(ShipKind.Leaky); pool.Add(ShipKind.Rescue); }
            if (m > 3f) { pool.Add(ShipKind.Liner); pool.Add(ShipKind.Pirate); }
            if (m > 4f || def.region == 3) pool.Add(ShipKind.Ghost);
            return pool[rnd.Next(pool.Count)];
        }

        void SpawnShip()
        {
            ShipKind kind;
            if (def.mode == Mode.Endless) { kind = EndlessKind(); spawned++; }
            else kind = order[spawned++];
            Vector2 p;
            if (rnd.NextDouble() < 0.7) p = new Vector2((-8f + (float)rnd.NextDouble() * 16f) * World.S, World.MaxZ + 16f + (float)rnd.NextDouble() * 8f);   // far out at sea
            else p = new Vector2(rnd.NextDouble() < 0.5 ? World.MinX - 14f : World.MaxX + 14f, (15f + (float)rnd.NextDouble() * 10f) * World.S);
            int h = p.x < -1.5f ? 0 : p.x > 1.5f ? 1 : rnd.Next(2);
            var ship = new Ship(kind, p, h, shipRoot, mpb) { holdMul = (1f + 0.1f * Save.Level(Upgrade.Lamp)) * Harbour.HoldMul };
            ships.Add(ship);
            OnSpawned(ship);
            TipForShip(kind);
            if (kind == ShipKind.Rescue)
            {
                ship.GiveSailor(SailorSpot(), shipRoot);
                Pop("MAN OVERBOARD!", ship.sailor, Pal.H("FF9A3A"));
                Sfx.I.Play("toot", 0.5f, 1.3f, Pan(ship.sailor));
            }
            // a distant bell tells you where a new boat appeared (pirates and ghosts come silently)
            if (ship.Friendly) Sfx.I.Play("bell", 0.28f, kind == ShipKind.Liner ? 0.5f : 0.7f, Pan(p));
        }

        Vector2 SailorSpot()
        {
            for (int tries = 0; tries < 40; tries++)
            {
                var p = new Vector2((-5.5f + (float)rnd.NextDouble() * 11f) * World.S, (8f + (float)rnd.NextDouble() * 10f) * World.S);
                bool ok = true;
                foreach (var r in world.reefs) if ((r.p - p).magnitude < r.r + 4f) { ok = false; break; }
                if (ok) return p;
            }
            return new Vector2(0, 12f * World.S);
        }

        /// <summary>Stereo pan for something at sea, relative to where you are looking.</summary>
        float Pan(Vector2 p)
        {
            p -= MyOrigin;
            float yaw = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg;
            return Mathf.Clamp(Mathf.DeltaAngle(beamYaw, yaw) / 90f, -1f, 1f);
        }

        void Pop(string text, Vector2 at, Color col)
        {
            popups.Add(new Popup { text = text, pos = new Vector3(at.x, 2.5f, at.y), t = 0f, col = col });
            if (IsHost) coopPops.Add(text.Replace("|", "").Replace("~", "").Replace("^", "") + "^" + F2(at.x) + "^" + F2(at.y) + "^" + ColorUtility.ToHtmlStringRGB(col));
        }

        void Strike(int n, Vector2 at)
        {
            strikes += n;
            Haptics.Buzz();
            shakeT = 0.4f;
        }

        float SpawnInterval => (def.mode == Mode.Endless ? Mathf.Lerp(5f, 1.8f, Mathf.Clamp01(playT / 600f)) : def.interval) * 1.25f;

        void UpdatePlaying(float dt)
        {
            HandlePlayInput();
            playT += dt;
            if (IsGuest) return; // the host runs the night; we only send our beam
            UpdateTracks(dt);
            hornCD = Mathf.Max(0f, hornCD - dt);
            UpdateWeather(dt);
            UpdateExtras(dt);

            if (def.clockwork)
            {
                float drain = (StormNow ? 0.055f : 0.03f) * Mathf.Pow(0.85f, Save.Level(Upgrade.Spring)) * (Modifier.Is("nocrank") && !IsFair ? 2f : 1f);
                energy = Mathf.Max(0f, energy - drain * dt);
            }

            if (def.mode == Mode.Tutorial) UpdateTutorial(dt);
            else if (def.mode == Mode.Endless || spawned < order.Count)
            {
                spawnT -= dt;
                if (spawnT <= 0f)
                {
                    SpawnShip();
                    spawnT = SpawnInterval * (0.8f + (float)rnd.NextDouble() * 0.4f);
                }
            }

            // ghosts hunt the nearest living boat
            foreach (var g in ships)
            {
                if (g.kind != ShipKind.Ghost || !g.Active) continue;
                Ship best = null; float bd = float.MaxValue;
                foreach (var s in ships)
                {
                    if (!s.Friendly || !s.Active) continue;
                    float d = (s.pos - g.pos).sqrMagnitude;
                    if (d < bd) { bd = d; best = s; }
                }
                g.chase = best;
            }

            float lm = LockMul * Harbour.LockMul;
            for (int i = 0; i < ships.Count; i++)
            {
                var s = ships[i];
                s.lit = s.Active && (InBeam(s) || FlareLights(s.pos) || PartnerLights(s.pos, s.Rad));
                // pirates: a brighter lamp makes them SLOWER to spot the harbour, and the lens doesn't help them
                float slm = s.kind == ShipKind.Pirate ? Mathf.Lerp(0.5f, 1f, beamPower) / (1f + 0.2f * Save.Level(Upgrade.Lamp)) * Harbour.PirateMul : lm;
                if (Save.Level(Upgrade.FogLamp) == 0 && world.fogs.Count > 0 && world.InFog(s.World3)) slm *= 0.5f;
                int ev = s.Step(dt, world, slm, def.drift, Gust);
                // distress horn when an unlit boat is about to hit the rocks
                s.warnT -= dt;
                if (s.state == ShipState.Sailing && s.Friendly && s.danger > 0.55f && s.warnT <= 0f)
                {
                    s.warnT = 4f;
                    Sfx.I.Play("toot", 0.5f, 1f, Pan(s.pos));
                    DangerCall(s);
                }
                if (ev == 2 && s.kind != ShipKind.Ghost) SpawnWreckage(s);
                if (ev != 0 && !PreEvent(s, ev)) { HandleEvent(s, ev); PostEvent(s, ev); }
                if (ev != 0) TrackOutcome(s, ev);
            }

            UpdateKrakens(dt);

            if (strikes >= MaxStrikes) { EndNight(false); return; }

            if (def.mode != Mode.Endless && def.mode != Mode.Tutorial)
            {
                bool anyActive = false;
                foreach (var s in ships) if (s.Active || s.state == ShipState.Wrecked) { anyActive = true; break; }
                if (spawned >= order.Count && !anyActive)
                {
                    endT += dt;
                    if (endT > 1f) EndNight(true);
                }
            }
        }

        void HandleEvent(Ship s, int ev)
        {
            switch (ev)
            {
                case 1:
                    if (s.kind == ShipKind.Pirate) { Pop("PIRATES SPOTTED THE HARBOUR!", s.pos, Pal.H("FF6E5A")); Sfx.I.Play("raid", 0.6f); }
                    else { Pop("LOCKED", s.pos, Pal.H("8CFF9E")); Sfx.I.Play("chime", 0.6f, 1f, Pan(s.pos)); }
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
                        Strike(s.spec.strikes, s.pos);
                        Pop(s.spec.strikes > 1 ? "THE LINER IS LOST! (2 WRECKS)" : "WRECKED!", s.pos, Pal.H("FF5A4A"));
                        Sfx.I.Play("crash", 1f, s.kind == ShipKind.Liner ? 0.7f : 1f, Pan(s.pos));
                    }
                    break;
                case 3:
                    if (s.kind == ShipKind.Pirate)
                    {
                        Strike(1, s.pos);
                        earned = Mathf.Max(0, earned - 20);
                        Pop("HARBOUR RAIDED! -20", s.pos, Pal.H("FF5A4A"));
                        Sfx.I.Play("raid", 1f);
                    }
                    else
                    {
                        saved++;
                        int rw = s.spec.reward;
                        if (s.kind == ShipKind.Rescue && !s.picked) rw = 7;
                        if (s.kind == ShipKind.Fishing) rw += Harbour.FishBonus;
                        if (s.kind == ShipKind.Rescue && s.picked) rescued++;
                        earned += rw;
                        Pop("SAFE +" + rw, s.pos, Pal.H("FFD36B"));
                        Sfx.I.Play("bell", 0.55f, 1f, Pan(s.pos));
                    }
                    break;
                case 4:
                    if (s.kind != ShipKind.Ghost)
                        Pop(s.kind == ShipKind.Pirate ? "The pirates slipped away" : "Lost at sea", s.pos, new Color(0.8f, 0.85f, 0.95f));
                    break;
                case 5:
                    Pop("LOST THE LIGHT", s.pos, Pal.H("FFB060"));
                    Sfx.I.Play("toot", 0.4f, 0.8f, Pan(s.pos));
                    break;
                case 6:
                    Pop("SAILOR SAVED!", s.pos, Pal.H("8CFF9E"));
                    Sfx.I.Play("chime", 0.7f, 1.2f, Pan(s.pos));
                    break;
                case 7:
                    ghostsBanished++;
                    earned += s.spec.reward;
                    Pop("GHOST BANISHED +" + s.spec.reward, s.pos, Pal.H("A8FFD0"));
                    Sfx.I.Play("bell", 0.5f, 1.5f, Pan(s.pos));
                    break;
                case 8:
                    Pop("CURSED! IT DRIFTS TO THE ROCKS", s.pos, Pal.H("7CFFB0"));
                    Sfx.I.Play("ghost", 0.7f, 1f, Pan(s.pos));
                    break;
                case 9:
                    Strike(1, s.sailor);
                    Pop("SAILOR LOST", s.sailor, Pal.H("FF5A4A"));
                    Sfx.I.Play("fail", 0.4f, 1.2f, Pan(s.sailor));
                    break;
            }
        }

        int MaxStrikes => def.mode == Mode.Tutorial ? 99 : Modifier.Is("onewreck") && !IsFair ? 1 : 3;

        int Score => saved * 100 + pirateSunk * 50 + ghostsBanished * 50 + rescued * 100;

        int bonusCoins;
        float playAccum;
        bool eventRewardNow;
        StyleItem weeklyPrizeNow;
        const int WeeklyPurse = 600;

        void EndNight(bool won)
        {
            float quarters = (1f + 0.1f * Save.Level(Upgrade.Quarters)) * Harbour.CoinMul;
            float mult = IsFair ? 1f : Modifier.Multiplier;
            lastBest = false;
            wearDone = 0;
            if (!IsFair && !prepReinforce)
            {
                wearDone = Mathf.RoundToInt((6f + (def.storm ? 5f : 0f) + 2f * strikes) * Mathf.Pow(0.85f, Save.Level(Upgrade.Workshop)));
                Save.LampCond -= wearDone;
            }
            int stars = won ? (strikes == 0 ? 3 : strikes == 1 ? 2 : 1) : 0;
            switch (CurMode)
            {
                case Mode.Campaign:
                    lastStars = stars;
                    if (won)
                    {
                        lastReward = Mathf.RoundToInt((earned + lastStars * 15) * quarters * mult * (def.stormMode ? 1.5f : 1f));
                        if (def.stormMode) Save.SubmitGoldStars(night, lastStars);
                        else Save.SubmitStars(night, lastStars);
                    }
                    else lastReward = earned / 2;
                    PublishLbSoon();
                    break;
                case Mode.Event:
                {
                    lastStars = stars;
                    lastReward = won ? Mathf.RoundToInt((earned + 50) * quarters * mult) : earned / 2;
                    var ev = SeasonEvent.Get(def.eventId);
                    eventRewardNow = false;
                    if (won && ev != null)
                    {
                        ev.MarkNight(def.eventNight);
                        if (ev.AllDone && !ev.Rewarded)
                        {
                            ev.Rewarded = true; ev.beam.Buy(); ev.tower.Buy();
                            lastReward += SeasonEvent.Reward; eventRewardNow = true;
                        }
                    }
                    break;
                }
                case Mode.Coop:
                    lastStars = stars;
                    lastReward = won ? earned : earned / 2;
                    Stats.Add("coop");
                    CoopHostEnd(won);
                    break;
                case Mode.Boss:
                    lastStars = stars;
                    lastReward = won ? Mathf.RoundToInt((earned + Bosses.Reward(def.boss)) * quarters * mult) : earned / 2;
                    weeklyPrizeNow = null;
                    if (won && def.boss == 0 && !Style.KrakenBeam.Owned) { Style.KrakenBeam.Buy(); Style.KrakenTower.Buy(); weeklyPrizeNow = Style.KrakenBeam; }
                    break;
                case Mode.Endless:
                    lastScore = saved;
                    lastReward = Mathf.RoundToInt(earned * quarters * mult);
                    if (saved > Save.EndlessBest) { Save.EndlessBest = saved; lastBest = true; }
                    PublishLbSoon();
                    won = false;
                    break;
                case Mode.Weekly:
                {
                    int wk = Levels.WeekKey;
                    lastScore = Score + krakensBeaten * 150 + (won ? (3 - strikes) * 400 : 0);
                    lastReward = Mathf.RoundToInt(earned * quarters);
                    lastBest = lastScore > Save.WeeklyBest(wk);
                    Save.SubmitWeekly(wk, lastScore);
                    Stats.Add("weeklies");
                    lastStars = stars;
                    weeklyPrizeNow = null;
                    if (won)
                    {
                        Stats.Add("weeklywins");
                        if (!Save.WeeklyWon(wk))
                        {
                            Save.SetWeeklyWon(wk);
                            lastReward += WeeklyPurse;
                            var prize = Style.WeeklyPrize(wk);
                            if (!prize.Owned) { prize.Buy(); weeklyPrizeNow = prize; }
                            else lastReward += 300;
                        }
                    }
                    PublishLbSoon();
                    break;
                }
                case Mode.Daily:
                    lastScore = Score + (won ? (3 - strikes) * 250 : 0);
                    lastReward = Mathf.RoundToInt(earned * 0.5f);
                    lastBest = lastScore > Save.DailyBest(Levels.DayKey);
                    Save.SubmitDaily(Levels.DayKey, lastScore);
                    Stats.Add("dailies");
                    lastStars = stars;
                    PublishLbSoon();
                    break;
            }
            ClearKrakens();
            bonusCoins = FinishExtras(won, mult);
            Save.Coins += lastReward + bonusCoins;
            CloudSave(true);
            BuildMap();
            Sfx.I.Play(won ? "dawn" : "fail", 0.8f);
            state = won ? State.Dawn : State.Failed;
            Sfx.I.storm = false;
            world.SetStorm(false);
            steerFinger = -1;
            choreHold = null;
        }

        // ---------------- frame ----------------

        float SkyPhase
        {
            get
            {
                if (def == null || state != State.Playing && state != State.Paused) return 0.5f;
                if (def.mode == Mode.Endless) return Mathf.Lerp(0.2f, 0.8f, Mathf.PingPong(playT / 180f, 1f));
                return Mathf.Clamp01(spawned / (float)Mathf.Max(1, order.Count) * 0.9f + playT * 0.002f);
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (Screen.width != fitW || Screen.height != fitH) FitCamera();

            if (Input.GetKeyDown(KeyCode.Escape)) Back();

            bool playing = state == State.Playing;
            if (playing) UpdatePlaying(dt);
            if (playing) { playAccum += dt; if (playAccum >= 10f) { playAccum -= 10f; Stats.Add("time", 10); } }
            UpdateBeam(dt, playing);
            world.Tick(dt, Time.time, playing);
            UpdateWreckage(dt);
            NetPump();
            UpdateCloud(dt);
            UpdateCoop(dt);
            UpdateTips(dt);
            if (playing) CheckTips();

            bool foggy = world.fogs.Count > 0;
            for (int i = ships.Count - 1; i >= 0; i--)
            {
                var s = ships[i];
                s.Visual(world, Time.time, foggy && Save.Level(Upgrade.FogLamp) < 2 && world.InFog(s.World3));
                if (s.state == ShipState.Gone) { s.Destroy(); ships.RemoveAt(i); }
            }
            foreach (var s in remote.Values) s.Visual(world, Time.time, foggy && world.InFog(s.World3));
            KrakenVisuals(Time.time);

            for (int i = popups.Count - 1; i >= 0; i--)
            {
                popups[i].t += dt;
                popups[i].pos.y += dt * 2.5f;
                if (popups[i].t > 1.6f) popups.RemoveAt(i);
            }

            // sky: dusk -> deep night -> first light, dawn glow on the win screen, lightning in storms
            var reg = def != null ? def.Region : Levels.Regions[0];
            float ph = SkyPhase;
            float duskK = ph < 0.15f ? 1f - ph / 0.15f : ph > 0.88f ? (ph - 0.88f) / 0.12f * 0.8f : 0f;
            float dawnK = state == State.Dawn || state == State.Ending ? 1f : 0f;
            float flash = 0f;
            if (flashT > 0f)
            {
                flashT -= dt;
                flash = (flashT > 0.35f || (flashT > 0.12f && flashT < 0.22f)) ? 1f : 0f;
            }
            Color bg = Color.Lerp(Color.Lerp(reg.sky, reg.dusk, duskK), Pal.H("4A3A58"), dawnK);
            cam.backgroundColor = Color.Lerp(cam.backgroundColor, bg, dt * 1.2f);
            Color amb = Color.Lerp(reg.ambient, reg.ambient * 1.8f + new Color(0.05f, 0.02f, 0.02f), Mathf.Max(duskK * 0.6f, 0f));
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, Color.Lerp(amb, new Color(0.45f, 0.36f, 0.38f), dawnK), dt * 1.2f);
            moon.intensity = Mathf.Lerp(0.35f, 0.9f, dawnK) + flash * 2.2f;
            moon.color = Color.Lerp(reg.moon, new Color(1f, 0.72f, 0.55f), dawnK);

            PlaceCamera(dt);
            // dirty glass blurs the view (smoothly, so wiping feels like it clears)
            float blurWant = (state == State.Playing || state == State.Paused) ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.9f, grime)) * 0.9f : 0f;
            glassBlur.amount = Mathf.MoveTowards(glassBlur.amount, blurWant, dt * 2f);
            glassBlur.enabled = glassBlur.amount > 0.01f;
            RenderSettings.fogColor = cam.backgroundColor;

            if (hornRingT >= 0f)
            {
                hornRingT += dt;
                float r = hornRingT / 1.2f * HornRange;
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
                case State.Nights: case State.Shop: case State.Settings: case State.Logbook: case State.Ranks: case State.Bosses: case State.Events: state = State.Title; break;
                case State.Coop: CoopLeave(); state = State.Title; break;
                case State.Intro: case State.Dawn: case State.Failed: GoMenu(); break;
                case State.Ending: Save.EndingSeen = true; GoMenu(); break;
                case State.Title: Application.Quit(); break;
            }
        }

        void GoMenu()
        {
            foreach (var s in ships) s.Destroy();
            ships.Clear();
            popups.Clear();
            Sfx.I.storm = false;
            world.SetStorm(false);
            ClearFloaters();
            ClearWreckage();
            if (coopRole != Role.None) CoopLeave();
            zoomOn = false;
            if (flareGo != null) flareGo.SetActive(false);
            if (def != null && (def.mode != Mode.Campaign || def.stormMode)) { def = Levels.Nights[night]; world.BuildNight(def); }
            RefreshLook();
            state = State.Title;
        }
    }
}
