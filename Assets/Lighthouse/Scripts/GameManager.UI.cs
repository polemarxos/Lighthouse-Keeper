using UnityEngine;

namespace Lighthouse
{
    /// <summary>Every screen and the in-game HUD (IMGUI, scaled from a 720x1280 layout).</summary>
    public partial class GameManager
    {
        float ui = 1f, stylesFor = -1f;
        GUIStyle sText, sSmall, sMid, sBig, sHuge, sBtn, sBtnSmall, sBtnOff, sBtnOffSmall, sPanel, sLeft;
        Texture2D tWhite, tPanel, tBtn, tBtnHover, tBtnDown, tBtnOff, tStar, tStarEmpty, tStarStorm, tRound, tBtnSel;
        GUIStyle sBtnSel;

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
        Rect FlareRect() => R(28, VH - 290 - BottomInset, 210, 100);
        Rect ChoreRect() => R(VW / 2 - 110, VH - 290 - BottomInset, 200, 100);
        Rect ZoomRect() => R(VW - 112, 124 + TopInset, 90, 90);
        Rect ShutterRect() => R(28, VH - 410 - BottomInset, 210, 100);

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
                tStarStorm = StarTex(Pal.H("FF8A3A"));
                tBtnSel = Rounded(Pal.H("3E7FBF"));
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
            sBtnSel = new GUIStyle(sBtnSmall);
            sBtnSel.normal.background = sBtnSel.hover.background = sBtnSel.focused.background = tBtnSel;
        }

