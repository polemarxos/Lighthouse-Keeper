using UnityEngine;

namespace Lighthouse
{
    /// <summary>Every screen and the in-game HUD (IMGUI, scaled from a 720x1280 layout).</summary>
    public partial class GameManager
    {
        float ui = 1f, stylesFor = -1f;
        GUIStyle sText, sSmall, sMid, sBig, sHuge, sBtn, sBtnSmall, sBtnOff, sPanel, sLeft;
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

        void OnGUI()
        {
            BuildStyles();
            switch (state)
            {
                case State.Title: DrawTitle(); break;
                case State.Nights: DrawNights(); break;
                case State.Shop: DrawShop(); break;
                case State.Settings: DrawSettings(); break;
                case State.Intro: DrawIntro(); break;
                case State.Playing: DrawHud(); break;
                case State.Paused: DrawHud(); DrawPause(); break;
                case State.Dawn: DrawEnd(true); break;
                case State.Failed: DrawEnd(false); break;
            }
        }

        void CoinsLine(float y)
        {
            Label(R(0, y, VW, 40), "Coins " + Save.Coins.ToString("N0") + "     Stars " + Save.TotalStars + " / " + Levels.Nights.Length * 3, sSmall, Pal.H("FFD36B"));
        }

        void DrawTitle()
        {
            Dim(0.25f);
            float y = VH * 0.1f + TopInset;
            Label(R(0, y, VW, 100), "LIGHTHOUSE", sBig, Pal.H("FFE7A3"));
            Label(R(0, y + 85, VW, 130), "KEEPER", sHuge, Color.white);
            Label(R(0, y + 215, VW, 44), GameInfo.Tagline, sSmall, new Color(0.8f, 0.87f, 1f));

            float by = VH * 0.58f;
            if (Btn(R(VW / 2 - 220, by, 440, 110), "PLAY")) state = State.Nights;
            if (Btn(R(VW / 2 - 220, by + 130, 440, 96), "UPGRADES")) state = State.Shop;
            if (Btn(R(VW / 2 - 220, by + 246, 440, 96), "SETTINGS")) state = State.Settings;
            CoinsLine(VH - 80 - BottomInset);
        }

        void DrawNights()
        {
            Dim(0.55f);
            float top = 40 + TopInset;
            Label(R(0, top, VW, 60), Levels.Region.ToUpper(), sMid, Pal.H("FFE7A3"));
            CoinsLine(top + 62);
            float cw = (VW - 90) / 2f, ch = 150f;
            for (int i = 0; i < Levels.Nights.Length; i++)
            {
                int col = i % 2, row = i / 2;
                var r = R(30 + col * (cw + 30), top + 130 + row * (ch + 18), cw, ch);
                bool open = Save.Unlocked(i);
                GUI.Box(r, GUIContent.none, sPanel);
                if (open && GUI.Button(r, GUIContent.none, GUIStyle.none)) { Sfx.I.Play("ui", 0.5f); LoadNight(i); }
                float x = 30 + col * (cw + 30), yy = top + 130 + row * (ch + 18);
                Label(R(x, yy + 12, cw, 40), "Night " + (i + 1), sSmall, open ? Pal.H("FFD36B") : new Color(1, 1, 1, 0.35f));
                Label(R(x + 8, yy + 46, cw - 16, 44), open ? Levels.Nights[i].name : "Locked", new GUIStyle(sText) { fontSize = F(27), fontStyle = FontStyle.Bold }, open ? Color.white : new Color(1, 1, 1, 0.35f));
                if (open) Stars(x + cw / 2f, yy + 96, 40, Mathf.Max(0, Save.Stars(i)));
            }
            if (Btn(R(VW / 2 - 160, VH - 120 - BottomInset, 320, 90), "BACK", sBtnSmall)) state = State.Title;
        }

