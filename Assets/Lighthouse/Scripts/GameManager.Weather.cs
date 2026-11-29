using UnityEngine;

namespace Lighthouse
{
    /// <summary>
    /// Random weather during a night: squalls (a short storm), gusts that push unlit boats
    /// sideways, and fog banks rolling in. How often depends on the night's weather level.
    /// </summary>
    public partial class GameManager
    {
        float eventT, squallT, gustT;
        Vector2 gustDir;
        bool stormShown;
        string bannerText;
        float bannerT;

        bool StormNow => def != null && (def.storm || squallT > 0f) && (state == State.Playing || state == State.Paused);
        Vector2 Gust => gustT > 0f ? gustDir * Mathf.Sin(Mathf.Clamp01(gustT / 12f) * Mathf.PI) : Vector2.zero;

        void ResetWeather()
        {
            eventT = 20f + Random.value * 15f;
            squallT = gustT = 0f;
            bannerT = 0f;
            stormShown = def != null && def.storm;
            world.SetStorm(stormShown);
        }

        void Banner(string text)
        {
            bannerText = text;
            bannerT = 3.5f;
        }

        void UpdateWeather(float dt)
        {
            bannerT = Mathf.Max(0f, bannerT - dt);
            squallT = Mathf.Max(0f, squallT - dt);
            gustT = Mathf.Max(0f, gustT - dt);

            if (def.weather > 0)
            {
                eventT -= dt;
                if (eventT <= 0f)
                {
                    eventT = def.weather >= 2 ? 22f + Random.value * 18f : 40f + Random.value * 30f;
                    int pick = Random.Range(0, 3);
                    if (pick == 0 && !def.storm)
                    {
                        squallT = 15f;
                        Banner("SQUALL!");
                    }
                    else if (pick == 1 || def.storm && pick == 0)
                    {
                        gustT = 12f;
                        bool fromWest = Random.value < 0.5f;
                        gustDir = new Vector2(fromWest ? 1f : -1f, 0f) * (def.weather >= 2 ? 0.75f : 0.55f) * World.S;
                        Banner(fromWest ? "GUST FROM THE WEST  >>>" : "<<<  GUST FROM THE EAST");
                        Sfx.I.Play("gust", 0.8f, 1f, fromWest ? -0.6f : 0.6f);
                    }
                    else
                    {
                        world.AddFogPatch(rnd);
                        Banner("FOG ROLLING IN");
                    }
                }
            }

            bool storm = StormNow;
            if (storm != stormShown)
            {
                stormShown = storm;
                world.SetStorm(storm);
                Sfx.I.storm = storm;
            }

            if (storm)
            {
                stormT -= dt;
                if (stormT <= 0f)
                {
                    stormT = 6f + Random.value * 8f;
                    flashT = 0.45f;
                    Sfx.I.Play("thunder", 0.55f + Random.value * 0.3f, 0.85f + Random.value * 0.3f);
                }
            }
        }
    }
}
