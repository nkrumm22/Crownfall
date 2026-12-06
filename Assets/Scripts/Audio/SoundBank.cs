using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    public enum SoundId
    {
        SwordHit, ArrowShoot, ArrowHit, Chop, Mine, Hammer, Death, Collapse,
        Select, Acknowledge, Error, Complete, UnitReady, Horn, Victory, Defeat, Click,
    }

    /// <summary>
    /// Every sound in the game is synthesised here in code (sine waves, filtered noise and a
    /// plucked-string algorithm), so there are no audio files and no licences to worry about.
    /// </summary>
    public static class SoundBank
    {
        public const int SampleRate = 22050;
        static readonly Dictionary<SoundId, AudioClip> clips = new Dictionary<SoundId, AudioClip>();
        static AudioClip music;
        static uint noiseState = 12345;

        public static AudioClip Get(SoundId id)
        {
            if (clips.TryGetValue(id, out var c) && c != null) return c;
            c = Create(id);
            clips[id] = c;
            return c;
        }

        // ---------- Building blocks ----------

        static float Noise()
        {
            // Fast deterministic white noise in -1..1
            noiseState ^= noiseState << 13; noiseState ^= noiseState >> 17; noiseState ^= noiseState << 5;
            return (noiseState & 0xFFFFFF) / (float)0x7FFFFF - 1f;
        }

        static float Sine(float freq, float t) => Mathf.Sin(2f * Mathf.PI * freq * t);
        static float Decay(float t, float rate) => Mathf.Exp(-t * rate);

        /// <summary>A brassy horn-like tone: a few harmonics with a soft attack.</summary>
        static float Horn(float freq, float t, float len)
        {
            float env = Mathf.Clamp01(t / 0.04f) * Mathf.Clamp01((len - t) / 0.08f);
            float s = 0f;
            for (int h = 1; h <= 6; h++) s += Sine(freq * h, t) / (h * 1.3f);
            return s * env * 0.5f;
        }

        /// <summary>A bell-like tone (inharmonic partials).</summary>
        static float Bell(float freq, float t) =>
            (Sine(freq, t) + 0.5f * Sine(freq * 2.76f, t) + 0.25f * Sine(freq * 5.4f, t)) * Decay(t, 6f);

        static AudioClip Build(string name, float seconds, System.Func<float, float> sample, float lowpass = 1f)
        {
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float v = sample(i / (float)SampleRate);
                prev += (v - prev) * lowpass; // simple one-pole low-pass filter (1 = off)
                data[i] = prev;
            }
            return ToClip(name, data);
        }

        static AudioClip ToClip(string name, float[] data)
        {
            float peak = 0.0001f;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] = data[i] / peak * 0.9f;
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------- Sound effects ----------

        static AudioClip Create(SoundId id)
        {
            switch (id)
            {
                case SoundId.SwordHit:
                    return Build("SwordHit", 0.35f, t =>
                        Sine(1250, t) * Decay(t, 18) + 0.7f * Sine(2630, t) * Decay(t, 25) +
                        0.5f * Sine(3870, t) * Decay(t, 32) + 0.6f * Noise() * Decay(t, 90));
                case SoundId.ArrowShoot:
                    return Build("ArrowShoot", 0.28f, t =>
                        Sine(190, t) * Decay(t, 22) * 0.8f +
                        Noise() * Mathf.Exp(-Mathf.Pow(t - 0.06f, 2) / 0.0015f) * 0.6f, 0.35f);
                case SoundId.ArrowHit:
                    return Build("ArrowHit", 0.16f, t =>
                        Sine(150f - 400f * t, t) * Decay(t, 30) + Noise() * Decay(t, 120) * 0.5f, 0.5f);
                case SoundId.Chop:
                    return Build("Chop", 0.22f, t =>
                        Sine(110, t) * Decay(t, 35) + Noise() * Decay(t, 45) * 0.9f, 0.25f);
                case SoundId.Mine:
                    return Build("Mine", 0.3f, t =>
                        Sine(2200, t) * Decay(t, 30) * 0.6f + Sine(3350, t) * Decay(t, 38) * 0.4f + Noise() * Decay(t, 150) * 0.7f);
                case SoundId.Hammer:
                    return Build("Hammer", 0.18f, t =>
                        Sine(240, t) * Decay(t, 40) + Noise() * Decay(t, 180) * 0.6f, 0.6f);
                case SoundId.Death:
                    return Build("Death", 0.55f, t =>
                        (Sine(260f - 260f * t, t) * 0.7f + Noise() * 0.4f) * Mathf.Clamp01(t / 0.02f) * Decay(t, 6), 0.18f);
                case SoundId.Collapse:
                    return Build("Collapse", 1.8f, t =>
                        Noise() * Mathf.Clamp01(t / 0.03f) * Decay(t, 2.2f) * (1f + 0.6f * Mathf.Sin(t * 37f)), 0.06f);
                case SoundId.Select:
                    return Build("Select", 0.09f, t => Sine(880, t) * Decay(t, 35));
                case SoundId.Click:
                    return Build("Click", 0.05f, t => Sine(1400, t) * Decay(t, 80));
                case SoundId.Acknowledge:
                    return Build("Acknowledge", 0.16f, t => t < 0.06f ? Sine(660, t) * Decay(t, 25) : Sine(990, t - 0.06f) * Decay(t - 0.06f, 25));
                case SoundId.Error:
                    return Build("Error", 0.22f, t => Mathf.Sign(Sine(140, t)) * 0.4f * Decay(t, 9), 0.2f);
                case SoundId.Complete:
                    return Build("Complete", 0.9f, t =>
                        Bell(523.25f, t) + (t > 0.12f ? Bell(659.25f, t - 0.12f) : 0f) + (t > 0.24f ? Bell(783.99f, t - 0.24f) : 0f));
                case SoundId.UnitReady:
                    return Build("UnitReady", 0.55f, t => t < 0.2f ? Horn(220f, t, 0.2f) : Horn(330f, t - 0.2f, 0.35f));
                case SoundId.Horn:
                    return Build("Horn", 1.2f, t => Horn(146.83f, t, 1.2f) * (1f + 0.05f * Sine(5, t)));
                case SoundId.Victory:
                    return Build("Victory", 2.4f, t => Fanfare(t, new[] { 293.66f, 369.99f, 440f, 587.33f }, 0.3f));
                default: // Defeat
                    return Build("Defeat", 2.4f, t => Fanfare(t, new[] { 440f, 349.23f, 293.66f, 220f }, 0.45f));
            }
        }

        static float Fanfare(float t, float[] notes, float step)
        {
            float s = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float start = i * step;
                float len = i == notes.Length - 1 ? 1.2f : step;
                if (t >= start && t < start + len) s += Horn(notes[i], t - start, len);
            }
            return s;
        }

        // ---------- Music ----------

        /// <summary>
        /// A ~45 second looping medieval-style tune: a drone, a plucked lute melody in
        /// D Dorian, a bass line and a frame drum. Generated once, then reused.
        /// </summary>
        public static AudioClip Music
        {
            get
            {
                if (music != null) return music;
                const float bpm = 84f;
                const int beats = 64;
                float beat = 60f / bpm;
                int n = Mathf.CeilToInt(beats * beat * SampleRate);
                var data = new float[n];
                var rng = new System.Random(7);

                // Drone on D and A, slowly breathing
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SampleRate;
                    float breathe = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / (beats * beat) * 4f);
                    data[i] += (Sine(73.42f, t) + 0.6f * Sine(110f, t) + 0.15f * Sine(146.83f, t)) * 0.12f * breathe;
                }

                // Bass line: one note per two bars
                float[] bass = { 146.83f, 130.81f, 146.83f, 110f, 146.83f, 130.81f, 116.54f, 110f };
                for (int bar = 0; bar < 8; bar++)
                    Pluck(data, bar * 8 * beat, bass[bar], 2.5f, 0.35f, 0.998f, rng);

                // Melody: a gentle random walk over the D Dorian scale
                float[] scale = { 293.66f, 329.63f, 349.23f, 392f, 440f, 493.88f, 523.25f, 587.33f, 659.25f };
                int degree = 4;
                float time = 0f;
                float[] rhythm = { 0.5f, 0.5f, 1f, 0.5f, 0.5f, 1f, 1f, 0.5f, 0.5f, 2f };
                int r = 0;
                while (time < beats * beat - 0.01f)
                {
                    float len = rhythm[r++ % rhythm.Length] * beat;
                    if (rng.NextDouble() > 0.12) // occasional rest
                        Pluck(data, time, scale[degree], 1.4f, 0.28f, 0.996f, rng);
                    degree = Mathf.Clamp(degree + rng.Next(-2, 3), 0, scale.Length - 1);
                    time += len;
                }

                // Frame drum: deep hit on 1 and 3, light tap on 2 and 4
                for (int b = 0; b < beats; b++)
                {
                    int start = Mathf.RoundToInt(b * beat * SampleRate);
                    bool strong = b % 2 == 0;
                    int len = SampleRate / 3;
                    for (int i = 0; i < len; i++)
                    {
                        float t = i / (float)SampleRate;
                        float v = strong ? Sine(70f - 30f * t, t) * Decay(t, 14) * 0.35f : Noise() * Decay(t, 60) * 0.08f;
                        data[(start + i) % n] += v;
                    }
                }

                music = ToClip("Crownfall Theme", data);
                return music;
            }
        }

        /// <summary>Karplus-Strong plucked string: a burst of noise fed through a short, fading delay loop.</summary>
        static void Pluck(float[] data, float startTime, float freq, float duration, float volume, float damping, System.Random rng)
        {
            int period = Mathf.Max(2, Mathf.RoundToInt(SampleRate / freq));
            var buf = new float[period];
            for (int i = 0; i < period; i++) buf[i] = (float)(rng.NextDouble() * 2 - 1);
            int start = Mathf.RoundToInt(startTime * SampleRate);
            int len = Mathf.RoundToInt(duration * SampleRate);
            int idx = 0;
            for (int i = 0; i < len; i++)
            {
                float v = buf[idx];
                int nextIdx = (idx + 1) % period;
                buf[idx] = damping * 0.5f * (buf[idx] + buf[nextIdx]);
                idx = nextIdx;
                data[(start + i) % data.Length] += v * volume; // wraps around so the loop is seamless
            }
        }
    }
}
