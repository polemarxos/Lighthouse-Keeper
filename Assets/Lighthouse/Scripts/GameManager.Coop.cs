using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Lighthouse
{
    /// <summary>
    /// Two-keeper online co-op over the Games Hub MQTT server. The host runs the night and sends
    /// snapshots; the guest keeps the second lighthouse across the bay and sends its beam.
    /// Topics: bg/lighthouse/coop/&lt;code&gt;/h (host to guest) and /g (guest to host).
    /// </summary>
    public partial class GameManager
    {
        enum Role { None, Host, Guest }
        Role coopRole = Role.None;
        string coopCode = "", joinCode = "", partnerName = "", coopStatus = "";
        float partnerSeen, coopSendT, joinRetryT;
        bool coopStarted;
        public static readonly Vector2 SecondLighthouse = new Vector2(-30f, 32f);

        // the partner's beam, as last reported
        float pYaw, pPitch = 12f, pHalf = 7f, pPower = 1f;
        Transform partnerBeamT; Mesh partnerBeamMesh; Material partnerBeamMat;
        float pBuiltHalf = -1f, pBuiltD = -1f;

        // guest-side copies of the host's ships
        readonly Dictionary<int, Ship> remote = new Dictionary<int, Ship>();
        readonly Dictionary<int, Vector2> remoteTarget = new Dictionary<int, Vector2>();

        bool IsGuest => coopRole == Role.Guest && def != null && def.mode == Mode.Coop;
        bool IsHost => coopRole == Role.Host && def != null && def.mode == Mode.Coop;
        Vector2 MyOrigin => IsGuest ? SecondLighthouse : Vector2.zero;
        string TopicH => Base + "coop/" + coopCode + "/h";
        string TopicG => Base + "coop/" + coopCode + "/g";
        static string F2(float f) => f.ToString("0.##", CultureInfo.InvariantCulture);
        static float PF(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        public static NightDef CoopNight(int seed)
        {
            var r = new System.Random(seed);
            int region = r.Next(Levels.Regions.Length);
            var d = new NightDef
            {
                name = "Two Keepers", mode = Mode.Coop, region = region, seed = seed,
                log = "Two lighthouses, one bay. You keep one light, your partner keeps the other.",
                lens = true, clockwork = false, weather = 0, drift = 1.25f, interval = 2.8f,
                fishing = 16, freighters = 5, pirates = 4, rescue = 1, leaky = 2, liners = 1,
                ghosts = region == 3 ? 3 : 0, fog = r.Next(2), storm = r.NextDouble() < 0.35,
                icebergs = region == 0 ? 2 : 0, whales = region == 2 ? 2 : 0,
            };
            d.reefs = Levels.Layout(region == 2 ? "coral" : "scatter", region == 2 ? 11 : 8, seed, region == 2);
            return d;
        }

        // ---------------- lobby ----------------

        void CoopHost()
        {
            CoopLeave();
            EnsureNet();
            coopRole = Role.Host;
            coopCode = Random.Range(1000, 10000).ToString();
            partnerName = ""; coopStarted = false;
            coopStatus = "Waiting for a partner...";
            subscribedCoop = false;
        }

        void CoopJoin(string code)
        {
            code = code.Trim();
            if (code.Length != 4) { coopStatus = "Enter the 4-digit code"; return; }
            CoopLeave();
            EnsureNet();
            coopRole = Role.Guest;
            coopCode = code;
            partnerName = ""; coopStarted = false;
            coopStatus = "Looking for room " + code + "...";
            subscribedCoop = false;
            joinRetryT = 0f;
        }

        void CoopLeave()
        {
            if (mq != null && mq.Connected && coopCode != "")
            {
                mq.Publish(coopRole == Role.Host ? TopicH : TopicG, "bye");
                mq.Unsubscribe(coopRole == Role.Host ? TopicG : TopicH);
            }
            coopRole = Role.None; coopCode = ""; partnerName = ""; coopStarted = false;
            foreach (var s in remote.Values) s.Destroy();
            remote.Clear(); remoteTarget.Clear();
            world.SetSecondLighthouse(false);
            if (partnerBeamT != null) partnerBeamT.gameObject.SetActive(false);
        }

        bool subscribedCoop;

        void CoopStart()
        {
            if (coopRole != Role.Host || partnerName == "") return;
            int seed = Random.Range(1, 999999);
            mq.Publish(TopicH, "start|" + seed);
            BeginCoop(seed);
        }

        void BeginCoop(int seed)
        {
            coopStarted = true;
            Load(CoopNight(seed));
            world.SetSecondLighthouse(true, IsGuest);
            partnerSeen = Time.time;
            BeginNight();
            if (IsGuest) { beamYaw = targetYaw = Mathf.Atan2(-SecondLighthouse.x, 60f - SecondLighthouse.y) * Mathf.Rad2Deg; }
        }

        // ---------------- network ----------------

        void UpdateCoop(float dt)
        {
            if (coopRole == Role.None || mq == null) return;
            if (mq.Connected && !subscribedCoop)
            {
                subscribedCoop = true;
                mq.Subscribe(coopRole == Role.Host ? TopicG : TopicH);
            }
            if (!mq.Connected) return;

            if (coopRole == Role.Guest && partnerName == "")
            {
                joinRetryT -= dt;
                if (joinRetryT <= 0f) { joinRetryT = 1.2f; mq.Publish(TopicG, "join|" + Save.PlayerName + "|" + Ranks.Rank); }
            }

            if (!coopStarted || def == null || def.mode != Mode.Coop) return;
            coopSendT -= dt;
            if (coopSendT <= 0f && (state == State.Playing || state == State.Paused))
            {
                if (IsHost) { coopSendT = 0.12f; mq.Publish(TopicH, Snapshot()); }
                else if (IsGuest) { coopSendT = 0.07f; mq.Publish(TopicG, "i|" + F2(beamYaw) + "|" + F2(lookPitch) + "|" + F2(HalfAngle) + "|" + F2(beamPower)); }
            }
            if (state == State.Playing && Time.time - partnerSeen > 8f)
            {
                if (IsHost) { Banner("YOUR PARTNER LEFT: KEEP GOING ALONE"); partnerSeen = Time.time + 1000f; pPower = 0f; }
                else if (IsGuest) { coopStatus = "Lost the host"; coopEnd = true; coopWon = false; CoopGuestEnd(false, saved, strikes, earned); }
            }
            UpdatePartnerBeam(dt);
            if (IsGuest) UpdateRemoteShips(dt);
        }

        bool coopEnd, coopWon;

        /// <summary>Handles a message on our co-op topic. Returns true if it was one.</summary>
        bool RouteCoop(string topic, string text)
        {
            if (coopRole == Role.None || coopCode == "") return false;
            if (topic != TopicH && topic != TopicG) return false;
            if (string.IsNullOrEmpty(text)) return true;
            var p = text.Split('|');
            if (coopRole == Role.Host && topic == TopicG)
            {
                partnerSeen = Time.time;
                if (p[0] == "join" && p.Length > 1)
                {
                    partnerName = p[1] + RankSuffix(p);
                    mq.Publish(TopicH, "hello|" + Save.PlayerName + "|" + Ranks.Rank);
                    coopStatus = partnerName + " joined! Press START.";
                }
                else if (p[0] == "i" && p.Length >= 5) { pYaw = PF(p[1]); pPitch = PF(p[2]); pHalf = PF(p[3]); pPower = PF(p[4]); }
                else if (p[0] == "bye") { coopStatus = partnerName + " left."; partnerName = ""; pPower = 0f; }
            }
            else if (coopRole == Role.Guest && topic == TopicH)
            {
                partnerSeen = Time.time;
                if (p[0] == "hello" && p.Length > 1) { partnerName = p[1] + RankSuffix(p); coopStatus = "Joined " + partnerName + "'s bay. Waiting for the host to start..."; }
                else if (p[0] == "start" && p.Length > 1) BeginCoop(int.Parse(p[1]));
                else if (p[0] == "s" && IsGuest && state == State.Playing) ApplySnapshot(text);
                else if (p[0] == "end" && IsGuest && p.Length >= 5) CoopGuestEnd(p[1] == "1", int.Parse(p[2]), int.Parse(p[3]), int.Parse(p[4]));
                else if (p[0] == "bye") { coopStatus = partnerName + " closed the room."; partnerName = ""; if (state == State.Playing) CoopGuestEnd(false, saved, strikes, earned); }
            }
            return true;
        }

        static string RankSuffix(string[] p)
        {
            if (p.Length < 3 || !int.TryParse(p[2], out int r) || r < 1) return "";
            return " (" + Ranks.Names[Mathf.Clamp(r, 1, Ranks.Names.Length) - 1] + ")";
        }

        readonly List<string> coopPops = new List<string>();

        string Snapshot()
        {
            var sb = new StringBuilder(1024);
            sb.Append("s|").Append(strikes).Append('|').Append(saved).Append('|').Append(earned).Append('|')
              .Append(F2(beamYaw)).Append('|').Append(F2(lookPitch)).Append('|').Append(F2(HalfAngle)).Append('|').Append(F2(beamPower)).Append('|');
            bool first = true;
            foreach (var s in ships)
            {
                if (s.state == ShipState.Gone) continue;
                if (!first) sb.Append(';');
                first = false;
                float lockFrac = s.spec.hold > 50f ? 1f : Mathf.Clamp01(s.lockLeft / (s.spec.hold * s.holdMul));
                int flags = (s.lit ? 1 : 0) | (s.hasSailor ? 2 : 0) | (s.picked ? 4 : 0) | (s.boss ? 8 : 0) | (s.curse > 0f ? 16 : 0);
                sb.Append(s.id).Append(',').Append((int)s.kind).Append(',').Append(F2(s.pos.x)).Append(',').Append(F2(s.pos.y)).Append(',')
                  .Append(F2(Mathf.Atan2(s.dir.y, s.dir.x))).Append(',').Append((int)s.state).Append(',').Append(F2(s.progress)).Append(',')
                  .Append(F2(lockFrac)).Append(',').Append(flags).Append(',').Append(F2(s.sailor.x)).Append(',').Append(F2(s.sailor.y)).Append(',').Append(s.harbour);
            }
            sb.Append('|');
            for (int i = 0; i < coopPops.Count; i++) { if (i > 0) sb.Append('~'); sb.Append(coopPops[i]); }
            coopPops.Clear();
            return sb.ToString();
        }

        void ApplySnapshot(string text)
        {
            var p = text.Split('|');
            if (p.Length < 10) return;
            strikes = int.Parse(p[1]); saved = int.Parse(p[2]); earned = int.Parse(p[3]);
            pYaw = PF(p[4]); pPitch = PF(p[5]); pHalf = PF(p[6]); pPower = PF(p[7]);
            var seen = new HashSet<int>();
            if (p[8].Length > 0)
                foreach (var e in p[8].Split(';'))
                {
                    var f = e.Split(',');
                    if (f.Length < 12) continue;
                    int id = int.Parse(f[0]);
                    var kind = (ShipKind)int.Parse(f[1]);
                    var pos = new Vector2(PF(f[2]), PF(f[3]));
                    float ang = PF(f[4]);
                    var st = (ShipState)int.Parse(f[5]);
                    int flags = int.Parse(f[8]);
                    seen.Add(id);
                    if (!remote.TryGetValue(id, out var s))
                    {
                        s = new Ship(kind, pos, int.Parse(f[11]), shipRoot, mpb);
                        if ((flags & 8) != 0) s.MakeBoss();
                        s.pos = pos;
                        remote[id] = s;
                        if (s.Friendly) Sfx.I.Play("bell", 0.28f, 0.7f, Pan(pos));
                    }
                    if (s.state != st)
                    {
                        if (st == ShipState.Wrecked && s.kind != ShipKind.Ghost) { SpawnWreckage(s); Sfx.I.Play("crash", 0.9f, 1f, Pan(s.pos)); }
                        if (st == ShipState.Locked) Sfx.I.Play("chime", 0.5f, 1f, Pan(s.pos));
                        if (st == ShipState.Arrived && s.Friendly) Sfx.I.Play("bell", 0.5f, 1f, Pan(s.pos));
                        s.state = st; s.stateT = 0f;
                    }
                    remoteTarget[id] = pos;
                    s.dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    s.progress = PF(f[6]);
                    s.lockLeft = PF(f[7]) * s.spec.hold * s.holdMul;
                    s.lit = (flags & 1) != 0;
                    s.curse = (flags & 16) != 0 ? 1f : 0f;
                    bool hasSailor = (flags & 2) != 0;
                    if (hasSailor && !s.hasSailor) s.GiveSailor(new Vector2(PF(f[9]), PF(f[10])), shipRoot);
                    s.picked = (flags & 4) != 0;
                    if (s.hasSailor && (!hasSailor || s.picked)) { s.hasSailor = hasSailor; }
                }
            var gone = new List<int>();
            foreach (var kv in remote) if (!seen.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var id in gone) { remote[id].Destroy(); remote.Remove(id); remoteTarget.Remove(id); }
            if (p.Length > 9 && p[9].Length > 0)
                foreach (var pop in p[9].Split('~'))
                {
                    var q = pop.Split('^');
                    if (q.Length < 4) continue;
                    ColorUtility.TryParseHtmlString("#" + q[3], out var c);
                    popups.Add(new Popup { text = q[0], pos = new Vector3(PF(q[1]), 2.5f, PF(q[2])), t = 0f, col = c });
                }
        }

        void UpdateRemoteShips(float dt)
        {
            foreach (var kv in remote)
            {
                var s = kv.Value;
                s.TickVisualOnly(dt);
                if (remoteTarget.TryGetValue(kv.Key, out var tp) && (s.state == ShipState.Sailing || s.state == ShipState.Locked || s.state == ShipState.Raiding))
                    s.pos = Vector2.Lerp(s.pos, tp, Mathf.Clamp01(dt * 8f));
            }
        }

        /// <summary>Host: does the partner's beam (from the second lighthouse) light this point?</summary>
        bool PartnerLights(Vector2 p, float rad)
        {
            if (!IsHost || pPower < 0.2f) return false;
            Vector2 rel = p - SecondLighthouse;
            float d = rel.magnitude, aim = Mathf.Clamp(EyeY / Mathf.Tan(Mathf.Max(2f, pPitch) * Mathf.Deg2Rad), 8f, 200f);
            if (d < 0.5f || d < aim * 0.5f - rad || d > aim * 1.4f + rad) return false;
            var dir = new Vector2(Mathf.Sin(pYaw * Mathf.Deg2Rad), Mathf.Cos(pYaw * Mathf.Deg2Rad));
            return Vector2.Angle(dir, rel) < pHalf + Mathf.Atan2(rad, d) * Mathf.Rad2Deg;
        }

        void UpdatePartnerBeam(float dt)
        {
            if (partnerBeamT == null)
            {
                partnerBeamT = new GameObject("PartnerBeam").transform;
                partnerBeamMesh = new Mesh { name = "pbeam" };
                partnerBeamMesh.MarkDynamic();
                partnerBeamMat = new Material(World.Glow) { color = new Color(0.75f, 0.9f, 1f, 1f) };
                World.MeshObj("PartnerCone", partnerBeamMesh, partnerBeamMat, partnerBeamT);
            }
            bool show = def != null && def.mode == Mode.Coop && (state == State.Playing || state == State.Paused);
            partnerBeamT.gameObject.SetActive(show);
            if (!show) return;
            Vector2 o = IsGuest ? Vector2.zero : SecondLighthouse;
            float aim = Mathf.Clamp(EyeY / Mathf.Tan(Mathf.Max(2f, pPitch) * Mathf.Deg2Rad), 8f, 200f);
            if (Mathf.Abs(pHalf - pBuiltHalf) > 0.05f || Mathf.Abs(aim - pBuiltD) > aim * 0.04f)
            {
                pBuiltHalf = pHalf; pBuiltD = aim;
                FanMesh(partnerBeamMesh, pHalf, aim, LampY);
            }
            partnerBeamT.position = new Vector3(o.x, LampY, o.y);
            partnerBeamT.rotation = Quaternion.Euler(0f, pYaw, 0f);
            partnerBeamMat.color = new Color(0.75f, 0.9f, 1f, Mathf.Clamp01(pPower));
        }

        /// <summary>The same light-fan shape as the main beam, for the partner's lamp.</summary>
        static void FanMesh(Mesh m, float half, float D, float lampY)
        {
            const int seg = 12;
            float far = D * 1.4f;
            float[] lens = { D * 0.5f, D, far }, alpha = { 0.4f, 0.55f, 0.05f };
            var v = new List<Vector3> { Vector3.zero };
            var c = new List<Color> { new Color(1, 1, 1, 0.01f) };
            var t = new List<int>();
            for (int ring = 0; ring < 3; ring++)
            {
                float len = lens[ring], y = -lampY * 0.97f * len / far;
                for (int i = 0; i <= seg; i++)
                {
                    float u = i / (float)seg * 2f - 1f, a = u * half * Mathf.Deg2Rad;
                    v.Add(new Vector3(Mathf.Sin(a) * len, y, Mathf.Cos(a) * len));
                    c.Add(new Color(1, 1, 1, 0.33f * alpha[ring] * (1f - u * u)));
                }
            }
            for (int i = 0; i < seg; i++) { t.Add(0); t.Add(1 + i); t.Add(2 + i); }
            for (int ring = 0; ring < 2; ring++)
            {
                int ra = 1 + ring * (seg + 1), rb = ra + seg + 1;
                for (int i = 0; i < seg; i++) { t.Add(ra + i); t.Add(rb + i); t.Add(rb + i + 1); t.Add(ra + i); t.Add(rb + i + 1); t.Add(ra + i + 1); }
            }
            m.Clear(); m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
        }

        void CoopHostEnd(bool won)
        {
            if (IsHost && mq != null && mq.Connected) mq.Publish(TopicH, "end|" + (won ? 1 : 0) + "|" + saved + "|" + strikes + "|" + earned);
        }

        void CoopGuestEnd(bool won, int sv, int st, int ea)
        {
            saved = sv; strikes = st; earned = ea;
            lastStars = won ? (st == 0 ? 3 : st == 1 ? 2 : 1) : 0;
            lastReward = won ? ea : ea / 2;
            bonusCoins = 0; wearDone = 0; objectivesDone = 0;
            rankBefore = Ranks.Rank;
            xpGained = saved * 10 + (won ? 60 : 10);
            Ranks.XP += xpGained;
            Stats.Add("coop"); if (won) Stats.Add("nights");
            Stats.Flush();
            newMedals = Medal.CheckAll();
            Save.Coins += lastReward;
            Sfx.I.Play(won ? "dawn" : "fail", 0.8f);
            state = won ? State.Dawn : State.Failed;
            Sfx.I.storm = false;
            world.SetStorm(false);
        }

        void DrawCoop()
        {
            Dim(0.65f);
            float top = 40 + TopInset;
            Label(R(0, top, VW, 60), "TWO KEEPERS", sMid, Pal.H("FFE7A3"));
            Label(R(30, top + 62, VW - 60, 70), "Play a night together online. You each keep a lighthouse on opposite sides of the bay, and every boat counts for both of you.", new GUIStyle(sSmall) { fontSize = F(21) }, new Color(0.85f, 0.9f, 1f));
            float y = top + 160;
            string net = mq == null ? "" : mq.state == Mqtt.St.Connecting ? "Connecting to the server..." : mq.state == Mqtt.St.Failed ? "Can't reach the server" : "";
            if (coopRole == Role.None)
            {
                if (Btn(R(VW / 2 - 220, y, 440, 100), "HOST A ROOM")) CoopHost();
                y += 150;
                Label(R(30, y, VW - 60, 40), "or join a friend's room:", sText);
                y += 50;
                var tf = new GUIStyle(GUI.skin.textField) { fontSize = F(44), alignment = TextAnchor.MiddleCenter };
                joinCode = GUI.TextField(R(VW / 2 - 220, y, 220, 90), joinCode, 4, tf);
                if (Btn(R(VW / 2 + 20, y, 200, 90), "JOIN")) CoopJoin(joinCode);
            }
            else
            {
                GUI.Box(R(30, y, VW - 60, 300), GUIContent.none, sPanel);
                Label(R(30, y + 20, VW - 60, 40), coopRole == Role.Host ? "ROOM CODE" : "ROOM", sText, Pal.H("FFD36B"));
                Label(R(30, y + 60, VW - 60, 110), coopCode, new GUIStyle(sHuge) { fontSize = F(96) });
                Label(R(30, y + 180, VW - 60, 90), net != "" ? net : coopStatus, sText, new Color(0.9f, 0.95f, 1f));
                y += 330;
                if (coopRole == Role.Host)
                {
                    bool ready = partnerName != "";
                    if (GUI.Button(R(VW / 2 - 220, y, 440, 110), ready ? "START" : "WAITING...", ready ? sBtn : sBtnOff) && ready) { Sfx.I.Play("ui", 0.5f); CoopStart(); }
                    y += 130;
                }
                if (Btn(R(VW / 2 - 160, y, 320, 84), "LEAVE ROOM", sBtnSmall)) CoopLeave();
            }
            if (coopStatus != "" && coopRole == Role.None) Label(R(30, VH - 220 - BottomInset, VW - 60, 40), coopStatus, sSmall, Pal.H("FFB060"));
            if (Btn(R(VW / 2 - 160, VH - 120 - BottomInset, 320, 86), "BACK", sBtnSmall)) { CoopLeave(); state = State.Title; }
        }

        // ---------------- quick tips ----------------

        string tipText; float tipT;
        readonly Queue<string> tipQueue = new Queue<string>();

        void Tip(string id, string text)
        {
            if (PlayerPrefs.GetInt("tip_" + id, 0) == 1) return;
            PlayerPrefs.SetInt("tip_" + id, 1);
            tipQueue.Enqueue(text);
        }

        void TipForShip(ShipKind k)
        {
            switch (k)
            {
                case ShipKind.Freighter: Tip("freighter", "FREIGHTER: slow and heavy, it needs the light longer to lock on."); break;
                case ShipKind.Pirate: Tip("pirate", "PIRATE (black sails): keep it OUT of the light. If its ring fills red it heads for the harbour."); break;
                case ShipKind.Rescue: Tip("rescue", "LIFEBOAT: light it to the sailor in the water, then home. The sailor can't wait long."); break;
                case ShipKind.Leaky: Tip("leaky", "LEAKING BOAT: its lock runs out very fast. Keep coming back to it."); break;
                case ShipKind.Liner: Tip("liner", "LINER: slow to lock. Losing one counts as two wrecks."); break;
                case ShipKind.Ghost: Tip("ghost", "GHOST SHIP: it hunts the nearest boat. Hold the beam on it to banish it."); break;
            }
        }

        void UpdateTips(float dt)
        {
            if (tipT > 0f) { tipT -= dt; return; }
            if (tipQueue.Count > 0) { tipText = tipQueue.Dequeue(); tipT = 6f; Sfx.I.Play("ui", 0.4f, 1.3f); }
            else tipText = null;
        }

        void CheckTips()
        {
            if (def == null || def.mode == Mode.Tutorial) return;
            if (world.fogs.Count > 0) Tip("fog", "FOG: boats inside fog banks are hidden until your beam finds them.");
            if (def.icebergs > 0) Tip("ice", "ICEBERGS drift across the bay. The safe water keeps moving.");
            if (def.clockwork && energy < 0.5f) Tip("crank", "The clockwork runs down: tap CRANK to keep the lens turning.");
            if (ChoreNeeded != null) Tip("chore", "LAMP CHORE: use the button in the middle to keep the lamp bright.");
            if (floaters.Count > 0) Tip("float", "Something floats on the water: light it to collect it (bottles hold letters, crates hold coins).");
            if (krakens.Count > 0) Tip("kraken", "KRAKEN! Tentacles hold a boat. Keep your beam on them until the purple ring fills, or the boat is dragged under.");
            if (StormNow) Tip("storm", "STORM: the lamp flickers and the clockwork runs down faster.");
        }

        void DrawTip()
        {
            if (tipText == null) return;
            float a = Mathf.Clamp01(tipT);
            var r = R(30, VH * 0.56f, VW - 60, 96);
            GUI.color = new Color(1, 1, 1, a);
            GUI.Box(r, GUIContent.none, sPanel);
            Label(R(46, VH * 0.56f + 6, VW - 92, 84), tipText, new GUIStyle(sText) { fontSize = F(21) }, new Color(1f, 0.92f, 0.7f, a));
            GUI.color = Color.white;
        }

        // ---------------- night map ----------------

        class Track { public ShipKind kind; public List<Vector2> pts = new List<Vector2>(); public int outcome; }
        readonly Dictionary<Ship, Track> tracks = new Dictionary<Ship, Track>();
        float trackT;
        Texture2D mapTex;
        bool showMap;

        void ResetTracks() { tracks.Clear(); trackT = 0f; showMap = false; }

        void UpdateTracks(float dt)
        {
            trackT -= dt;
            bool sample = trackT <= 0f;
            if (sample) trackT = 1.2f;
            foreach (var s in ships)
            {
                if (s.boss) continue;
                if (!tracks.TryGetValue(s, out var tr)) { tr = new Track { kind = s.kind }; tracks[s] = tr; tr.pts.Add(s.pos); }
                if (sample && s.Active) tr.pts.Add(s.pos);
            }
        }

        void TrackOutcome(Ship s, int ev)
        {
            if (!tracks.TryGetValue(s, out var tr)) return;
            tr.pts.Add(s.pos);
            if (ev == 2) tr.outcome = s.kind == ShipKind.Pirate ? 4 : 2;  // wrecked (pirate sunk = good)
            else if (ev == 3) tr.outcome = s.kind == ShipKind.Pirate ? 5 : 1; // raid / saved
            else if (ev == 4) tr.outcome = 3;                                  // lost at sea
            else if (ev == 7) tr.outcome = 4;                                  // banished
        }

        void BuildMap()
        {
            const int N = 512;
            if (mapTex == null) mapTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            var bg = new Color32(10, 26, 48, 235);
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            float minX = World.MinX - 26f, maxX = World.MaxX + 26f, minZ = World.MinZ - 6f, maxZ = World.MaxZ + 30f;
            float scale = (N - 20) / Mathf.Max(maxX - minX, maxZ - minZ);
            Vector2Int P(Vector2 w) => new Vector2Int(10 + Mathf.RoundToInt((w.x - minX) * scale), 10 + Mathf.RoundToInt((w.y - minZ) * scale));
            void Dot(Vector2Int c, int r, Color32 col)
            {
                for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r) { int X = c.x + x, Y = c.y + y; if (X >= 0 && X < N && Y >= 0 && Y < N) px[Y * N + X] = col; }
            }
            void Line(Vector2 a, Vector2 b, Color32 col, int w)
            {
                var A = P(a); var B = P(b);
                int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(B.x - A.x), Mathf.Abs(B.y - A.y)));
                for (int i = 0; i <= steps; i++) Dot(Vector2Int.RoundToInt(Vector2.Lerp(A, B, i / (float)steps)), w, col);
            }
            foreach (var r in world.reefs)
            {
                if (r.whale) continue;
                var c = P(r.p);
                Dot(c, Mathf.Max(2, Mathf.RoundToInt(r.r * scale)), r.iceberg ? new Color32(200, 230, 245, 255) : r.island ? new Color32(90, 90, 100, 255) : new Color32(70, 76, 88, 255));
            }
            foreach (var h in World.Harbours) Dot(P(new Vector2(h.x, h.z)), 7, new Color32(80, 200, 110, 255));
            Dot(P(Vector2.zero), 6, new Color32(255, 215, 110, 255));
            if (def != null && def.mode == Mode.Coop) Dot(P(SecondLighthouse), 6, new Color32(190, 225, 255, 255));
            foreach (var tr in tracks.Values)
            {
                Color32 col;
                switch (tr.outcome)
                {
                    case 1: col = new Color32(110, 230, 140, 255); break;   // home safe
                    case 2: col = new Color32(255, 80, 70, 255); break;     // wrecked
                    case 4: col = tr.kind == ShipKind.Ghost ? new Color32(160, 255, 210, 255) : new Color32(150, 110, 90, 255); break;
                    case 5: col = new Color32(255, 60, 160, 255); break;    // raided the harbour
                    default: col = new Color32(150, 160, 180, 255); break;
                }
                for (int i = 1; i < tr.pts.Count; i++) Line(tr.pts[i - 1], tr.pts[i], col, 1);
                if (tr.pts.Count > 0 && tr.outcome == 2) { var e = P(tr.pts[tr.pts.Count - 1]); for (int k = -6; k <= 6; k++) { Dot(new Vector2Int(e.x + k, e.y + k), 1, col); Dot(new Vector2Int(e.x + k, e.y - k), 1, col); } }
            }
            mapTex.SetPixels32(px);
            mapTex.Apply();
        }

        void DrawMapOverlay()
        {
            if (!showMap || mapTex == null) return;
            Dim(0.75f);
            float s = Mathf.Min(VW - 40, VH - 300);
            var r = R(VW / 2 - s / 2, 90 + TopInset, s, s);
            GUI.DrawTexture(r, mapTex);
            Label(R(20, 100 + TopInset + s, VW - 40, 36), "green home  ·  red wrecked  ·  pink raided  ·  pale ghosts  ·  brown pirates sunk", new GUIStyle(sSmall) { fontSize = F(18) }, new Color(0.9f, 0.93f, 1f));
            if (Btn(R(VW / 2 - 140, VH - 140 - BottomInset, 280, 84), "CLOSE", sBtnSmall)) showMap = false;
        }
    }
}