        void DrawShop()
        {
            Dim(0.6f);
            float top = 40 + TopInset;
            Label(R(0, top, VW, 60), "UPGRADES", sMid, Pal.H("FFE7A3"));
            CoinsLine(top + 62);
            float y = top + 130;
            var name = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(30), fontStyle = FontStyle.Bold };
            var desc = new GUIStyle(sText) { alignment = TextAnchor.UpperLeft, fontSize = F(21) };
            foreach (var u in UpgradeInfo.All)
            {
                int lvl = Save.Level(u.id);
                GUI.Box(R(24, y, VW - 48, 170), GUIContent.none, sPanel);
                Label(R(48, y + 14, VW - 300, 44), u.name, name);
                Label(R(48, y + 60, VW - 300, 60), u.desc, desc, new Color(0.8f, 0.86f, 0.95f));
                for (int p = 0; p < u.max; p++)
                {
                    GUI.color = p < lvl ? Pal.H("FFD36B") : new Color(1, 1, 1, 0.2f);
                    GUI.DrawTexture(R(48 + p * 44, y + 128, 34, 18), tRound);
                }
                GUI.color = Color.white;
                if (lvl >= u.max) Label(R(VW - 250, y + 50, 210, 70), "MAX", sMid, Pal.H("8CFF9E"));
                else
                {
                    int cost = u.Cost(lvl);
                    bool can = Save.Coins >= cost;
                    if (GUI.Button(R(VW - 250, y + 40, 210, 90), cost + " c", can ? sBtnSmall : new GUIStyle(sBtnOff) { fontSize = F(26) }) && can)
                    {
                        Save.Coins -= cost;
                        Save.SetLevel(u.id, lvl + 1);
                        Sfx.I.Play("coin", 0.7f);
                    }
                }
                y += 186;
            }
            if (Btn(R(VW / 2 - 160, VH - 120 - BottomInset, 320, 90), "BACK", sBtnSmall)) state = State.Title;
        }

        void DrawSettings()
        {
            Dim(0.6f);
            float top = 60 + TopInset;
            Label(R(0, top, VW, 60), "SETTINGS", sMid, Pal.H("FFE7A3"));
            float y = top + 140;
            if (Btn(R(VW / 2 - 220, y, 440, 100), "Sound: " + (Save.Sound ? "ON" : "OFF"))) { Save.Sound = !Save.Sound; Sfx.I.ApplySettings(); }
            if (Btn(R(VW / 2 - 220, y + 120, 440, 100), "Vibration: " + (Save.Vibrate ? "ON" : "OFF"))) Save.Vibrate = !Save.Vibrate;
            Label(R(40, y + 270, VW - 80, 300),
                "<b>How to play</b>\nYou stand in the lamp room. Drag to look around: the beam shines where you look. Hold it on a boat until its ring fills: it locks on and steers for the harbour.\nA locked boat's ring slowly empties in the dark. Light it again before it runs out.\nBoats left in the dark drift onto the rocks. Listen for bells and horns. 3 wrecks and the night is lost.\nPirates (black sails): keep them OUT of the light.",
                new GUIStyle(sText) { fontSize = F(24) }, new Color(0.85f, 0.9f, 1f));
            Label(R(0, VH - 200 - BottomInset, VW, 40), "Version " + Application.version, sSmall, new Color(1, 1, 1, 0.5f));
            if (Btn(R(VW / 2 - 160, VH - 130 - BottomInset, 320, 90), "BACK", sBtnSmall)) state = State.Title;
        }

        void DrawIntro()
        {
            Dim(0.45f);
            float y = VH * 0.16f + TopInset;
            Label(R(0, y, VW, 50), "NIGHT " + (night + 1), sMid, Pal.H("FFD36B"));
            Label(R(20, y + 55, VW - 40, 90), def.name, sBig, Color.white);
            GUI.Box(R(40, y + 170, VW - 80, 300), GUIContent.none, sPanel);
            Label(R(70, y + 190, VW - 140, 40), "Keeper's log", new GUIStyle(sText) { fontSize = F(22), fontStyle = FontStyle.Italic, alignment = TextAnchor.UpperLeft }, Pal.H("FFD36B"));
            Label(R(70, y + 228, VW - 140, 230), def.log, sLeft, new Color(0.9f, 0.93f, 1f));

            string ships = def.fishing + " fishing boats";
            if (def.freighters > 0) ships += ", " + def.freighters + " freighters";
            if (def.pirates > 0) ships += ", " + def.pirates + " pirates";
            Label(R(30, y + 490, VW - 60, 80), "Tonight: " + ships, sSmall, new Color(0.8f, 0.87f, 1f));
            if (Save.Stars(night) >= 0) Stars(VW / 2, y + 570, 50, Save.Stars(night));

            if (Btn(R(VW / 2 - 220, VH - 290 - BottomInset, 440, 120), "LIGHT THE LAMP")) { state = State.Playing; Sfx.I.Play("chime", 0.6f, 0.8f); }
            if (Btn(R(VW / 2 - 160, VH - 150 - BottomInset, 320, 90), "BACK", sBtnSmall)) { GoMenu(); state = State.Nights; }
        }

