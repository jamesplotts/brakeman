using UnityEngine;

namespace Brakeman
{
    // Radio sounds made in code: the fallback when the Voice folder is missing.
    internal static class Squelch
    {
        private const int Rate = 44100;

        // A short burst of band-limited static with a click at each end: the radio keying up.
        internal static AudioClip MakeBurst()
        {
            int n = (int)(Rate * 0.16f);
            var data = new float[n];
            var rng = new System.Random(1882);
            float lp = 0f, hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.35f;          // take the fizz off
                hp = lp - prev;                       // and the rumble
                prev = lp;
                float env = Mathf.Min(1f, t * 40f) * Mathf.Min(1f, (1f - t) * 12f);
                data[i] = hp * 1.6f * env;
            }
            AddClick(data, 0);
            AddClick(data, n - 220);
            return Clip("BrakemanSquelch", data);
        }

        // Two quick beeps: the warning when the shove is too fast.
        internal static AudioClip MakeKeyUp()
        {
            int n = (int)(Rate * 0.32f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                bool on = t < 0.11f || (t > 0.17f && t < 0.28f);
                if (!on)
                    continue;
                float local = t < 0.14f ? t : t - 0.17f;
                float env = Mathf.Min(1f, local * 200f) * Mathf.Min(1f, (0.11f - local) * 200f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 1250f * t) * 0.45f * Mathf.Clamp01(env);
            }
            return Clip("BrakemanBeep", data);
        }

        // Filled through the reader callback (SetData's overloads trip up the net472 compiler).
        internal static AudioClip Clip(string name, float[] samples, int rate = Rate)
        {
            int pos = 0;
            return AudioClip.Create(name, samples.Length, 1, rate, false, buffer =>
            {
                for (int i = 0; i < buffer.Length; i++)
                    buffer[i] = pos < samples.Length ? samples[pos++] : 0f;
            }, newPos => pos = newPos);
        }

        private static void AddClick(float[] data, int at)
        {
            for (int i = 0; i < 220 && at + i < data.Length; i++)
            {
                if (at + i < 0)
                    continue;
                float k = 1f - i / 220f;
                data[at + i] += Mathf.Sin(i * 0.9f) * 0.5f * k * k;
            }
        }
    }
}
