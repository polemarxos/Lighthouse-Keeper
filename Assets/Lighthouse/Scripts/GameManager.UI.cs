using UnityEngine;

namespace Lighthouse
{
    /// <summary>Every screen and the in-game HUD (IMGUI, scaled from a 720x1280 layout).</summary>
    public partial class GameManager
    {
        float ui = 1f, stylesFor = -1f;
        GUIStyle sText, sSmall, sMid, sBig, sHuge, sBtn, sBtnSmall, sBtnOff, sBtnOffSmall, sPanel, sLeft;
        Texture2D tWhite, tPanel, tBtn, tBtnHover, tBtnDown, tBtnOff, tStar, tStarEmpty, tRound;

        float VW => Screen.width / ui;
        float VH => Screen.height / ui;
        float TopInset => (Screen.height - Screen.safeArea.yMax) / ui;
        float BottomInset => Screen.safeArea.yMin / ui;
        Rect R(float x, float y, float w, float h) => new Rect(x * ui, y * ui, w * ui, h * ui);
        int F(float px) => Mathf.Max(8, Mathf.RoundToInt(px * ui));

        Rect PauseRect() => R(VW - 112, 22 + TopInset, 90, 90);
        Rect CrankRect() => R(VW - 210, VH - 230 - BottomInset, 180, 180);
        Rect LensRect() => R(28, VH - 170 - BottomInset, 210, 110);
        Rect HornRect() => R(VW / 2 - 110, VH - 170 - BottomInset, 200, 110);

