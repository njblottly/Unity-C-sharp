using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Fuseblock.EditorTools
{
    /// <summary>Makes every sound effect from simple waves and noise.</summary>
    public static class SoundForge
    {
        const int Rate = 44100;
        static System.Random rng = new System.Random(7);

        static float Noise() => (float)rng.NextDouble() * 2f - 1f;
        static float Sine(float t, float hz) => Mathf.Sin(t * hz * Mathf.PI * 2f);
        static float Tri(float t, float hz) => Mathf.PingPong(t * hz * 2f, 1f) * 2f - 1f;
        static float Square(float t, float hz) => Mathf.Repeat(t * hz, 1f) < 0.5f ? 1f : -1f;
        static float Decay(float t, float speed) => t < 0f ? 0f : Mathf.Exp(-t * speed) * Mathf.Clamp01(t * 400f);

        static AudioClip Make(string name, float seconds, Func<float, float> wave, float lowpass = 1f, bool loop = false)
        {
            int n = (int)(seconds * Rate);
            var s = new float[n];
            float last = 0f, peak = 0.001f;
            for (int i = 0; i < n; i++)
            {
                last += (wave(i / (float)Rate) - last) * lowpass;
                s[i] = last;
            }
            if (loop)
            {
                int fade = n / 5; // blend the end into the start so the loop has no click
                for (int i = 0; i < fade; i++)
                {
                    float k = i / (float)fade;
                    s[i] = s[i] * k + s[n - fade + i] * (1f - k);
                }
                Array.Resize(ref s, n - fade);
                n = s.Length;
            }
            foreach (float v in s) peak = Mathf.Max(peak, Mathf.Abs(v));
            string path = "Assets/Fuseblock/Audio/" + name + ".wav";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write("RIFF".ToCharArray()); w.Write(36 + n * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16);
                w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write("data".ToCharArray()); w.Write(n * 2);
                for (int i = 0; i < n; i++)
                {
                    float tail = loop ? 1f : Mathf.Clamp01((n - i) / 600f);
                    w.Write((short)(s[i] / peak * 0.8f * tail * 32767f));
                }
            }
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        public static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Fuseblock/Audio/" + name + ".wav");

        public static void MakeAll()
        {
            rng = new System.Random(7);
            Make("step", 0.12f, t => Noise() * Decay(t, 45f), 0.12f);
            Make("hit_stone", 0.22f, t => Noise() * Decay(t, 60f) + Tri(t, 420f) * Decay(t, 32f) * 0.6f + Sine(t, 1310f) * Decay(t, 40f) * 0.3f, 0.6f);
            Make("hit_soft", 0.2f, t => Noise() * Decay(t, 26f) + Sine(t, 110f) * Decay(t, 30f), 0.2f);
            Make("collect", 0.25f, t => Tri(t, 620f) * Decay(t, 20f) + Tri(t, 930f) * Decay(t - 0.07f, 16f));
            Make("pick_up", 0.2f, t => Tri(t, 240f + t * 900f) * Decay(t, 18f) + Noise() * Decay(t, 70f) * 0.3f, 0.5f);
            Make("put_down", 0.24f, t => Sine(t, 120f - t * 200f) * Decay(t, 20f) + Noise() * Decay(t, 60f) * 0.5f, 0.3f);
            // The important one: a heavy clunk, then a bright little chord.
            Make("fuse", 0.7f, t => Sine(t, 95f) * Decay(t, 16f) * 1.2f + Noise() * Decay(t, 75f) * 0.9f
                + Tri(t, 659f) * Decay(t - 0.03f, 8f) * 0.35f + Tri(t, 988f) * Decay(t - 0.09f, 7f) * 0.35f + Sine(t, 1976f) * Decay(t - 0.09f, 12f) * 0.18f, 0.7f);
            Make("reject", 0.24f, t => Square(t, t < 0.1f ? 170f : 130f) * (t < 0.09f || t > 0.12f ? 1f : 0f) * Decay(Mathf.Repeat(t, 0.12f), 12f), 0.15f);
            Make("detach", 0.26f, t => Noise() * Decay(t, 70f) + Tri(t, 520f - t * 1200f) * Decay(t, 16f) * 0.6f, 0.5f);
            Make("complete", 1.5f, t =>
            {
                float[] hz = { 392f, 494f, 587f, 784f };
                float v = 0f;
                for (int i = 0; i < 4; i++) v += Tri(t, hz[i]) * Decay(t - i * 0.13f, i == 3 ? 3f : 6f);
                return v;
            }, 0.6f);
            Make("finish", 2.2f, t =>
            {
                float[] hz = { 523f, 659f, 784f, 1047f, 784f, 1047f };
                float v = 0f;
                for (int i = 0; i < 6; i++) v += Tri(t, hz[i]) * Decay(t - i * 0.14f, i == 5 ? 2.2f : 7f);
                return v + Sine(t, 131f) * Decay(t, 2f) * 0.7f;
            }, 0.6f);
            Make("station_start", 0.4f, t => Noise() * Decay(t, 14f) * 0.5f + Sine(t, 150f + t * 160f) * Decay(t, 9f), 0.25f);
            Make("station_done", 0.6f, t => Sine(t, 1175f) * Decay(t, 7f) + Sine(t, 2350f) * Decay(t, 12f) * 0.4f);
            Make("click", 0.05f, t => Square(t, 900f) * Decay(t, 90f), 0.5f);
            Make("furnace_loop", 2.5f, t => Noise() * (0.7f + 0.3f * Mathf.PerlinNoise(t * 7f, 0f)) + (rng.NextDouble() < 0.0006 ? Noise() * 14f : 0f), 0.06f, true);
            Make("bench_loop", 1.75f, t => { float b = Mathf.Repeat(t, 0.35f); return Noise() * Decay(b, 60f) + Sine(b, 340f) * Decay(b, 26f) * 0.8f; }, 0.5f);
            Make("ride_loop", 2f, t => Noise() * 0.5f + (Mathf.Repeat(t, 0.08f) < 0.004f ? Noise() * 2.5f : 0f), 0.1f, true);
        }
    }
}
