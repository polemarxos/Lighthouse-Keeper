using System;
using UnityEngine;

namespace Lighthouse
{
    /// <summary>
    /// Seasonal events: each runs for a few weeks a year with 3 special nights. Finishing all three
    /// gives coins and an exclusive beam colour and tower paint.
    /// </summary>
    public class SeasonEvent
    {
        public string id, name, blurb, theme;
        public int fromMonth, fromDay, toMonth, toDay, region;
        public StyleItem beam, tower;
        public string[] nightNames, logs;
        public Action<NightDef, int> setup;
        public const int Reward = 300;

        public bool ActiveOn(DateTime d)
        {
            int md = d.Month * 100 + d.Day, a = fromMonth * 100 + fromDay, b = toMonth * 100 + toDay;
            return a <= b ? md >= a && md <= b : md >= a || md <= b; // ranges may wrap over New Year
        }
        public bool Active => ActiveOn(DateTime.Now);
        public bool NightDone(int i) => PlayerPrefs.GetInt("ev_" + id + "_" + i, 0) == 1;
        public void MarkNight(int i) { PlayerPrefs.SetInt("ev_" + id + "_" + i, 1); PlayerPrefs.Save(); }
        public bool AllDone { get { for (int i = 0; i < 3; i++) if (!NightDone(i)) return false; return true; } }
        public bool Rewarded { get => PlayerPrefs.GetInt("ev_" + id + "_rw", 0) == 1; set { PlayerPrefs.SetInt("ev_" + id + "_rw", value ? 1 : 0); PlayerPrefs.Save(); } }

        public DateTime Ends
        {
            get
            {
                var now = DateTime.Now;
                var end = new DateTime(now.Year, toMonth, toDay);
                if (end < now.Date) end = end.AddYears(1);
                return end;
            }
        }

        public NightDef Night(int i)
        {
            var d = new NightDef
            {
                name = nightNames[i], log = logs[i], mode = Mode.Event, eventId = id, eventNight = i, theme = theme,
                region = region, seed = 7000 + id.GetHashCode() % 500 + i * 31, clockwork = true, lens = true, weather = 1,
            };
            setup(d, i);
            if (d.reefs == null) d.reefs = Levels.Layout(region == 2 ? "coral" : i == 1 ? "channel" : "scatter", region == 2 ? 10 : 6 + i, d.seed, region == 2);
            return d;
        }

        static StyleItem S(string id, string name, string a, string b) =>
            new StyleItem { id = id, name = name, a = Pal.H(a), b = Pal.H(b), cost = 0, needMedals = 0, needRank = 1, eventOnly = true };

        public static readonly SeasonEvent[] All =
        {
            new SeasonEvent { id = "winter", name = "Winter Festival", theme = "winter", region = 0, fromMonth = 12, fromDay = 1, toMonth = 1, toDay = 6,
                blurb = "Northern lights over the fjord, and every boat is strung with festive lights on the way home for the holidays.",
                beam = S("beam_aurora", "Aurora", "9FFFD8", "C8A0FF"), tower = S("tower_holly", "Holly", "F4F1EA", "1F6B3A"),
                nightNames = new[] { "Festival Lights", "The Long Dark", "Midwinter" },
                logs = new[] { "The village has hung lanterns on every mast. Bring the festival boats home.",
                               "The longest night of the year, and the fjord is full of ice.",
                               "Midwinter: the whole fleet comes home for the feast. Northern lights overhead." },
                setup = (d, i) => { d.fishing = 7 + i * 2; d.freighters = 2 + i; d.icebergs = 1 + i; d.interval = 4.2f - i * 0.4f; d.drift = 1.1f + i * 0.1f; d.storm = i == 1; d.pirates = i; } },
            new SeasonEvent { id = "halloween", name = "Ghost Fleet Night", theme = "halloween", region = 3, fromMonth = 10, fromDay = 20, toMonth = 11, toDay = 3,
                blurb = "Once a year the drowned fleet sails out of the fog all at once. Pumpkin lanterns float on the bay.",
                beam = S("beam_pumpkin", "Pumpkin", "FF8A2A", "FF8A2A"), tower = S("tower_haunt", "Haunted", "3A3A3A", "FF8A2A"),
                nightNames = new[] { "Pumpkin Tide", "All Hallows' Fog", "The Drowned Fleet" },
                logs = new[] { "Pumpkin lanterns bob on the water. Something moves in the fog behind them.",
                               "Fog as thick as wool, and ghosts inside it.",
                               "Every ghost ship that ever sank on this coast, all in one night." },
                setup = (d, i) => { d.fishing = 6 + i; d.freighters = 2; d.ghosts = 3 + i * 2; d.fog = 2 + i; d.interval = 4f - i * 0.3f; d.drift = 1.2f + i * 0.1f; } },
            new SeasonEvent { id = "spring", name = "Spring Regatta", theme = "spring", region = 1, fromMonth = 4, fromDay = 1, toMonth = 4, toDay = 30,
                blurb = "The racing season opens: fast boats, lots of them, all racing for the harbour at once.",
                beam = S("beam_primrose", "Primrose", "FFF07A", "FFF07A"), tower = S("tower_regatta", "Regatta", "FFFFFF", "1E6FD9"),
                nightNames = new[] { "Starting Gun", "Close Racing", "The Cup" },
                logs = new[] { "Twenty boats over the start line. Keep them off the rocks!", "The fleet bunches up in the channel.", "The final race for the Keeper's Cup." },
                setup = (d, i) => { d.fishing = 12 + i * 3; d.rescue = 1; d.interval = 2.4f - i * 0.2f; d.drift = 1.15f; d.weather = 2; } },
            new SeasonEvent { id = "summer", name = "Lantern Night", theme = "summer", region = 2, fromMonth = 7, fromDay = 15, toMonth = 8, toDay = 31,
                blurb = "The islanders send paper lanterns into the sky, and floating lanterns drift across the warm bay. Light them for gifts.",
                beam = S("beam_lantern", "Lantern Red", "FF6A4A", "FF6A4A"), tower = S("tower_sand", "Summer Sand", "F3E3C0", "2EA3A3"),
                nightNames = new[] { "First Lanterns", "Whale Lights", "Ten Thousand Lanterns" },
                logs = new[] { "The sky fills with paper lanterns. Light the floating ones for gifts.", "Whales come to see the lanterns.", "The whole island lets its lanterns go tonight." },
                setup = (d, i) => { d.fishing = 7 + i * 2; d.freighters = 2; d.liners = 1; d.whales = i; d.pirates = 1 + i; d.interval = 3.8f - i * 0.3f; d.drift = 1.2f; } },
        };

        public static SeasonEvent Current { get { foreach (var e in All) if (e.Active) return e; return null; } }
        public static SeasonEvent Get(string id) { foreach (var e in All) if (e.id == id) return e; return null; }
    }
}
