using UnityEngine;

namespace Lighthouse
{
    /// <summary>
    /// Restore the harbour: a long coin project. Each piece is bought in order, shows up in the
    /// harbour towns and gives a small lasting bonus.
    /// </summary>
    public static class Harbour
    {
        public class Project { public string name, desc; public int cost; }

        public static readonly Project[] All =
        {
            new Project { name = "Mend the Jetty", desc = "+5% coins at dawn", cost = 400 },
            new Project { name = "Net Loft", desc = "Fishing boats pay +5 coins", cost = 600 },
            new Project { name = "Chandlery", desc = "Oil and repairs 25% cheaper", cost = 900 },
            new Project { name = "Signal Mast", desc = "Boats lock 8% faster", cost = 1200 },
            new Project { name = "Breakwater", desc = "Locks last 15% longer", cost = 1600 },
            new Project { name = "Harbour Tavern", desc = "+10% coins at dawn", cost = 2100 },
            new Project { name = "Watch House", desc = "Pirates 15% slower to spot the harbour", cost = 2700 },
            new Project { name = "Harbour Lights", desc = "+10% coins; lamps line both harbours", cost = 3500 },
        };

        public static int Level { get => PlayerPrefs.GetInt("harbour", 0); set { PlayerPrefs.SetInt("harbour", value); PlayerPrefs.Save(); } }
        public static bool Has(int i) => Level > i;
        public static bool Done => Level >= All.Length;

        public static float CoinMul => 1f + (Has(0) ? 0.05f : 0f) + (Has(5) ? 0.1f : 0f) + (Has(7) ? 0.1f : 0f);
        public static int FishBonus => Has(1) ? 5 : 0;
        public static float PriceMul => Has(2) ? 0.75f : 1f;
        public static float LockMul => Has(3) ? 1.08f : 1f;
        public static float HoldMul => Has(4) ? 1.15f : 1f;
        public static float PirateMul => Has(6) ? 0.85f : 1f;
    }
}
