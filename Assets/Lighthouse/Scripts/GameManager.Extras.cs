using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    /// <summary>
    /// Everything a night offers besides boats: objectives, lamp chores, bottles and crates,
    /// signal flares, the radio, lifeboat station and harbour guns, preparation, challenge
    /// modifiers, boss behaviour, stats, medals, XP and ranks.
    /// </summary>
    public partial class GameManager
    {
        // ---------------- objectives ----------------

        enum Obj { NoRaid, SaveLiners, RescueAll, BanishAll, NoWreck, NoLost, LightOn, Flotsam, SinkPirates }
        static readonly Dictionary<Obj, string> ObjText = new Dictionary<Obj, string>
        {
            { Obj.NoRaid, "No pirate reaches the harbour" }, { Obj.SaveLiners, "Bring every liner home" },
            { Obj.RescueAll, "Rescue every sailor" }, { Obj.BanishAll, "Banish every ghost" },
            { Obj.NoWreck, "No wrecks" }, { Obj.NoLost, "Never lose a lock" },
            { Obj.LightOn, "Never let the light go out" }, { Obj.Flotsam, "Collect 2 bottles or crates" },
            { Obj.SinkPirates, "Let the rocks take 2 pirates" },
        };
        readonly List<Obj> objectives = new List<Obj>();
        int raids, linersLost, sailorsLost, ghostsLeft, locksLost, flotsamGot, objectivesDone;
        bool lightWentOut;
        const int ObjectiveBonus = 30;

        void PickObjectives()
        {
            objectives.Clear();
            var pool = new List<Obj> { Obj.NoWreck, Obj.NoLost, Obj.Flotsam };
            if (def.pirates > 0) pool.Add(Obj.NoRaid);
            if (def.pirates >= 2) pool.Add(Obj.SinkPirates);
            if (def.liners > 0) pool.Add(Obj.SaveLiners);
            if (def.rescue > 0) pool.Add(Obj.RescueAll);
            if (def.ghosts > 0) pool.Add(Obj.BanishAll);
            if (def.clockwork) pool.Add(Obj.LightOn);
            var r = new System.Random(def.seed * 13 + 5);
            while (objectives.Count < 2 && pool.Count > 0)
            {
                int i = r.Next(pool.Count);
                objectives.Add(pool[i]);
                pool.RemoveAt(i);
            }
        }

        bool ObjDone(Obj o, bool won)
        {
            switch (o)
            {
                case Obj.NoRaid: return raids == 0;
                case Obj.SaveLiners: return won && linersLost == 0;
                case Obj.RescueAll: return won && sailorsLost == 0 && rescued >= def.rescue;
                case Obj.BanishAll: return ghostsBanished >= def.ghosts;
                case Obj.NoWreck: return won && strikes == 0;
                case Obj.NoLost: return won && locksLost == 0;
                case Obj.LightOn: return won && !lightWentOut;
                case Obj.Flotsam: return flotsamGot >= 2;
                case Obj.SinkPirates: return pirateSunk >= 2;
            }
            return false;
        }

        // ---------------- lamp chores ----------------

        float grime, reservoir = 1f, wickT, assistT, wiperT;
        bool wickSmoking;
        string choreHold; float choreHoldT;
        int wickTaps;
        // preparation bought before the night
        bool prepReinforce, prepFlare, prepWick, prepOil;

        string ChoreNeeded
        {
            get
            {
                if (wickSmoking) return "TRIM WICK";
                if (reservoir < 0.25f) return "POUR OIL";
                if (grime > 0.3f) return "WIPE GLASS";
                return null;
            }
        }

        float ChoreFactor => (1f - 0.55f * grime) * (wickSmoking && Mathf.PerlinNoise(Time.time * 6f, 3.3f) > 0.5f ? 0.35f : 1f) * (reservoir <= 0f ? 0.3f : 1f);

        void UpdateChores(float dt)
        {
            grime = Mathf.Min(1f, grime + dt * (StormNow ? 0.011f : 0.0045f) * (1f - 0.25f * Save.Level(Upgrade.SaltGlass)));
            int wiper = Save.Level(Upgrade.Wiper);
            if (wiper > 0)
            {
                wiperT += dt;
                if (wiperT >= 50f - 10f * wiper) { wiperT = 0f; if (grime > 0.05f) { grime = 0f; Sfx.I.Play("crank", 0.35f, 1.8f); } }
            }
            reservoir = Mathf.Max(0f, reservoir - dt / (prepOil ? 300f : 150f));
            if (!prepWick && !wickSmoking)
            {
                wickT -= dt;
                if (wickT <= 0f) { wickSmoking = true; wickTaps = 0; Banner("THE WICK IS SMOKING: TRIM IT"); }
            }
            // holding a chore button
            if (choreHold != null)
            {
                choreHoldT += dt;
                if (choreHold == "WIPE GLASS") grime = Mathf.Max(0f, grime - dt * 0.9f);
                if (choreHold == "POUR OIL") reservoir = Mathf.Min(1f, reservoir + dt * 0.7f);
                if (choreHoldT > 1.2f && (choreHold == "WIPE GLASS" && grime <= 0.01f || choreHold == "POUR OIL" && reservoir >= 0.99f))
                { Stats.Add("chores"); choreHold = null; Sfx.I.Play("ui", 0.5f, 1.4f); }
                if (!ChoreButtonHeld()) choreHold = null;
            }
            // the assistant keeper helps
            int asst = Save.Level(Upgrade.Assistant);
            if (asst > 0)
            {
                if (def.clockwork) energy = Mathf.Min(1f, energy + dt * 0.012f * asst);
                if (ChoreNeeded != null)
                {
                    assistT += dt;
                    if (assistT > 9f / asst)
                    {
                        assistT = 0f;
                        if (wickSmoking) { wickSmoking = false; wickT = 70f + Random.value * 60f; }
                        else if (reservoir < 0.25f) reservoir = 1f;
                        else grime = 0f;
                        Pop("The assistant did a chore", new Vector2(0, 6f), Pal.H("C8E0FF"));
                    }
                }
                else assistT = 0f;
            }
        }

        bool ChoreButtonHeld() => HeldIn(ChoreRect(), KeyCode.C);

        /// <summary>Is any finger (or the mouse, or a key) holding this HUD rectangle?</summary>
        bool HeldIn(Rect r, KeyCode key)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var tc = Input.GetTouch(i);
                if (tc.phase == TouchPhase.Ended || tc.phase == TouchPhase.Canceled) continue;
                if (r.Contains(new Vector2(tc.position.x, Screen.height - tc.position.y))) return true;
            }
            if (Input.touchCount == 0 && Input.GetMouseButton(0))
                return r.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
            return Input.GetKey(key);
        }

        void ChorePress()
        {
            var c = ChoreNeeded;
            if (c == null) return;
            if (c == "TRIM WICK")
            {
                wickTaps++;
                Sfx.I.Play("crank", 0.6f, 1.6f);
                if (wickTaps >= 3) { wickSmoking = false; wickT = 70f + Random.value * 60f; Stats.Add("chores"); Sfx.I.Play("ui", 0.5f, 1.4f); }
            }
            else { choreHold = c; choreHoldT = 0f; Sfx.I.Play("ui", 0.4f, 0.8f); }
        }

        // ---------------- bottles and crates ----------------

        class Floater { public Vector2 p; public bool bottle; public float t, progress; public GameObject go; public Renderer glow; }
        readonly List<Floater> floaters = new List<Floater>();
        float floatT;
        static Mesh bottleMesh, crateMesh, floatGlow;
        string lastLetter;

        void SpawnFloater()
        {
            if (bottleMesh == null)
            {
                var b = new MB();
                Kit.Cone(b, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, 80), Vector3.one), 6, 0.12f, 0.12f, 0.4f, Pal.H("3E8A5A"), 0.05f, 1);
                Kit.Cone(b, Matrix4x4.TRS(new Vector3(-0.4f, 0.07f, 0), Quaternion.Euler(0, 0, 80), Vector3.one), 6, 0.05f, 0.05f, 0.14f, Pal.H("8A6A4A"), 0.05f, 2);
                bottleMesh = b.Build("bottle");
                var c = new MB();
                Kit.Box(c, Matrix4x4.Translate(new Vector3(0, 0.1f, 0)), new Vector3(0.6f, 0.4f, 0.6f), Pal.H("8A6238"));
                Kit.Box(c, Matrix4x4.Translate(new Vector3(0, 0.1f, 0)), new Vector3(0.62f, 0.08f, 0.62f), Pal.H("5A3E22"));
                crateMesh = c.Build("crate");
                var g = new MB();
                Kit.Ico(g, Matrix4x4.identity, 1, new Color(0.25f, 0.35f, 0.3f), 0f, 0f, 1);
                floatGlow = g.Build("floatglow");
            }
            for (int tries = 0; tries < 30; tries++)
            {
                var p = new Vector2((-6f + Random.value * 12f) * World.S, (7f + Random.value * 14f) * World.S);
                bool ok = true;
                foreach (var r in world.reefs) if ((r.p - p).magnitude < r.r + 3f) { ok = false; break; }
                if (!ok) continue;
                bool bottle = Random.value < 0.45f;
                var go = World.MeshObj(bottle ? "Bottle" : "Crate", bottle ? bottleMesh : crateMesh, World.Lit, shipRoot);
                go.transform.localScale = Vector3.one * 2.2f;
                var gl = World.MeshObj("Glow", floatGlow, World.Glow, go.transform);
                gl.transform.localScale = Vector3.one * 0.7f;
                floaters.Add(new Floater { p = p, bottle = bottle, go = go, glow = gl.GetComponent<Renderer>() });
                return;
            }
        }

        void UpdateFloaters(float dt)
        {
            floatT -= dt;
            if (floatT <= 0f && def.mode != Mode.Boss) { floatT = def.theme == "summer" ? 9f + Random.value * 6f : 25f + Random.value * 20f; SpawnFloater(); }
            for (int i = floaters.Count - 1; i >= 0; i--)
            {
                var f = floaters[i];
                f.t += dt;
                bool lit = InBeam(f.p, 1.2f) || FlareLights(f.p);
                f.progress = lit ? f.progress + dt / 1.2f : Mathf.Max(0f, f.progress - dt * 0.5f);
                float y = world.SeaHeight(f.p.x, f.p.y, Time.time);
                f.go.transform.position = new Vector3(f.p.x, y, f.p.y);
                f.go.transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f + i) * 12f, f.t * 10f, Mathf.Cos(Time.time + i) * 10f);
                f.glow.enabled = Mathf.Repeat(Time.time + i * 0.37f, 1.6f) < 0.8f || lit;
                if (f.progress >= 1f)
                {
                    flotsamGot++;
                    if (f.bottle)
                    {
                        Stats.Add("bottles");
                        int li = Letters.FindNext();
                        lastLetter = li >= 0 ? Letters.All[li] : null;
                        Pop(li >= 0 ? "MESSAGE IN A BOTTLE! (letter " + (li + 1) + ")" : "AN EMPTY BOTTLE +10", f.p, Pal.H("A8FFD0"));
                        if (li < 0) earned += 10;
                    }
                    else
                    {
                        Stats.Add("crates");
                        int c = 15 + Random.Range(0, 16);
                        earned += c;
                        Pop("CRATE +" + c, f.p, Pal.H("FFD36B"));
                    }
                    Sfx.I.Play("coin", 0.7f, 1f, Pan(f.p));
                    Destroy(f.go);
                    floaters.RemoveAt(i);
                }
                else if (f.t > 45f) { Destroy(f.go); floaters.RemoveAt(i); }
            }
        }

        void ClearFloaters()
        {
            ClearKrakens();
            foreach (var f in floaters) if (f.go != null) Destroy(f.go);
            floaters.Clear();
        }

        // ---------------- flares ----------------

        int flaresLeft;
        float flareT;
        Vector2 flareAt;
        GameObject flareGo;
        Light flareLight;
        const float FlareRadius = 16f;

        bool FlareLights(Vector2 p) => flareT > 0f && (p - flareAt).magnitude < FlareRadius;

        void FireFlare()
        {
            if (flaresLeft <= 0 || flareT > 0f) return;
            flaresLeft--;
            flareT = 4.5f;
            flareAt = new Vector2(Mathf.Sin(beamYaw * Mathf.Deg2Rad), Mathf.Cos(beamYaw * Mathf.Deg2Rad)) * AimDist;
            Stats.Add("flares");
            Sfx.I.Play("flare", 0.9f);
            if (flareGo == null)
            {
                flareGo = new GameObject("Flare");
                flareLight = flareGo.AddComponent<Light>();
                flareLight.type = LightType.Point;
                flareLight.color = Pal.H("FF5A3A");
                flareLight.range = FlareRadius * 2.4f;
                flareLight.shadows = LightShadows.None;
                var g = new MB();
                Kit.Ico(g, Matrix4x4.identity, 1, new Color(1f, 0.45f, 0.3f), 0f, 0f, 1);
                World.MeshObj("Spark", g.Build("spark"), World.Glow, flareGo.transform).transform.localScale = Vector3.one * 1.6f;
            }
            flareGo.SetActive(true);
        }

        void UpdateFlare(float dt)
        {
            if (flareGo == null) return;
            if (flareT > 0f)
            {
                flareT -= dt;
                float k = 1f - flareT / 4.5f;
                flareGo.transform.position = new Vector3(flareAt.x, Mathf.Lerp(26f, 6f, k), flareAt.y);
                flareLight.intensity = 6f * Mathf.Clamp01(flareT);
            }
            else if (flareGo.activeSelf) flareGo.SetActive(false);
        }

        // ---------------- radio + compass ----------------

        string radioText;
        float radioT;

        static string Compass(Vector2 p)
        {
            string[] n = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
            float yaw = Mathf.Repeat(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg, 360f);
            return n[Mathf.RoundToInt(yaw / 45f) % 8];
        }

        static string Heading(float yaw)
        {
            string[] n = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            yaw = Mathf.Repeat(yaw, 360f);
            return n[Mathf.RoundToInt(yaw / 45f) % 8] + " " + Mathf.RoundToInt(yaw) + "°";
        }

        void Radio(string text)
        {
            if (Save.Level(Upgrade.Radio) <= 0) return;
            radioText = "RADIO: " + text;
            radioT = 4f;
            Sfx.I.Play("radio", 0.35f);
        }

        // ---------------- night setup / teardown ----------------

        int lifeboatsLeft, gunsLeft, lockedOnceStat;
        float bossSpawnT;
        Ship galleon;
        int xpGained, rankBefore;
        List<Medal> newMedals = new List<Medal>();

        /// <summary>Applies challenge modifiers to a freshly loaded night (call from Load).</summary>
        void ApplyModifiers()
        {
            if (IsFair || def.mode == Mode.Tutorial || def.mode == Mode.Coop) return; // the Daily is the same for everyone
            if (Modifier.Is("rough")) def.drift *= 1.35f;
            if (Modifier.Is("fog")) def.fog += 3;
        }

        void ResetExtras()
        {
            PickObjectives();
            raids = linersLost = sailorsLost = locksLost = flotsamGot = objectivesDone = 0;
            lightWentOut = false;
            grime = 0f; reservoir = 1f; wickT = 60f + Random.value * 60f; wickSmoking = false; choreHold = null; assistT = 0f;
            prepReinforce = prepFlare = prepWick = prepOil = false;
            ClearFloaters();
            floatT = 15f + Random.value * 10f;
            flareT = 0f;
            radioT = 0f;
            galleon = null;
            bossSpawnT = 12f;
            newMedals.Clear();
        }

        void BeginExtras()
        {
            flaresLeft = IsGuest ? 0 : Save.Level(Upgrade.Flares) + (prepFlare ? 1 : 0);
            lifeboatsLeft = Save.Level(Upgrade.Lifeboat);
            gunsLeft = Save.Level(Upgrade.Guns);
            ghostsLeft = def.ghosts;
            if (def.mode == Mode.Boss && def.boss == 3)
            {
                galleon = new Ship(ShipKind.Ghost, Vector2.zero, 0, shipRoot, mpb);
                galleon.MakeBoss();
                ships.Add(galleon);
            }
            if (def.mode == Mode.Boss && def.boss == 0)
                foreach (var r in world.reefs) if (r.whale) { r.r = 3.2f; }
            BeginKrakens();
        }

        void UpdateExtras(float dt)
        {
            if (def.mode == Mode.Coop) { UpdateFlare(dt); return; } // co-op: no chores or flotsam, just the bay
            UpdateChores(dt);
            UpdateFloaters(dt);
            UpdateFlare(dt);
            radioT = Mathf.Max(0f, radioT - dt);
            if (def.clockwork && energy <= 0f) lightWentOut = true;

            if (def.mode == Mode.Boss)
            {
                // the hurricane: the wind never stops and slowly turns
                if (def.boss == 2) { gustT = 12f * 0.5f; gustDir = new Vector2(Mathf.Cos(playT * 0.15f), Mathf.Sin(playT * 0.15f) * 0.4f) * 0.8f * World.S; }
                // the galleon keeps sending little ghosts while it sails
                if (def.boss == 3 && galleon != null && galleon.Active)
                {
                    bossSpawnT -= dt;
                    if (bossSpawnT <= 0f)
                    {
                        bossSpawnT = 16f;
                        var g = new Ship(ShipKind.Ghost, galleon.pos, 0, shipRoot, mpb);
                        ships.Add(g);
                        Sfx.I.Play("ghost", 0.5f, 0.8f, Pan(galleon.pos));
                    }
                }
            }
        }

        /// <summary>Called for every ship event before the normal handling. Returns true if the event was absorbed.</summary>
        bool PreEvent(Ship s, int ev)
        {
            if (ev == 2 && s.Friendly && lifeboatsLeft > 0)
            {
                lifeboatsLeft--;
                Pop("LIFEBOAT SAVED THE CREW!", s.pos, Pal.H("8CC8FF"));
                Sfx.I.Play("crash", 0.7f, 1f, Pan(s.pos));
                Sfx.I.Play("bell", 0.4f, 1.3f, Pan(s.pos));
                return true;
            }
            if (ev == 3 && s.kind == ShipKind.Pirate && gunsLeft > 0)
            {
                gunsLeft--;
                pirateSunk++;
                Pop("HARBOUR GUNS DROVE THEM OFF!", s.pos, Pal.H("FFD36B"));
                Sfx.I.Play("boom", 0.9f, 1f, Pan(s.pos));
                return true;
            }
            return false;
        }

        void PostEvent(Ship s, int ev)
        {
            switch (ev)
            {
                case 1:
                    if (s.Friendly && Save.Level(Upgrade.Radio) >= 1 && s.stateT <= 0f) { }
                    break;
                case 2:
                    if (s.kind == ShipKind.Pirate) Stats.Add("pirates");
                    else { Stats.Add("wrecks"); if (s.kind == ShipKind.Liner) linersLost++; }
                    break;
                case 3:
                    if (s.kind == ShipKind.Pirate) raids++;
                    else
                    {
                        Stats.Add("saved");
                        if (s.kind == ShipKind.Liner) Stats.Add("liners");
                        if (s.kind == ShipKind.Rescue && s.picked) Stats.Add("rescued");
                        if (s.nameIdx >= 0) ShipNames.MarkSaved(s.nameIdx);
                        Stats.Add("type_" + (int)s.kind);
                    }
                    break;
                case 5: locksLost++; break;
                case 7:
                    Stats.Add("ghosts");
                    if (s.boss) { Pop("THE GALLEON IS BANISHED!", s.pos, Pal.H("A8FFD0")); Banner("THE GHOST GALLEON IS GONE"); }
                    break;
                case 9: sailorsLost++; break;
            }
        }

        void OnSpawned(Ship s)
        {
            if (s.Friendly && def.theme == "winter")
            {
                Color[] festive = { Pal.H("FF4A4A"), Pal.H("4AFF7A"), Pal.H("FFD24A"), Pal.H("6AB0FF"), Pal.H("FF7AE0") };
                s.SetLightTint(festive[Random.Range(0, festive.Length)], mpb);
            }
            if (s.Friendly)
            {
                s.nameIdx = Random.Range(0, ShipNames.All.Length);
                Radio(s.spec.name + " '" + ShipNames.All[s.nameIdx] + "', " + Compass(s.pos));
            }
        }

        void DangerCall(Ship s)
        {
            if (Save.Level(Upgrade.Radio) >= 2) Radio("Mayday! " + s.spec.name + " near the rocks, " + Compass(s.pos) + "!");
        }

        /// <summary>End of night bookkeeping: objectives, XP, ranks, stats and medals. Returns bonus coins.</summary>
        int FinishExtras(bool won, float mult)
        {
            objectivesDone = 0;
            if (def.mode == Mode.Campaign || def.mode == Mode.Boss)
                foreach (var o in objectives) if (ObjDone(o, won)) objectivesDone++;
            Stats.Add("objectives", objectivesDone);
            Stats.Add("played");
            Stats.Max("bestnight", saved);
            if (won)
            {
                Stats.Add("nights");
                if (strikes == 0) Stats.Add("perfect");
                if (Modifier.ActiveCount >= 3 && !IsFair) Stats.Add("hardwin");
            }
            if (def.mode == Mode.Boss && won) { Stats.Add("bosses"); Bosses.MarkDone(def.boss); }

            rankBefore = Ranks.Rank;
            xpGained = Mathf.RoundToInt((saved * 10 + objectivesDone * 30 + (won ? 50 + lastStars * 20 : 10) + ghostsBanished * 10 + pirateSunk * 10) * mult);
            Ranks.XP += xpGained;
            int bonus = objectivesDone * ObjectiveBonus;
            for (int r = rankBefore + 1; r <= Ranks.Rank; r++) bonus += Ranks.RewardCoins(r);
            Stats.Flush();
            newMedals = Medal.CheckAll();
            return bonus;
        }
    }
}