        void DrawHud()
        {
            float top = 20 + TopInset;
            GUI.Box(R(16, top, VW - 150, 104), GUIContent.none, sPanel);
            Label(R(36, top + 8, VW - 190, 40), "Night " + (night + 1) + "  " + def.name, new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(26), fontStyle = FontStyle.Bold }, Pal.H("FFE7A3"));
            int remaining = order.Count - spawned;
            foreach (var s in ships) if (s.Active) remaining++;
            Label(R(36, top + 54, VW - 190, 40), "Safe " + saved + "   Coming " + remaining + "   Coins +" + earned, new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = F(23) });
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

            if (playT < 6f && night == 0)
                Label(R(30, VH * 0.36f, VW - 60, 120), "Drag to look around: the beam shines where you look.\nHold it on a boat until the ring fills.", new GUIStyle(sText) { fontSize = F(28) }, new Color(1, 1, 1, Mathf.Clamp01(6f - playT)));
        }

        void DrawPause()
        {
            Dim(0.6f);
            Label(R(0, VH * 0.25f, VW, 90), "PAUSED", sBig);
            float y = VH * 0.42f;
            if (Btn(R(VW / 2 - 220, y, 440, 110), "RESUME")) state = State.Playing;
            if (Btn(R(VW / 2 - 220, y + 130, 440, 96), "RESTART NIGHT")) LoadNight(night);
            if (Btn(R(VW / 2 - 220, y + 246, 440, 96), "MENU")) GoMenu();
        }

        void DrawEnd(bool won)
        {
            Dim(0.45f);
            float y = VH * 0.16f + TopInset;
            Label(R(0, y, VW, 110), won ? "DAWN" : "THE LIGHT FAILED", won ? sHuge : sBig, won ? Pal.H("FFD9A0") : Pal.H("FF7A6A"));
            Label(R(0, y + 120, VW, 50), "Night " + (night + 1) + ": " + def.name, sText, new Color(0.9f, 0.92f, 1f));
            if (won) Stars(VW / 2, y + 190, 90, lastStars);
            float ty = y + 310;
            Label(R(0, ty, VW, 44), "Ships brought home: " + saved, sText);
            if (pirateSunk > 0) Label(R(0, ty + 46, VW, 44), "Pirate ships sunk: " + pirateSunk, sText);
            Label(R(0, ty + 92, VW, 44), "Wrecks: " + strikes + " / 3", sText);
            Label(R(0, ty + 150, VW, 56), "+" + lastReward + " coins" + (won ? "" : " (half pay)"), sMid, Pal.H("FFD36B"));

            float by = VH - 420 - BottomInset;
            bool last = night >= Levels.Nights.Length - 1;
            if (won && !last) { if (Btn(R(VW / 2 - 220, by, 440, 110), "NEXT NIGHT")) LoadNight(night + 1); }
            else if (won) Label(R(0, by, VW, 110), "You kept the light through every night of the " + Levels.Region + ". More coasts coming soon!", sSmall, Pal.H("FFE7A3"));
            else if (Btn(R(VW / 2 - 220, by, 440, 110), "TRY AGAIN")) LoadNight(night);
            if (Btn(R(VW / 2 - 220, by + 128, 440, 96), "UPGRADES")) { GoMenu(); state = State.Shop; }
            if (Btn(R(VW / 2 - 220, by + 242, 440, 96), "MENU")) GoMenu();
        }
    }
}
