using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    /// <summary>Lifetime counters (PlayerPrefs) used by medals, ranks and the ship's log.</summary>
    public static class Stats
    {
        public static int Get(string k) => PlayerPrefs.GetInt("st_" + k, 0);
        public static void Add(string k, int n = 1) { PlayerPrefs.SetInt("st_" + k, Get(k) + n); }
        public static void Max(string k, int v) { if (v > Get(k)) PlayerPrefs.SetInt("st_" + k, v); }
        public static void Flush() => PlayerPrefs.Save();
    }

    // ---------------- medals ----------------

    public class Medal
    {
        public string id, name, desc;
        public Func<bool> test;
        public bool Earned => PlayerPrefs.GetInt("medal_" + id, 0) == 1;
        public void Give() { PlayerPrefs.SetInt("medal_" + id, 1); PlayerPrefs.Save(); }

        static Medal M(string id, string name, string desc, Func<bool> t) => new Medal { id = id, name = name, desc = desc, test = t };
        static Func<bool> S(string k, int n) => () => Stats.Get(k) >= n;

        public static readonly Medal[] All =
        {
            M("first", "First Light", "Finish your first night", S("nights", 1)),
            M("night10", "Night Watch", "Finish 10 nights", S("nights", 10)),
            M("night40", "Every Coast", "Finish 40 nights", S("nights", 40)),
            M("night100", "Old Salt", "Finish 100 nights", S("nights", 100)),
            M("save50", "Harbour Light", "Bring 50 boats home", S("saved", 50)),
            M("save250", "Guiding Star", "Bring 250 boats home", S("saved", 250)),
            M("save1000", "Thousand Lights", "Bring 1,000 boats home", S("saved", 1000)),
            M("perfect1", "Not a Scratch", "Finish a night with no wrecks", S("perfect", 1)),
            M("perfect10", "Spotless", "10 nights with no wrecks", S("perfect", 10)),
            M("stars30", "Bright Keeper", "Earn 30 stars", () => Save.TotalStars >= 30),
            M("stars120", "All the Stars", "Earn all 120 stars", () => Save.TotalStars >= 120),
            M("region1", "Fjord Keeper", "Finish the Northern Fjords", () => Save.Stars(9) >= 0),
            M("region2", "Cornish Keeper", "Finish the Cornwall Cliffs", () => Save.Stars(19) >= 0),
            M("region3", "Island Keeper", "Finish the Tropic Isles", () => Save.Stars(29) >= 0),
            M("ending", "All Forty Home", "Finish the story", () => Save.Stars(39) >= 0),
            M("rescue1", "Man Overboard", "Rescue a sailor", S("rescued", 1)),
            M("rescue25", "Lifesaver", "Rescue 25 sailors", S("rescued", 25)),
            M("pirate1", "Wrecker's Justice", "Let the rocks take a pirate", S("pirates", 1)),
            M("pirate50", "Pirate Bane", "Sink 50 pirate ships", S("pirates", 50)),
            M("ghost1", "Ghost Light", "Banish a ghost ship", S("ghosts", 1)),
            M("ghost50", "Ghost Hunter", "Banish 50 ghost ships", S("ghosts", 50)),
            M("whale10", "Whale Watcher", "See 10 whales surface", S("whales", 10)),
            M("liner10", "Ocean Liners", "Bring 10 liners home", S("liners", 10)),
            M("flare1", "Up She Goes", "Fire a signal flare", S("flares", 1)),
            M("flare50", "Fireworks", "Fire 50 flares", S("flares", 50)),
            M("bottle1", "Message in a Bottle", "Find a bottle", S("bottles", 1)),
            M("bottle20", "Every Letter", "Find all 20 letters", () => Letters.Found >= Letters.All.Length),
            M("crate25", "Beachcomber", "Collect 25 crates", S("crates", 25)),
            M("chore50", "Elbow Grease", "Do 50 lamp chores", S("chores", 50)),
            M("objective10", "Goal Getter", "Complete 10 night objectives", S("objectives", 10)),
            M("objective50", "Overachiever", "Complete 50 night objectives", S("objectives", 50)),
            M("endless25", "Long Night", "Save 25 ships in one Endless Night", () => Save.EndlessBest >= 25),
            M("endless75", "Endless Keeper", "Save 75 ships in one Endless Night", () => Save.EndlessBest >= 75),
            M("daily7", "Week of Nights", "Play the Daily Night 7 days in a row", () => Save.DailyStreak >= 7),
            M("boss1", "Giant Slayer", "Survive a boss night", S("bosses", 1)),
            M("boss4", "Legend of the Sea", "Survive all four boss nights", () => Bosses.Beaten >= 4),
            M("storm10", "Storm Chaser", "Earn 10 gold stars in Storm Mode", () => Save.GoldStarsTotal >= 10),
            M("modifier", "Glutton for Punishment", "Win a night with 3 challenge modifiers", S("hardwin", 1)),
            M("kraken1", "Calamari", "Drive off a kraken", S("krakens", 1)),
            M("kraken25", "Kraken Tamer", "Drive off 25 krakens", S("krakens", 25)),
            M("weekly1", "Weekly Keeper", "Win a Weekly Challenge", S("weeklywins", 1)),
            M("harbour4", "Builder", "Restore 4 harbour projects", () => Harbour.Level >= 4),
            M("harbour8", "Harbour Master", "Restore the whole harbour", () => Harbour.Done),
            M("coop1", "Two Keepers", "Play a night with a friend", S("coop", 1)),
            M("event1", "Festive Keeper", "Finish all three nights of a seasonal event", () => { foreach (var e in SeasonEvent.All) if (e.AllDone) return true; return false; }),
            M("rich", "Treasure Chest", "Have 5,000 coins at once", () => Save.Coins >= 5000),
            M("upgrade", "Master Craftsman", "Max out any upgrade's tier II", () => { foreach (var u in UpgradeInfo.All) if (u.tier2 && Save.Level(u.id) >= u.TotalMax) return true; return false; }),
            M("rank10", "Senior Keeper", "Reach rank 10", () => Ranks.Rank >= 10),
            M("rank30", "Master Keeper", "Reach the top rank", () => Ranks.Rank >= Ranks.Names.Length),
        };

        public static int Count { get { int n = 0; foreach (var m in All) if (m.Earned) n++; return n; } }

        /// <summary>Gives every newly earned medal and returns them.</summary>
        public static List<Medal> CheckAll()
        {
            var got = new List<Medal>();
            foreach (var m in All)
                if (!m.Earned && m.test()) { m.Give(); got.Add(m); }
            return got;
        }
    }

    // ---------------- keeper ranks ----------------

    public static class Ranks
    {
        public static readonly string[] Names =
        {
            "Apprentice", "Lamp Boy", "Wick Trimmer", "Oil Carrier", "Glass Polisher", "Junior Keeper", "Keeper", "Night Keeper", "Watchman", "Senior Keeper",
            "Signalman", "Fog Warden", "Storm Keeper", "Harbour Guardian", "Lightmaster", "Coast Warden", "Beacon Bearer", "Lens Master", "Chief Keeper", "Keeper of the North",
            "Keeper of the Cliffs", "Keeper of the Isles", "Ghost Warden", "Sea Guardian", "Admiral's Light", "Legend of the Coast", "Eternal Flame", "Lighthouse Lord", "Grand Keeper", "Master Keeper",
        };
        public static int XP { get => PlayerPrefs.GetInt("xp", 0); set { PlayerPrefs.SetInt("xp", value); PlayerPrefs.Save(); } }
        /// <summary>XP needed to reach rank r (1-based; rank 1 needs 0).</summary>
        public static int Need(int r) => r <= 1 ? 0 : Mathf.RoundToInt(120f * Mathf.Pow(r - 1, 1.6f));
        public static int RankFor(int xp) { int r = 1; while (r < Names.Length && xp >= Need(r + 1)) r++; return r; }
        public static int Rank => RankFor(XP);
        public static string Title => Names[Rank - 1];
        public static float Progress
        {
            get
            {
                int r = Rank; if (r >= Names.Length) return 1f;
                return Mathf.InverseLerp(Need(r), Need(r + 1), XP);
            }
        }
        public static int RewardCoins(int rank) => 50 + rank * 15;
    }

    // ---------------- customisation ----------------

    public class StyleItem
    {
        public string id, name;
        public Color a, b;
        public int cost, needMedals, needRank;
        public bool eventOnly;
        public string how = "event reward";
        public bool Owned => (cost == 0 && !eventOnly) || PlayerPrefs.GetInt("style_" + id, 0) == 1;
        public bool Unlocked => !eventOnly && Medal.Count >= needMedals && Ranks.Rank >= needRank;
        public void Buy() { PlayerPrefs.SetInt("style_" + id, 1); PlayerPrefs.Save(); }
    }

    public static class Style
    {
        static StyleItem I(string id, string name, string a, string b, int cost, int medals, int rank) =>
            new StyleItem { id = id, name = name, a = Pal.H(a), b = Pal.H(b), cost = cost, needMedals = medals, needRank = rank };

        public static readonly StyleItem[] Beams =
        {
            I("beam_warm", "Warm Lamp", "FFEBB3", "FFEBB3", 0, 0, 1),
            I("beam_white", "Clear White", "F2F6FF", "F2F6FF", 150, 2, 1),
            I("beam_amber", "Amber", "FFC060", "FFC060", 250, 5, 3),
            I("beam_ice", "Ice Blue", "B8E4FF", "B8E4FF", 400, 10, 6),
            I("beam_emerald", "Emerald", "A8FFC8", "A8FFC8", 600, 15, 10),
            I("beam_rose", "Rose", "FFB8D0", "FFB8D0", 800, 22, 15),
            I("beam_gold", "Royal Gold", "FFE070", "FFE070", 1500, 30, 22),
        };
        public static readonly StyleItem[] Towers =
        {
            I("tower_red", "Red Stripes", "F2EFE8", "C9372C", 0, 0, 1),
            I("tower_black", "Black and White", "F2EFE8", "2A2C30", 200, 3, 2),
            I("tower_blue", "Harbour Blue", "F2EFE8", "2F6DB0", 300, 6, 4),
            I("tower_green", "Island Green", "F2EFE8", "3E8A4E", 400, 9, 7),
            I("tower_spiral", "Sunset", "F7C873", "D9572E", 700, 14, 12),
            I("tower_ghost", "Ghost Light", "CFE8DA", "5D7A70", 900, 20, 18),
            I("tower_gold", "Gilded", "F4E6C0", "C99A2E", 2000, 30, 25),
        };
        static StyleItem P(string id, string name, string a, string b, string how) =>
            new StyleItem { id = id, name = name, a = Pal.H(a), b = Pal.H(b), cost = 0, needMedals = 0, needRank = 1, eventOnly = true, how = how };

        /// <summary>Won by beating the Kraken boss night.</summary>
        public static readonly StyleItem KrakenBeam = P("beam_kraken", "Kraken Ink", "C890FF", "C890FF", "beat the Kraken");
        public static readonly StyleItem KrakenTower = P("tower_kraken", "Deep Sea", "2E2440", "8E4FB8", "beat the Kraken");

        /// <summary>Weekly Challenge prizes: one a week, in turn.</summary>
        public static readonly StyleItem[] WeeklyPrizes =
        {
            P("beam_abyss", "Abyss Teal", "5AF0E0", "5AF0E0", "weekly prize"),
            P("tower_storm", "Storm Grey", "C9CED6", "4A5260", "weekly prize"),
            P("beam_violet", "Twilight", "B8A0FF", "B8A0FF", "weekly prize"),
            P("tower_coral", "Coral Reef", "FFE6D6", "F0705A", "weekly prize"),
            P("beam_mint", "Sea Glass", "B0FFD8", "B0FFD8", "weekly prize"),
            P("tower_midnight", "Midnight", "1E2638", "E8C86A", "weekly prize"),
            P("beam_sunrise", "Sunrise", "FFB27A", "FFB27A", "weekly prize"),
            P("tower_copper", "Copper", "E6C8A8", "B5653A", "weekly prize"),
        };
        public static StyleItem WeeklyPrize(int week) => WeeklyPrizes[((week % WeeklyPrizes.Length) + WeeklyPrizes.Length) % WeeklyPrizes.Length];

        static bool IsBeam(StyleItem s) => s.id.StartsWith("beam_");

        /// <summary>The normal styles plus every event, kraken and weekly reward.</summary>
        public static StyleItem[] AllBeams { get { var l = new System.Collections.Generic.List<StyleItem>(Beams); foreach (var e in SeasonEvent.All) l.Add(e.beam); l.Add(KrakenBeam); foreach (var w in WeeklyPrizes) if (IsBeam(w)) l.Add(w); return l.ToArray(); } }
        public static StyleItem[] AllTowers { get { var l = new System.Collections.Generic.List<StyleItem>(Towers); foreach (var e in SeasonEvent.All) l.Add(e.tower); l.Add(KrakenTower); foreach (var w in WeeklyPrizes) if (!IsBeam(w)) l.Add(w); return l.ToArray(); } }

        public static StyleItem Beam { get { var id = PlayerPrefs.GetString("sel_beam", "beam_warm"); foreach (var s in AllBeams) if (s.id == id && s.Owned) return s; return Beams[0]; } }
        public static StyleItem Tower { get { var id = PlayerPrefs.GetString("sel_tower", "tower_red"); foreach (var s in AllTowers) if (s.id == id && s.Owned) return s; return Towers[0]; } }
        public static void SelectBeam(StyleItem s) { PlayerPrefs.SetString("sel_beam", s.id); PlayerPrefs.Save(); }
        public static void SelectTower(StyleItem s) { PlayerPrefs.SetString("sel_tower", s.id); PlayerPrefs.Save(); }
    }

    // ---------------- letters in bottles ----------------

    public static class Letters
    {
        public static readonly string[] All =
        {
            "To whoever finds this: the Mary Rose sails tonight from Falmouth. Forty of us aboard. Pray for a clear light. - Tom, deckhand",
            "My dearest Ann, the captain says we'll be home by Sunday. I've bought you a blue ribbon in the market. - your Will",
            "Elias, the money is under the third stone of the jetty. One dark night, that's all we ask. - J.",
            "The keeper at the Cove is an honest man. Too honest. We'll find his price. - unsigned",
            "I saw the light go out at midnight. Then the screaming started. God help them. - a fisherman's wife",
            "Recipe for keeper's stew: fish heads, potatoes, a pinch of salt and a long night. - E.",
            "If you find this bottle, you are farther from home than I am. Keep going anyway. - a sailor, 1871",
            "Ship's cat 'Pepper' is the best mouser on the coast. If she washes up, please feed her. - Cook, the Marigold",
            "We hid the brandy in the sea caves under the cliffs. The lighthouse cannot see the caves. - smugglers' note",
            "Elias never took the money. They found it on the jetty, wet and untouched, the morning after. - the harbourmaster",
            "The lamp did not fail because he was paid. It failed because someone cut the oil line. - a letter, unsigned",
            "In the islands they say the dead sail at the edge of the fog, waiting for someone to light their way. - a pearl diver",
            "Whales sing to the lighthouse at night. I swear it. They know where the reef is. - a child, Tropic Isles",
            "To my son: the sea gives and the sea takes. Be the one who keeps the light. - your father",
            "Elias wrote to me every month from the islands. Every letter ends: 'Forty. I count them every night.' - his sister",
            "The ghost galleon has no crew, only lanterns. Don't look at the lanterns too long. - a frightened captain",
            "Cut the oil line, they told me, or they'd burn my boat. I'm sorry, Elias. I'm so sorry. - the boy from the Cove",
            "Whoever keeps the light now: thank you. I sleep better knowing it burns. - an old sailor",
            "The Mary Rose's bell was found on the Haunted Isle, ringing on its own at dawn. - island records",
            "I forgave the boy long ago. I could never forgive myself. Keep the light, keeper. - Elias",
        };
        public static bool Has(int i) => PlayerPrefs.GetInt("letter_" + i, 0) == 1;
        public static int Found { get { int n = 0; for (int i = 0; i < All.Length; i++) if (Has(i)) n++; return n; } }
        /// <summary>Finds the next unread letter; -1 if all are found.</summary>
        public static int FindNext()
        {
            for (int i = 0; i < All.Length; i++)
                if (!Has(i)) { PlayerPrefs.SetInt("letter_" + i, 1); PlayerPrefs.Save(); return i; }
            return -1;
        }
    }

    // ---------------- named ships ----------------

    public static class ShipNames
    {
        public static readonly string[] All =
        {
            "Marigold", "Sea Swallow", "Good Hope", "Northern Star", "Kittiwake", "Brave Molly", "Silver Herring", "Polaris",
            "Jenny Wren", "Morning Tide", "Old Faithful", "Saint Brendan", "Puffin", "Iron Duke", "Bonny Lass", "Grey Gull",
            "Pride of Penzance", "Lucky Seven", "Wanderer", "Spindrift", "Fair Wind", "Elspeth", "Blue Lantern", "Cormorant",
            "Daybreak", "Harvest Moon", "Ocean Rose", "Starling", "Rosalind", "Valiant", "Tern", "Merry Widow",
            "Coral Queen", "Pearl of the Isles", "Monsoon", "Frigate Bird", "Dolphin", "Southern Cross", "Mango Moon", "Trade Wind",
            "Aurora", "Saga", "Fjordhest", "Snowdrop", "Midnight Sun", "Valkyrie", "Ice Maiden", "Hope of Bergen",
            "Grace Darling", "Endeavour", "Resolute", "Admiral Hood", "Lady Caroline", "City of Truro", "Atlantic Princess", "Countess of Kent",
            "Little Sparrow", "Second Chance", "Homeward", "Elias Hope",
        };
        public static bool Saved(int i) => PlayerPrefs.GetInt("named_" + i, 0) == 1;
        public static void MarkSaved(int i) { if (i >= 0 && i < All.Length) PlayerPrefs.SetInt("named_" + i, 1); }
        public static int Count { get { int n = 0; for (int i = 0; i < All.Length; i++) if (Saved(i)) n++; return n; } }
    }

    // ---------------- challenge modifiers ----------------

    public class Modifier
    {
        public string id, name, desc;
        public float mult;
        public bool On { get => PlayerPrefs.GetInt("mod_" + id, 0) == 1; set { PlayerPrefs.SetInt("mod_" + id, value ? 1 : 0); PlayerPrefs.Save(); } }

        public static readonly Modifier[] All =
        {
            new Modifier { id = "onewreck", name = "One Wreck", desc = "The first wreck ends the night", mult = 2f },
            new Modifier { id = "nocrank", name = "Weak Spring", desc = "The clockwork runs down twice as fast", mult = 1.5f },
            new Modifier { id = "fog", name = "Fog Everywhere", desc = "Three extra fog banks", mult = 1.5f },
            new Modifier { id = "rough", name = "Rough Seas", desc = "Boats drift 35% harder", mult = 1.5f },
            new Modifier { id = "narrow", name = "Pinhole Lens", desc = "The beam is 30% narrower", mult = 1.3f },
        };
        public static float Multiplier { get { float m = 1f; foreach (var x in All) if (x.On) m *= x.mult; return m; } }
        public static int ActiveCount { get { int n = 0; foreach (var x in All) if (x.On) n++; return n; } }
        public static bool Is(string id) { foreach (var x in All) if (x.id == id) return x.On; return false; }
    }

    // ---------------- boss nights ----------------

    public static class Bosses
    {
        public static readonly string[] Names = { "The Kraken", "The Pirate Armada", "The Hurricane", "The Ghost Galleon" };
        public static readonly string[] Blurbs =
        {
            "Tentacles rise all over the fjord and grab the boats. Hold the beam on them until they let go, or the boat is dragged under.",
            "Twenty black sails at once. The harbour guns will help, but keep those sails in the dark.",
            "The wind never stops and keeps turning. Every unlit boat is thrown sideways onto the rocks.",
            "A galleon of green fire, ten times the size of any ghost. Hold the beam on it again and again while its little ghosts hunt the living.",
        };
        public static bool Unlocked(int i) => Save.Stars((i + 1) * Levels.PerRegion - 1) >= 0;
        public static bool Done(int i) => PlayerPrefs.GetInt("boss_" + i, 0) == 1;
        public static void MarkDone(int i) { PlayerPrefs.SetInt("boss_" + i, 1); PlayerPrefs.Save(); }
        public static int Beaten { get { int n = 0; for (int i = 0; i < 4; i++) if (Done(i)) n++; return n; } }
        public static int Reward(int i) => 400 + i * 150;

        public static NightDef Make(int i)
        {
            var d = new NightDef { mode = Mode.Boss, boss = i, region = i == 0 ? 0 : i == 1 ? 1 : i == 2 ? 2 : 3, seed = 9000 + i * 77,
                name = Names[i], log = Blurbs[i], clockwork = true, lens = true, weather = 1, drift = 1.35f, interval = 3.2f };
            switch (i)
            {
                case 0: d.fishing = 12; d.freighters = 4; d.liners = 1; d.rescue = 1; d.whales = 6; d.icebergs = 1; d.krakens = 7; d.reefs = Levels.Layout("scatter", 4, d.seed, false); break;
                case 1: d.fishing = 9; d.freighters = 3; d.liners = 2; d.pirates = 14; d.reefs = Levels.Layout("channel", 8, d.seed, false); d.interval = 2.6f; break;
                case 2: d.fishing = 10; d.freighters = 4; d.leaky = 2; d.rescue = 2; d.storm = true; d.weather = 3; d.reefs = Levels.Layout("coral", 12, d.seed, true); d.drift = 1.45f; break;
                default: d.fishing = 9; d.freighters = 3; d.liners = 1; d.ghosts = 3; d.fog = 2; d.reefs = Levels.Layout("ring", 8, d.seed, false); break;
            }
            return d;
        }
    }
}
