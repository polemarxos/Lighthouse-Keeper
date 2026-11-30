using UnityEngine;

namespace Lighthouse
{
    public static class GameInfo
    {
        public const string Name = "Lighthouse Keeper";
        public const string Tagline = "Keep the light. Bring them home.";
    }

    /// <summary>Starts the game automatically in any scene: no scene setup or prefabs needed.</summary>
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (GameManager.Instance != null) return;
            new GameObject(GameInfo.Name).AddComponent<GameManager>();
        }
    }

    /// <summary>Colour helpers.</summary>
    public static class Pal
    {
        public static Color H(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
    }

    public enum Upgrade { Lamp = 0, Lens = 1, Gears = 2, Spring = 3, Foghorn = 4, Workshop = 5, Quarters = 6, Flares = 7, Radio = 8, FogLamp = 9, Lifeboat = 10, Guns = 11, Assistant = 12, Tower = 13 }

    public static class Save
    {
        static bool B(string k, bool def) => PlayerPrefs.GetInt(k, def ? 1 : 0) == 1;
        static void SB(string k, bool v) { PlayerPrefs.SetInt(k, v ? 1 : 0); PlayerPrefs.Save(); }

        public static bool Sound { get => B("snd", true); set => SB("snd", value); }
        public static bool Vibrate { get => B("vib", true); set => SB("vib", value); }

        public static int Coins { get => PlayerPrefs.GetInt("coins", 0); set { PlayerPrefs.SetInt("coins", Mathf.Max(0, value)); PlayerPrefs.Save(); } }

        /// <summary>Best stars (0-3) for a night; -1 = never finished.</summary>
        public static int Stars(int night) => PlayerPrefs.GetInt("stars_" + night, -1);
        public static void SubmitStars(int night, int stars)
        {
            if (stars > Stars(night)) { PlayerPrefs.SetInt("stars_" + night, stars); PlayerPrefs.Save(); }
        }
        public static bool Unlocked(int night) => night == 0 || Stars(night - 1) >= 0;
        public static int TotalStars
        {
            get { int s = 0; for (int i = 0; i < Levels.Nights.Length; i++) s += Mathf.Max(0, Stars(i)); return s; }
        }

        // ---- keeper life ----
        /// <summary>Lamp condition 0..100: wears down every night, repaired in the Lighthouse screen.</summary>
        public static int LampCond { get => PlayerPrefs.GetInt("lampcond", 100); set { PlayerPrefs.SetInt("lampcond", Mathf.Clamp(value, 0, 100)); PlayerPrefs.Save(); } }
        /// <summary>Barrels of lamp oil: one per campaign or endless night.</summary>
        public static int Oil { get => PlayerPrefs.GetInt("oil", 3); set { PlayerPrefs.SetInt("oil", Mathf.Clamp(value, 0, OilMax)); PlayerPrefs.Save(); } }
        public const int OilMax = 9;

        public static string PlayerName
        {
            get
            {
                string n = PlayerPrefs.GetString("pname", "");
                if (string.IsNullOrEmpty(n)) { n = "Keeper" + Random.Range(100, 1000); PlayerPrefs.SetString("pname", n); PlayerPrefs.Save(); }
                return n;
            }
            set { PlayerPrefs.SetString("pname", value); PlayerPrefs.Save(); }
        }

        // ---- endgame ----
        public static int EndlessBest { get => PlayerPrefs.GetInt("endless_best", 0); set { PlayerPrefs.SetInt("endless_best", value); PlayerPrefs.Save(); } }
        public static int DailyBest(int day) => PlayerPrefs.GetInt("daily_" + day, 0);
        public static void SubmitDaily(int day, int score)
        {
            if (score > DailyBest(day)) PlayerPrefs.SetInt("daily_" + day, score);
            int last = PlayerPrefs.GetInt("daily_last", 0);
            if (last != day)
            {
                int yesterday = int.Parse(System.DateTime.ParseExact(day.ToString(), "yyyyMMdd", null).AddDays(-1).ToString("yyyyMMdd"));
                PlayerPrefs.SetInt("daily_streak", last == yesterday ? DailyStreak + 1 : 1);
                PlayerPrefs.SetInt("daily_last", day);
            }
            PlayerPrefs.Save();
        }
        public static int DailyStreak => PlayerPrefs.GetInt("daily_streak", 0);
        public static bool EndingSeen { get => PlayerPrefs.GetInt("ending", 0) == 1; set { PlayerPrefs.SetInt("ending", value ? 1 : 0); PlayerPrefs.Save(); } }

        public static int GoldStars(int night) => PlayerPrefs.GetInt("gstars_" + night, -1);
        public static void SubmitGoldStars(int night, int stars) { if (stars > GoldStars(night)) { PlayerPrefs.SetInt("gstars_" + night, stars); PlayerPrefs.Save(); } }
        public static int GoldStarsTotal { get { int s = 0; for (int i = 0; i < Levels.Nights.Length; i++) s += Mathf.Max(0, GoldStars(i)); return s; } }

        public static int Level(Upgrade u) => PlayerPrefs.GetInt("up_" + (int)u, 0);
        public static void SetLevel(Upgrade u, int lvl) { PlayerPrefs.SetInt("up_" + (int)u, lvl); PlayerPrefs.Save(); }
    }

    public class UpgradeInfo
    {
        public Upgrade id;
        public string name, desc, room;
        public int max, baseCost;
        public bool tier2 = true, equipment;
        /// <summary>With tier II the upgrade continues past its first maximum up to twice as far, at triple cost.</summary>
        public int TotalMax => tier2 ? max * 2 : max;
        public int Cost(int lvl) => lvl < max ? baseCost * (lvl + 1) : baseCost * (lvl + 1) * 3;
        public bool InTier2(int lvl) => tier2 && lvl >= max;

        public static readonly UpgradeInfo[] All =
        {
            // rooms
            new UpgradeInfo { id = Upgrade.Lamp, room = "Lamp Room", name = "Brighter Lamp", desc = "Locks 15% faster, last 10% longer; pirates 20% slower to spot the harbour", max = 5, baseCost = 60 },
            new UpgradeInfo { id = Upgrade.Lens, room = "Lamp Room", name = "Wider Lens", desc = "The beam gets a little wider", max = 4, baseCost = 80 },
            new UpgradeInfo { id = Upgrade.Gears, room = "Clockwork Room", name = "Smooth Gears", desc = "The beam turns faster", max = 4, baseCost = 50 },
            new UpgradeInfo { id = Upgrade.Spring, room = "Clockwork Room", name = "Strong Spring", desc = "The clockwork runs down slower", max = 4, baseCost = 70 },
            new UpgradeInfo { id = Upgrade.Foghorn, room = "Fog Signal", name = "Foghorn", desc = "Button: nearby ships stop for 3 s", max = 3, baseCost = 150 },
            new UpgradeInfo { id = Upgrade.Workshop, room = "Workshop", name = "Workshop", desc = "Lamp wears slower, repairs cheaper", max = 4, baseCost = 90 },
            new UpgradeInfo { id = Upgrade.Quarters, room = "Keeper's Quarters", name = "Quarters", desc = "+10% coins at dawn per level", max = 4, baseCost = 120 },
            // equipment
            new UpgradeInfo { id = Upgrade.Flares, equipment = true, room = "Signal Locker", name = "Signal Flares", desc = "Button: a flare lights an area and locks every boat in it", max = 3, baseCost = 120 },
            new UpgradeInfo { id = Upgrade.Radio, equipment = true, room = "Radio Room", name = "Radio", desc = "Calls new boats (and later, boats in danger) with direction", max = 2, baseCost = 100, tier2 = false },
            new UpgradeInfo { id = Upgrade.FogLamp, equipment = true, room = "Lamp Room", name = "Fog Lamp", desc = "Full lock speed in fog; level 2: see boats inside fog", max = 2, baseCost = 110, tier2 = false },
            new UpgradeInfo { id = Upgrade.Lifeboat, equipment = true, room = "Lifeboat Station", name = "Lifeboat Station", desc = "Per level, once a night: a wrecked crew is saved (no wreck)", max = 2, baseCost = 150 },
            new UpgradeInfo { id = Upgrade.Guns, equipment = true, room = "Harbour", name = "Harbour Guns", desc = "Per level, once a night: a pirate raid is fought off", max = 2, baseCost = 140 },
            new UpgradeInfo { id = Upgrade.Assistant, equipment = true, room = "Keeper's Quarters", name = "Assistant Keeper", desc = "Cranks the clockwork and does chores for you", max = 3, baseCost = 160 },
            new UpgradeInfo { id = Upgrade.Tower, equipment = true, room = "Tower", name = "Taller Tower", desc = "+3 m per level: see and shine farther", max = 3, baseCost = 250, tier2 = false },
        };
    }

    public static class Haptics
    {
        public static void Buzz()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Save.Vibrate) Handheld.Vibrate();
#endif
        }
    }
}
