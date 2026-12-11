using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    /// <summary>The guided tutorial night, wreck debris, and cloud save on the Games Hub server.</summary>
    public partial class GameManager
    {
        // ---------------- tutorial ----------------

        public static bool TutorialDone { get => PlayerPrefs.GetInt("tutorial", 0) == 1; set { PlayerPrefs.SetInt("tutorial", value ? 1 : 0); PlayerPrefs.Save(); } }

        int tutStep;
        float tutT, tutYaw0, tutPitch0, tutTurned;
        int tutCranks;
        Ship tutShip, tutPirate;

        static readonly string[] TutText =
        {
            "Welcome, keeper.\nDrag LEFT and RIGHT to turn the lamp.",
            "Now drag UP and DOWN to look near or far.\nThe beam only lights the sea where you look.",
            "A boat! Find its lantern.\nHold the beam on it until the ring fills.",
            "Locked on: it steers for the harbour.\nThe ring empties in the dark, so light it again before it runs out.",
            "Black sails: a PIRATE.\nKeep it OUT of the light (tilt past it) and light the fishing boat.",
            "The clockwork is running down!\nTap CRANK a few times to wind it.",
            "Salt on the glass dims the lamp.\nHOLD the WIPE GLASS button.",
            "Well done. You're ready, keeper.\nListen for bells (new boats) and horns (danger). Good luck!",
        };

        public static NightDef TutorialNight() => new NightDef
        {
            name = "Learning the Lamp", mode = Mode.Tutorial, seed = 7, region = 0,
            log = "Before your first night, the harbourmaster shows you how the lamp works. Nothing can go badly wrong tonight.",
            reefs = new[] { new Vector3(-3f, 12f, 1.2f), new Vector3(3.5f, 9f, 1.1f), new Vector3(0f, 17f, 1.3f) },
            drift = 0.5f, lens = false, clockwork = false,
        };

        void StartTutorial() { Load(TutorialNight()); tutStep = 0; tutT = 0f; tutTurned = 0f; }

        Ship TutSpawn(ShipKind k, Vector2 p)
        {
            var s = new Ship(k, p, p.x < 0 ? 0 : 1, shipRoot, mpb) { holdMul = 1.6f };
            ships.Add(s);
            if (s.Friendly) Sfx.I.Play("bell", 0.4f, 0.7f, Pan(p));
            return s;
        }

        void NextTut() { tutStep++; tutT = 0f; Sfx.I.Play("chime", 0.5f, 1.2f); }

        void UpdateTutorial(float dt)
        {
            tutT += dt;
            switch (tutStep)
            {
                case 0:
                    if (tutT < 0.1f) { tutYaw0 = beamYaw; tutTurned = 0f; }
                    tutTurned += Mathf.Abs(Mathf.DeltaAngle(tutYaw0, beamYaw)); tutYaw0 = beamYaw;
                    if (tutTurned > 90f && tutT > 2f) NextTut();
                    break;
                case 1:
                    if (tutT < 0.1f) tutPitch0 = lookPitch;
                    if (Mathf.Abs(lookPitch - tutPitch0) > 6f && tutT > 2f) NextTut();
                    break;
                case 2:
                    if (tutShip == null) tutShip = TutSpawn(ShipKind.Fishing, new Vector2(beamYaw > 0 ? -8f : 8f, 50f));
                    tutShip.stun = 1f; // waits for you
                    if (tutShip.state == ShipState.Locked) NextTut();
                    if (!tutShip.Active) { tutShip = null; }
                    break;
                case 3:
                    if (tutShip == null || !tutShip.Active) { tutShip = null; NextTut(); }
                    break;
                case 4:
                    if (tutT < 0.1f)
                    {
                        tutShip = TutSpawn(ShipKind.Fishing, new Vector2(-10f, 62f));
                        tutPirate = TutSpawn(ShipKind.Pirate, new Vector2(-6f, 34f));
                    }
                    bool a = tutShip == null || !tutShip.Active, b = tutPirate == null || !tutPirate.Active;
                    if (tutPirate != null && tutPirate.Active && tutT > 25f) { tutPirate.state = ShipState.Gone; }
                    if (a && b && tutT > 3f) { tutShip = tutPirate = null; NextTut(); }
                    break;
                case 5:
                    if (tutT < 0.1f) { def.clockwork = true; energy = 0.25f; tutCranks = 0; }
                    if (energy > 0.7f) NextTut();
                    break;
                case 6:
                    if (tutT < 0.1f) grime = 0.6f;
                    if (grime < 0.05f && tutT > 1f) NextTut();
                    break;
                case 7:
                    if (tutT > 5f) FinishTutorial();
                    break;
            }
            // keep chores and wear quiet during the lesson
            if (tutStep != 6) grime = 0f;
            reservoir = 1f; wickSmoking = false;
            if (tutStep < 5) energy = 1f;
        }

        void FinishTutorial()
        {
            TutorialDone = true;
            foreach (var s in ships) s.Destroy();
            ships.Clear();
            Save.Coins += 50;
            Sfx.I.Play("dawn", 0.8f);
            LoadNight(0);
        }

        void DrawTutorial()
        {
            if (def == null || def.mode != Mode.Tutorial || tutStep >= TutText.Length) return;
            var r = R(30, VH * 0.24f, VW - 60, 190);
            GUI.Box(r, GUIContent.none, sPanel);
            Label(R(50, VH * 0.24f + 12, VW - 100, 166), TutText[tutStep], new GUIStyle(sText) { fontSize = F(25) }, Color.white);
            if (Btn(R(VW - 230, VH * 0.24f + 196, 200, 64), "SKIP", sBtnOffSmall)) FinishTutorial();
        }

        // ---------------- wreckage ----------------

        class Piece { public GameObject go; public Vector3 vel, spin; public float t, life; public bool buoy; }
        readonly List<Piece> pieces = new List<Piece>();
        static Mesh plankMesh, buoyMesh;

        void SpawnWreckage(Ship s)
        {
            if (plankMesh == null)
            {
                var m = new MB();
                Kit.Box(m, Matrix4x4.identity, new Vector3(0.12f, 0.05f, 0.6f), Pal.H("6E5238"));
                plankMesh = m.Build("plank");
                var b = new MB();
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI * 2f / 12f;
                    Kit.Ico(b, Kit.TRS(new Vector3(Mathf.Cos(a) * 0.3f, 0, Mathf.Sin(a) * 0.3f), Quaternion.identity, Vector3.one * 0.11f), 0, i % 3 == 0 ? Color.white : Pal.H("FF5A1A"), 0f, 0.05f, i);
                }
                buoyMesh = b.Build("lifebuoy");
            }
            var c = new Vector3(s.pos.x, 0.3f, s.pos.y);
            int n = s.kind == ShipKind.Liner ? 14 : s.kind == ShipKind.Freighter ? 10 : 7;
            for (int i = 0; i < n; i++)
            {
                var go = World.MeshObj("Debris", plankMesh, World.Lit, shipRoot);
                go.transform.position = c + UnityEngine.Random.insideUnitSphere * 0.8f;
                go.transform.localScale = Vector3.one * (1.2f + UnityEngine.Random.value * 1.4f);
                var v = UnityEngine.Random.insideUnitSphere * 3f; v.y = 2f + UnityEngine.Random.value * 3f;
                pieces.Add(new Piece { go = go, vel = v, spin = UnityEngine.Random.insideUnitSphere * 200f, life = 7f + UnityEngine.Random.value * 3f });
            }
            if (s.Friendly)
            {
                var go = World.MeshObj("Lifebuoy", buoyMesh, World.Lit, shipRoot);
                go.transform.position = c;
                go.transform.localScale = Vector3.one * 2f;
                mpb.Clear(); mpb.SetFloat("_Emission", 0.25f);
                go.GetComponent<Renderer>().SetPropertyBlock(mpb);
                pieces.Add(new Piece { go = go, vel = new Vector3(UnityEngine.Random.value - 0.5f, 3f, UnityEngine.Random.value - 0.5f), life = 14f, buoy = true });
            }
        }

        void UpdateWreckage(float dt)
        {
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                var p = pieces[i];
                p.t += dt;
                var pos = p.go.transform.position;
                float sea = world.SeaHeight(pos.x, pos.z, Time.time);
                if (pos.y > sea + 0.05f) p.vel.y -= 9.8f * dt;              // flying
                else
                {
                    p.vel.y = 0f; p.vel.x *= 1f - dt * 1.5f; p.vel.z *= 1f - dt * 1.5f; p.spin *= 1f - dt * 2f;
                    float sink = p.t > p.life - 2f ? (p.t - (p.life - 2f)) * 0.6f : 0f;
                    pos.y = sea - sink;
                }
                pos += p.vel * dt;
                p.go.transform.position = pos;
                if (p.buoy) p.go.transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.6f + i) * 10f, p.t * 20f, Mathf.Cos(Time.time * 1.3f + i) * 10f);
                else p.go.transform.Rotate(p.spin * dt);
                if (p.t > p.life) { Destroy(p.go); pieces.RemoveAt(i); }
            }
        }

        void ClearWreckage()
        {
            foreach (var p in pieces) if (p.go != null) Destroy(p.go);
            pieces.Clear();
        }

        // ---------------- cloud save ----------------

        /// <summary>Everything that makes up a keeper's progress, by PlayerPrefs key.</summary>
        static IEnumerable<string> SaveKeys()
        {
            string[] fixedKeys = { "coins", "oil", "lampcond", "xp", "pname", "endless_best", "daily_last", "daily_streak", "ending", "tutorial", "sel_beam", "sel_tower", "login_last", "login_streak" };
            foreach (var k in fixedKeys) yield return k;
            for (int i = 0; i < Levels.Nights.Length; i++) { yield return "stars_" + i; yield return "gstars_" + i; }
            foreach (Upgrade u in Enum.GetValues(typeof(Upgrade))) yield return "up_" + (int)u;
            string[] stats = { "nights", "saved", "perfect", "rescued", "pirates", "ghosts", "whales", "liners", "flares", "bottles", "crates", "chores", "objectives", "hardwin", "bosses", "dailies", "coop", "played", "wrecks", "bestnight", "time", "krakens", "weeklies", "weeklywins" };
            foreach (var k in stats) yield return "st_" + k;
            for (int i = 0; i < ShipSpec.All.Length; i++) yield return "st_type_" + i;
            foreach (var m in Medal.All) yield return "medal_" + m.id;
            foreach (var s in Style.AllBeams) yield return "style_" + s.id;
            foreach (var s in Style.AllTowers) yield return "style_" + s.id;
            foreach (var e in SeasonEvent.All) { for (int i = 0; i < 3; i++) yield return "ev_" + e.id + "_" + i; yield return "ev_" + e.id + "_rw"; }
            for (int i = 0; i < Letters.All.Length; i++) yield return "letter_" + i;
            for (int i = 0; i < ShipNames.All.Length; i++) yield return "named_" + i;
            for (int i = 0; i < 4; i++) yield return "boss_" + i;
            yield return "daily_" + Levels.DayKey;
            yield return "harbour";
            yield return "weekly_" + Levels.WeekKey;
            yield return "weeklywon_" + Levels.WeekKey;
        }

        static readonly HashSet<string> StringKeys = new HashSet<string> { "pname", "sel_beam", "sel_tower", "login_last" };

        [Serializable] class CloudBlob { public string[] k; public string[] v; public long at; }

        string cloudStatus = "";
        string restoreCode = "";
        string pendingRestore;
        float restoreWait;

        public static string CloudCode => PlayerId;

        string MakeBlob()
        {
            var ks = new List<string>(); var vs = new List<string>();
            foreach (var k in SaveKeys())
            {
                if (!PlayerPrefs.HasKey(k)) continue;
                ks.Add(k);
                vs.Add(StringKeys.Contains(k) ? PlayerPrefs.GetString(k) : PlayerPrefs.GetInt(k).ToString());
            }
            return JsonUtility.ToJson(new CloudBlob { k = ks.ToArray(), v = vs.ToArray(), at = DateTime.UtcNow.Ticks });
        }

        void CloudSave(bool quiet)
        {
            EnsureNet();
            if (mq == null || !mq.Connected) { if (!quiet) cloudStatus = "Connecting... try again in a moment"; cloudPending = true; return; }
            mq.Publish(Base + "save/" + CloudCode, MakeBlob(), true);
            PlayerPrefs.SetString("cloud_at", DateTime.Now.ToString("d MMM HH:mm", System.Globalization.CultureInfo.InvariantCulture)); PlayerPrefs.Save();
            if (!quiet) cloudStatus = "Saved to the cloud";
            cloudPending = false;
        }

        bool cloudPending;

        void CloudRestore(string code)
        {
            code = code.Trim().ToLowerInvariant();
            if (code.Length < 8) { cloudStatus = "That code is too short"; return; }
            EnsureNet();
            pendingRestore = code;
            restoreWait = 8f;
            cloudStatus = "Looking for your save...";
            if (mq != null && mq.Connected) mq.Subscribe(Base + "save/" + code);
        }

        /// <summary>Called from NetPump for every message: picks up a requested restore.</summary>
        bool RouteSave(string topic, string text)
        {
            if (!topic.StartsWith(Base + "save/")) return false;
            string code = topic.Substring((Base + "save/").Length);
            if (pendingRestore == null || code != pendingRestore || string.IsNullOrEmpty(text)) return true;
            var blob = JsonUtility.FromJson<CloudBlob>(text);
            if (blob == null || blob.k == null) { cloudStatus = "That save could not be read"; pendingRestore = null; return true; }
            for (int i = 0; i < blob.k.Length && i < blob.v.Length; i++)
            {
                if (StringKeys.Contains(blob.k[i])) PlayerPrefs.SetString(blob.k[i], blob.v[i]);
                else if (int.TryParse(blob.v[i], out int n)) PlayerPrefs.SetInt(blob.k[i], n);
            }
            PlayerPrefs.SetString("lb_id", code); // keep the same keeper id (and cloud code) on this phone
            PlayerPrefs.Save();
            mq.Unsubscribe(Base + "save/" + code);
            pendingRestore = null;
            nameEdit = null;
            cloudStatus = "Progress restored!";
            RefreshLook();
            Sfx.I.Play("dawn", 0.7f);
            return true;
        }

        void UpdateCloud(float dt)
        {
            if (pendingRestore != null)
            {
                if (mq != null && mq.Connected && restoreWait > 7.9f) mq.Subscribe(Base + "save/" + pendingRestore);
                restoreWait -= dt;
                if (restoreWait <= 0f) { cloudStatus = "No save found for that code"; pendingRestore = null; }
            }
            if (cloudPending && mq != null && mq.Connected) CloudSave(true);
        }

        void DrawCloudPanel(float y)
        {
            GUI.Box(R(24, y, VW - 48, 300), GUIContent.none, sPanel);
            Label(R(48, y + 10, VW - 96, 36), "CLOUD SAVE", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = F(24) }, Pal.H("FFD36B"));
            Label(R(48, y + 46, VW - 96, 34), "Your code: " + CloudCode + "   (last saved " + PlayerPrefs.GetString("cloud_at", "never") + ")", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(20) });
            float bw = (VW - 120) / 2f;
            if (Btn(R(48, y + 88, bw, 70), "SAVE NOW", sBtnSmall)) CloudSave(false);
            if (Btn(R(72 + bw, y + 88, bw, 70), "COPY CODE", sBtnSmall)) { GUIUtility.systemCopyBuffer = CloudCode; cloudStatus = "Code copied"; }
            var tf = new GUIStyle(GUI.skin.textField) { fontSize = F(28), alignment = TextAnchor.MiddleLeft, padding = new RectOffset(F(12), F(12), 0, 0) };
            restoreCode = GUI.TextField(R(48, y + 172, VW - 330, 64), restoreCode, 16, tf);
            if (Btn(R(VW - 270, y + 168, 222, 70), "RESTORE", sBtnSmall)) CloudRestore(restoreCode);
            Label(R(48, y + 246, VW - 96, 40), cloudStatus != "" ? cloudStatus : "Saves itself after every night. To move to a new phone, enter your code there.", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(18) }, new Color(0.85f, 0.9f, 1f));
        }
    }
}
