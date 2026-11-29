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

    public enum Upgrade { Lamp = 0, Lens = 1, Gears = 2, Spring = 3, Foghorn = 4 }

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

        public static int Level(Upgrade u) => PlayerPrefs.GetInt("up_" + (int)u, 0);
        public static void SetLevel(Upgrade u, int lvl) { PlayerPrefs.SetInt("up_" + (int)u, lvl); PlayerPrefs.Save(); }
    }

    public class UpgradeInfo
    {
        public Upgrade id;
        public string name, desc;
        public int max, baseCost;
        public int Cost(int lvl) => baseCost * (lvl + 1);

        public static readonly UpgradeInfo[] All =
        {
            new UpgradeInfo { id = Upgrade.Lamp, name = "Brighter Lamp", desc = "Ships lock on 15% faster per level", max = 5, baseCost = 60 },
            new UpgradeInfo { id = Upgrade.Lens, name = "Wider Lens", desc = "The beam gets wider", max = 4, baseCost = 80 },
            new UpgradeInfo { id = Upgrade.Gears, name = "Smooth Gears", desc = "The beam turns faster", max = 4, baseCost = 50 },
            new UpgradeInfo { id = Upgrade.Spring, name = "Strong Spring", desc = "The clockwork runs down slower", max = 4, baseCost = 70 },
            new UpgradeInfo { id = Upgrade.Foghorn, name = "Foghorn", desc = "Button: ships nearby stop for 3 s. Later levels: shorter cooldown", max = 3, baseCost = 150 },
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
