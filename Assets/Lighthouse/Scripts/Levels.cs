using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    public enum ShipKind { Fishing = 0, Freighter = 1, Pirate = 2 }

    public class ShipSpec
    {
        public string name;
        public float speed, lockTime, radius, hold;
        public int reward;

        public static readonly ShipSpec[] All =
        {
            new ShipSpec { name = "Fishing boat", speed = 1.55f, lockTime = 0.6f, radius = 0.35f, hold = 6f, reward = 10 },
            new ShipSpec { name = "Freighter", speed = 0.9f, lockTime = 1.8f, radius = 0.55f, hold = 8f, reward = 25 },
            new ShipSpec { name = "Pirate", speed = 1.3f, lockTime = 1.0f, radius = 0.4f, hold = 99f, reward = 15 },
        };
        public static ShipSpec Of(ShipKind k) => All[(int)k];
    }

    /// <summary>One handmade night: reef layout, the ships that come, and which mechanics are on.</summary>
    public class NightDef
    {
        public string name, log;
        public Vector3[] reefs;           // x, z, radius
        public int fishing, freighters, pirates;
        public float interval = 6f;       // seconds between ships
        public float drift = 1f;          // how hard the current pulls unlit ships toward the rocks
        public int fog, icebergs;
        public bool storm, clockwork, lens;
        public int seed = 1;

        public int ShipCount => fishing + freighters + pirates;

        /// <summary>Spawn order (seeded, so a night always plays the same).</summary>
        public List<ShipKind> Order()
        {
            var l = new List<ShipKind>();
            for (int i = 0; i < fishing; i++) l.Add(ShipKind.Fishing);
            for (int i = 0; i < freighters; i++) l.Add(ShipKind.Freighter);
            for (int i = 0; i < pirates; i++) l.Add(ShipKind.Pirate);
            var r = new System.Random(seed);
            for (int i = l.Count - 1; i > 0; i--) { int j = r.Next(i + 1); var t = l[i]; l[i] = l[j]; l[j] = t; }
            // the first ship is always a friendly fishing boat so every night starts gently
            int f = l.IndexOf(ShipKind.Fishing);
            if (f > 0) { var t = l[0]; l[0] = l[f]; l[f] = t; }
            return l;
        }
    }

    public static class Levels
    {
        public const string Region = "Northern Fjords";

        static Vector3 R(float x, float z, float r) => new Vector3(x, z, r);

        public static readonly NightDef[] Nights =
        {
            new NightDef { name = "First Light", seed = 11,
                log = "The old keeper left. The lamp is mine now. The beam shines where I look. Hold it on a boat until it locks on, and light it again now and then, or it loses its way.",
                reefs = new[] { R(-3f, 12f, 1.2f), R(3.5f, 9f, 1.1f), R(0f, 17f, 1.3f) },
                fishing = 4, interval = 7f, drift = 0.7f },

            new NightDef { name = "Heavy Cargo", seed = 22,
                log = "Freighters tonight. Slow and heavy, they need the light on them much longer.",
                reefs = new[] { R(-4f, 8f, 1.2f), R(2f, 11f, 1.3f), R(-1f, 16f, 1.1f), R(4.5f, 17f, 1f) },
                fishing = 3, freighters = 2, interval = 6.5f, drift = 0.8f },

            new NightDef { name = "Two Lenses", seed = 33,
                log = "Found a second lens in the store room. WIDE catches more boats, NARROW locks them faster.",
                reefs = new[] { R(-5f, 10f, 1f), R(-1.5f, 9f, 1.2f), R(2.5f, 13f, 1.2f), R(5f, 8f, 1f), R(0f, 19f, 1.3f) },
                fishing = 6, freighters = 2, interval = 5f, drift = 0.9f, lens = true },

            new NightDef { name = "Fog Bank", seed = 44,
                log = "Fog rolls in from the sea. Boats inside it can't be seen until the beam finds them.",
                reefs = new[] { R(-3f, 7f, 1.1f), R(3f, 7f, 1.1f), R(0f, 12f, 1.4f), R(-4.5f, 16f, 1f), R(4f, 17f, 1.2f) },
                fishing = 5, freighters = 2, interval = 5.5f, drift = 1f, fog = 3, lens = true },

            new NightDef { name = "Wind the Lamp", seed = 55,
                log = "A storm. The clockwork that turns the lens runs down fast. Keep tapping the crank or the light goes out.",
                reefs = new[] { R(-5.5f, 12f, 1f), R(-2f, 8f, 1.1f), R(1.5f, 14f, 1.3f), R(4.5f, 9.5f, 1.1f), R(-1f, 20f, 1f) },
                fishing = 6, freighters = 3, interval = 5f, drift = 1f, storm = true, clockwork = true, lens = true },

            new NightDef { name = "Black Sails", seed = 66,
                log = "Black sails on the horizon. Pirates follow the light to the harbour. Keep them in the dark and let the rocks have them.",
                reefs = new[] { R(-4f, 9f, 1.2f), R(0f, 10.5f, 1f), R(4f, 9f, 1.2f), R(-2.5f, 16f, 1.1f), R(2.5f, 16.5f, 1.1f) },
                fishing = 5, freighters = 2, pirates = 2, interval = 5f, drift = 1.05f, clockwork = true, lens = true },

            new NightDef { name = "Busy Waters", seed = 77,
                log = "The whole fleet is coming home at once. Don't stay on one boat too long.",
                reefs = new[] { R(-5f, 7f, 1f), R(-2f, 11f, 1.2f), R(1.5f, 7.5f, 1f), R(4.5f, 12f, 1.2f), R(-4f, 17f, 1.1f), R(1f, 18f, 1.2f) },
                fishing = 9, freighters = 3, pirates = 2, interval = 3.4f, drift = 1.1f, clockwork = true, lens = true },

            new NightDef { name = "Ice Drift", seed = 88,
                log = "Icebergs broke off the glacier. They drift with the current, so the safe water keeps moving.",
                reefs = new[] { R(-4.5f, 9f, 1f), R(4f, 8f, 1.1f), R(0f, 15f, 1.2f) },
                fishing = 6, freighters = 3, pirates = 1, interval = 4.5f, drift = 1.1f, icebergs = 3, clockwork = true, lens = true },

            new NightDef { name = "The Storm", seed = 99,
                log = "The worst storm in years. Rain, fog and black sails. Keep that crank turning.",
                reefs = new[] { R(-5f, 11f, 1.1f), R(-2f, 7f, 1f), R(2f, 10f, 1.3f), R(5f, 6.5f, 1f), R(-1.5f, 16f, 1.2f), R(3.5f, 18f, 1.1f) },
                fishing = 7, freighters = 3, pirates = 2, interval = 4.2f, drift = 1.2f, fog = 2, storm = true, clockwork = true, lens = true },

            new NightDef { name = "The Longest Night", seed = 111,
                log = "The last entry in the old keeper's logbook stops on this night. I won't let the light go out.",
                reefs = new[] { R(-5f, 8f, 1f), R(-2.5f, 12f, 1.2f), R(0.5f, 8f, 1f), R(3f, 12.5f, 1.2f), R(5.5f, 9f, 1f), R(-3.5f, 18f, 1.1f), R(1.5f, 18.5f, 1.2f) },
                fishing = 10, freighters = 4, pirates = 3, interval = 3.3f, drift = 1.25f, fog = 2, icebergs = 2, storm = true, clockwork = true, lens = true },
        };
    }
}
