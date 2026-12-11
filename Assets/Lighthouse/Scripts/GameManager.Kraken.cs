using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    /// <summary>The kraken: tentacles grab a boat; light them until they let go.</summary>
    public partial class GameManager
    {
        readonly List<Kraken> krakens = new List<Kraken>();
        int krakensLeft, krakensBeaten, krakensLost;
        float krakenT;
        public const int KrakenReward = 30;

        bool KrakenNight => def != null && def.mode != Mode.Coop && def.mode != Mode.Tutorial && (def.krakens > 0 || def.mode == Mode.Endless);

        float KrakenInterval =>
            def.mode == Mode.Boss ? 11f :
            def.mode == Mode.Endless ? 45f :
            def.mode == Mode.Weekly ? 18f : 24f;

        float KrakenGrip => def.mode == Mode.Boss ? 7f : def.mode == Mode.Weekly ? 7.5f : 9f;

        void BeginKrakens()
        {
            ClearKrakens();
            krakensBeaten = krakensLost = 0;
            krakensLeft = def.mode == Mode.Endless ? 9999 : def.krakens;
            krakenT = def.mode == Mode.Endless ? 150f : def.mode == Mode.Boss ? 10f : 22f + (float)rnd.NextDouble() * 10f;
        }

        void ClearKrakens()
        {
            foreach (var k in krakens) k.Destroy();
            krakens.Clear();
        }

        void UpdateKrakens(float dt)
        {
            if (!KrakenNight) return;
            if (krakensLeft > 0)
            {
                krakenT -= dt;
                if (krakenT <= 0f)
                {
                    if (SpawnKraken()) { krakensLeft--; krakenT = KrakenInterval * (0.8f + (float)rnd.NextDouble() * 0.4f); }
                    else krakenT = 3f;
                }
            }

            float lm = LockMul * Harbour.LockMul;
            for (int i = krakens.Count - 1; i >= 0; i--)
            {
                var k = krakens[i];
                k.lit = InBeam(k.pos, k.Rad) || FlareLights(k.pos);
                int r = k.Step(dt, lm);
                if (r == 1)
                {
                    krakensBeaten++;
                    earned += KrakenReward;
                    Stats.Add("krakens");
                    Pop("KRAKEN DRIVEN OFF +" + KrakenReward, k.pos, Pal.H("E0A8FF"));
                    Sfx.I.Play("bell", 0.6f, 0.8f, Pan(k.pos));
                    Sfx.I.Play("whale", 0.6f, 0.7f, Pan(k.pos));
                }
                else if (r == 2)
                {
                    krakensLost++;
                    var s = k.target;
                    s.ForceWreck();
                    Pop("DRAGGED UNDER BY THE KRAKEN!", s.pos, Pal.H("FF5A4A"));
                    if (s.kind != ShipKind.Ghost) SpawnWreckage(s);
                    if (!PreEvent(s, 2)) { HandleEvent(s, 2); PostEvent(s, 2); }
                    TrackOutcome(s, 2);
                    Haptics.Buzz();
                }
                if (k.Done) { k.Destroy(); krakens.RemoveAt(i); }
            }
        }

        void KrakenVisuals(float time) { foreach (var k in krakens) k.Visual(time); }

        bool SpawnKraken()
        {
            Ship best = null; float bestScore = -1f;
            foreach (var s in ships)
            {
                if (!s.Active || !s.Friendly || s.gripped || s.kind == ShipKind.Ghost || s.boss) continue;
                float fromMe = (s.pos - MyOrigin).magnitude;
                if (fromMe < 9f) continue; // not right under the lighthouse
                float fromHarbour = float.MaxValue;
                foreach (var h in World.Harbours) fromHarbour = Mathf.Min(fromHarbour, (s.pos - new Vector2(h.x, h.z)).magnitude);
                if (fromHarbour < 7f) continue;
                bool taken = false;
                foreach (var k in krakens) if (k.target == s) taken = true;
                if (taken) continue;
                float score = fromHarbour + (float)rnd.NextDouble() * 6f;
                if (score > bestScore) { bestScore = score; best = s; }
            }
            if (best == null) return false;
            var kr = new Kraken(best, shipRoot, KrakenGrip, rnd);
            krakens.Add(kr);
            Pop("KRAKEN!", best.pos, Pal.H("C070FF"));
            Sfx.I.Play("whale", 0.9f, 0.5f, Pan(best.pos));
            Sfx.I.Play("toot", 0.5f, 0.8f, Pan(best.pos));
            Radio("Tentacles round a boat! Light them!");
            Haptics.Buzz();
            return true;
        }
    }
}
