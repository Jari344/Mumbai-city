using System;
using UnityEngine;

namespace Mumbai.Audio
{
    /// <summary>
    /// Pure C# procedural AudioClip synthesizer generating looping vehicle engines,
    /// Indian dual-tone horns, gear shifts, tire screech, Arabian Sea waves, monsoon rain,
    /// footsteps, and ambient Mumbai city traffic bed. Works immediately out-of-the-box
    /// without external copyrighted sound files.
    /// </summary>
    public static class MumbaiAudioSynthesizer
    {
        private const int SampleRate = 22050;

        public static AudioClip CreateEngineLoop(float baseFreq = 68f, float rasp = 0.35f, string name = "Engine_Car")
        {
            int len = SampleRate * 2;
            float[] data = new float[len];
            double p1 = 0, p2 = 0, p3 = 0;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float wobble = 1f + 0.015f * Mathf.Sin(t * Mathf.PI * 6f);
                p1 += baseFreq * wobble / SampleRate;
                p2 += baseFreq * 2f * wobble / SampleRate;
                p3 += baseFreq * 3.5f * wobble / SampleRate;
                float s = Mathf.Sin((float)(p1 * 2 * Math.PI)) * 0.45f
                        + Mathf.Sin((float)(p2 * 2 * Math.PI)) * 0.30f
                        + Mathf.Sin((float)(p3 * 2 * Math.PI)) * 0.16f * rasp;
                float saw = (float)((p1 % 1.0) * 2.0 - 1.0) * rasp * 0.32f;
                data[i] = Mathf.Clamp((float)Math.Tanh((s + saw) * 1.4f) * 0.55f, -1f, 1f);
            }
            return BuildClip(name, data);
        }

        public static AudioClip CreateAutoRickshawLoop()
        {
            int len = SampleRate * 2;
            float[] data = new float[len];
            double phase = 0;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float putt = 0.45f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * 14f)), 0.6f);
                phase += 98f / SampleRate;
                float tone = Mathf.Sin((float)(phase * 2 * Math.PI)) * 0.4f + Mathf.Sin((float)(phase * 4 * Math.PI)) * 0.35f;
                float buz = (float)((phase % 1.0) * 2.0 - 1.0) * 0.25f;
                data[i] = Mathf.Clamp((tone + buz) * putt * 0.55f, -1f, 1f);
            }
            return BuildClip("Engine_AutoRickshaw", data);
        }

        public static AudioClip CreateBusDieselLoop()
        {
            return CreateEngineLoop(46f, 0.55f, "Engine_BusDiesel");
        }

        public static AudioClip CreateHornClip(bool dualTone = true)
        {
            int len = (int)(SampleRate * 0.55f);
            float[] data = new float[len];
            float f1 = dualTone ? 415f : 520f;
            float f2 = dualTone ? 523f : 526f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t * 45f) * Mathf.Clamp01((0.55f - t) * 25f);
                float wave = Mathf.Sin(t * f1 * 2 * Mathf.PI) * 0.5f + Mathf.Sin(t * f2 * 2 * Mathf.PI) * 0.45f;
                wave += Mathf.Sin(t * f1 * 4 * Mathf.PI) * 0.18f;
                data[i] = Mathf.Clamp((float)Math.Tanh(wave * 1.5f) * env * 0.65f, -1f, 1f);
            }
            return BuildClip(dualTone ? "Horn_Dual" : "Horn_Auto", data);
        }

        public static AudioClip CreateTireScreechLoop()
        {
            int len = SampleRate;
            float[] data = new float[len];
            var rng = new System.Random(101);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, 0.18f);
                float squeal = Mathf.Sin(t * 1720f * 2 * Mathf.PI + lp * 2.2f) * 0.3f;
                data[i] = Mathf.Clamp((squeal + (noise - lp) * 0.18f) * 0.45f, -1f, 1f);
            }
            return BuildClip("Tire_Screech", data);
        }

        public static AudioClip CreateGearShiftClip()
        {
            int len = (int)(SampleRate * 0.16f);
            float[] data = new float[len];
            var rng = new System.Random(7);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Exp(-t * 16f);
                float thud = Mathf.Sin(t * 180f * Mathf.PI) * 0.6f;
                float click = ((float)rng.NextDouble() * 2f - 1f) * 0.3f * Mathf.Exp(-t * 40f);
                data[i] = Mathf.Clamp((thud + click) * env * 0.65f, -1f, 1f);
            }
            return BuildClip("Gear_Shift", data);
        }

        public static AudioClip CreateCrashClip()
        {
            int len = (int)(SampleRate * 0.45f);
            float[] data = new float[len];
            var rng = new System.Random(303);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Exp(-t * 7.5f);
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, n, 0.12f);
                float boom = Mathf.Sin(t * 95f * Mathf.PI) * 0.7f * Mathf.Exp(-t * 12f);
                data[i] = Mathf.Clamp((boom + lp * 0.75f + n * 0.25f) * env * 0.8f, -1f, 1f);
            }
            return BuildClip("Crash_Impact", data);
        }

        public static AudioClip CreateFootstepClip()
        {
            int len = (int)(SampleRate * 0.11f);
            float[] data = new float[len];
            var rng = new System.Random(88);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Exp(-t * 24f);
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, n, 0.25f);
                data[i] = Mathf.Clamp(lp * env * 0.6f, -1f, 1f);
            }
            return BuildClip("Footstep_Wet", data);
        }

        public static AudioClip CreateOceanWavesLoop()
        {
            int len = SampleRate * 4;
            float[] data = new float[len];
            var rng = new System.Random(404);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, n, 0.045f);
                lp2 = Mathf.Lerp(lp2, lp, 0.09f);
                float swell = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2 * Mathf.PI / 4f), 2.2f);
                data[i] = Mathf.Clamp(lp2 * swell * 2.2f * 0.5f, -1f, 1f);
            }
            return BuildClip("Ambience_Ocean", data);
        }

        public static AudioClip CreateRainLoop()
        {
            int len = SampleRate * 3;
            float[] data = new float[len];
            var rng = new System.Random(505);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, n, 0.28f);
                float hiss = n - lp;
                data[i] = Mathf.Clamp((lp * 0.35f + hiss * 0.45f) * 0.38f, -1f, 1f);
            }
            return BuildClip("Ambience_Rain", data);
        }

        public static AudioClip CreateCityAmbienceLoop()
        {
            int len = SampleRate * 4;
            float[] data = new float[len];
            var rng = new System.Random(606);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, n, 0.025f);
                float distantTraffic = lp * 1.4f;
                float distantHorn = 0f;
                if (t > 1.8f && t < 2.05f)
                    distantHorn = Mathf.Sin(t * 440f * 2 * Mathf.PI) * 0.04f * Mathf.Sin((t - 1.8f) / 0.25f * Mathf.PI);
                data[i] = Mathf.Clamp((distantTraffic + distantHorn) * 0.5f, -1f, 1f);
            }
            return BuildClip("Ambience_City", data);
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
