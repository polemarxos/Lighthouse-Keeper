using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    public enum ShipKind { Fishing = 0, Freighter = 1, Pirate = 2, Rescue = 3, Leaky = 4, Liner = 5, Ghost = 6 }

    public class ShipSpec
    {
        public string name;
        public float speed, lockTime, radius, hold;
        public int reward, strikes = 1;
        public bool friendly = true;

        public static readonly ShipSpec[] All =
        {
            new ShipSpec { name = "Fishing boat", speed = 1.55f, lockTime = 0.6f, radius = 0.35f, hold = 6f, reward = 7 },
            new ShipSpec { name = "Freighter", speed = 0.9f, lockTime = 1.8f, radius = 0.55f, hold = 8f, reward = 18 },
            new ShipSpec { name = "Pirate", speed = 1.3f, lockTime = 1.0f, radius = 0.4f, hold = 99f, reward = 10, friendly = false },
            new ShipSpec { name = "Rescue boat", speed = 1.75f, lockTime = 0.5f, radius = 0.35f, hold = 7f, reward = 25 },
            new ShipSpec { name = "Leaking boat", speed = 1.1f, lockTime = 0.8f, radius = 0.4f, hold = 2.2f, reward = 20 },
            new ShipSpec { name = "Liner", speed = 0.75f, lockTime = 2.6f, radius = 0.85f, hold = 10f, reward = 40, strikes = 2 },
            new ShipSpec { name = "Ghost ship", speed = 1.25f, lockTime = 2.0f, radius = 0.45f, hold = 99f, reward = 15, friendly = false },
        };
        public static ShipSpec Of(ShipKind k) => All[(int)k];
    }

    /// <summary>A coast with its own colours, weather and dangers.</summary>
    public class RegionDef
    {
        public string name, blurb;
        public Color sky, dusk, ambient, seaTint, rockTint, fogTint, moon;
        public bool snow, coral;
    }

    public enum Mode { Campaign = 0, Endless = 1, Daily = 2, Boss = 3, Tutorial = 4, Event = 5, Coop = 6, Weekly = 7 }

    /// <summary>One night: reef layout, the ships that come, and which mechanics are on.</summary>
    public class NightDef
    {
        public string name, log;
        public int region;
        public Vector3[] reefs;           // x, z, radius (layout units, spread by World.S)
        public int fishing, freighters, pirates, rescue, leaky, liners, ghosts;
        public float interval = 6f;
        public float drift = 1f;
        public int fog, icebergs, whales;
        public int krakens;               // how many times tentacles rise tonight
        public int weather;               // 0 calm, 1 some squalls/gusts/fog, 2 rough
        public bool storm, clockwork, lens, finale;
        public int seed = 1;
        public Mode mode = Mode.Campaign;
        public int boss = -1;
        public string eventId; public int eventNight; public string theme;
        public bool stormMode;   // New Game+: the same night, harder, for gold stars

        public NightDef Clone() => (NightDef)MemberwiseClone();

        public int ShipCount => fishing + freighters + pirates + rescue + leaky + liners + ghosts;
        public RegionDef Region => Levels.Regions[Mathf.Clamp(region, 0, Levels.Regions.Length - 1)];

        public List<ShipKind> Order()
        {
            var l = new List<ShipKind>();
            void Add(ShipKind k, int n) { for (int i = 0; i < n; i++) l.Add(k); }
            Add(ShipKind.Fishing, fishing); Add(ShipKind.Freighter, freighters); Add(ShipKind.Pirate, pirates);
            Add(ShipKind.Rescue, rescue); Add(ShipKind.Leaky, leaky); Add(ShipKind.Liner, liners); Add(ShipKind.Ghost, ghosts);
            var r = new System.Random(seed);
            for (int i = l.Count - 1; i > 0; i--) { int j = r.Next(i + 1); var t = l[i]; l[i] = l[j]; l[j] = t; }
            int f = l.IndexOf(ShipKind.Fishing);
            if (f > 0) { var t = l[0]; l[0] = l[f]; l[f] = t; }
            return l;
        }
    }

    public static class Levels
    {
        public const int PerRegion = 10;

        public static readonly RegionDef[] Regions =
        {
            new RegionDef { name = "Northern Fjords", blurb = "Ice, snow and the old keeper's empty chair.",
                sky = Pal.H("060B16"), dusk = Pal.H("2A2A4A"), ambient = new Color(0.10f, 0.13f, 0.22f),
                seaTint = new Color(0.9f, 0.95f, 1.05f), rockTint = Color.white, fogTint = new Color(0.75f, 0.8f, 0.9f), moon = new Color(0.55f, 0.65f, 1f), snow = true },
            new RegionDef { name = "Cornwall Cliffs", blurb = "Smugglers' coves, wrecker lights and lifeboats.",
                sky = Pal.H("0A0C14"), dusk = Pal.H("3A2A3A"), ambient = new Color(0.12f, 0.12f, 0.18f),
                seaTint = new Color(0.85f, 0.95f, 0.9f), rockTint = new Color(1.05f, 0.98f, 0.9f), fogTint = new Color(0.78f, 0.78f, 0.82f), moon = new Color(0.7f, 0.72f, 0.9f) },
            new RegionDef { name = "Tropic Isles", blurb = "Coral reefs, whales and typhoon season.",
                sky = Pal.H("08121A"), dusk = Pal.H("4A2A3A"), ambient = new Color(0.12f, 0.16f, 0.2f),
                seaTint = new Color(0.6f, 1.15f, 1.1f), rockTint = new Color(1.35f, 0.85f, 0.9f), fogTint = new Color(0.8f, 0.9f, 0.9f), moon = new Color(0.8f, 0.85f, 1f), coral = true },
            new RegionDef { name = "Haunted Isle", blurb = "Where the lost ships still sail.",
                sky = Pal.H("050D0B"), dusk = Pal.H("1E2A2A"), ambient = new Color(0.08f, 0.14f, 0.12f),
                seaTint = new Color(0.7f, 0.95f, 0.85f), rockTint = new Color(0.85f, 0.95f, 0.9f), fogTint = new Color(0.55f, 0.85f, 0.7f), moon = new Color(0.6f, 1f, 0.8f) },
        };

        static Vector3 R(float x, float z, float r) => new Vector3(x, z, r);

        public static readonly NightDef[] Nights = BuildNights();

        public static int RegionOf(int night) => night / PerRegion;
        public static bool RegionUnlocked(int region) => region == 0 || Save.Stars(region * PerRegion - 1) >= 0;
        public static bool CampaignDone => Save.Stars(Nights.Length - 1) >= 0;
        /// <summary>Endless and Daily open once the first region is finished.</summary>
        public static bool ExtrasUnlocked => Save.Stars(PerRegion - 1) >= 0;

        static NightDef[] BuildNights()
        {
            var n = new List<NightDef>();

            // ---------- Region 1: Northern Fjords ----------
            n.Add(new NightDef { name = "First Light", seed = 11,
                log = "The old keeper, Elias, left without a word. The lamp is mine now. The beam shines where I look. Hold it on a boat until it locks on, and light it again now and then, or it loses its way.",
                reefs = new[] { R(-3f, 12f, 1.2f), R(3.5f, 9f, 1.1f), R(0f, 17f, 1.3f) }, fishing = 4, interval = 7f, drift = 0.7f });
            n.Add(new NightDef { name = "Heavy Cargo", seed = 22,
                log = "Freighters tonight. Slow and heavy, they need the light on them much longer. Elias kept a tally of every ship on the wall. The last mark is two winters old.",
                reefs = new[] { R(-4f, 8f, 1.2f), R(2f, 11f, 1.3f), R(-1f, 16f, 1.1f), R(4.5f, 17f, 1f) }, fishing = 3, freighters = 2, interval = 6.5f, drift = 0.8f });
            n.Add(new NightDef { name = "Two Lenses", seed = 33,
                log = "Found a second lens in the store room. WIDE catches more boats, NARROW locks them faster. Wrapped around it: a letter from Cornwall, never opened.",
                reefs = new[] { R(-5f, 10f, 1f), R(-1.5f, 9f, 1.2f), R(2.5f, 13f, 1.2f), R(5f, 8f, 1f), R(0f, 19f, 1.3f) }, fishing = 6, freighters = 2, interval = 5f, drift = 0.9f, lens = true });
            n.Add(new NightDef { name = "Fog Bank", seed = 44,
                log = "Fog rolls in from the sea. Boats inside it can't be seen until the beam finds them. Elias wrote: 'In the fog, listen. The sea tells you where they are.'",
                reefs = new[] { R(-3f, 7f, 1.1f), R(3f, 7f, 1.1f), R(0f, 12f, 1.4f), R(-4.5f, 16f, 1f), R(4f, 17f, 1.2f) }, fishing = 5, freighters = 2, interval = 5.5f, drift = 1f, fog = 3, lens = true });
            n.Add(new NightDef { name = "Wind the Lamp", seed = 55,
                log = "A storm. The clockwork that turns the lens runs down fast. Keep tapping the crank or the light goes out. The crank handle is worn smooth where his hand held it.",
                reefs = new[] { R(-5.5f, 12f, 1f), R(-2f, 8f, 1.1f), R(1.5f, 14f, 1.3f), R(4.5f, 9.5f, 1.1f), R(-1f, 20f, 1f) }, fishing = 6, freighters = 3, interval = 5f, drift = 1f, storm = true, clockwork = true, lens = true });
            n.Add(new NightDef { name = "Black Sails", seed = 66,
                log = "Black sails on the horizon. Pirates follow the light to the harbour. Keep them in the dark and let the rocks have them. Elias knew these sails. He drew them in the margin.",
                reefs = new[] { R(-4f, 9f, 1.2f), R(0f, 10.5f, 1f), R(4f, 9f, 1.2f), R(-2.5f, 16f, 1.1f), R(2.5f, 16.5f, 1.1f) }, fishing = 5, freighters = 2, pirates = 2, interval = 5f, drift = 1.05f, clockwork = true, lens = true });
            n.Add(new NightDef { name = "Busy Waters", seed = 77,
                log = "The whole fleet is coming home at once. Don't stay on one boat too long. I opened the Cornwall letter: 'Come back, Elias. What happened at Wrecker's Cove was not your fault.'",
                reefs = new[] { R(-5f, 7f, 1f), R(-2f, 11f, 1.2f), R(1.5f, 7.5f, 1f), R(4.5f, 12f, 1.2f), R(-4f, 17f, 1.1f), R(1f, 18f, 1.2f) }, fishing = 9, freighters = 3, pirates = 2, interval = 3.4f, drift = 1.1f, clockwork = true, lens = true, weather = 1 });
            n.Add(new NightDef { name = "Ice Drift", seed = 88,
                log = "Icebergs broke off the glacier. They drift with the current, so the safe water keeps moving. What happened at Wrecker's Cove?",
                reefs = new[] { R(-4.5f, 9f, 1f), R(4f, 8f, 1.1f), R(0f, 15f, 1.2f) }, fishing = 6, freighters = 3, pirates = 1, interval = 4.5f, drift = 1.1f, icebergs = 3, clockwork = true, lens = true, weather = 1 });
            n.Add(new NightDef { name = "The Storm", seed = 99,
                log = "The worst storm in years. Rain, fog and black sails. Keep that crank turning. Under the floorboards: a ticket south, to Cornwall.",
                reefs = new[] { R(-5f, 11f, 1.1f), R(-2f, 7f, 1f), R(2f, 10f, 1.3f), R(5f, 6.5f, 1f), R(-1.5f, 16f, 1.2f), R(3.5f, 18f, 1.1f) }, fishing = 7, freighters = 3, pirates = 2, interval = 4.2f, drift = 1.2f, fog = 2, storm = true, clockwork = true, lens = true });
            n.Add(new NightDef { name = "The Longest Night", seed = 111,
                log = "The fjord is safe for the winter. A new keeper is coming. I'm taking the ticket. I'll find out what happened to Elias.",
                reefs = new[] { R(-5f, 8f, 1f), R(-2.5f, 12f, 1.2f), R(0.5f, 8f, 1f), R(3f, 12.5f, 1.2f), R(5.5f, 9f, 1f), R(-3.5f, 18f, 1.1f), R(1.5f, 18.5f, 1.2f) }, fishing = 10, freighters = 4, pirates = 3, interval = 3.3f, drift = 1.25f, fog = 2, icebergs = 2, storm = true, clockwork = true, lens = true });

            // ---------- Region 2: Cornwall Cliffs ----------
            void C(string name, string log, string style, int reefs, Action<NightDef> set)
            {
                int idx = n.Count;
                var d = new NightDef { name = name, log = log, seed = 1000 + idx * 37, region = idx / PerRegion, clockwork = true, lens = true };
                set(d);
                if (d.reefs == null) d.reefs = Layout(style, reefs, d.seed, d.region == 2);
                n.Add(d);
            }
            C("Wrecker's Cove", "Cornwall. The lighthouse at Wrecker's Cove leans into the wind. The village says Elias kept it once, until the night of the Mary Rose. Then a sailor's cry: a man overboard. Guide the lifeboat to him, then home.", "scatter", 6,
                d => { d.fishing = 5; d.freighters = 2; d.rescue = 1; d.interval = 5f; d.drift = 1.1f; d.weather = 1; });
            C("Smugglers' Moon", "Smugglers run brandy past the cliffs on moonless nights. They want the light dark. I won't give it to them.", "channel", 6,
                d => { d.fishing = 5; d.freighters = 2; d.pirates = 3; d.interval = 4.6f; d.drift = 1.1f; d.weather = 1; });
            C("Taking Water", "A trawler is leaking. A boat that's sinking loses its way almost at once in the dark. Keep the light on it.", "gates", 6,
                d => { d.fishing = 5; d.freighters = 2; d.leaky = 2; d.interval = 4.8f; d.drift = 1.15f; d.weather = 1; });
            C("Gale Warning", "Gusts push every unlit boat sideways. The old harbourmaster says Elias's lamp went out the night the Mary Rose sank. Nobody knows why.", "scatter", 7,
                d => { d.fishing = 6; d.freighters = 3; d.rescue = 1; d.pirates = 1; d.interval = 4.4f; d.drift = 1.15f; d.weather = 2; });
            C("The Liner", "A great liner, lit like a town. Slow to lock and slow to turn. If she goes down it counts twice.", "channel", 6,
                d => { d.fishing = 5; d.freighters = 2; d.liners = 1; d.pirates = 2; d.interval = 4.6f; d.drift = 1.15f; d.weather = 1; });
            C("Sea Mist", "Mist so thick I can hear the boats before I see them. In the logbook here, Elias's hand again: 'They paid me to let the light fail. One night only. God forgive me.'", "ring", 6,
                d => { d.fishing = 6; d.freighters = 2; d.leaky = 1; d.rescue = 1; d.fog = 3; d.interval = 4.4f; d.drift = 1.2f; d.weather = 1; });
            C("Contraband", "The smugglers are back with three cutters. Someone in the village warns them when the lamp is weak.", "gates", 7,
                d => { d.fishing = 6; d.freighters = 2; d.pirates = 4; d.leaky = 1; d.interval = 4.0f; d.drift = 1.2f; d.weather = 1; });
            C("Lifeboat Night", "Two sailors in the water at once. The lifeboat crew trust my light completely.", "scatter", 7,
                d => { d.fishing = 6; d.freighters = 3; d.rescue = 2; d.leaky = 1; d.interval = 4.0f; d.drift = 1.2f; d.weather = 2; });
            C("Cornish Storm", "Thunder over the cliffs. The Mary Rose went down on a night like this, forty souls. Elias sailed south the next morning, to the Tropic Isles.", "channel", 7,
                d => { d.fishing = 7; d.freighters = 3; d.liners = 1; d.pirates = 2; d.rescue = 1; d.storm = true; d.interval = 3.8f; d.drift = 1.25f; d.weather = 1; });
            C("Wreckers' Reckoning", "The smugglers' last run. If the light holds tonight, the cove is free of them. Then I follow Elias south.", "ring", 8,
                d => { d.fishing = 8; d.freighters = 3; d.pirates = 5; d.leaky = 2; d.rescue = 1; d.liners = 1; d.fog = 1; d.storm = true; d.interval = 3.4f; d.drift = 1.3f; d.weather = 2; });

            // ---------- Region 3: Tropic Isles ----------
            C("Coral Gardens", "Warm water and coral just under the surface, everywhere. Lots of small reefs instead of a few big rocks. Elias kept this light for a year. The islanders called him 'the quiet one'.", "coral", 11,
                d => { d.fishing = 6; d.freighters = 2; d.interval = 4.6f; d.drift = 1.2f; d.weather = 1; });
            C("Whale Song", "Whales! They surface without warning and any boat in their way is wrecked. When they dive, the water is clear again.", "coral", 9,
                d => { d.fishing = 6; d.freighters = 2; d.whales = 2; d.rescue = 1; d.interval = 4.4f; d.drift = 1.2f; d.weather = 1; });
            C("Spice Route", "Liners and freighters bound for the spice islands, and pirates waiting for them.", "channel", 8,
                d => { d.fishing = 5; d.freighters = 3; d.liners = 1; d.pirates = 3; d.interval = 4.2f; d.drift = 1.2f; d.weather = 1; });
            C("Typhoon Season", "The first typhoon. Squalls, gusts and rain. Elias's journal: 'Every wreck I see out there has the Mary Rose's name on it.'", "coral", 10,
                d => { d.fishing = 7; d.freighters = 2; d.leaky = 2; d.storm = true; d.interval = 4.2f; d.drift = 1.25f; d.weather = 2; });
            C("Pearl Divers", "Divers in the water all night. Two lifeboats, and whales in the bay.", "scatter", 8,
                d => { d.fishing = 6; d.freighters = 2; d.rescue = 2; d.whales = 2; d.interval = 4.0f; d.drift = 1.25f; d.weather = 1; });
            C("Night Market", "Every boat in the islands is coming to the night market.", "coral", 11,
                d => { d.fishing = 10; d.freighters = 3; d.leaky = 1; d.pirates = 2; d.interval = 3.2f; d.drift = 1.25f; d.weather = 1; });
            C("The Eye", "The eye of the typhoon passes over: calm, then the far wall hits. The islanders say Elias left for the Haunted Isle, 'to keep a light for the dead'.", "ring", 9,
                d => { d.fishing = 7; d.freighters = 3; d.liners = 1; d.whales = 1; d.storm = true; d.fog = 1; d.interval = 3.8f; d.drift = 1.3f; d.weather = 2; });
            C("Reef Pirates", "Pirates hide among the coral and wait for a ship to stray.", "coral", 10,
                d => { d.fishing = 6; d.freighters = 2; d.pirates = 5; d.rescue = 1; d.interval = 3.8f; d.drift = 1.3f; d.weather = 1; });
            C("Monsoon", "Rain for a week. The lamp room smells of rust and salt.", "gates", 9,
                d => { d.fishing = 8; d.freighters = 3; d.leaky = 2; d.rescue = 1; d.whales = 2; d.fog = 2; d.storm = true; d.interval = 3.5f; d.drift = 1.3f; d.weather = 2; });
            C("Farewell to the Isles", "One last night in the warm. Then a fishing boat will take me to the Haunted Isle, where no captain will go.", "coral", 12,
                d => { d.fishing = 9; d.freighters = 3; d.liners = 2; d.pirates = 3; d.whales = 2; d.leaky = 1; d.storm = true; d.interval = 3.2f; d.drift = 1.35f; d.weather = 2; });

            // ---------- Region 4: Haunted Isle ----------
            C("The Isle", "The lighthouse here has been dark for years, yet the lamp was warm when I arrived. Out on the water, ships that shouldn't exist. Ghost ships hide in the dark and chase the living. Hold the beam on one to banish it.", "scatter", 7,
                d => { d.fishing = 5; d.freighters = 2; d.ghosts = 2; d.fog = 2; d.interval = 4.6f; d.drift = 1.25f; d.weather = 1; });
            C("Whispers", "Something taps the glass at night. The logbook writes itself: 'Mary Rose. Forty souls.'", "ring", 8,
                d => { d.fishing = 6; d.freighters = 2; d.ghosts = 3; d.leaky = 1; d.fog = 2; d.interval = 4.2f; d.drift = 1.3f; d.weather = 1; });
            C("Dead Calm", "No wind, no waves. The ghosts move faster when the sea is still.", "gates", 8,
                d => { d.fishing = 6; d.freighters = 3; d.ghosts = 3; d.pirates = 2; d.interval = 4.0f; d.drift = 1.3f; d.weather = 0; });
            C("Elias", "I saw him. An old man on the gallery of the dark tower across the bay, holding a lantern. When I lit him, he was gone.", "scatter", 9,
                d => { d.fishing = 7; d.freighters = 2; d.ghosts = 3; d.rescue = 1; d.storm = true; d.fog = 1; d.interval = 3.8f; d.drift = 1.3f; d.weather = 2; });
            C("Drowned Bells", "Church bells under the sea. Every ghost I banish rings one.", "coral", 11,
                d => { d.fishing = 7; d.freighters = 3; d.ghosts = 4; d.leaky = 2; d.fog = 2; d.interval = 3.6f; d.drift = 1.35f; d.weather = 1; });
            C("The Wreckers' Ghosts", "The smugglers who paid Elias drowned on the same night. They still sail, black sails and dead lanterns.", "channel", 9,
                d => { d.fishing = 7; d.freighters = 2; d.pirates = 4; d.ghosts = 3; d.liners = 1; d.interval = 3.5f; d.drift = 1.35f; d.weather = 2; });
            C("Green Fire", "St Elmo's fire on every mast. A note under the lamp, in Elias's hand: 'Keep the light until they are all home. All forty.'", "ring", 9,
                d => { d.fishing = 8; d.freighters = 3; d.ghosts = 4; d.rescue = 1; d.storm = true; d.fog = 2; d.interval = 3.4f; d.drift = 1.4f; d.weather = 2; });
            C("Ice and Ghosts", "Icebergs this far south, carrying the cold of the fjord where it all began.", "scatter", 7,
                d => { d.fishing = 8; d.freighters = 3; d.ghosts = 4; d.icebergs = 3; d.leaky = 1; d.interval = 3.3f; d.drift = 1.4f; d.weather = 1; });
            C("The Last Watch", "Thirty-nine ships brought home on this coast. I keep count, like Elias did. One more night.", "gates", 10,
                d => { d.fishing = 9; d.freighters = 3; d.ghosts = 5; d.pirates = 2; d.liners = 1; d.whales = 1; d.storm = true; d.fog = 2; d.interval = 3.1f; d.drift = 1.45f; d.weather = 2; });
            C("The Mary Rose", "Tonight the ghost fleet sails, and the Mary Rose with them. Keep the light. Bring them all home.", "ring", 10,
                d => { d.fishing = 8; d.freighters = 3; d.liners = 2; d.rescue = 2; d.ghosts = 8; d.storm = true; d.fog = 3; d.interval = 2.9f; d.drift = 1.5f; d.weather = 2; d.finale = true; });

            // the kraken wakes in the later regions
            int[] kr =
            {
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 1, 0, 1, 1,
                0, 0, 1, 1, 0, 1, 1, 1, 2, 2,
                1, 1, 1, 2, 1, 2, 2, 2, 2, 3,
            };
            for (int i = 0; i < n.Count && i < kr.Length; i++) n[i].krakens = kr[i];
            return n.ToArray();
        }

        public static readonly string EndingText =
            "At dawn the ghost fleet sailed into the harbour, one ship after another, and the Mary Rose was the last of them. " +
            "On her deck stood an old man with a lantern. He raised it to the lighthouse once, and then the fog took them all.\n\n" +
            "In the logbook, under the night's tally, a new line in Elias's hand:\n'All forty home. Thank you, keeper.'\n\n" +
            "The lamp is yours now, on every coast.";

        // ---------- generated layouts (layout units: x -7..7, z 5..22) ----------

        public static Vector3[] Layout(string style, int count, int seed, bool coral)
        {
            var r = new System.Random(seed);
            var l = new List<Vector3>();
            float Rnd(float a, float b) => a + (float)r.NextDouble() * (b - a);
            bool Free(Vector3 p, float gap)
            {
                if (Mathf.Abs(p.x) > 7.2f || p.y < 5f || p.y > 22.5f) return false;  // stay on the playfield
                if (Mathf.Abs(p.x) > 5.2f && p.y < 6f) return false;                // keep harbour mouths open
                if (new Vector2(p.x, p.y).magnitude < 4.5f) return false;           // keep the lighthouse rock clear
                foreach (var q in l) if (new Vector2(p.x - q.x, p.y - q.y).magnitude < p.z + q.z + gap) return false;
                return true;
            }
            void Try(Vector3 p, float gap) { if (Free(p, gap)) l.Add(p); }
            int guard = 0;
            switch (style)
            {
                case "channel": // two staggered walls with a lane between
                    for (int i = 0; i < count && guard++ < 400; i++)
                    {
                        float side = i % 2 == 0 ? -1f : 1f;
                        Try(new Vector3(side * Rnd(2.2f, 5.8f), 6f + (i / 2) * (15f / Mathf.Max(1, count / 2)) + Rnd(-0.8f, 0.8f), Rnd(0.9f, 1.3f)), 0.8f);
                    }
                    break;
                case "gates": // pairs of rocks with a gap between them
                    for (int i = 0; i < count / 2 && guard++ < 400; i++)
                    {
                        float z = 7f + i * (14f / Mathf.Max(1, count / 2)), cx = Rnd(-4f, 4f), gap = Rnd(2.4f, 3.4f);
                        Try(new Vector3(cx - gap, z, Rnd(0.8f, 1.2f)), 0.4f);
                        Try(new Vector3(cx + gap, z + Rnd(-0.6f, 0.6f), Rnd(0.8f, 1.2f)), 0.4f);
                    }
                    break;
                case "ring": // an arc of rocks around the bay
                    for (int i = 0; i < count && guard++ < 400; i++)
                    {
                        float a = Mathf.Lerp(-38f, 38f, (i + 0.5f) / count) * Mathf.Deg2Rad, rad = Rnd(10f, 13.5f);
                        Try(new Vector3(Mathf.Sin(a) * rad, Mathf.Cos(a) * rad + 1f, Rnd(0.9f, 1.3f)), 0.5f);
                    }
                    break;
            }
            while (l.Count < count && guard++ < 2000) // scatter / coral / top-up
            {
                bool small = style == "coral" || coral;
                Try(new Vector3(Rnd(-6.8f, 6.8f), Rnd(5.5f, 21.5f), small ? Rnd(0.5f, 0.85f) : Rnd(0.9f, 1.3f)), small ? 1.1f : 1.4f);
            }
            return l.ToArray();
        }

        // ---------- endless + daily ----------

        public static NightDef Endless(int seed)
        {
            var r = new System.Random(seed);
            int region = r.Next(Regions.Length);
            var d = new NightDef { name = "Endless Night", mode = Mode.Endless, region = region, seed = seed,
                log = "No dawn tonight. Keep the light as long as you can.",
                clockwork = true, lens = true, weather = 2, drift = 1.2f, interval = 5f, fog = 1,
                icebergs = region == 0 ? 2 : 0, whales = region == 2 ? 2 : 0 };
            d.reefs = Layout(region == 2 ? "coral" : "scatter", region == 2 ? 10 : 7, seed, region == 2);
            return d;
        }

        /// <summary>Storm Mode (New Game+): faster drift, quicker boats, an extra pirate, rough weather.</summary>
        public static NightDef StormVersion(int night)
        {
            var d = Nights[night].Clone();
            d.stormMode = true;
            d.drift *= 1.3f;
            d.interval *= 0.82f;
            d.pirates += 1;
            d.fishing += 2;
            d.weather = 2;
            d.clockwork = true; d.lens = true;
            d.krakens += Levels.RegionOf(night) >= 1 ? 1 : 0;
            return d;
        }
        public static bool StormUnlocked(int region) => Save.Stars(region * PerRegion + PerRegion - 1) >= 0;

        public static int DayKey => int.Parse(DateTime.Now.ToString("yyyyMMdd"));

        /// <summary>Weeks counted from Monday 1 Jan 2024; changes every Monday at midnight.</summary>
        public static int WeekKey => 2000 + (DateTime.Now.Date - new DateTime(2024, 1, 1)).Days / 7;
        public static int DaysLeftInWeek => 7 - ((DateTime.Now.Date - new DateTime(2024, 1, 1)).Days % 7);

        /// <summary>The Weekly Challenge: one hard night per week, the same for everyone.</summary>
        public static NightDef Weekly()
        {
            int key = WeekKey;
            var r = new System.Random(key * 31 + 7);
            int region = r.Next(Regions.Length);
            string[] styles = { "scatter", "channel", "gates", "ring", "coral" };
            string style = region == 2 ? "coral" : styles[r.Next(4)];
            var d = new NightDef { name = "Weekly Challenge", mode = Mode.Weekly, region = region, seed = key * 13 + 5,
                log = "One hard night for every keeper this week. Beat it for a big purse and this week's prize. Your best score goes on the board.",
                clockwork = true, lens = true, weather = 2, drift = 1.4f, interval = 3.0f,
                fishing = 14, freighters = 5, pirates = 5, rescue = 2, leaky = 3, liners = 2,
                ghosts = region == 3 ? 3 : 1, fog = 1 + r.Next(3), storm = true, krakens = 4,
                icebergs = region == 0 ? 3 : 0, whales = region == 2 ? 3 : 0 };
            d.reefs = Layout(style, style == "coral" ? 12 : 9, key, region == 2);
            return d;
        }

        public static NightDef Daily()
        {
            int key = DayKey;
            var r = new System.Random(key);
            int region = r.Next(Regions.Length);
            string[] styles = { "scatter", "channel", "gates", "ring", "coral" };
            string style = region == 2 ? "coral" : styles[r.Next(4)];
            var d = new NightDef { name = "Daily Night", mode = Mode.Daily, region = region, seed = key,
                log = "The same night for every keeper today. One score counts: your best.",
                clockwork = true, lens = true, weather = 2, drift = 1.25f, interval = 3.6f,
                fishing = 12, freighters = 4, pirates = 3, rescue = 1, leaky = 2, liners = 1,
                ghosts = region == 3 ? 3 : 0, fog = r.Next(3), storm = r.NextDouble() < 0.5,
                icebergs = region == 0 ? 2 : 0, whales = region == 2 ? 2 : 0 };
            d.reefs = Layout(style, style == "coral" ? 10 : 7, key, region == 2);
            return d;
        }
    }
}
