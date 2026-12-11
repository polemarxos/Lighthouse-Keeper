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

    public enum Upgrade { Lamp = 0, Lens = 1, Gears = 2, Spring = 3, Foghorn = 4, Workshop = 5, Quarters = 6, Flares = 7, Radio = 8, FogLamp = 9, Lifeboat = 10, Guns = 11, Assistant = 12, Tower = 13, SaltGlass = 14, Wiper = 15 }

    public static class Save
    {
        static bool B(string k, bool def) => PlayerPrefs.GetInt(k, def ? 1 : 0) == 1;
        static void SB(string k, bool v) { PlayerPrefs.SetInt(k, v ? 1 : 0); PlayerPrefs.Save(); }

        public static bool Sound { get => B("snd", true); set => SB("snd", value); }
        public static bool Vibrate { get => B("vib", true); set => SB("vib", value); }

        static readonly string[] VolKeys = { "vol_master", "vol_sea", "vol_fx", "vol_radio" };
        /// <summary>Volumes 0..1: 0 master, 1 sea and weather, 2 effects, 3 radio.</summary>
        public static float Vol(int i) => PlayerPrefs.GetFloat(VolKeys[i], 1f);
        public static void SetVol(int i, float v) { PlayerPrefs.SetFloat(VolKeys[i], Mathf.Clamp01(v)); PlayerPrefs.Save(); }

        /// <summary>Daily login reward: returns the streak day (1..) if a reward is due today, else 0.</summary>
        public static int ClaimLogin(out int coins, out int oil)
        {
            coins = 0; oil = 0;
            var today = System.DateTime.Now.Date;
            string last = PlayerPrefs.GetString("login_last", "");
            if (last == today.ToString("yyyyMMdd")) return 0;
            int streak = last == today.AddDays(-1).ToString("yyyyMMdd") ? PlayerPrefs.GetInt("login_streak", 0) + 1 : 1;
            PlayerPrefs.SetString("login_last", today.ToString("yyyyMMdd"));
            PlayerPrefs.SetInt("login_streak", streak);
            int d = (streak - 1) % 7 + 1;
            coins = 25 + 10 * (d - 1) + (d == 7 ? 100 : 0);
            oil = d == 7 ? 2 : 1;
            Coins += coins;
            Oil = Mathf.Min(OilMax, Oil + oil);
            PlayerPrefs.Save();
            return streak;
        }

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
        public static int WeeklyBest(int week) => PlayerPrefs.GetInt("weekly_" + week, 0);
        public static void SubmitWeekly(int week, int score) { if (score > WeeklyBest(week)) { PlayerPrefs.SetInt("weekly_" + week, score); PlayerPrefs.Save(); } }
        public static bool WeeklyWon(int week) => PlayerPrefs.GetInt("weeklywon_" + week, 0) == 1;
        public static void SetWeeklyWon(int week) { PlayerPrefs.SetInt("weeklywon_" + week, 1); PlayerPrefs.Save(); }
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
        /// <summary>Costs rise steeply: about twice the old price and more for every level.</summary>
        public int Cost(int lvl)
        {
            float c = baseCost * 2f * Mathf.Pow(lvl + 1, 1.3f) * (lvl < max ? 1f : 3f);
            return Mathf.RoundToInt(c / 5f) * 5;
        }
        /// <summary>How many regions the keeper has reached (1-4); 5 once the whole campaign is done.</summary>
        public static int Progress
        {
            get
            {
                if (Save.Stars(Levels.Nights.Length - 1) >= 0) return 5;
                int n = 1;
                for (int r = 1; r < Levels.Regions.Length; r++) if (Levels.RegionUnlocked(r)) n = r + 1;
                return n;
            }
        }
        /// <summary>The highest level you may buy now: tier I opens a part per region, tier II after the story.</summary>
        public int Cap
        {
            get
            {
                int p = Progress;
                if (p >= 5) return TotalMax;
                return Mathf.Clamp(Mathf.CeilToInt(max * p / 4f), 1, max);
            }
        }
        /// <summary>What unlocks the next level when it is capped.</summary>
        public string CapHint(int lvl) => lvl >= max ? "finish the story" : "reach region " + Mathf.Min(4, Progress + 1);
        public bool InTier2(int lvl) => tier2 && lvl >= max;

        public static readonly UpgradeInfo[] All =
        {
            // rooms
            new UpgradeInfo { id = Upgrade.Lamp, room = "Lamp Room", name = "Brighter Lamp", desc = "Faster locks; pirates slower to spot", max = 5, baseCost = 60 },
            new UpgradeInfo { id = Upgrade.Lens, room = "Lamp Room", name = "Wider Lens", desc = "A wider beam", max = 4, baseCost = 80 },
            new UpgradeInfo { id = Upgrade.Gears, room = "Clockwork Room", name = "Smooth Gears", desc = "The beam turns faster", max = 4, baseCost = 50 },
            new UpgradeInfo { id = Upgrade.Spring, room = "Clockwork Room", name = "Strong Spring", desc = "Clockwork runs down slower", max = 4, baseCost = 70 },
            new UpgradeInfo { id = Upgrade.Foghorn, room = "Fog Signal", name = "Foghorn", desc = "Button: the bay holds still for 3 s", max = 3, baseCost = 150 },
            new UpgradeInfo { id = Upgrade.Workshop, room = "Workshop", name = "Workshop", desc = "Slower wear, cheaper repairs", max = 4, baseCost = 90 },
            new UpgradeInfo { id = Upgrade.SaltGlass, room = "Lamp Room", name = "Salt-proof Glass", desc = "Grime builds 25% slower per level", max = 3, baseCost = 90, tier2 = false },
            new UpgradeInfo { id = Upgrade.Quarters, room = "Keeper's Quarters", name = "Quarters", desc = "+10% coins at dawn per level", max = 4, baseCost = 120 },
            // equipment
            new UpgradeInfo { id = Upgrade.Flares, equipment = true, room = "Signal Locker", name = "Signal Flares", desc = "Button: light an area, lock its boats", max = 3, baseCost = 120 },
            new UpgradeInfo { id = Upgrade.Radio, equipment = true, room = "Radio Room", name = "Radio", desc = "Calls new boats and boats in danger", max = 2, baseCost = 100, tier2 = false },
            new UpgradeInfo { id = Upgrade.FogLamp, equipment = true, room = "Lamp Room", name = "Fog Lamp", desc = "Lock in fog; level 2: see in fog", max = 2, baseCost = 110, tier2 = false },
            new UpgradeInfo { id = Upgrade.Lifeboat, equipment = true, room = "Lifeboat Station", name = "Lifeboat Station", desc = "Saves one wrecked crew per night", max = 2, baseCost = 150 },
            new UpgradeInfo { id = Upgrade.Guns, equipment = true, room = "Harbour", name = "Harbour Guns", desc = "Drives off one pirate raid a night", max = 2, baseCost = 140 },
            new UpgradeInfo { id = Upgrade.Assistant, equipment = true, room = "Keeper's Quarters", name = "Assistant Keeper", desc = "Cranks and does chores for you", max = 3, baseCost = 160 },
            new UpgradeInfo { id = Upgrade.Wiper, equipment = true, room = "Lamp Room", name = "Clockwork Wiper", desc = "Wipes the glass every 40/30/20 s", max = 3, baseCost = 130, tier2 = false },
            new UpgradeInfo { id = Upgrade.Tower, equipment = true, room = "Tower", name = "Taller Tower", desc = "+3 m per level: see farther", max = 3, baseCost = 250, tier2 = false },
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
