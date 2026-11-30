using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lighthouse
{
    /// <summary>All sound is synthesised at startup: waves, storm, bells, foghorn. No audio assets.</summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        const int SR = 44100;
        const float TAU = 6.2831853f;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] pool;
        int next;
        AudioSource waves, wind, rain;
        readonly System.Random rng = new System.Random(7);
        float hornT = 20f;
        public bool storm;

        void Awake()
        {
            I = this;
            pool = new AudioSource[14];
            for (int i = 0; i < pool.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                pool[i] = s;
            }
            BuildAll();
            waves = Loop("waves", 0.5f, true);
            wind = Loop("wind", 0f, true);
            rain = Loop("rain", 0f, true);
            ApplySettings();
        }

        AudioSource Loop(string clip, float vol, bool play)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clips[clip];
            s.loop = true;
            s.volume = vol;
            if (play) s.Play();
            return s;
        }

        public void ApplySettings() => AudioListener.volume = Save.Sound ? Save.Vol(0) : 0f;

        public void Play(string name, float vol = 1f, float pitch = 1f, float pan = 0f)
        {
            if (!clips.TryGetValue(name, out var c)) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.Stop();
            s.clip = c;
            s.volume = Mathf.Clamp01(vol * Save.Vol(name == "radio" ? 3 : 2));
            s.pitch = pitch;
            s.panStereo = Mathf.Clamp(pan, -1f, 1f);
            s.Play();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float wv = storm ? 0.75f : 0.5f;
            float sea = Save.Vol(1);
            waves.volume = Mathf.MoveTowards(waves.volume, wv * sea, dt * 0.3f);
            wind.volume = Mathf.MoveTowards(wind.volume, (storm ? 0.45f : 0.08f) * sea, dt * 0.3f);
            if (!wind.isPlaying) wind.Play();
            float rv = storm ? 0.3f * sea : 0f;
            rain.volume = Mathf.MoveTowards(rain.volume, rv, dt * 0.3f);
            if (rv > 0f && !rain.isPlaying) rain.Play();
            if (rain.volume <= 0f && rain.isPlaying) rain.Stop();

            // a far-away foghorn now and then
            hornT -= dt;
            if (hornT <= 0f)
            {
                hornT = 25f + (float)rng.NextDouble() * 30f;
                Play("horn", 0.12f, 0.8f, (float)rng.NextDouble() * 1.4f - 0.7f);
            }
        }

        float N() => (float)(rng.NextDouble() * 2.0 - 1.0);
        static float Env(float t, float a, float decay) => (t < a ? t / a : 1f) * Mathf.Exp(-Mathf.Max(0f, t - a) * decay);

        void Synth(string name, float seconds, Func<float, float> f, bool loop = false)
        {
            int n = Mathf.Max(1, (int)(seconds * SR));
            int extra = loop ? SR / 2 : 0;
            var raw = new float[n + extra];
            for (int i = 0; i < raw.Length; i++) raw[i] = f(i / (float)SR);
            var d = new float[n];
            Array.Copy(raw, d, n);
            if (loop)
                for (int i = 0; i < extra; i++) { float k = i / (float)extra; d[i] = d[i] * k + raw[n + i] * (1f - k); }
            else
            {
                int fo = Mathf.Min(n, 400);
                for (int i = 0; i < fo; i++) d[n - 1 - i] *= i / (float)fo;
            }
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(d, 0);
            clips[name] = clip;
        }

        void BuildAll()
        {
            // Waves: low noise with slow swells (period ~5 s), seamless loop
            float a = 0f, b = 0f;
            Synth("waves", 10f, t =>
            {
                a += (N() - a) * 0.02f;
                b += (a - b) * 0.08f;
                float swell = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(TAU * t / 5f), 2f);
                float swell2 = 0.5f + 0.5f * Mathf.Sin(TAU * t / 2.5f + 1.3f);
                return b * 3.2f * swell * (0.7f + 0.3f * swell2);
            }, true);

            float w = 0f, w2 = 0f;
            Synth("wind", 8f, t =>
            {
                float g = 0.015f + 0.012f * Mathf.Sin(TAU * t / 4f);
                w += (N() - w) * g;
                w2 += (w - w2) * 0.06f;
                return w2 * 2.6f * (0.55f + 0.45f * Mathf.Sin(TAU * t / 2f + 1f));
            }, true);

            float rl = 0f;
            Synth("rain", 5f, t =>
            {
                rl += (N() - rl) * 0.4f;
                return rl * 0.5f + (rng.NextDouble() < 0.0008 ? N() * 0.7f : 0f);
            }, true);

            // Lock-on: two-note glassy chime
            Synth("chime", 0.8f, t =>
            {
                float s = Mathf.Sin(TAU * 1318.5f * t) * Env(t, 0.002f, 6f) * 0.3f;
                float t2 = t - 0.09f;
                if (t2 > 0) s += Mathf.Sin(TAU * 1975.5f * t2) * Env(t2, 0.002f, 5f) * 0.28f;
                return s;
            });

            // Harbour bell: inharmonic bell partials
            Synth("bell", 2.2f, t =>
            {
                float[] f = { 523f, 1046f, 1258f, 1568f, 2093f };
                float[] g = { 0.5f, 0.3f, 0.2f, 0.12f, 0.08f };
                float s = 0f;
                for (int i = 0; i < f.Length; i++) s += Mathf.Sin(TAU * f[i] * t) * g[i] * Mathf.Exp(-t * (1.6f + i * 0.9f));
                return s * 0.5f * (t < 0.003f ? t / 0.003f : 1f);
            });

            // Wreck: wood crack + low thump + splash noise
            float sp = 0f;
            Synth("crash", 1.4f, t =>
            {
                sp += (N() - sp) * 0.25f;
                float crack = N() * Env(t, 0.001f, 30f) * 0.6f;
                float thump = Mathf.Sin(TAU * Mathf.Lerp(110f, 45f, Mathf.Clamp01(t * 3f)) * t) * Env(t, 0.003f, 6f) * 0.7f;
                float splash = sp * Env(t - 0.08f < 0 ? 0 : t - 0.08f, 0.05f, 3f) * (t > 0.08f ? 0.6f : 0f);
                return crack + thump + splash;
            });

            // Foghorn: low reedy tone with a slow swell
            Synth("horn", 2.6f, t =>
            {
                float env = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((2.6f - t) / 0.5f);
                float f = 98f * (1f + 0.004f * Mathf.Sin(TAU * 5f * t));
                float s = 0f;
                for (int h = 1; h <= 7; h++) s += Mathf.Sin(TAU * f * h * t) / h;
                return s * env * 0.32f;
            });

            // Short ship's horn: distress / lost-the-light cue
            Synth("toot", 0.9f, t =>
            {
                float env = Mathf.Clamp01(t / 0.04f) * Mathf.Clamp01((0.9f - t) / 0.25f);
                float f = 220f, x = 0f;
                for (int h = 1; h <= 5; h++) x += Mathf.Sin(TAU * f * h * t) / h;
                return x * env * 0.3f;
            });

            // Whale: low rising moan with a breathy blow
            float wb = 0f;
            Synth("whale", 2.4f, t =>
            {
                float f = 70f + 90f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 2.2f));
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 2.4f));
                wb += (N() - wb) * 0.2f;
                float blow = t < 0.5f ? wb * (1f - t / 0.5f) * 0.6f : 0f;
                return (Mathf.Sin(TAU * f * t) + 0.3f * Mathf.Sin(TAU * f * 2.01f * t)) * env * 0.35f + blow;
            });

            // Ghost: detuned eerie chord swelling and fading
            Synth("ghost", 2.2f, t =>
            {
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 2.2f));
                float s = Mathf.Sin(TAU * 440f * t) + Mathf.Sin(TAU * 446f * t) + 0.7f * Mathf.Sin(TAU * 523f * t * (1f + 0.01f * Mathf.Sin(TAU * 3f * t)));
                return s * env * 0.12f;
            });

            // Gust: a rushing swell of wind
            float gw = 0f, gw2 = 0f;
            Synth("gust", 2.5f, t =>
            {
                gw += (N() - gw) * 0.06f;
                gw2 += (gw - gw2) * 0.1f;
                return gw2 * 3.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 2.5f));
            });

            // Flare: whoosh up and a pop
            float fl = 0f;
            Synth("flare", 1.6f, t =>
            {
                fl += (N() - fl) * 0.3f;
                float whoosh = t < 0.9f ? fl * Mathf.Sin(Mathf.PI * t / 0.9f) * 0.5f : 0f;
                float pop = t > 0.9f ? (N() * 0.6f + Mathf.Sin(TAU * 90f * t) * 0.5f) * Mathf.Exp(-(t - 0.9f) * 9f) : 0f;
                return whoosh + pop;
            });

            // Radio: crackle and a short beep
            Synth("radio", 0.45f, t => (N() * 0.25f * (0.5f + 0.5f * Mathf.Sin(TAU * 13f * t)) + (t > 0.3f ? Mathf.Sin(TAU * 1400f * t) * 0.2f : 0f)) * Env(t, 0.005f, 3f));

            // Harbour gun: deep boom
            Synth("boom", 2f, t => (Mathf.Sin(TAU * Mathf.Lerp(80f, 35f, Mathf.Clamp01(t)) * t) * 0.8f + N() * 0.5f * Mathf.Exp(-t * 6f)) * Env(t, 0.002f, 2.2f));

            // Crank ratchet click
            Synth("crank", 0.06f, t => (N() * 0.6f + Mathf.Sin(TAU * 2400f * t) * 0.4f) * Env(t, 0.0005f, 90f) * 0.6f);

            // Thunder: long low rumble
            float th = 0f, th2 = 0f;
            Synth("thunder", 3.5f, t =>
            {
                th += (N() - th) * 0.03f;
                th2 += (th - th2) * 0.05f;
                float env = (t < 0.05f ? t / 0.05f : 1f) * Mathf.Exp(-t * 1.1f) * (0.7f + 0.3f * Mathf.Sin(TAU * t * 1.7f));
                return th2 * env * 6f;
            });

            Synth("coin", 0.25f, t => (Mathf.Sin(TAU * 1568f * t) * (t < 0.06f ? 1f : 0f) + Mathf.Sin(TAU * 2093f * t) * (t >= 0.06f ? 1f : 0f)) * Env(t, 0.002f, 12f) * 0.3f);
            Synth("ui", 0.07f, t => Mathf.Sin(TAU * 1100f * t) * Env(t, 0.001f, 60f) * 0.35f);
            Synth("raid", 1.0f, t => Mathf.Sign(Mathf.Sin(TAU * Mathf.Lerp(440f, 220f, t) * t)) * Env(t, 0.01f, 3f) * 0.18f);

            Synth("dawn", 2.4f, t =>
            {
                float[] f = { 523.25f, 659.25f, 783.99f, 1046.5f };
                float s = 0f;
                for (int i = 0; i < 4; i++)
                {
                    float tt = t - i * 0.16f;
                    if (tt < 0) continue;
                    s += (Mathf.Sin(TAU * f[i] * tt) + 0.2f * Mathf.Sin(TAU * f[i] * 2f * tt)) * Env(tt, 0.01f, 1.6f) * 0.2f;
                }
                return s;
            });

            Synth("fail", 1.6f, t =>
            {
                float[] f = { 392f, 349.2f, 311.1f };
                float s = 0f;
                for (int i = 0; i < 3; i++)
                {
                    float tt = t - i * 0.3f;
                    if (tt < 0) continue;
                    s += Mathf.Sin(TAU * f[i] * tt) * Env(tt, 0.01f, 2.5f) * 0.25f;
                }
                return s;
            });
        }
    }
}
