using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    [Serializable] public class LbEntry { public string n; public int d, ds, e, st, v, r, w, ws; }

    /// <summary>
    /// Online leaderboard on the Games Hub server (MQTT). Every keeper keeps one retained
    /// message (bg/lighthouse/lb/&lt;id&gt;) with today's Daily score, their Endless best and
    /// their campaign stars; everyone reads them all. Works offline: it just shows nothing.
    /// </summary>
    public partial class GameManager
    {
        const string NetHost = "boardgamesagk.duckdns.org";
        const int NetPort = 1884;
        const string Base = "bg/lighthouse/";

        Mqtt mq;
        bool subscribed, lbDirty;
        readonly Dictionary<string, LbEntry> lb = new Dictionary<string, LbEntry>();
        int ranksTab;
        static readonly string[] RankTabs = { "TODAY", "WEEK", "ENDLESS", "STARS" };
        string nameEdit;

        static string PlayerId
        {
            get
            {
                string id = PlayerPrefs.GetString("lb_id", "");
                if (id.Length < 8)
                {
                    const string a = "abcdefghjkmnpqrstuvwxyz23456789";
                    var sb = new System.Text.StringBuilder();
                    for (int i = 0; i < 10; i++) sb.Append(a[UnityEngine.Random.Range(0, a.Length)]);
                    id = sb.ToString();
                    PlayerPrefs.SetString("lb_id", id); PlayerPrefs.Save();
                }
                return id;
            }
        }

        void Connect()
        {
            mq?.Close();
            mq = new Mqtt();
            subscribed = false;
            mq.Connect(NetHost, NetPort, "lhk-" + PlayerId, null);
        }

        void EnsureNet()
        {
            if (mq == null || mq.state == Mqtt.St.Failed || mq.state == Mqtt.St.Idle) Connect();
        }

        void PublishLbSoon()
        {
            lbDirty = true;
            EnsureNet();
        }

        void NetPump()
        {
            if (mq == null) return;
            if (mq.Connected && !subscribed)
            {
                subscribed = true;
                mq.Subscribe(Base + "lb/+");
                lbDirty = true;
            }
            mq.Tick();
            if (lbDirty && mq.Connected && subscribed) PublishLb();
            int guard = 0;
            while (guard++ < 400 && mq.TryGet(out string topic, out string text))
            {
                try { if (!RouteCoop(topic, text) && !RouteSave(topic, text)) RouteLb(topic, text); } catch (Exception e) { Debug.LogWarning("[Lighthouse] net: " + e.Message); }
            }
        }

        void PublishLb()
        {
            int day = Levels.DayKey;
            int wk = Levels.WeekKey;
            var e = new LbEntry { n = Save.PlayerName, d = day, ds = Save.DailyBest(day), e = Save.EndlessBest, st = Save.TotalStars, v = 1, r = Ranks.Rank, w = wk, ws = Save.WeeklyBest(wk) };
            lbDirty = false;
            if (e.ds <= 0 && e.e <= 0 && e.st <= 0 && e.ws <= 0) return;
            mq.Publish(Base + "lb/" + PlayerId, JsonUtility.ToJson(e), true);
            lb[PlayerId] = e;
        }

        void RouteLb(string topic, string text)
        {
            if (!topic.StartsWith(Base + "lb/")) return;
            string id = topic.Substring((Base + "lb/").Length);
            if (string.IsNullOrEmpty(text)) { lb.Remove(id); return; }
            var e = JsonUtility.FromJson<LbEntry>(text);
            if (e != null && e.v == 1 && !string.IsNullOrEmpty(e.n)) lb[id] = e;
        }

        int LbScore(LbEntry e)
        {
            switch (ranksTab)
            {
                case 0: return e.d == Levels.DayKey ? e.ds : 0;
                case 1: return e.w == Levels.WeekKey ? e.ws : 0;
                case 2: return e.e;
                default: return e.st;
            }
        }

        void DrawRanks()
        {
            Dim(0.6f);
            float top0 = 40 + TopInset;
            float pw = Mathf.Min(680, VW - 30), px = (VW - pw) / 2;
            Label(R(0, top0, VW, 60), "KEEPERS", sMid, Pal.H("FFE7A3"));
            string status = mq == null ? "" : mq.state == Mqtt.St.Connecting ? "Connecting..." : mq.state == Mqtt.St.Failed ? "Can't reach the server" : lb.Count + " keepers";
            Label(R(0, top0 + 60, VW, 36), status, sSmall, Pal.H("FFD36B"));
            float tw = (pw - 30) / 4f;
            for (int t = 0; t < 4; t++)
                if (Btn(R(px + t * (tw + 10), top0 + 105, tw, 70), RankTabs[t], ranksTab == t ? sBtn : sBtnOffSmall)) ranksTab = t;

            var list = new List<KeyValuePair<string, LbEntry>>();
            foreach (var kv in lb) if (LbScore(kv.Value) > 0) list.Add(kv);
            list.Sort((a, b) => LbScore(b.Value).CompareTo(LbScore(a.Value)));
            string me = PlayerId;

            float top = top0 + 195, rowH = 68;
            int rows = 10;
            GUI.Box(R(px, top, pw, rows * rowH + 24), GUIContent.none, sPanel);
            var nm = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(27), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var sc = new GUIStyle(nm) { alignment = TextAnchor.MiddleRight };
            for (int i = 0; i < Mathf.Min(rows, list.Count); i++)
            {
                bool mine = list[i].Key == me;
                float y = top + 12 + i * rowH;
                if (mine) { GUI.color = new Color(1f, 0.85f, 0.4f, 0.25f); GUI.DrawTexture(R(px + 10, y, pw - 20, rowH - 4), tWhite); GUI.color = Color.white; }
                Color c = i == 0 ? Pal.H("FFD36B") : i == 1 ? Pal.H("D6DEE6") : i == 2 ? Pal.H("E0A070") : Color.white;
                Label(R(px + 24, y, 70, rowH), (i + 1) + ".", nm, c);
                var le = list[i].Value;
                string rt = le.r > 0 ? Ranks.Names[Mathf.Clamp(le.r, 1, Ranks.Names.Length) - 1] : "";
                Label(R(px + 90, y + 2, pw - 290, rowH * 0.6f), le.n + (mine ? " (you)" : ""), nm);
                if (rt != "") Label(R(px + 90, y + rowH * 0.52f, pw - 290, rowH * 0.42f), "Rank " + le.r + "  " + rt, new GUIStyle(nm) { fontSize = F(16), fontStyle = FontStyle.Normal }, new Color(0.8f, 0.86f, 0.95f));
                Label(R(px + pw - 200, y, 176, rowH), LbScore(list[i].Value).ToString("N0"), sc, c);
            }
            if (list.Count == 0)
                Label(R(px + 20, top + 20, pw - 40, rows * rowH - 20), mq != null && mq.Connected ? "No scores yet.\nBe the first keeper on the board!" : "", new GUIStyle(sText) { fontSize = F(26) });
            int myRank = list.FindIndex(k => k.Key == me);
            string mine2 = ranksTab == 0 ? "Today's best: " + Save.DailyBest(Levels.DayKey).ToString("N0") + "   Streak: " + Save.DailyStreak
                : ranksTab == 1 ? "This week's best: " + Save.WeeklyBest(Levels.WeekKey).ToString("N0") + "   " + Levels.DaysLeftInWeek + " days left"
                : ranksTab == 2 ? "Your endless best: " + Save.EndlessBest + " ships" : "Your stars: " + Save.TotalStars;
            if (myRank >= rows) mine2 = "You: #" + (myRank + 1) + "   " + mine2;
            Label(R(0, top + rows * rowH + 34, VW, 44), mine2, sSmall, Pal.H("FFE7A3"));
            if (mq != null && mq.state == Mqtt.St.Failed && Btn(R(VW / 2 - 160, VH - 250 - BottomInset, 320, 90), "TRY AGAIN", sBtnSmall)) Connect();
            if (Btn(R(VW / 2 - 160, VH - 130 - BottomInset, 320, 90), "BACK", sBtnSmall)) state = State.Title;
        }

        void DrawNameField(float y)
        {
            if (nameEdit == null) nameEdit = Save.PlayerName;
            Label(R(40, y, 180, 70), "Name", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft });
            var tf = new GUIStyle(GUI.skin.textField) { fontSize = F(32), alignment = TextAnchor.MiddleLeft, padding = new RectOffset(F(14), F(14), 0, 0) };
            string ne = GUI.TextField(R(190, y + 4, VW - 230, 66), nameEdit, 16, tf);
            if (ne != nameEdit)
            {
                nameEdit = ne;
                if (ne.Trim().Length > 0) { Save.PlayerName = ne.Trim(); lbDirty = true; }
            }
        }

        void OnApplicationQuit() => mq?.Close();
    }
}