        static Texture2D Rounded(Color c, int size = 48, int rad = 18)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(rad - x - 0.5f, x + 0.5f - (size - rad)));
                    float dy = Mathf.Max(0, Mathf.Max(rad - y - 0.5f, y + 0.5f - (size - rad)));
                    float a = Mathf.Clamp01(rad - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    float shade = y < 6 ? 0.8f : 1f;
                    px[y * size + x] = new Color(c.r * shade, c.g * shade, c.b * shade, c.a * a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static Texture2D StarTex(Color c)
        {
            const int S = 64;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[S * S];
            var poly = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 30f : 12.5f;
                poly[i] = new Vector2(32f + Mathf.Cos(a) * r, 31f + Mathf.Sin(a) * r);
            }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                            if (Inside(poly, new Vector2(x + (sx + 0.5f) / 3f, y + (sy + 0.5f) / 3f))) hits++;
                    px[y * S + x] = new Color(c.r, c.g, c.b, c.a * hits / 9f);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }

        void BuildStyles()
        {
            ui = Mathf.Min(Screen.width / 720f, Screen.height / 1280f);
            if (Mathf.Approximately(stylesFor, ui) && sText != null) return;
            stylesFor = ui;
            if (tWhite == null)
            {
                tWhite = new Texture2D(1, 1); tWhite.SetPixel(0, 0, Color.white); tWhite.Apply();
                tPanel = Rounded(new Color(0.06f, 0.1f, 0.18f, 0.88f));
                tBtn = Rounded(Pal.H("D9962E"));
                tBtnHover = Rounded(Pal.H("E8A53A"));
                tBtnDown = Rounded(Pal.H("B37521"));
                tBtnOff = Rounded(new Color(0.3f, 0.34f, 0.4f, 1f));
                tRound = Rounded(Color.white, 64, 32);
                tStar = StarTex(Pal.H("FFD36B"));
                tStarEmpty = StarTex(new Color(1f, 1f, 1f, 0.22f));
            }
            var border = new RectOffset(18, 18, 18, 18);
            sText = new GUIStyle(GUI.skin.label) { fontSize = F(30), wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter };
            sText.normal.textColor = Color.white;
            sSmall = new GUIStyle(sText) { fontSize = F(24) };
            sLeft = new GUIStyle(sText) { alignment = TextAnchor.UpperLeft, fontSize = F(27) };
            sMid = new GUIStyle(sText) { fontSize = F(44), fontStyle = FontStyle.Bold };
            sBig = new GUIStyle(sText) { fontSize = F(72), fontStyle = FontStyle.Bold };
            sHuge = new GUIStyle(sText) { fontSize = F(112), fontStyle = FontStyle.Bold };
            sPanel = new GUIStyle { border = border };
            sPanel.normal.background = tPanel;
            sBtn = new GUIStyle(GUI.skin.button) { fontSize = F(34), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, border = border, wordWrap = true };
            sBtn.normal.background = tBtn; sBtn.hover.background = tBtnHover; sBtn.active.background = tBtnDown; sBtn.focused.background = tBtn;
            sBtn.normal.textColor = sBtn.hover.textColor = sBtn.active.textColor = sBtn.focused.textColor = Color.white;
            sBtnOff = new GUIStyle(sBtn);
            sBtnOff.normal.background = sBtnOff.hover.background = sBtnOff.active.background = sBtnOff.focused.background = tBtnOff;
            sBtnSmall = new GUIStyle(sBtn) { fontSize = F(26) };
            sBtnOffSmall = new GUIStyle(sBtnOff) { fontSize = F(26) };
        }

        void Label(Rect r, string s, GUIStyle st, Color? col = null)
        {
            var c = st.normal.textColor;
            string plain = System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");
            st.normal.textColor = new Color(0, 0, 0, 0.6f);
            float o = Mathf.Max(1f, 2f * ui);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), plain, st);
            st.normal.textColor = col ?? Color.white;
            GUI.Label(r, s, st);
            st.normal.textColor = c;
        }

        bool Btn(Rect r, string s, GUIStyle st = null)
        {
            if (GUI.Button(r, s, st ?? sBtn)) { Sfx.I.Play("ui", 0.5f); return true; }
            return false;
        }

        void Stars(float cx, float y, float size, int n)
        {
            for (int i = 0; i < 3; i++)
                GUI.DrawTexture(R(cx - size * 1.5f + i * size, y, size * 0.95f, size * 0.95f), i < n ? tStar : tStarEmpty);
        }

        void Dim(float a)
        {
            GUI.color = new Color(0.02f, 0.03f, 0.07f, a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tWhite);
            GUI.color = Color.white;
        }

        string NightTitle => def.mode == Mode.Endless ? "Endless Night  ·  " + def.Region.name
            : def.mode == Mode.Daily ? "Daily Night  ·  " + def.Region.name
            : "Night " + (night + 1) + "  " + def.name;

        void OnGUI()
        {
            BuildStyles();
            switch (state)
            {
                case State.Title: DrawTitle(); break;
                case State.Nights: DrawNights(); break;
                case State.Shop: DrawShop(); break;
                case State.Settings: DrawSettings(); break;
                case State.Logbook: DrawLogbook(); break;
                case State.Ranks: DrawRanks(); break;
                case State.Intro: DrawIntro(); break;
                case State.Playing: DrawHud(); break;
                case State.Paused: DrawHud(); DrawPause(); break;
                case State.Dawn: DrawEnd(true); break;
                case State.Failed: DrawEnd(false); break;
                case State.Ending: DrawEnding(); break;
            }
        }

        void CoinsLine(float y)
        {
            Label(R(0, y, VW, 40), "Coins " + Save.Coins.ToString("N0") + "     Stars " + Save.TotalStars + " / " + Levels.Nights.Length * 3 + "     Oil " + Save.Oil, sSmall, Pal.H("FFD36B"));
        }

        void DrawTitle()
        {
            Dim(0.25f);
            float y = 40 + TopInset;
            Label(R(0, y, VW, 90), "LIGHTHOUSE", sBig, Pal.H("FFE7A3"));
            Label(R(0, y + 75, VW, 120), "KEEPER", sHuge, Color.white);
            Label(R(0, y + 195, VW, 44), GameInfo.Tagline, sSmall, new Color(0.8f, 0.87f, 1f));

            float by = y + 270, bw = 460, bx = VW / 2 - bw / 2, bh = 86, gap = 100;
            if (Btn(R(bx, by, bw, bh + 10), "PLAY")) { nightsTab = Mathf.Clamp(Levels.RegionOf(FirstUnfinished()), 0, 3); state = State.Nights; }
            by += gap + 10;
            bool extras = Levels.ExtrasUnlocked;
            if (GUI.Button(R(bx, by, bw, bh), extras ? "ENDLESS NIGHT" : "ENDLESS  (finish region 1)", extras ? sBtnSmall : sBtnOffSmall) && extras)
            { Sfx.I.Play("ui", 0.5f); Load(Levels.Endless(Random.Range(1, 999999))); }
            by += gap;
            string daily = Save.DailyBest(Levels.DayKey) > 0 ? "DAILY NIGHT  ·  best " + Save.DailyBest(Levels.DayKey).ToString("N0") : "DAILY NIGHT";
            if (GUI.Button(R(bx, by, bw, bh), extras ? daily : "DAILY  (finish region 1)", extras ? sBtnSmall : sBtnOffSmall) && extras)
            { Sfx.I.Play("ui", 0.5f); Load(Levels.Daily()); }
            by += gap;
            if (Btn(R(bx, by, bw, bh), "LIGHTHOUSE", sBtnSmall)) { shopTab = 0; state = State.Shop; }
            by += gap;
            float hw = (bw - 16) / 2;
            if (Btn(R(bx, by, hw, bh), "LOGBOOK", sBtnSmall)) { logPage = Mathf.Max(0, UnlockedPages - 1); state = State.Logbook; }
            if (Btn(R(bx + hw + 16, by, hw, bh), "KEEPERS", sBtnSmall)) { EnsureNet(); state = State.Ranks; }
            by += gap;
            if (Btn(R(bx, by, bw, bh), "SETTINGS", sBtnSmall)) state = State.Settings;
            if (Save.LampCond < 50)
                Label(R(0, VH - 120 - BottomInset, VW, 40), "The lamp needs repairs (" + Save.LampCond + "%)", sSmall, Pal.H("FFB060"));
            else if (Save.Oil == 0)
                Label(R(0, VH - 120 - BottomInset, VW, 40), "Out of lamp oil: buy some in the Lighthouse", sSmall, Pal.H("FFB060"));
            CoinsLine(VH - 74 - BottomInset);
        }

        int nightsTab, shopTab, logPage;

        void DrawNights()
        {
            Dim(0.55f);
            float top = 30 + TopInset;
            var reg = Levels.Regions[nightsTab];
            bool regOpen = Levels.RegionUnlocked(nightsTab);
            // region tabs
            float tw = (VW - 60 - 30) / 4f;
            for (int r = 0; r < 4; r++)
            {
                bool open = Levels.RegionUnlocked(r);
                if (GUI.Button(R(30 + r * (tw + 10), top, tw, 70), (r + 1).ToString(), r == nightsTab ? sBtn : sBtnOffSmall)) { nightsTab = r; Sfx.I.Play("ui", 0.4f); }
                if (!open) Label(R(30 + r * (tw + 10), top + 44, tw, 30), "locked", new GUIStyle(sText) { fontSize = F(16) }, new Color(1, 1, 1, 0.5f));
            }
            Label(R(0, top + 80, VW, 56), reg.name.ToUpper(), sMid, Pal.H("FFE7A3"));
            Label(R(30, top + 132, VW - 60, 36), regOpen ? reg.blurb : "Finish " + Levels.Regions[nightsTab - 1].name + " to sail here.", sSmall, new Color(0.85f, 0.9f, 1f));
            float cw = (VW - 90) / 2f, ch = 130f, y0 = top + 180;
            for (int k = 0; k < Levels.PerRegion; k++)
            {
                int i = nightsTab * Levels.PerRegion + k;
                int col = k % 2, row = k / 2;
                float x = 30 + col * (cw + 30), yy = y0 + row * (ch + 14);
                var r = R(x, yy, cw, ch);
                bool open = Save.Unlocked(i);
                GUI.Box(r, GUIContent.none, sPanel);
                if (open && GUI.Button(r, GUIContent.none, GUIStyle.none)) { Sfx.I.Play("ui", 0.5f); LoadNight(i); }
                Label(R(x, yy + 8, cw, 36), "Night " + (i + 1), new GUIStyle(sSmall) { fontSize = F(22) }, open ? Pal.H("FFD36B") : new Color(1, 1, 1, 0.35f));
                Label(R(x + 8, yy + 40, cw - 16, 44), open ? Levels.Nights[i].name : "Locked", new GUIStyle(sText) { fontSize = F(25), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip }, open ? Color.white : new Color(1, 1, 1, 0.35f));
                if (open) Stars(x + cw / 2f, yy + 84, 36, Mathf.Max(0, Save.Stars(i)));
            }
            if (Btn(R(VW / 2 - 160, VH - 110 - BottomInset, 320, 86), "BACK", sBtnSmall)) state = State.Title;
        }

        int RepairCost => Mathf.CeilToInt((100 - Save.LampCond) * 1.2f * (1f - 0.15f * Save.Level(Upgrade.Workshop)));
        const int OilPrice = 20;

        void DrawShop()
        {
            Dim(0.6f);
            float top = 30 + TopInset;
            Label(R(0, top, VW, 60), "THE LIGHTHOUSE", sMid, Pal.H("FFE7A3"));
            CoinsLine(top + 58);
            float tw = (VW - 70) / 2f;
            if (GUI.Button(R(30, top + 104, tw, 70), "SUPPLIES", shopTab == 0 ? sBtn : sBtnOffSmall)) { shopTab = 0; Sfx.I.Play("ui", 0.4f); }
            if (GUI.Button(R(40 + tw, top + 104, tw, 70), "ROOMS", shopTab == 1 ? sBtn : sBtnOffSmall)) { shopTab = 1; Sfx.I.Play("ui", 0.4f); }
            float y = top + 194;
            var name = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(29), fontStyle = FontStyle.Bold };
            var desc = new GUIStyle(sText) { alignment = TextAnchor.UpperLeft, fontSize = F(21) };
            if (shopTab == 0)
            {
                // lamp condition
                GUI.Box(R(24, y, VW - 48, 220), GUIContent.none, sPanel);
                Label(R(48, y + 14, VW - 96, 44), "Lamp condition  " + Save.LampCond + "%", name);
                Label(R(48, y + 58, VW - 96, 60), "The lamp wears down every night, faster in storms and with wrecks. Below 40% it sputters, and it always shines dimmer when worn.", desc, new Color(0.8f, 0.86f, 0.95f));
                var bar = R(48, y + 128, VW - 320, 30);
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(bar, tRound);
                GUI.color = Color.Lerp(Pal.H("FF5A4A"), Pal.H("8CFF9E"), Save.LampCond / 100f);
                GUI.DrawTexture(new Rect(bar.x + 3 * ui, bar.y + 3 * ui, (bar.width - 6 * ui) * Save.LampCond / 100f, bar.height - 6 * ui), tRound);
                GUI.color = Color.white;
                int cost = RepairCost;
                bool can = cost > 0 && Save.Coins >= cost;
                if (GUI.Button(R(VW - 250, y + 112, 210, 80), cost > 0 ? "REPAIR " + cost + "c" : "PERFECT", can ? sBtnSmall : sBtnOffSmall) && can)
                { Save.Coins -= cost; Save.LampCond = 100; Sfx.I.Play("crank", 1f, 0.7f); }
                y += 240;
                // oil
                GUI.Box(R(24, y, VW - 48, 200), GUIContent.none, sPanel);
                Label(R(48, y + 14, VW - 96, 44), "Lamp oil  " + Save.Oil + " / " + Save.OilMax + " barrels", name);
                Label(R(48, y + 58, VW - 300, 90), "One barrel burns each campaign or endless night. Without oil the lamp burns dim. The Daily Night brings its own.", desc, new Color(0.8f, 0.86f, 0.95f));
                for (int i = 0; i < Save.OilMax; i++)
                {
                    GUI.color = i < Save.Oil ? Pal.H("D9962E") : new Color(1, 1, 1, 0.15f);
                    GUI.DrawTexture(R(48 + i * 38, y + 154, 28, 30), tRound);
                }
                GUI.color = Color.white;
                bool canOil = Save.Oil < Save.OilMax && Save.Coins >= OilPrice;
                if (GUI.Button(R(VW - 250, y + 64, 210, 80), "BUY  " + OilPrice + "c", canOil ? sBtnSmall : sBtnOffSmall) && canOil)
                { Save.Coins -= OilPrice; Save.Oil += 1; Sfx.I.Play("coin", 0.7f); }
            }
            else
            {
                foreach (var u in UpgradeInfo.All)
                {
                    int lvl = Save.Level(u.id);
                    GUI.Box(R(24, y, VW - 48, 118), GUIContent.none, sPanel);
                    Label(R(48, y + 6, VW - 300, 30), u.room.ToUpper(), new GUIStyle(desc) { fontSize = F(17) }, Pal.H("FFD36B"));
                    Label(R(48, y + 28, VW - 300, 40), u.name, name);
                    Label(R(48, y + 66, VW - 300, 30), u.desc, new GUIStyle(desc) { fontSize = F(19), wordWrap = false, clipping = TextClipping.Clip }, new Color(0.8f, 0.86f, 0.95f));
                    for (int p = 0; p < u.max; p++)
                    {
                        GUI.color = p < lvl ? Pal.H("FFD36B") : new Color(1, 1, 1, 0.2f);
                        GUI.DrawTexture(R(48 + p * 38, y + 96, 30, 14), tRound);
                    }
                    GUI.color = Color.white;
                    if (lvl >= u.max) Label(R(VW - 250, y + 20, 210, 70), "MAX", sMid, Pal.H("8CFF9E"));
                    else
                    {
                        int cost = u.Cost(lvl);
                        bool can = Save.Coins >= cost;
                        if (GUI.Button(R(VW - 250, y + 18, 210, 80), cost + " c", can ? sBtnSmall : sBtnOffSmall) && can)
                        {
                            Save.Coins -= cost;
                            Save.SetLevel(u.id, lvl + 1);
                            Sfx.I.Play("coin", 0.7f);
                        }
                    }
                    y += 128;
                }
            }
            if (Btn(R(VW / 2 - 160, VH - 104 - BottomInset, 320, 84), "BACK", sBtnSmall)) state = State.Title;
        }

        int UnlockedPages
        {
            get { int n = 0; for (int i = 0; i < Levels.Nights.Length; i++) if (Save.Unlocked(i)) n = i + 1; return n; }
        }

        void DrawLogbook()
        {
            Dim(0.65f);
            float top = 40 + TopInset;
            Label(R(0, top, VW, 60), "KEEPER'S LOGBOOK", sMid, Pal.H("FFE7A3"));
            int pages = UnlockedPages;
            logPage = Mathf.Clamp(logPage, 0, Mathf.Max(0, pages - 1));
            var nd = Levels.Nights[logPage];
            GUI.Box(R(30, top + 90, VW - 60, 720), GUIContent.none, sPanel);
            Label(R(60, top + 110, VW - 120, 36), Levels.Regions[nd.region].name + "  ·  Night " + (logPage + 1), new GUIStyle(sSmall) { alignment = TextAnchor.UpperLeft }, Pal.H("FFD36B"));
            Label(R(60, top + 150, VW - 120, 60), nd.name, new GUIStyle(sMid) { alignment = TextAnchor.UpperLeft, fontSize = F(40) });
            Label(R(60, top + 220, VW - 120, 420), nd.log, new GUIStyle(sLeft) { fontSize = F(28), fontStyle = FontStyle.Italic }, new Color(0.92f, 0.94f, 1f));
            if (Save.Stars(logPage) >= 0) Stars(VW / 2, top + 720, 56, Save.Stars(logPage));
            Label(R(0, top + 820, VW, 40), "Page " + (logPage + 1) + " of " + pages + (pages < Levels.Nights.Length ? "  (more pages as you play)" : ""), sSmall, new Color(1, 1, 1, 0.6f));
            float by = top + 870, bw = (VW - 100) / 2f;
            if (GUI.Button(R(40, by, bw, 90), "<  PREV", logPage > 0 ? sBtnSmall : sBtnOffSmall) && logPage > 0) { logPage--; Sfx.I.Play("ui", 0.4f); }
            if (GUI.Button(R(60 + bw, by, bw, 90), "NEXT  >", logPage < pages - 1 ? sBtnSmall : sBtnOffSmall) && logPage < pages - 1) { logPage++; Sfx.I.Play("ui", 0.4f); }
            if (Save.EndingSeen && Btn(R(VW / 2 - 200, by + 110, 400, 80), "READ THE ENDING", sBtnSmall)) state = State.Ending;
            if (Btn(R(VW / 2 - 160, VH - 104 - BottomInset, 320, 84), "BACK", sBtnSmall)) state = State.Title;
        }

        void DrawSettings()
        {
            Dim(0.6f);
            float top = 50 + TopInset;
            Label(R(0, top, VW, 60), "SETTINGS", sMid, Pal.H("FFE7A3"));
            float y = top + 100;
            DrawNameField(y);
            y += 100;
            if (Btn(R(VW / 2 - 220, y, 440, 90), "Sound: " + (Save.Sound ? "ON" : "OFF"), sBtnSmall)) { Save.Sound = !Save.Sound; Sfx.I.ApplySettings(); }
            if (Btn(R(VW / 2 - 220, y + 106, 440, 90), "Vibration: " + (Save.Vibrate ? "ON" : "OFF"), sBtnSmall)) Save.Vibrate = !Save.Vibrate;
            Label(R(40, y + 220, VW - 80, 520),
                "<b>How to play</b>\nYou stand in the lamp room. Drag to look around: the beam shines where you look. Hold it on a boat until its ring fills and it locks on. The ring empties in the dark, so light it again before it runs out.\n" +
                "Boats in the dark drift onto the rocks. Listen for bells (new boats) and horns (danger). 3 wrecks lose the night; a liner counts as 2.\n" +
                "Pirates: keep them OUT of the light. Lifeboats: light them to the sailor, then home. Leaking boats lose their way fast. Ghost ships: hold the beam on them to banish them before they reach a boat. Whales wreck anything when they surface.",
                new GUIStyle(sText) { fontSize = F(22), alignment = TextAnchor.UpperLeft }, new Color(0.85f, 0.9f, 1f));
            Label(R(0, VH - 170 - BottomInset, VW, 36), "Version " + Application.version, sSmall, new Color(1, 1, 1, 0.5f));
            if (Btn(R(VW / 2 - 160, VH - 120 - BottomInset, 320, 86), "BACK", sBtnSmall)) state = State.Title;
        }

        void DrawIntro()
        {
            Dim(0.45f);
            float y = VH * 0.1f + TopInset;
            string head = def.mode == Mode.Campaign ? "NIGHT " + (night + 1) + "  ·  " + def.Region.name.ToUpper() : def.mode == Mode.Endless ? "ENDLESS NIGHT" : "DAILY NIGHT  ·  " + System.DateTime.Now.ToString("d MMM");
            Label(R(0, y, VW, 50), head, sText, Pal.H("FFD36B"));
            Label(R(20, y + 50, VW - 40, 90), def.mode == Mode.Campaign ? def.name : def.Region.name, sBig, Color.white);
            GUI.Box(R(40, y + 165, VW - 80, 320), GUIContent.none, sPanel);
            Label(R(70, y + 183, VW - 140, 40), def.mode == Mode.Campaign ? "Keeper's log" : "Tonight", new GUIStyle(sText) { fontSize = F(22), fontStyle = FontStyle.Italic, alignment = TextAnchor.UpperLeft }, Pal.H("FFD36B"));
            Label(R(70, y + 220, VW - 140, 260), def.log, new GUIStyle(sLeft) { fontSize = F(25) }, new Color(0.9f, 0.93f, 1f));

            if (def.mode != Mode.Endless)
            {
                var parts = new System.Collections.Generic.List<string>();
                void P(int n, string what) { if (n > 0) parts.Add(n + " " + what); }
                P(def.fishing, "fishing"); P(def.freighters, "freighters"); P(def.liners, def.liners == 1 ? "liner" : "liners");
                P(def.rescue, "lifeboats"); P(def.leaky, "leaking"); P(def.pirates, "pirates"); P(def.ghosts, "ghosts");
                Label(R(30, y + 500, VW - 60, 70), "Tonight: " + string.Join(", ", parts), sSmall, new Color(0.8f, 0.87f, 1f));
            }
            var haz = new System.Collections.Generic.List<string>();
            if (def.storm) haz.Add("storm"); if (def.fog > 0) haz.Add("fog"); if (def.icebergs > 0) haz.Add("icebergs");
            if (def.whales > 0) haz.Add("whales"); if (def.weather >= 2) haz.Add("rough weather"); else if (def.weather == 1) haz.Add("changing weather");
            if (haz.Count > 0) Label(R(30, y + 568, VW - 60, 40), "Watch for: " + string.Join(", ", haz), sSmall, Pal.H("FFB060"));
            if (def.mode == Mode.Campaign && Save.Stars(night) >= 0) Stars(VW / 2, y + 615, 46, Save.Stars(night));
            if (def.mode == Mode.Daily) Label(R(0, y + 615, VW, 40), "Today's best: " + Save.DailyBest(Levels.DayKey).ToString("N0") + "    Streak: " + Save.DailyStreak + " days", sSmall, Pal.H("FFE7A3"));
            if (def.mode == Mode.Endless) Label(R(0, y + 615, VW, 40), "Your best: " + Save.EndlessBest + " ships", sSmall, Pal.H("FFE7A3"));
            if (def.mode != Mode.Daily && Save.Oil == 0) Label(R(0, VH - 340 - BottomInset, VW, 40), "No oil left: the lamp will burn dim", sSmall, Pal.H("FF7A6A"));

            if (Btn(R(VW / 2 - 220, VH - 290 - BottomInset, 440, 120), "LIGHT THE LAMP")) BeginNight();
            if (Btn(R(VW / 2 - 160, VH - 150 - BottomInset, 320, 90), "BACK", sBtnSmall)) { var m = def.mode; GoMenu(); state = m == Mode.Campaign ? State.Nights : State.Title; }
        }

        void DrawHud()
        {
            float top = 20 + TopInset;
            GUI.Box(R(16, top, VW - 150, 104), GUIContent.none, sPanel);
            Label(R(36, top + 8, VW - 190, 40), NightTitle, new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(26), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip }, Pal.H("FFE7A3"));
            string line;
            if (def.mode == Mode.Endless)
                line = "Safe " + saved + "   " + Mathf.FloorToInt(playT / 60f) + ":" + Mathf.FloorToInt(playT % 60f).ToString("00") + "   Best " + Save.EndlessBest;
            else
            {
                int remaining = order.Count - spawned;
                foreach (var s in ships) if (s.Active && s.Friendly) remaining++;
                line = "Safe " + saved + "   Coming " + remaining + (def.mode == Mode.Daily ? "   Score " + Score : "   Coins +" + earned);
            }
            Label(R(36, top + 54, VW - 190, 40), line, new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(23), wordWrap = false });
            if (noOil || lampCondAtStart < 40)
                Label(R(36, top + 104, VW - 72, 34), noOil ? "No oil: the lamp burns dim" : "Worn lamp: it sputters (repair it in the Lighthouse)", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(20) }, Pal.H("FFB060"));
            if (bannerT > 0f)
                Label(R(0, VH * 0.2f, VW, 70), bannerText, sMid, new Color(1f, 0.85f, 0.55f, Mathf.Clamp01(bannerT)));
            // strikes: three red lamps
            for (int i = 0; i < 3; i++)
            {
                GUI.color = i < strikes ? Pal.H("FF4A3D") : new Color(1, 1, 1, 0.18f);
                GUI.DrawTexture(R(VW - 140 - (3 - i) * 40, top + 60, 30, 30), tRound);
            }
            GUI.color = Color.white;

            GUI.Box(PauseRect(), GUIContent.none, sPanel);
            Label(PauseRect(), "II", sMid);

            if (def.clockwork)
            {
                var cr = CrankRect();
                bool low = energy < 0.3f;
                GUI.color = low && Mathf.Repeat(Time.time, 0.6f) < 0.3f ? Pal.H("FF7043") : Color.white;
                GUI.Box(cr, GUIContent.none, sBtn);
                GUI.color = Color.white;
                Label(new Rect(cr.x, cr.y + 20 * ui, cr.width, 60 * ui), "CRANK", new GUIStyle(sText) { fontSize = F(30), fontStyle = FontStyle.Bold });
                // spinning handle
                var c = new Vector2(cr.center.x, cr.y + cr.height * 0.66f);
                var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(crankSpin + Time.time * 40f * energy, c);
                GUI.DrawTexture(new Rect(c.x - 40 * ui, c.y - 6 * ui, 80 * ui, 12 * ui), tWhite);
                GUI.DrawTexture(new Rect(c.x + 28 * ui, c.y - 12 * ui, 16 * ui, 24 * ui), tWhite);
                GUI.matrix = m;
                // spring gauge
                var g = R(VW - 210, VH - 270 - BottomInset, 180, 26);
                GUI.color = new Color(0, 0, 0, 0.55f);
                GUI.DrawTexture(g, tRound);
                GUI.color = Color.Lerp(Pal.H("FF5A4A"), Pal.H("FFD36B"), energy * 2f);
                GUI.DrawTexture(new Rect(g.x + 3 * ui, g.y + 3 * ui, (g.width - 6 * ui) * energy, g.height - 6 * ui), tRound);
                GUI.color = Color.white;
                if (energy <= 0f) Label(R(0, VH * 0.42f, VW, 60), "THE LIGHT IS OUT! CRANK!", sMid, Pal.H("FF7043"));
            }
            if (def.lens)
            {
                GUI.Box(LensRect(), GUIContent.none, sBtn);
                Label(LensRect(), narrow ? "NARROW\n<size=" + F(20) + ">fast lock</size>" : "WIDE\n<size=" + F(20) + ">big beam</size>", new GUIStyle(sText) { fontSize = F(30), fontStyle = FontStyle.Bold });
            }
            if (HornOwned)
            {
                var hr = HornRect();
                GUI.Box(hr, GUIContent.none, hornCD > 0f ? sBtnOff : sBtn);
                Label(hr, hornCD > 0f ? "HORN " + Mathf.CeilToInt(hornCD) : "FOGHORN", new GUIStyle(sText) { fontSize = F(28), fontStyle = FontStyle.Bold });
            }

            // popups
            var ps = new GUIStyle(sText) { fontSize = F(26), fontStyle = FontStyle.Bold, wordWrap = false };
            foreach (var p in popups)
            {
                var sp = cam.WorldToScreenPoint(p.pos);
                if (sp.z < 0) continue;
                float a = Mathf.Clamp01(1.6f - p.t);
                var col = p.col; col.a = a;
                var r = new Rect(sp.x - 300 * ui, Screen.height - sp.y - 20 * ui, 600 * ui, 40 * ui);
                r.x = Mathf.Clamp(r.x, -200 * ui, Screen.width - 400 * ui);
                Label(r, p.text, ps, col);
            }

            if (playT < 6f && night == 0 && def.mode == Mode.Campaign)
                Label(R(30, VH * 0.36f, VW - 60, 120), "Drag to look around: the beam shines where you look.\nHold it on a boat until the ring fills.", new GUIStyle(sText) { fontSize = F(28) }, new Color(1, 1, 1, Mathf.Clamp01(6f - playT)));
        }

        void DrawPause()
        {
            Dim(0.6f);
            Label(R(0, VH * 0.25f, VW, 90), "PAUSED", sBig);
            float y = VH * 0.42f;
            if (Btn(R(VW / 2 - 220, y, 440, 110), "RESUME")) state = State.Playing;
            if (Btn(R(VW / 2 - 220, y + 130, 440, 96), "RESTART")) Restart();
            if (Btn(R(VW / 2 - 220, y + 246, 440, 96), "MENU")) GoMenu();
        }

        void Restart()
        {
            if (def.mode == Mode.Campaign) LoadNight(night);
            else if (def.mode == Mode.Daily) Load(Levels.Daily());
            else Load(Levels.Endless(Random.Range(1, 999999)));
        }

        void DrawEnd(bool won)
        {
            Dim(0.45f);
            float y = VH * 0.12f + TopInset;
            string title = def.mode == Mode.Endless ? "THE LIGHT WENT OUT" : won ? "DAWN" : "THE LIGHT FAILED";
            Label(R(0, y, VW, 110), title, won ? sHuge : sBig, won ? Pal.H("FFD9A0") : Pal.H("FF7A6A"));
            Label(R(0, y + 120, VW, 50), NightTitle, sText, new Color(0.9f, 0.92f, 1f));
            float ty = y + 190;
            if (def.mode == Mode.Campaign && won) { Stars(VW / 2, ty, 90, lastStars); ty += 110; }
            if (def.mode != Mode.Campaign)
            {
                string big = def.mode == Mode.Endless ? lastScore + " ships" : lastScore.ToString("N0");
                Label(R(0, ty, VW, 90), big, sBig, Pal.H("FFE7A3"));
                if (lastBest) Label(R(0, ty + 80, VW, 44), "NEW BEST!", sText, Pal.H("8CFF9E"));
                if (def.mode == Mode.Endless) Label(R(0, ty + 120, VW, 40), "Survived " + Mathf.FloorToInt(playT / 60f) + ":" + Mathf.FloorToInt(playT % 60f).ToString("00") + "   Best " + Save.EndlessBest + " ships", sSmall);
                else Label(R(0, ty + 120, VW, 40), "Today's best " + Save.DailyBest(Levels.DayKey).ToString("N0") + "   Streak " + Save.DailyStreak + " days", sSmall);
                ty += 170;
            }
            Label(R(0, ty, VW, 44), "Ships brought home: " + saved, sText);
            ty += 44;
            if (rescued > 0) { Label(R(0, ty, VW, 44), "Sailors rescued: " + rescued, sText); ty += 44; }
            if (pirateSunk > 0) { Label(R(0, ty, VW, 44), "Pirate ships sunk: " + pirateSunk, sText); ty += 44; }
            if (ghostsBanished > 0) { Label(R(0, ty, VW, 44), "Ghosts banished: " + ghostsBanished, sText); ty += 44; }
            Label(R(0, ty, VW, 44), "Wrecks: " + Mathf.Min(strikes, 3) + " / 3", sText);
            ty += 56;
            Label(R(0, ty, VW, 56), "+" + lastReward + " coins" + (def.mode == Mode.Campaign && !won ? " (half pay)" : ""), sMid, Pal.H("FFD36B"));
            if (wearDone > 0) Label(R(0, ty + 56, VW, 36), "Lamp wear -" + wearDone + "%  (now " + Save.LampCond + "%)", sSmall, Pal.H("FFB060"));

            float by = VH - 390 - BottomInset;
            bool last = night >= Levels.Nights.Length - 1;
            if (def.mode == Mode.Campaign)
            {
                if (won && def.finale) { if (Btn(R(VW / 2 - 220, by, 440, 110), "THE MARY ROSE...")) { Save.EndingSeen = true; state = State.Ending; } }
                else if (won && !last) { if (Btn(R(VW / 2 - 220, by, 440, 110), "NEXT NIGHT")) LoadNight(night + 1); }
                else if (!won) { if (Btn(R(VW / 2 - 220, by, 440, 110), "TRY AGAIN")) LoadNight(night); }
            }
            else if (Btn(R(VW / 2 - 220, by, 440, 110), "PLAY AGAIN")) Restart();
            float hw = 212;
            if (Btn(R(VW / 2 - 220, by + 128, hw, 90), "LIGHTHOUSE", sBtnSmall)) { GoMenu(); shopTab = 0; state = State.Shop; }
            if (def.mode != Mode.Campaign) { if (Btn(R(VW / 2 + 8, by + 128, hw, 90), "KEEPERS", sBtnSmall)) { GoMenu(); EnsureNet(); state = State.Ranks; } }
            else if (Btn(R(VW / 2 + 8, by + 128, hw, 90), "MENU", sBtnSmall)) GoMenu();
            if (def.mode != Mode.Campaign && Btn(R(VW / 2 - 160, by + 236, 320, 80), "MENU", sBtnSmall)) GoMenu();
        }

        void DrawEnding()
        {
            Dim(0.55f);
            float y = 70 + TopInset;
            Label(R(0, y, VW, 90), "ALL FORTY HOME", sBig, Pal.H("FFD9A0"));
            GUI.Box(R(30, y + 120, VW - 60, 700), GUIContent.none, sPanel);
            Label(R(60, y + 150, VW - 120, 650), Levels.EndingText, new GUIStyle(sLeft) { fontSize = F(28), fontStyle = FontStyle.Italic }, new Color(0.95f, 0.95f, 1f));
            Label(R(30, y + 840, VW - 60, 80), "Endless Night and the Daily Night are waiting. How long can you keep the light?", sSmall, Pal.H("FFE7A3"));
            if (Btn(R(VW / 2 - 200, VH - 140 - BottomInset, 400, 100), "CONTINUE")) { Save.EndingSeen = true; GoMenu(); }
        }
    }
}