        void Label(Rect r, string s, GUIStyle st, Color? col = null)
        {
            var c = st.normal.textColor;
            // shadow: same text (size and bold tags kept, colour tags removed) so it lines up exactly
            string shadow = System.Text.RegularExpressions.Regex.Replace(s, "</?color[^>]*>", "");
            st.normal.textColor = new Color(0, 0, 0, 0.6f);
            float o = Mathf.Max(1f, 2f * ui);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), shadow, st);
            st.normal.textColor = col ?? Color.white;
            GUI.Label(r, s, st);
            st.normal.textColor = c;
        }

        bool Btn(Rect r, string s, GUIStyle st = null)
        {
            if (GUI.Button(r, s, st ?? sBtn)) { Sfx.I.Play("ui", 0.5f); return true; }
            return false;
        }

        void Stars(float cx, float y, float size, int n, bool storm = false)
        {
            for (int i = 0; i < 3; i++)
                GUI.DrawTexture(R(cx - size * 1.5f + i * size, y, size * 0.95f, size * 0.95f), i < n ? (storm ? tStarStorm : tStar) : tStarEmpty);
        }

        void Dim(float a)
        {
            GUI.color = new Color(0.02f, 0.03f, 0.07f, a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tWhite);
            GUI.color = Color.white;
        }

        string NightTitle => def.mode == Mode.Endless ? "Endless Night  ·  " + def.Region.name
            : def.mode == Mode.Daily ? "Daily Night  ·  " + def.Region.name
            : def.mode == Mode.Weekly ? "Weekly Challenge  ·  " + def.Region.name
            : def.mode == Mode.Boss ? "Boss Night  ·  " + def.name
            : def.mode == Mode.Tutorial ? def.name
            : def.mode == Mode.Event ? def.name
            : def.mode == Mode.Coop ? "Two Keepers  ·  " + def.Region.name
            : (def.stormMode ? "STORM  " : "") + "Night " + (night + 1) + "  " + def.name;

        void OnGUI()
        {
            BuildStyles();
            switch (state)
            {
                case State.Title: DrawTitle(); break;
                case State.Nights: DrawNights(); break;
                case State.Bosses: DrawBosses(); break;
                case State.Shop: if (towerPreview) DrawTowerPreview(); else DrawShop(); break;
                case State.Settings: DrawSettings(); break;
                case State.Logbook: DrawCollection(); break;
                case State.Ranks: DrawRanks(); break;
                case State.Intro: DrawIntro(); break;
                case State.Playing: DrawGlass(); DrawHud(); DrawHudExtras(); DrawTutorial(); DrawTip(); break;
                case State.Paused: DrawGlass(); DrawHud(); DrawHudExtras(); DrawPause(); break;
                case State.Dawn: DrawEnd(true); DrawMapOverlay(); break;
                case State.Failed: DrawEnd(false); DrawMapOverlay(); break;
                case State.Events: DrawEvents(); break;
                case State.Coop: DrawCoop(); break;
                case State.Ending: DrawEnding(); break;
            }
        }

        void CoinsLine(float y)
        {
            Label(R(0, y, VW, 40), "Coins " + Save.Coins.ToString("N0") + "    Stars " + Save.TotalStars + "/" + Levels.Nights.Length * 3 + "    Medals " + Medal.Count + "    Oil " + Save.Oil, new GUIStyle(sSmall) { fontSize = F(22) }, Pal.H("FFD36B"));
        }

        void RankBar(float y)
        {
            Label(R(0, y, VW, 36), "Rank " + Ranks.Rank + "  ·  " + Ranks.Title, new GUIStyle(sSmall) { fontStyle = FontStyle.Bold }, Pal.H("FFE7A3"));
            var bar = R(VW / 2 - 160, y + 38, 320, 14);
            GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(bar, tRound);
            GUI.color = Pal.H("FFD36B");
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Ranks.Progress, bar.height), tRound);
            GUI.color = Color.white;
        }

        void DrawTitle()
        {
            Dim(0.25f);
            GUI.enabled = loginDay <= 0; // the daily reward panel sits on top
            float y = 30 + TopInset;
            Label(R(0, y, VW, 80), "LIGHTHOUSE", new GUIStyle(sBig) { fontSize = F(64) }, Pal.H("FFE7A3"));
            Label(R(0, y + 62, VW, 110), "KEEPER", new GUIStyle(sHuge) { fontSize = F(100) }, Color.white);
            RankBar(y + 172);

            float by = y + 236, bw = 460, bx = VW / 2 - bw / 2, bh = 80, gap = 92;
            if (Btn(R(bx, by, bw, bh + 8), "PLAY"))
            {
                if (!TutorialDone && Save.Stars(0) < 0) StartTutorial();
                else { nightsTab = Mathf.Clamp(Levels.RegionOf(FirstUnfinished()), 0, 3); state = State.Nights; }
            }
            by += gap + 8;
            bool extras = Levels.ExtrasUnlocked;
            if (GUI.Button(R(bx, by, bw, bh), extras ? "ENDLESS NIGHT" : "ENDLESS  (finish region 1)", extras ? sBtnSmall : sBtnOffSmall) && extras)
            { Sfx.I.Play("ui", 0.5f); Load(Levels.Endless(Random.Range(1, 999999))); }
            by += gap;
            float dw = (bw - 16) / 2;
            if (!extras) GUI.Button(R(bx, by, bw, bh), "DAILY & WEEKLY  (finish region 1)", sBtnOffSmall);
            else
            {
                if (Btn(R(bx, by, dw, bh), "DAILY", sBtnSmall)) { Sfx.I.Play("ui", 0.5f); Load(Levels.Daily()); }
                bool wkWon = Save.WeeklyWon(Levels.WeekKey);
                if (Btn(R(bx + dw + 16, by, dw, bh), wkWon ? "WEEKLY · WON" : "WEEKLY", wkWon ? sBtnSmall : sBtnSel)) { Sfx.I.Play("ui", 0.5f); Load(Levels.Weekly()); }
            }
            by += gap;
            bool bossOpen = Bosses.Unlocked(0);
            if (GUI.Button(R(bx, by, bw, bh), bossOpen ? "BOSS NIGHTS  " + Bosses.Beaten + "/4" : "BOSS NIGHTS  (finish region 1)", bossOpen ? sBtnSmall : sBtnOffSmall) && bossOpen)
            { Sfx.I.Play("ui", 0.5f); state = State.Bosses; }
            by += gap;
            if (Btn(R(bx, by, bw, bh), "LIGHTHOUSE", sBtnSmall)) { shopTab = 0; towerPreview = false; state = State.Shop; }
            by += gap;
            var ev = SeasonEvent.Current;
            float hw2 = (bw - 16) / 2;
            if (Btn(R(bx, by, hw2, bh), "CO-OP", sBtnSmall)) { coopStatus = ""; EnsureNet(); state = State.Coop; }
            if (ev != null) { if (Btn(R(bx + hw2 + 16, by, hw2, bh), ev.name.ToUpper(), sBtnSel)) state = State.Events; }
            else GUI.Button(R(bx + hw2 + 16, by, hw2, bh), "NO EVENT NOW", sBtnOffSmall);
            by += gap;
            float hw = (bw - 16) / 2;
            if (Btn(R(bx, by, hw, bh), "COLLECTION", sBtnSmall)) { colTab = 0; readKind = -1; colPage = Levels.RegionOf(Mathf.Max(0, UnlockedPages - 1)); state = State.Logbook; }
            if (Btn(R(bx + hw + 16, by, hw, bh), "KEEPERS", sBtnSmall)) { EnsureNet(); state = State.Ranks; }
            by += gap;
            if (Btn(R(bx, by, bw, bh), "SETTINGS", sBtnSmall)) state = State.Settings;
            if (Save.LampCond < 50) Label(R(0, VH - 116 - BottomInset, VW, 40), "The lamp needs repairs (" + Save.LampCond + "%)", sSmall, Pal.H("FFB060"));
            else if (Save.Oil == 0) Label(R(0, VH - 116 - BottomInset, VW, 40), "Out of lamp oil: buy some in the Lighthouse", sSmall, Pal.H("FFB060"));
            CoinsLine(VH - 70 - BottomInset);

            GUI.enabled = true;
            if (loginDay > 0)
            {
                Dim(0.6f);
                int d = (loginDay - 1) % 7 + 1;
                GUI.Box(R(40, VH * 0.3f, VW - 80, 420), GUIContent.none, sPanel);
                Label(R(40, VH * 0.3f + 24, VW - 80, 60), "DAILY REWARD", sMid, Pal.H("FFE7A3"));
                Label(R(40, VH * 0.3f + 90, VW - 80, 40), "Day " + d + " of 7" + (loginDay > 7 ? "   (streak " + loginDay + ")" : ""), sText);
                for (int i = 0; i < 7; i++)
                {
                    GUI.color = i < d ? Pal.H("FFD36B") : new Color(1, 1, 1, 0.18f);
                    GUI.DrawTexture(R(VW / 2 - 7 * 34 + i * 68 + 8, VH * 0.3f + 146, 52, 52), i == 6 ? tStar : tRound);
                }
                GUI.color = Color.white;
                Label(R(40, VH * 0.3f + 216, VW - 80, 56), "+" + loginCoins + " coins   +" + loginOil + " oil", sMid, Pal.H("FFD36B"));
                Label(R(40, VH * 0.3f + 270, VW - 80, 36), d == 7 ? "A full week! Big bonus today." : "Come back tomorrow for more. Day 7 is the big one.", sSmall, new Color(0.85f, 0.9f, 1f));
                if (Btn(R(VW / 2 - 150, VH * 0.3f + 320, 300, 80), "THANKS")) loginDay = 0;
            }
        }

        int nightsTab, shopTab, logPage, colTab, colPage;
        bool stormView;

        void DrawNights()
        {
            Dim(0.55f);
            float top = 30 + TopInset;
            var reg = Levels.Regions[nightsTab];
            bool regOpen = Levels.RegionUnlocked(nightsTab);
            float tw = (VW - 60 - 30) / 4f;
            for (int r = 0; r < 4; r++)
            {
                bool open = Levels.RegionUnlocked(r);
                if (GUI.Button(R(30 + r * (tw + 10), top, tw, 70), (r + 1).ToString(), r == nightsTab ? sBtn : sBtnOffSmall)) { nightsTab = r; Sfx.I.Play("ui", 0.4f); }
                if (!open) Label(R(30 + r * (tw + 10), top + 44, tw, 30), "locked", new GUIStyle(sText) { fontSize = F(16) }, new Color(1, 1, 1, 0.5f));
            }
            Label(R(0, top + 80, VW, 56), reg.name.ToUpper(), sMid, Pal.H("FFE7A3"));
            Label(R(30, top + 132, VW - 60, 36), regOpen ? reg.blurb : "Finish " + Levels.Regions[Mathf.Max(0, nightsTab - 1)].name + " to sail here.", sSmall, new Color(0.85f, 0.9f, 1f));
            bool stormOk = Levels.StormUnlocked(nightsTab);
            if (!stormOk) stormView = false;
            if (GUI.Button(R(VW / 2 - 200, top + 174, 400, 62), stormOk ? (stormView ? "STORM MODE: ON" : "STORM MODE: OFF") : "STORM MODE  (finish this coast)", stormView ? sBtnSel : sBtnOffSmall) && stormOk)
            { stormView = !stormView; Sfx.I.Play("ui", 0.4f); }
            float cw = (VW - 90) / 2f, ch = 128f, y0 = top + 250;
            for (int k = 0; k < Levels.PerRegion; k++)
            {
                int i = nightsTab * Levels.PerRegion + k;
                int col = k % 2, row = k / 2;
                float x = 30 + col * (cw + 30), yy = y0 + row * (ch + 12);
                var r = R(x, yy, cw, ch);
                bool open = stormView ? Save.Stars(i) >= 0 : Save.Unlocked(i);
                GUI.Box(r, GUIContent.none, sPanel);
                if (open && GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    Sfx.I.Play("ui", 0.5f);
                    if (stormView) { night = i; Load(Levels.StormVersion(i)); }
                    else LoadNight(i);
                }
                Label(R(x, yy + 8, cw, 36), (stormView ? "Storm " : "Night ") + (i + 1), new GUIStyle(sSmall) { fontSize = F(22) }, open ? (stormView ? Pal.H("FF9A5A") : Pal.H("FFD36B")) : new Color(1, 1, 1, 0.35f));
                Label(R(x + 8, yy + 40, cw - 16, 44), open ? Levels.Nights[i].name : "Locked", new GUIStyle(sText) { fontSize = F(25), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip }, open ? Color.white : new Color(1, 1, 1, 0.35f));
                if (open) Stars(x + cw / 2f, yy + 84, 34, Mathf.Max(0, stormView ? Save.GoldStars(i) : Save.Stars(i)), stormView);
            }
            if (Btn(R(VW / 2 - 160, VH - 104 - BottomInset, 320, 84), "BACK", sBtnSmall)) state = State.Title;
        }

        void DrawEvents()
        {
            Dim(0.6f);
            var ev = SeasonEvent.Current;
            float top = 40 + TopInset;
            if (ev == null) { Label(R(0, top + 200, VW, 60), "No event right now", sMid); if (Btn(R(VW / 2 - 160, VH - 104 - BottomInset, 320, 84), "BACK", sBtnSmall)) state = State.Title; return; }
            Label(R(0, top, VW, 60), ev.name.ToUpper(), sMid, Pal.H("8CFFC8"));
            int days = Mathf.Max(0, (ev.Ends - System.DateTime.Now.Date).Days);
            Label(R(30, top + 58, VW - 60, 36), days == 0 ? "Last day today!" : days + " days left", sSmall, Pal.H("FFD36B"));
            Label(R(30, top + 96, VW - 60, 80), ev.blurb, new GUIStyle(sSmall) { fontSize = F(21) }, new Color(0.85f, 0.9f, 1f));
            float y = top + 190;
            for (int i = 0; i < 3; i++)
            {
                bool open = i == 0 || ev.NightDone(i - 1);
                var r = R(24, y, VW - 48, 150);
                GUI.Box(r, GUIContent.none, sPanel);
                if (open && GUI.Button(r, GUIContent.none, GUIStyle.none)) { Sfx.I.Play("ui", 0.5f); Load(ev.Night(i)); }
                Label(R(48, y + 12, VW - 96, 44), (ev.NightDone(i) ? "DONE  ·  " : "") + "Night " + (i + 1) + ":  " + (open ? ev.nightNames[i] : "Locked"), new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(27), fontStyle = FontStyle.Bold }, open ? (ev.NightDone(i) ? Pal.H("8CFF9E") : Color.white) : new Color(1, 1, 1, 0.4f));
                Label(R(48, y + 60, VW - 96, 80), open ? ev.logs[i] : "Finish the night before.", new GUIStyle(sText) { alignment = TextAnchor.UpperLeft, fontSize = F(20) }, new Color(0.8f, 0.86f, 0.95f, open ? 1f : 0.5f));
                y += 164;
            }
            GUI.Box(R(24, y + 10, VW - 48, 170), GUIContent.none, sPanel);
            Label(R(48, y + 22, VW - 96, 36), ev.Rewarded ? "REWARD CLAIMED" : "FINISH ALL 3 NIGHTS FOR:", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold }, Pal.H("FFD36B"));
            GUI.color = ev.beam.a; GUI.DrawTexture(R(48, y + 70, 44, 44), tRound);
            GUI.color = ev.tower.a; GUI.DrawTexture(R(VW / 2, y + 70, 44, 44), tRound);
            GUI.color = ev.tower.b; GUI.DrawTexture(R(VW / 2 + 48, y + 70, 44, 44), tRound);
            GUI.color = Color.white;
            Label(R(100, y + 70, VW / 2 - 110, 44), ev.beam.name + " beam", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(20) });
            Label(R(VW / 2 + 100, y + 70, VW / 2 - 130, 44), ev.tower.name + " tower", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(20) });
            Label(R(48, y + 124, VW - 96, 40), "+ " + SeasonEvent.Reward + " coins", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(22) }, Pal.H("FFD36B"));
            if (Btn(R(VW / 2 - 160, VH - 104 - BottomInset, 320, 84), "BACK", sBtnSmall)) state = State.Title;
        }

        void DrawBosses()
        {
            Dim(0.6f);
            float top = 40 + TopInset;
            Label(R(0, top, VW, 60), "BOSS NIGHTS", sMid, Pal.H("FF9A5A"));
            Label(R(30, top + 58, VW - 60, 40), "One for each coast. Survive the night to win a big reward and a medal.", sSmall, new Color(0.85f, 0.9f, 1f));
            float y = top + 120;
            for (int i = 0; i < 4; i++)
            {
                bool open = Bosses.Unlocked(i);
                var r = R(24, y, VW - 48, 200);
                GUI.Box(r, GUIContent.none, sPanel);
                if (open && GUI.Button(r, GUIContent.none, GUIStyle.none)) { Sfx.I.Play("ui", 0.5f); Load(Bosses.Make(i)); }
                Label(R(48, y + 12, VW - 96, 44), (Bosses.Done(i) ? "BEATEN  ·  " : "") + Bosses.Names[i], new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(30), fontStyle = FontStyle.Bold }, open ? (Bosses.Done(i) ? Pal.H("8CFF9E") : Color.white) : new Color(1, 1, 1, 0.35f));
                Label(R(48, y + 58, VW - 96, 100), open ? Bosses.Blurbs[i] : "Finish " + Levels.Regions[i].name + " to unlock.", new GUIStyle(sText) { alignment = TextAnchor.UpperLeft, fontSize = F(20) }, new Color(0.8f, 0.86f, 0.95f, open ? 1f : 0.5f));
                Label(R(48, y + 158, VW - 96, 34), "Reward " + Bosses.Reward(i) + " coins", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(20) }, Pal.H("FFD36B"));
                y += 214;
            }
            if (Btn(R(VW / 2 - 160, VH - 104 - BottomInset, 320, 84), "BACK", sBtnSmall)) state = State.Title;
        }

        int RepairCost => Mathf.CeilToInt((100 - Save.LampCond) * 1.2f * Mathf.Pow(0.85f, Save.Level(Upgrade.Workshop)) * Harbour.PriceMul);
        int OilPrice => Harbour.Has(2) ? 15 : 20;
        static readonly string[] ShopTabs = { "SUPPLIES", "ROOMS", "EQUIP", "STYLE", "HARBOUR" };

        void DrawShop()
        {
            Dim(0.6f);
            float top = 24 + TopInset;
            Label(R(0, top, VW, 56), "THE LIGHTHOUSE", sMid, Pal.H("FFE7A3"));
            CoinsLine(top + 52);
            float tw = (VW - 60 - 32) / 5f;
            var tabSt = new GUIStyle(sBtnOffSmall) { fontSize = F(19) };
            var tabSel = new GUIStyle(sBtn) { fontSize = F(19) };
            for (int t = 0; t < 5; t++)
                if (GUI.Button(R(30 + t * (tw + 8), top + 96, tw, 66), ShopTabs[t], shopTab == t ? tabSel : tabSt)) { shopTab = t; Sfx.I.Play("ui", 0.4f); }
            float y = top + 178;
            var name = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(28), fontStyle = FontStyle.Bold };
            var desc = new GUIStyle(sText) { alignment = TextAnchor.UpperLeft, fontSize = F(21) };
            if (shopTab == 0)
            {
                GUI.Box(R(24, y, VW - 48, 220), GUIContent.none, sPanel);
                Label(R(48, y + 14, VW - 96, 44), "Lamp condition  " + Save.LampCond + "%", name);
                Label(R(48, y + 58, VW - 96, 60), "The lamp wears down every night, faster in storms and with wrecks. Below 40% it sputters, and a worn lamp shines dimmer.", desc, new Color(0.8f, 0.86f, 0.95f));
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
                GUI.Box(R(24, y, VW - 48, 200), GUIContent.none, sPanel);
                Label(R(48, y + 14, VW - 96, 44), "Lamp oil  " + Save.Oil + " / " + Save.OilMax + " barrels", name);
                Label(R(48, y + 58, VW - 300, 90), "One barrel burns each night (not the Daily). Without oil the lamp burns dim.", desc, new Color(0.8f, 0.86f, 0.95f));
                for (int i = 0; i < Save.OilMax; i++)
                {
                    GUI.color = i < Save.Oil ? Pal.H("D9962E") : new Color(1, 1, 1, 0.15f);
                    GUI.DrawTexture(R(48 + i * 38, y + 154, 28, 30), tRound);
                }
                GUI.color = Color.white;
                bool canOil = Save.Oil < Save.OilMax && Save.Coins >= OilPrice;
                if (GUI.Button(R(VW - 250, y + 64, 210, 80), "BUY  " + OilPrice + "c", canOil ? sBtnSmall : sBtnOffSmall) && canOil)
                { Save.Coins -= OilPrice; Save.Oil += 1; Sfx.I.Play("coin", 0.7f); }
                y += 220;
                if (Save.Oil < Save.OilMax)
                {
                    int fill = (Save.OilMax - Save.Oil) * OilPrice;
                    bool canFill = Save.Coins >= fill;
                    if (GUI.Button(R(VW / 2 - 200, y, 400, 76), "FILL THE STORE  " + fill + "c", canFill ? sBtnSmall : sBtnOffSmall) && canFill)
                    { Save.Coins -= fill; Save.Oil = Save.OilMax; Sfx.I.Play("coin", 0.8f); }
                }
            }
            else if (shopTab == 1 || shopTab == 2)
            {
                foreach (var u in UpgradeInfo.All)
                {
                    if (u.equipment != (shopTab == 2)) continue;
                    int lvl = Save.Level(u.id);
                    bool t2 = u.InTier2(lvl);
                    GUI.Box(R(24, y, VW - 48, 104), GUIContent.none, sPanel);
                    Label(R(48, y + 4, VW - 300, 26), u.room.ToUpper() + (t2 ? "  ·  TIER II" : ""), new GUIStyle(desc) { fontSize = F(16) }, t2 ? Pal.H("C8A0FF") : Pal.H("FFD36B"));
                    Label(R(48, y + 22, VW - 300, 36), u.name, new GUIStyle(name) { fontSize = F(26) });
                    Label(R(48, y + 56, VW - 310, 28), u.desc, new GUIStyle(desc) { fontSize = F(18), wordWrap = false }, new Color(0.8f, 0.86f, 0.95f));
                    int shown = t2 ? lvl - u.max : lvl;
                    for (int p = 0; p < u.max; p++)
                    {
                        GUI.color = p < shown ? (t2 ? Pal.H("C8A0FF") : Pal.H("FFD36B")) : new Color(1, 1, 1, 0.2f);
                        GUI.DrawTexture(R(48 + p * 38, y + 86, 30, 12), tRound);
                    }
                    GUI.color = Color.white;
                    if (lvl >= u.TotalMax) Label(R(VW - 250, y + 16, 210, 70), "MAX", sMid, Pal.H("8CFF9E"));
                    else if (lvl >= u.Cap)
                    {
                        GUI.Button(R(VW - 250, y + 14, 210, 76), "LOCKED", sBtnOffSmall);
                        Label(R(VW - 250, y + 88, 210, 20), u.CapHint(lvl), new GUIStyle(desc) { fontSize = F(14), alignment = TextAnchor.MiddleCenter, wordWrap = false }, Pal.H("FFB060"));
                    }
                    else
                    {
                        int cost = u.Cost(lvl);
                        bool can = Save.Coins >= cost;
                        if (GUI.Button(R(VW - 250, y + 14, 210, 76), (lvl == u.max ? "II  " : "") + cost + "c", can ? sBtnSmall : sBtnOffSmall) && can)
                        {
                            Save.Coins -= cost;
                            Save.SetLevel(u.id, lvl + 1);
                            Sfx.I.Play("coin", 0.7f);
                            if (u.id == Upgrade.Tower) RefreshLook();
                            Medal.CheckAll();
                        }
                    }
                    y += 112;
                }
            }
            else if (shopTab == 3) DrawStyle(y);
            else DrawHarbour(y, name, desc);
            if (Btn(R(VW / 2 - 160, VH - 100 - BottomInset, 320, 80), "BACK", sBtnSmall)) state = State.Title;
        }

        void DrawHarbour(float y, GUIStyle name, GUIStyle desc)
        {
            Label(R(30, y, VW - 60, 34), "Rebuild the harbour towns piece by piece. Each gives a lasting bonus.", new GUIStyle(desc) { fontSize = F(19), alignment = TextAnchor.MiddleCenter }, new Color(0.8f, 0.86f, 0.95f));
            y += 42;
            int lvl = Harbour.Level;
            for (int i = 0; i < Harbour.All.Length; i++)
            {
                var pj = Harbour.All[i];
                bool done = i < lvl, next = i == lvl;
                GUI.Box(R(24, y, VW - 48, 92), GUIContent.none, sPanel);
                Label(R(48, y + 6, VW - 300, 40), (i + 1) + ". " + pj.name, new GUIStyle(name) { fontSize = F(25) }, done ? Pal.H("8CFF9E") : next ? Color.white : new Color(1, 1, 1, 0.45f));
                Label(R(48, y + 48, VW - 300, 34), pj.desc, new GUIStyle(desc) { fontSize = F(18), wordWrap = false }, done || next ? new Color(0.8f, 0.86f, 0.95f) : new Color(1, 1, 1, 0.35f));
                if (done) Label(R(VW - 250, y + 10, 210, 72), "BUILT", sMid, Pal.H("8CFF9E"));
                else if (next)
                {
                    bool can = Save.Coins >= pj.cost;
                    if (GUI.Button(R(VW - 250, y + 8, 210, 76), "BUILD " + pj.cost.ToString("N0") + "c", can ? sBtnSmall : sBtnOffSmall) && can)
                    {
                        Save.Coins -= pj.cost;
                        Harbour.Level = lvl + 1;
                        Sfx.I.Play("crank", 1f, 0.8f); Sfx.I.Play("bell", 0.5f, 1.1f);
                        world.BuildHarbourWorks(Harbour.Level);
                        Medal.CheckAll();
                        CloudSave(true);
                    }
                }
                else Label(R(VW - 250, y + 10, 210, 72), pj.cost.ToString("N0") + "c", new GUIStyle(sMid) { fontSize = F(26) }, new Color(1, 1, 1, 0.35f));
                y += 98;
            }
        }

        bool towerPreview;

        /// <summary>Hide the shop and let the camera show the lighthouse in its paint; tap to come back.</summary>
        void DrawTowerPreview()
        {
            Label(R(0, VH - 150 - BottomInset, VW, 40), Style.Tower.name + "  ·  " + Style.Beam.name, sMid, Pal.H("FFE7A3"));
            Label(R(0, VH - 104 - BottomInset, VW, 34), "Tap anywhere to go back", sSmall, new Color(1, 1, 1, 0.75f));
            if (GUI.Button(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none, GUIStyle.none)) towerPreview = false;
        }

        void DrawStyle(float y)
        {
            Label(R(30, y, VW - 60, 40), "BEAM COLOUR", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold }, Pal.H("FFD36B"));
            y = StyleGrid(Style.AllBeams, y + 44, Style.Beam, s => Style.SelectBeam(s));
            Label(R(30, y + 10, VW - 60, 40), "TOWER PAINT", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold }, Pal.H("FFD36B"));
            if (Btn(R(VW - 260, y + 4, 230, 52), "VIEW TOWER", new GUIStyle(sBtnSmall) { fontSize = F(20) })) { towerPreview = true; Sfx.I.Play("ui", 0.4f); }
            StyleGrid(Style.AllTowers, y + 54, Style.Tower, s => { Style.SelectTower(s); RefreshLook(); });
        }

        float StyleGrid(StyleItem[] items, float y, StyleItem current, System.Action<StyleItem> select)
        {
            float cw = (VW - 60 - 30) / 4f, chh = 92;
            for (int i = 0; i < items.Length; i++)
            {
                var it = items[i];
                float x = 30 + (i % 4) * (cw + 10), yy = y + (i / 4) * (chh + 8);
                var r = R(x, yy, cw, chh);
                GUI.Box(r, GUIContent.none, it == current ? sBtnSel : sPanel);
                GUI.color = it.a; GUI.DrawTexture(R(x + 10, yy + 8, 30, 30), tRound);
                GUI.color = it.b; GUI.DrawTexture(R(x + 44, yy + 8, 30, 30), tRound);
                GUI.color = Color.white;
                Label(R(x + 4, yy + 40, cw - 8, 26), it.name, new GUIStyle(sText) { fontSize = F(16), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip });
                string sub = it.Owned ? (it == current ? "in use" : "tap to use") : it.eventOnly ? it.how : !it.Unlocked ? it.needMedals + " medals, rank " + it.needRank : it.cost + "c";
                Label(R(x + 4, yy + 64, cw - 8, 22), sub, new GUIStyle(sText) { fontSize = F(14) }, it.Owned ? new Color(0.8f, 1f, 0.85f) : it.Unlocked ? Pal.H("FFD36B") : new Color(1, 1, 1, 0.45f));
                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    if (it.Owned) { select(it); Sfx.I.Play("ui", 0.5f); }
                    else if (it.Unlocked && Save.Coins >= it.cost) { Save.Coins -= it.cost; it.Buy(); select(it); Sfx.I.Play("coin", 0.8f); }
                    else Sfx.I.Play("ui", 0.4f, 0.6f);
                }
            }
            return y + ((items.Length + 3) / 4) * (chh + 8);
        }

        int UnlockedPages
        {
            get { int n = 0; for (int i = 0; i < Levels.Nights.Length; i++) if (Save.Unlocked(i)) n = i + 1; return Mathf.Max(1, n); }
        }

        static readonly string[] ColTabs = { "LOGBOOK", "LETTERS", "SHIPS", "MEDALS", "STATS" };

        void PageButtons(float by, ref int page, int pages)
        {
            float bw = (VW - 100) / 2f;
            if (GUI.Button(R(40, by, bw, 76), "<  PREV", page > 0 ? sBtnSmall : sBtnOffSmall) && page > 0) { page--; Sfx.I.Play("ui", 0.4f); }
            if (GUI.Button(R(60 + bw, by, bw, 76), "NEXT  >", page < pages - 1 ? sBtnSmall : sBtnOffSmall) && page < pages - 1) { page++; Sfx.I.Play("ui", 0.4f); }
        }

        // the page reader that opens when you tap a log entry or a letter
        int readKind = -1, readIdx;

        void DrawCollection()
        {
            Dim(0.65f);
            GUI.enabled = readKind < 0; // the reader sits on top
            float top = 24 + TopInset;
            Label(R(0, top, VW, 56), "COLLECTION", sMid, Pal.H("FFE7A3"));
            float tw = (VW - 40 - 4 * 8) / 5f;
            var tabOn = new GUIStyle(sBtn) { fontSize = F(19) };
            var tabOff = new GUIStyle(sBtnOff) { fontSize = F(19) };
            for (int t = 0; t < ColTabs.Length; t++)
                if (GUI.Button(R(20 + t * (tw + 8), top + 64, tw, 60), ColTabs[t], colTab == t ? tabOn : tabOff)) { colTab = t; colPage = 0; readKind = -1; Sfx.I.Play("ui", 0.4f); }
            float y = top + 140;
            float listH = VH - y - 210 - BottomInset;
            var title = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(23), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            var sub = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(18), wordWrap = false, clipping = TextClipping.Clip };
            switch (colTab)
            {
                case 0: // logbook: one coast per page, tap an entry to read it
                {
                    colPage = Mathf.Clamp(colPage, 0, Levels.Regions.Length - 1);
                    Label(R(0, y, VW, 34), Levels.Regions[colPage].name.ToUpper(), new GUIStyle(sSmall) { fontStyle = FontStyle.Bold }, Pal.H("FFD36B"));
                    float rh = Mathf.Min(84f, (listH - 44) / 10f);
                    for (int k = 0; k < Levels.PerRegion; k++)
                    {
                        int i = colPage * Levels.PerRegion + k;
                        bool open = Save.Unlocked(i);
                        float yy = y + 42 + k * rh;
                        var r = R(24, yy, VW - 48, rh - 6);
                        GUI.Box(r, GUIContent.none, sPanel);
                        Label(R(44, yy + 2, 70, rh - 10), (i + 1).ToString(), new GUIStyle(title) { alignment = TextAnchor.MiddleCenter }, open ? Pal.H("FFD36B") : new Color(1, 1, 1, 0.3f));
                        Label(R(120, yy + 4, VW - 330, (rh - 10) * 0.55f), open ? Levels.Nights[i].name : "Not reached yet", title, open ? Color.white : new Color(1, 1, 1, 0.35f));
                        if (open) Label(R(120, yy + 4 + (rh - 10) * 0.5f, VW - 330, (rh - 10) * 0.5f), Levels.Nights[i].log, sub, new Color(0.75f, 0.82f, 0.95f));
                        if (Save.Stars(i) >= 0) Stars(VW - 130, yy + (rh - 6) / 2 - 15, 30, Save.Stars(i));
                        if (open && GUI.Button(r, GUIContent.none, GUIStyle.none)) { readKind = 0; readIdx = i; Sfx.I.Play("ui", 0.4f); }
                    }
                    PageButtons(VH - 200 - BottomInset, ref colPage, Levels.Regions.Length);
                    if (Save.EndingSeen && Btn(R(VW - 200, top + 6, 170, 52), "ENDING", new GUIStyle(sBtnSmall) { fontSize = F(20) })) state = State.Ending;
                    break;
                }
                case 1: // letters: 10 per page, tap to read
                {
                    int n = Letters.All.Length, pages = (n + 9) / 10;
                    colPage = Mathf.Clamp(colPage, 0, pages - 1);
                    Label(R(0, y, VW, 34), "Found " + Letters.Found + " of " + n + "  ·  light floating bottles to find more", new GUIStyle(sSmall) { fontSize = F(20) }, Pal.H("FFD36B"));
                    float rh = Mathf.Min(84f, (listH - 44) / 10f);
                    for (int k = 0; k < 10 && colPage * 10 + k < n; k++)
                    {
                        int i = colPage * 10 + k;
                        bool has = Letters.Has(i);
                        float yy = y + 42 + k * rh;
                        var r = R(24, yy, VW - 48, rh - 6);
                        GUI.Box(r, GUIContent.none, sPanel);
                        Label(R(44, yy + 2, 70, rh - 10), (i + 1).ToString(), new GUIStyle(title) { alignment = TextAnchor.MiddleCenter }, has ? Pal.H("A8FFD0") : new Color(1, 1, 1, 0.3f));
                        string txt = Letters.All[i];
                        int dash = txt.LastIndexOf(" - ");
                        string from = dash > 0 ? txt.Substring(dash + 3) : "";
                        Label(R(120, yy + 4, VW - 170, (rh - 10) * 0.55f), has ? (from != "" ? "From: " + from : "A letter") : "Sealed bottle", title, has ? Color.white : new Color(1, 1, 1, 0.35f));
                        Label(R(120, yy + 4 + (rh - 10) * 0.5f, VW - 170, (rh - 10) * 0.5f), has ? txt : "Not found yet", sub, has ? new Color(0.75f, 0.82f, 0.95f) : new Color(1, 1, 1, 0.3f));
                        if (has && GUI.Button(r, GUIContent.none, GUIStyle.none)) { readKind = 1; readIdx = i; Sfx.I.Play("ui", 0.4f); }
                    }
                    PageButtons(VH - 200 - BottomInset, ref colPage, pages);
                    break;
                }
                case 2: // ship's log
                {
                    string[] desc = { "Quick to lock, quick to lose.", "Slow and heavy. Long to lock.", "Keep them in the dark.", "Lights the way to a sailor, then home.", "Loses its way fast in the dark.", "A town at sea. Losing one counts twice.", "Banish it with the beam." };
                    float rh = 74f, yy = y;
                    for (int k = 0; k < 7; k++)
                    {
                        var sp = ShipSpec.All[k];
                        int cnt = k == 2 ? Stats.Get("pirates") : k == 6 ? Stats.Get("ghosts") : Stats.Get("type_" + k);
                        string verb = k == 2 ? "sunk" : k == 6 ? "banished" : "home";
                        GUI.Box(R(24, yy, VW - 48, rh - 6), GUIContent.none, sPanel);
                        Label(R(44, yy + 4, VW - 300, 34), sp.name, title);
                        Label(R(VW - 260, yy + 4, 216, 34), cnt + " " + verb, new GUIStyle(title) { alignment = TextAnchor.MiddleRight, fontSize = F(21) }, Pal.H("FFD36B"));
                        Label(R(44, yy + 36, VW - 88, 28), desc[k], sub, new Color(0.75f, 0.82f, 0.95f));
                        yy += rh;
                    }
                    GUI.Box(R(24, yy + 6, VW - 48, VH - yy - 140 - BottomInset), GUIContent.none, sPanel);
                    Label(R(44, yy + 14, VW - 88, 34), "Named ships brought home: " + ShipNames.Count + " / " + ShipNames.All.Length, title, Pal.H("FFE7A3"));
                    var names = new System.Collections.Generic.List<string>();
                    for (int i = 0; i < ShipNames.All.Length; i++) names.Add(ShipNames.Saved(i) ? ShipNames.All[i] : "?");
                    Label(R(44, yy + 52, VW - 88, VH - yy - 210 - BottomInset), string.Join("  ·  ", names), new GUIStyle(sText) { alignment = TextAnchor.UpperLeft, fontSize = F(17) }, new Color(0.85f, 0.9f, 1f));
                    break;
                }
                case 3: // medals
                {
                    const int per = 8;
                    int pages = (Medal.All.Length + per - 1) / per;
                    colPage = Mathf.Clamp(colPage, 0, pages - 1);
                    Label(R(0, y, VW, 34), Medal.Count + " / " + Medal.All.Length + " medals", new GUIStyle(sSmall) { fontStyle = FontStyle.Bold }, Pal.H("FFD36B"));
                    float yy = y + 42, rh = Mathf.Min(92, (listH - 44) / per);
                    for (int i = colPage * per; i < Mathf.Min(Medal.All.Length, (colPage + 1) * per); i++)
                    {
                        var m = Medal.All[i];
                        GUI.Box(R(24, yy, VW - 48, rh - 6), GUIContent.none, sPanel);
                        GUI.color = m.Earned ? Pal.H("FFD36B") : new Color(1, 1, 1, 0.15f);
                        GUI.DrawTexture(R(40, yy + (rh - 6) / 2 - 20, 40, 40), tStar);
                        GUI.color = Color.white;
                        Label(R(96, yy + 4, VW - 150, (rh - 10) * 0.55f), m.name, title, m.Earned ? Color.white : new Color(1, 1, 1, 0.5f));
                        Label(R(96, yy + 4 + (rh - 10) * 0.5f, VW - 150, (rh - 10) * 0.5f), m.desc, sub, new Color(0.75f, 0.82f, 0.95f, m.Earned ? 1f : 0.55f));
                        yy += rh;
                    }
                    PageButtons(VH - 200 - BottomInset, ref colPage, pages);
                    break;
                }
                default: DrawJournalStats(y); break;
            }
            if (Btn(R(VW / 2 - 160, VH - 104 - BottomInset, 320, 84), "BACK", sBtnSmall)) state = State.Title;
            GUI.enabled = true;
            DrawReader();
        }

        void DrawReader()
        {
            if (readKind < 0) return;
            Dim(0.7f);
            int count = readKind == 0 ? UnlockedPages : Letters.All.Length;
            string head, name, body;
            if (readKind == 0)
            {
                var nd = Levels.Nights[readIdx];
                head = Levels.Regions[nd.region].name + "  ·  Night " + (readIdx + 1);
                name = nd.name; body = nd.log;
            }
            else { head = "Letter " + (readIdx + 1) + " of " + Letters.All.Length; name = "Message in a bottle"; body = Letters.All[readIdx]; }
            var bodyStyle = new GUIStyle(sLeft) { fontSize = F(27), fontStyle = FontStyle.Italic };
            float bh = bodyStyle.CalcHeight(new GUIContent(body), (VW - 120) * ui) / ui;
            float ph = Mathf.Min(VH - 360, 170 + bh + 40);
            float py = Mathf.Max(80 + TopInset, (VH - ph) / 2 - 60);
            GUI.Box(R(30, py, VW - 60, ph), GUIContent.none, sPanel);
            Label(R(60, py + 20, VW - 120, 34), head, new GUIStyle(sSmall) { alignment = TextAnchor.UpperLeft }, Pal.H("FFD36B"));
            Label(R(60, py + 56, VW - 120, 56), name, new GUIStyle(sMid) { alignment = TextAnchor.UpperLeft, fontSize = F(36) });
            Label(R(60, py + 124, VW - 120, bh + 20), body, bodyStyle, new Color(0.93f, 0.95f, 1f));
            float by = py + ph + 20, bw = (VW - 100) / 2f;
            // step to the previous/next readable page
            int prev = readIdx - 1, next = readIdx + 1;
            if (readKind == 1) { while (prev >= 0 && !Letters.Has(prev)) prev--; while (next < count && !Letters.Has(next)) next++; }
            if (GUI.Button(R(40, by, bw, 76), "<  PREV", prev >= 0 ? sBtnSmall : sBtnOffSmall) && prev >= 0) { readIdx = prev; Sfx.I.Play("ui", 0.4f); }
            if (GUI.Button(R(60 + bw, by, bw, 76), "NEXT  >", next < count ? sBtnSmall : sBtnOffSmall) && next < count) { readIdx = next; Sfx.I.Play("ui", 0.4f); }
            if (Btn(R(VW / 2 - 140, by + 92, 280, 76), "CLOSE", sBtnSmall)) readKind = -1;
        }

        void DrawJournalStats(float y)
        {
            int secs = Stats.Get("time");
            var rows = new (string, string)[]
            {
                ("Time keeping the light", (secs / 3600) + " h " + (secs / 60 % 60) + " min"),
                ("Nights played", Stats.Get("played").ToString()),
                ("Nights won", Stats.Get("nights") + "  (" + Stats.Get("perfect") + " without a wreck)"),
                ("Boats brought home", Stats.Get("saved").ToString("N0")),
                ("Most boats in one night", Stats.Get("bestnight").ToString()),
                ("Wrecks", Stats.Get("wrecks").ToString()),
                ("Sailors rescued", Stats.Get("rescued").ToString()),
                ("Pirates sunk", Stats.Get("pirates").ToString()),
                ("Ghosts banished", Stats.Get("ghosts").ToString()),
                ("Whales seen", Stats.Get("whales").ToString()),
                ("Krakens driven off", Stats.Get("krakens").ToString()),
                ("Weekly challenges won", Stats.Get("weeklywins").ToString()),
                ("Harbour projects", Harbour.Level + " / " + Harbour.All.Length),
                ("Flares fired", Stats.Get("flares").ToString()),
                ("Bottles  /  crates", Stats.Get("bottles") + "  /  " + Stats.Get("crates")),
                ("Lamp chores", Stats.Get("chores").ToString()),
                ("Goals completed", Stats.Get("objectives").ToString()),
                ("Boss nights won", Stats.Get("bosses") + " / 4"),
                ("Endless best", Save.EndlessBest + " boats"),
                ("Daily nights  (streak)", Stats.Get("dailies") + "  (" + Save.DailyStreak + " days)"),
                ("Co-op nights", Stats.Get("coop").ToString()),
                ("Stars  /  gold stars", Save.TotalStars + "  /  " + Save.GoldStarsTotal),
                ("Rank", Ranks.Rank + "  " + Ranks.Title + "  (" + Ranks.XP.ToString("N0") + " XP)"),
            };
            float rh = Mathf.Min(48f, (VH - y - 130 - BottomInset) / rows.Length);
            GUI.Box(R(24, y, VW - 48, rh * rows.Length + 16), GUIContent.none, sPanel);
            var l = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(20), wordWrap = false };
            var r = new GUIStyle(l) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
            for (int i = 0; i < rows.Length; i++)
            {
                float yy = y + 8 + i * rh;
                Label(R(44, yy, VW / 2, rh), rows[i].Item1, l, new Color(0.8f, 0.86f, 0.95f));
                Label(R(VW / 2 - 40, yy, VW / 2 - 4, rh), rows[i].Item2, r, Color.white);
            }
        }

        static readonly string[] PrepNames = { "Reinforce lamp", "Extra flare", "Spare wick", "Oil reserve" };
        static readonly string[] PrepDesc = { "no wear tonight", "+1 flare", "no smoking wick", "oil lasts twice as long" };
        static readonly int[] PrepCost = { 25, 30, 15, 15 };
        bool[] Prep => new[] { prepReinforce, prepFlare, prepWick, prepOil };
        void SetPrep(int i, bool v) { if (i == 0) prepReinforce = v; else if (i == 1) prepFlare = v; else if (i == 2) prepWick = v; else prepOil = v; }
        int PrepTotal { get { int t = 0; var p = Prep; for (int i = 0; i < 4; i++) if (p[i]) t += PrepCost[i]; return t; } }

        string Forecast => (def.krakens > 0 && def.mode != Mode.Coop ? "Kraken waters! " : "") + Weather;

        string Weather
        {
            get
            {
                if (def.weather >= 3 || def.storm && def.weather >= 2) return "Barometer: falling fast. Storm and gales tonight.";
                if (def.storm) return "Barometer: falling. A storm is coming.";
                if (def.fog > 0) return "Barometer: steady, damp air. Fog banks likely.";
                if (def.weather >= 2) return "Barometer: unsettled. Squalls and gusts.";
                if (def.weather == 1) return "Barometer: changeable. Some weather possible.";
                return "Barometer: high and steady. A calm night.";
            }
        }

        void DrawIntro()
        {
            Dim(0.5f);
            float y = 24 + TopInset;
            string head = def.mode == Mode.Campaign ? (def.stormMode ? "STORM MODE  ·  " : "") + "NIGHT " + (night + 1) + "  ·  " + def.Region.name.ToUpper()
                : def.mode == Mode.Endless ? "ENDLESS NIGHT" : def.mode == Mode.Boss ? "BOSS NIGHT" : def.mode == Mode.Tutorial ? "TUTORIAL" : def.mode == Mode.Event ? (SeasonEvent.Get(def.eventId)?.name.ToUpper() ?? "EVENT") + "  ·  NIGHT " + (def.eventNight + 1) : "DAILY NIGHT  ·  " + System.DateTime.Now.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture);
            Label(R(0, y, VW, 40), head, new GUIStyle(sText) { fontSize = F(24) }, def.stormMode || def.mode == Mode.Boss ? Pal.H("FF9A5A") : Pal.H("FFD36B"));
            Label(R(20, y + 36, VW - 40, 76), def.mode == Mode.Campaign || def.mode == Mode.Boss || def.mode == Mode.Tutorial || def.mode == Mode.Event ? def.name : def.Region.name, new GUIStyle(sBig) { fontSize = F(56) }, Color.white);
            GUI.Box(R(30, y + 116, VW - 60, 230), GUIContent.none, sPanel);
            Label(R(56, y + 128, VW - 112, 210), def.log, new GUIStyle(sLeft) { fontSize = F(22) }, new Color(0.9f, 0.93f, 1f));
            float ly = y + 354;
            if (def.mode != Mode.Endless)
            {
                var parts = new System.Collections.Generic.List<string>();
                void P(int n, string what) { if (n > 0) parts.Add(n + " " + what); }
                P(def.fishing, "fishing"); P(def.freighters, "freighters"); P(def.liners, def.liners == 1 ? "liner" : "liners");
                P(def.rescue, "lifeboats"); P(def.leaky, "leaking"); P(def.pirates, "pirates"); P(def.ghosts, "ghosts");
                Label(R(30, ly, VW - 60, 56), "Tonight: " + string.Join(", ", parts), new GUIStyle(sSmall) { fontSize = F(20) }, new Color(0.8f, 0.87f, 1f));
                ly += 52;
            }
            Label(R(30, ly, VW - 60, 34), Forecast, new GUIStyle(sSmall) { fontSize = F(20) }, Pal.H("FFB060"));
            ly += 38;
            if (objectives.Count > 0 && def.mode != Mode.Endless && !IsFair)
            {
                Label(R(30, ly, VW - 60, 30), "Goals (+" + ObjectiveBonus + " coins each):  " + ObjText[objectives[0]] + (objectives.Count > 1 ? "  ·  " + ObjText[objectives[1]] : ""), new GUIStyle(sSmall) { fontSize = F(19) }, Pal.H("A8FFD0"));
                ly += 40;
            }
            if (!IsFair && def.mode != Mode.Tutorial)
            {
                // preparation
                Label(R(30, ly, VW - 60, 30), "PREPARE  (paid when you light the lamp)", new GUIStyle(sSmall) { fontSize = F(18), fontStyle = FontStyle.Bold }, Pal.H("FFD36B"));
                ly += 32;
                float cw = (VW - 70) / 2f;
                var p = Prep;
                for (int i = 0; i < 4; i++)
                {
                    var r = R(30 + (i % 2) * (cw + 10), ly + (i / 2) * 64, cw, 58);
                    if (GUI.Button(r, PrepNames[i] + "  " + PrepCost[i] + "c\n<size=" + F(15) + ">" + PrepDesc[i] + "</size>", p[i] ? sBtnSel : new GUIStyle(sBtnOffSmall) { fontSize = F(19), richText = true }))
                    {
                        bool v = !p[i];
                        if (!v || Save.Coins >= PrepTotal + PrepCost[i]) SetPrep(i, v);
                        Sfx.I.Play("ui", 0.4f);
                    }
                }
                ly += 136;
                // challenge modifiers
                Label(R(30, ly, VW - 60, 30), "CHALLENGES  ·  coins and XP x" + Modifier.Multiplier.ToString("0.0#"), new GUIStyle(sSmall) { fontSize = F(18), fontStyle = FontStyle.Bold }, Pal.H("FF9A5A"));
                ly += 32;
                float mw = (VW - 80) / 3f;
                for (int i = 0; i < Modifier.All.Length; i++)
                {
                    var m = Modifier.All[i];
                    var r = R(30 + (i % 3) * (mw + 10), ly + (i / 3) * 64, mw, 58);
                    if (GUI.Button(r, m.name + "  x" + m.mult.ToString("0.0#"), m.On ? sBtnSel : new GUIStyle(sBtnOffSmall) { fontSize = F(18) }))
                    {
                        m.On = !m.On;
                        Sfx.I.Play("ui", 0.4f);
                        Load(def.mode == Mode.Campaign ? (def.stormMode ? Levels.StormVersion(night) : Levels.Nights[night]) : def.mode == Mode.Boss ? Bosses.Make(def.boss) : Levels.Endless(def.seed));
                        return;
                    }
                }
                ly += 130;
            }
            else if (def.mode == Mode.Weekly)
            {
                Label(R(0, ly, VW, 40), "This week's best: " + Save.WeeklyBest(Levels.WeekKey).ToString("N0") + "    " + Levels.DaysLeftInWeek + " days left", sSmall, Pal.H("FFE7A3"));
                ly += 40;
                var pz = Style.WeeklyPrize(Levels.WeekKey);
                Label(R(0, ly, VW, 40), Save.WeeklyWon(Levels.WeekKey) ? "Prize won this week" : "Win it: +" + WeeklyPurse + " coins and \"" + pz.name + "\"", sSmall, Pal.H("E0A8FF"));
                ly += 44;
            }
            else if (def.mode == Mode.Daily)
            {
                Label(R(0, ly, VW, 40), "Today's best: " + Save.DailyBest(Levels.DayKey).ToString("N0") + "    Streak: " + Save.DailyStreak + " days", sSmall, Pal.H("FFE7A3"));
                ly += 44;
            }
            if (def.mode == Mode.Campaign && !def.stormMode && Save.Stars(night) >= 0) Stars(VW / 2, ly, 40, Save.Stars(night));
            if (def.mode == Mode.Campaign && def.stormMode && Save.GoldStars(night) >= 0) Stars(VW / 2, ly, 40, Save.GoldStars(night), true);
            if (def.mode == Mode.Endless) Label(R(0, ly, VW, 40), "Your best: " + Save.EndlessBest + " ships", sSmall, Pal.H("FFE7A3"));
            if (!IsFair && def.mode != Mode.Tutorial && Save.Oil == 0) Label(R(0, VH - 260 - BottomInset, VW, 34), "No oil left: the lamp will burn dim", sSmall, Pal.H("FF7A6A"));

            if (Btn(R(VW / 2 - 220, VH - 220 - BottomInset, 440, 100), "LIGHT THE LAMP" + (PrepTotal > 0 && !IsFair ? "  -" + PrepTotal + "c" : "")))
            {
                if (!IsFair && def.mode != Mode.Tutorial) { if (Save.Coins >= PrepTotal) Save.Coins -= PrepTotal; else { prepReinforce = prepFlare = prepWick = prepOil = false; } }
                BeginNight();
            }
            if (Btn(R(VW / 2 - 160, VH - 108 - BottomInset, 320, 84), "BACK", sBtnSmall))
            {
                var m = def.mode;
                GoMenu();
                state = m == Mode.Campaign ? State.Nights : m == Mode.Boss ? State.Bosses : m == Mode.Event ? State.Events : State.Title;
            }
        }

        // ---------------- in-night extras on the HUD ----------------

        class Drop { public float x, y, v, s; }
        readonly System.Collections.Generic.List<Drop> drops = new System.Collections.Generic.List<Drop>();

        /// <summary>Rain running down the lamp-room glass in storms, and salt grime as it builds up.</summary>
        void DrawGlass()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (grime > 0.05f)
            {
                GUI.color = new Color(0.55f, 0.5f, 0.4f, grime * 0.22f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tWhite);
            }
            bool rain = StormNow;
            if (rain && drops.Count < 70 && Random.value < 0.5f)
                drops.Add(new Drop { x = Random.value * Screen.width, y = Random.value * Screen.height * 0.6f, v = 20f + Random.value * 120f, s = (6f + Random.value * 12f) * ui });
            float dt = Time.unscaledDeltaTime;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.y += d.v * dt * ui * (state == State.Playing ? 1f : 0f);
                GUI.color = new Color(0.85f, 0.92f, 1f, 0.28f);
                GUI.DrawTexture(new Rect(d.x, d.y, d.s * 0.7f, d.s), tRound);
                GUI.color = new Color(0.85f, 0.92f, 1f, 0.08f);
                GUI.DrawTexture(new Rect(d.x + d.s * 0.2f, d.y - d.s * 2f, d.s * 0.3f, d.s * 2f), tWhite);
                if (d.y > Screen.height || !rain && Random.value < 0.02f) drops.RemoveAt(i);
            }
            GUI.color = Color.white;
        }

        void DrawHudExtras()
        {
            float top = 20 + TopInset;
            // compass + aim distance under the top panel
            Label(R(16, top + 108, VW - 150, 30), Heading(beamYaw) + "    beam at " + Mathf.RoundToInt(AimDist) + " m", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(19) }, new Color(1f, 1f, 1f, 0.7f));
            // objectives
            float oy = top + 138;
            if (def.mode == Mode.Campaign || def.mode == Mode.Boss)
                foreach (var o in objectives)
                {
                    bool failed = o == Obj.NoRaid && raids > 0 || o == Obj.NoWreck && strikes > 0 || o == Obj.NoLost && locksLost > 0 || o == Obj.LightOn && lightWentOut || o == Obj.SaveLiners && linersLost > 0 || o == Obj.RescueAll && sailorsLost > 0;
                    bool done = o == Obj.Flotsam && flotsamGot >= 2 || o == Obj.SinkPirates && pirateSunk >= 2 || o == Obj.BanishAll && def.ghosts > 0 && ghostsBanished >= def.ghosts;
                    Label(R(16, oy, VW - 32, 28), (done ? "DONE  " : failed ? "FAILED  " : "GOAL  ") + ObjText[o], new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(18) }, done ? Pal.H("8CFF9E") : failed ? Pal.H("FF7A6A") : new Color(0.85f, 0.95f, 0.9f, 0.85f));
                    oy += 26;
                }
            if (galleon != null && galleon.Active)
            {
                Label(R(0, oy + 4, VW, 30), "GHOST GALLEON", new GUIStyle(sText) { fontSize = F(20), fontStyle = FontStyle.Bold }, Pal.H("A8FFD0"));
                var bar = R(VW / 2 - 200, oy + 34, 400, 16);
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(bar, tRound);
                GUI.color = Pal.H("A8FFD0"); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * (1f - galleon.progress), bar.height), tRound);
                GUI.color = Color.white;
            }
            // radio
            if (radioT > 0f)
                Label(R(20, VH - 470 - BottomInset, VW - 40, 50), radioText, new GUIStyle(sText) { fontSize = F(21), fontStyle = FontStyle.Bold }, new Color(0.75f, 1f, 0.8f, Mathf.Clamp01(radioT)));
            // through the telescope: names, and early warning markers for pirates and ghosts
            if (zoomOn) DrawZoomTags();
            // telescope + shutter
            var zr = ZoomRect();
            GUI.Box(zr, GUIContent.none, zoomOn ? sBtnSel : sPanel);
            Label(zr, zoomOn ? "x2.5" : "ZOOM", new GUIStyle(sText) { fontSize = F(20), fontStyle = FontStyle.Bold });
            var shr = ShutterRect();
            GUI.Box(shr, GUIContent.none, shutterHeld ? sBtnSel : sPanel);
            Label(shr, shutterHeld ? "SHUTTER\n<size=" + F(15) + ">closed</size>" : "SHUTTER\n<size=" + F(15) + ">hold to darken</size>", new GUIStyle(sText) { fontSize = F(22), fontStyle = FontStyle.Bold });
            // flare button
            if (Save.Level(Upgrade.Flares) > 0 || flaresLeft > 0)
            {
                var fr = FlareRect();
                GUI.Box(fr, GUIContent.none, flaresLeft > 0 && flareT <= 0f ? sBtn : sBtnOff);
                Label(fr, "FLARE  " + flaresLeft, new GUIStyle(sText) { fontSize = F(26), fontStyle = FontStyle.Bold });
            }
            // chore button
            var chore = ChoreNeeded;
            if (chore != null)
            {
                var cr = ChoreRect();
                GUI.color = Mathf.Repeat(Time.time, 0.8f) < 0.4f ? Pal.H("FFB060") : Color.white;
                GUI.Box(cr, GUIContent.none, choreHold != null ? sBtnSel : sBtn);
                GUI.color = Color.white;
                string hint = chore == "TRIM WICK" ? "tap x" + (3 - wickTaps) : "hold";
                Label(cr, chore + "\n<size=" + F(16) + ">" + hint + "</size>", new GUIStyle(sText) { fontSize = F(22), fontStyle = FontStyle.Bold });
            }
            // lamp oil gauge (small, left of the crank gauge)
            if (reservoir < 0.5f)
                Label(R(VW - 420, VH - 274 - BottomInset, 200, 30), "Lamp oil " + Mathf.RoundToInt(reservoir * 100) + "%", new GUIStyle(sText) { alignment = TextAnchor.MiddleRight, fontSize = F(18) }, Pal.H("FFB060"));
        }

        void DrawZoomTags()
        {
            var tag = new GUIStyle(sText) { fontSize = F(19), fontStyle = FontStyle.Bold, wordWrap = false };
            foreach (var s in ships)
            {
                if (!s.Active) continue;
                bool ghost = s.kind == ShipKind.Ghost, pirate = s.kind == ShipKind.Pirate;
                if (s.hidden && !ghost && !pirate) continue;
                var sp = cam.WorldToScreenPoint(new Vector3(s.pos.x, 3.5f + s.Rad, s.pos.y));
                if (sp.z < 0 || sp.x < 0 || sp.x > Screen.width || sp.y < 0 || sp.y > Screen.height) continue;
                string text; Color col;
                if (pirate) { text = "PIRATE"; col = Pal.H("FF5A4A"); }
                else if (ghost) { text = s.boss ? "GHOST GALLEON" : "GHOST"; col = Pal.H("7CFFB0"); }
                else { text = s.spec.name + (s.nameIdx >= 0 ? " '" + ShipNames.All[s.nameIdx] + "'" : ""); col = s.state == ShipState.Locked ? Pal.H("8CFF9E") : Color.white; }
                float y = Screen.height - sp.y;
                if (pirate || ghost)
                {
                    GUI.color = new Color(col.r, col.g, col.b, 0.85f);
                    GUI.DrawTexture(new Rect(sp.x - 9 * ui, y + 26 * ui, 18 * ui, 18 * ui), tRound);
                    GUI.color = Color.white;
                }
                Label(new Rect(sp.x - 250 * ui, y, 500 * ui, 28 * ui), text + "  " + Mathf.RoundToInt(s.pos.magnitude) + " m", tag, col);
            }
        }

        // ---------------- end of night ----------------

        void DrawEnd(bool won)
        {
            Dim(0.5f);
            float y = 40 + TopInset;
            string title = def.mode == Mode.Endless ? "THE LIGHT WENT OUT" : def.mode == Mode.Boss ? (won ? "VICTORY" : "DEFEATED") : won ? "DAWN" : "THE LIGHT FAILED";
            if (tracks.Count > 0 && !showMap && Btn(R(VW - 160, 30 + TopInset, 130, 64), "MAP", sBtnSmall)) showMap = true;
            Label(R(0, y, VW, 100), title, won ? new GUIStyle(sHuge) { fontSize = F(96) } : sBig, won ? Pal.H("FFD9A0") : Pal.H("FF7A6A"));
            Label(R(0, y + 100, VW, 40), NightTitle, sText, new Color(0.9f, 0.92f, 1f));
            float ty = y + 150;
            if ((def.mode == Mode.Campaign || def.mode == Mode.Boss) && won) { Stars(VW / 2, ty, 76, lastStars, def.stormMode); ty += 90; }
            if (def.mode == Mode.Endless || IsFair)
            {
                string big = def.mode == Mode.Endless ? lastScore + " ships" : lastScore.ToString("N0");
                Label(R(0, ty, VW, 80), big, sBig, Pal.H("FFE7A3"));
                if (lastBest) Label(R(0, ty + 72, VW, 40), "NEW BEST!", sText, Pal.H("8CFF9E"));
                ty += 116;
            }
            var line = new GUIStyle(sText) { fontSize = F(25) };
            string facts = "Home " + saved;
            if (rescued > 0) facts += "   Rescued " + rescued;
            if (pirateSunk > 0) facts += "   Pirates sunk " + pirateSunk;
            if (ghostsBanished > 0) facts += "   Ghosts " + ghostsBanished;
            if (krakensBeaten > 0) facts += "   Kraken " + krakensBeaten;
            facts += "   Wrecks " + Mathf.Min(strikes, 3);
            Label(R(20, ty, VW - 40, 40), facts, line);
            ty += 44;
            if (objectives.Count > 0 && (def.mode == Mode.Campaign || def.mode == Mode.Boss))
            {
                Label(R(20, ty, VW - 40, 36), "Goals " + objectivesDone + "/" + objectives.Count + (objectivesDone > 0 ? "  +" + objectivesDone * ObjectiveBonus + "c" : ""), line, Pal.H("A8FFD0"));
                ty += 40;
            }
            Label(R(0, ty, VW, 52), "+" + (lastReward + bonusCoins) + " coins" + ((def.mode == Mode.Campaign || def.mode == Mode.Boss) && !won ? " (half pay)" : ""), sMid, Pal.H("FFD36B"));
            ty += 54;
            Label(R(0, ty, VW, 34), "+" + xpGained + " XP" + (Ranks.Rank > rankBefore ? "   RANK UP: " + Ranks.Title + "!" : ""), new GUIStyle(sSmall) { fontStyle = FontStyle.Bold }, Ranks.Rank > rankBefore ? Pal.H("8CFF9E") : Pal.H("FFE7A3"));
            ty += 36;
            if (wearDone > 0) { Label(R(0, ty, VW, 30), "Lamp wear -" + wearDone + "%  (now " + Save.LampCond + "%)", new GUIStyle(sSmall) { fontSize = F(19) }, Pal.H("FFB060")); ty += 30; }
            foreach (var m in newMedals) { Label(R(0, ty, VW, 30), "MEDAL: " + m.name, new GUIStyle(sSmall) { fontSize = F(20), fontStyle = FontStyle.Bold }, Pal.H("FFD36B")); ty += 30; if (ty > VH - 430) break; }
            if (weeklyPrizeNow != null) { Label(R(0, ty, VW, 30), "PRIZE: \"" + weeklyPrizeNow.name + "\" unlocked (Style)", new GUIStyle(sSmall) { fontSize = F(20), fontStyle = FontStyle.Bold }, Pal.H("E0A8FF")); ty += 30; }
            if (lastLetter != null) { Label(R(0, ty, VW, 30), "A letter was found (see Collection)", new GUIStyle(sSmall) { fontSize = F(19) }, Pal.H("A8FFD0")); ty += 30; }

            float by = VH - 330 - BottomInset;
            bool last = night >= Levels.Nights.Length - 1;
            if (def.mode == Mode.Event)
            {
                var ev = SeasonEvent.Get(def.eventId);
                if (eventRewardNow) Label(R(0, by - 60, VW, 50), "EVENT COMPLETE! New beam and tower paint unlocked", sText, Pal.H("8CFF9E"));
                if (won && ev != null && def.eventNight < 2) { if (Btn(R(VW / 2 - 220, by, 440, 100), "NEXT EVENT NIGHT")) Load(ev.Night(def.eventNight + 1)); }
                else if (Btn(R(VW / 2 - 220, by, 440, 100), won ? "EVENT NIGHTS" : "TRY AGAIN")) { if (won) { GoMenu(); state = State.Events; } else Restart(); }
            }
            else if (def.mode == Mode.Coop)
            {
                if (Btn(R(VW / 2 - 220, by, 440, 100), "CO-OP MENU")) { GoMenu(); state = State.Coop; }
            }
            else if (def.mode == Mode.Campaign && !def.stormMode)
            {
                if (won && def.finale) { if (Btn(R(VW / 2 - 220, by, 440, 100), "THE MARY ROSE...")) { Save.EndingSeen = true; state = State.Ending; } }
                else if (won && !last) { if (Btn(R(VW / 2 - 220, by, 440, 100), "NEXT NIGHT")) LoadNight(night + 1); }
                else if (!won) { if (Btn(R(VW / 2 - 220, by, 440, 100), "TRY AGAIN")) LoadNight(night); }
            }
            else if (Btn(R(VW / 2 - 220, by, 440, 100), won && def.mode == Mode.Campaign ? "NEXT STORM" : "PLAY AGAIN"))
            {
                if (def.mode == Mode.Campaign && won && night < Levels.Nights.Length - 1 && Save.Stars(night + 1) >= 0) { night++; Load(Levels.StormVersion(night)); }
                else Restart();
            }
            float hw = 212;
            if (Btn(R(VW / 2 - 220, by + 116, hw, 84), "LIGHTHOUSE", sBtnSmall)) { GoMenu(); shopTab = 0; towerPreview = false; state = State.Shop; }
            if (def.mode == Mode.Endless || IsFair) { if (Btn(R(VW / 2 + 8, by + 116, hw, 84), "KEEPERS", sBtnSmall)) { ranksTab = def.mode == Mode.Weekly ? 1 : def.mode == Mode.Daily ? 0 : 2; GoMenu(); EnsureNet(); state = State.Ranks; } }
            else if (Btn(R(VW / 2 + 8, by + 116, hw, 84), "MENU", sBtnSmall)) GoMenu();
            if ((def.mode == Mode.Endless || IsFair) && Btn(R(VW / 2 - 160, by + 214, 320, 74), "MENU", sBtnSmall)) GoMenu();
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
                line = def.mode == Mode.Coop ? "Safe " + saved + "   Coins +" + earned + "   with " + (partnerName != "" ? partnerName : "...")
                    : "Safe " + saved + "   Coming " + remaining + (IsFair ? "   Score " + Score : "   Coins +" + earned);
            }
            Label(R(36, top + 54, VW - 190, 40), line, new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(23), wordWrap = false });
            if (noOil || lampCondAtStart < 40)
                Label(R(36, VH - 390 - BottomInset, VW - 72, 34), noOil ? "No oil: the lamp burns dim" : "Worn lamp: it sputters (repair it in the Lighthouse)", new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(20) }, Pal.H("FFB060"));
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

            if (playT < 8f && night == 0 && def.mode == Mode.Campaign && !def.stormMode)
                Label(R(30, VH * 0.36f, VW - 60, 160), "Drag left/right to turn, up/down to look near or far.\nThe beam only lights the sea where you look.\nHold it on a boat until the ring fills.", new GUIStyle(sText) { fontSize = F(28) }, new Color(1, 1, 1, Mathf.Clamp01(8f - playT)));
        }

        static readonly string[] VolNames = { "Volume", "Sea & weather", "Effects", "Radio" };

        void DrawSettings()
        {
            Dim(0.65f);
            float top = 30 + TopInset;
            Label(R(0, top, VW, 56), "SETTINGS", sMid, Pal.H("FFE7A3"));
            float y = top + 70;
            DrawNameField(y);
            y += 84;
            for (int i = 0; i < 4; i++)
            {
                float v = Save.Vol(i);
                Label(R(36, y, 230, 56), VolNames[i], new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(24) });
                if (Btn(R(260, y + 2, 70, 52), "-", sBtnSmall)) { Save.SetVol(i, Mathf.Round(v * 10f - 1f) / 10f); Sfx.I.ApplySettings(); }
                var bar = R(342, y + 18, VW - 342 - 112, 20);
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(bar, tRound);
                GUI.color = Pal.H("FFD36B"); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * v, bar.height), tRound);
                GUI.color = Color.white;
                if (Btn(R(VW - 100, y + 2, 70, 52), "+", sBtnSmall)) { Save.SetVol(i, Mathf.Round(v * 10f + 1f) / 10f); Sfx.I.ApplySettings(); }
                y += 62;
            }
            y += 8;
            float bw = (VW - 70) / 2f;
            if (Btn(R(30, y, bw, 78), "Vibration: " + (Save.Vibrate ? "ON" : "OFF"), sBtnSmall)) Save.Vibrate = !Save.Vibrate;
            if (Btn(R(40 + bw, y, bw, 78), "TUTORIAL", sBtnSmall)) StartTutorial();
            y += 94;
            DrawCloudPanel(y);
            Label(R(0, VH - 150 - BottomInset, VW, 32), "Version " + Application.version, new GUIStyle(sSmall) { fontSize = F(18) }, new Color(1, 1, 1, 0.5f));
            if (Btn(R(VW / 2 - 160, VH - 112 - BottomInset, 320, 84), "BACK", sBtnSmall)) state = State.Title;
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
            if (def.mode == Mode.Tutorial) StartTutorial();
            else if (def.mode == Mode.Coop) { GoMenu(); state = State.Coop; }
            else if (def.mode == Mode.Event) Load(SeasonEvent.Get(def.eventId).Night(def.eventNight));
            else if (def.mode == Mode.Campaign && def.stormMode) Load(Levels.StormVersion(night));
            else if (def.mode == Mode.Campaign) LoadNight(night);
            else if (def.mode == Mode.Boss) Load(Bosses.Make(def.boss));
            else if (def.mode == Mode.Daily) Load(Levels.Daily());
            else if (def.mode == Mode.Weekly) Load(Levels.Weekly());
            else Load(Levels.Endless(Random.Range(1, 999999)));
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
