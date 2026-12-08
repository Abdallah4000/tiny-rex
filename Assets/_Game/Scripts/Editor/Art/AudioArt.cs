using System;
using System.IO;
using System.Linq;
using TinyRex.UI;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Synthesised placeholder sound effects (Audio/Generated/*.wav). To use final sounds, put a file with the same
    /// name in Audio/Final (wav / ogg / mp3), e.g. Audio/Final/Coin.ogg, and run Update Project: the final file wins.
    /// </summary>
    public static class AudioArt
    {
        private const string GeneratedFolder = "Assets/_Game/Audio/Generated";
        private const string FinalFolder = "Assets/_Game/Audio/Final";
        private const int Rate = 22050;

        public static void Build(UISkin skin)
        {
            ArtKit.EnsureFolder(GeneratedFolder);
            ArtKit.EnsureFolder(FinalFolder);
            skin.click = Clip("Click", 0.07f, t => Tone(t, Mathf.Lerp(1100f, 800f, t / 0.07f)) * Env(t, 0.07f, 0.004f));
            skin.coinSound = Clip("Coin", 0.22f, t => (Square(t, t < 0.07f ? 1318f : 1760f) * 0.35f) * Env(t, 0.22f, 0.003f));
            skin.upgrade = Clip("Upgrade", 0.42f, t =>
            {
                float note = t < 0.12f ? 523f : t < 0.24f ? 659f : 784f;
                return (Tone(t, note) * 0.7f + Tone(t, note * 2f) * 0.15f) * Env(t, 0.42f, 0.005f);
            });
            skin.hatch = Clip("Hatch", 0.6f, t =>
            {
                float crack = t < 0.12f ? Noise() * Env(t, 0.12f, 0.002f) * 0.6f : 0f;
                float chime = t > 0.1f ? (Tone(t, 880f) + Tone(t, 1320f) * 0.5f) * Env(t - 0.1f, 0.5f, 0.01f) * 0.5f : 0f;
                return crack + chime;
            });
            skin.unlock = Clip("Unlock", 0.8f, t =>
            {
                float[] notes = { 523f, 659f, 784f, 1047f };
                int i = Mathf.Min(3, (int)(t / 0.12f));
                return (Tone(t, notes[i]) * 0.6f + Square(t, notes[i]) * 0.12f) * Env(t, 0.8f, 0.01f);
            });
            skin.error = Clip("Error", 0.2f, t => Square(t, 150f) * 0.25f * Env(t, 0.2f, 0.005f));
            EditorUtility.SetDirty(skin);
        }

        private static AudioClip Clip(string name, float seconds, Func<float, float> wave)
        {
            foreach (string ext in new[] { ".wav", ".ogg", ".mp3" })
            {
                var final = AssetDatabase.LoadAssetAtPath<AudioClip>($"{FinalFolder}/{name}{ext}");
                if (final != null) return final;
            }
            string path = $"{GeneratedFolder}/{name}.wav";
            int n = Mathf.CeilToInt(seconds * Rate);
            var samples = new float[n];
            for (int i = 0; i < n; i++) samples[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f) * 0.8f;
            File.WriteAllBytes(path, Wav(samples));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            if (importer != null)
            {
                importer.forceToMono = true;
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = s;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static float Tone(float t, float hz) => Mathf.Sin(2f * Mathf.PI * hz * t);
        private static float Square(float t, float hz) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * hz * t));
        private static readonly System.Random Rng = new System.Random(3);
        private static float Noise() => (float)(Rng.NextDouble() * 2.0 - 1.0);

        // Quick attack, smooth decay to silence at the end.
        private static float Env(float t, float length, float attack)
        {
            if (t < 0f || t > length) return 0f;
            float a = Mathf.Clamp01(t / attack);
            float d = 1f - t / length;
            return a * d * d;
        }

        private static byte[] Wav(float[] samples)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                int dataBytes = samples.Length * 2;
                w.Write("RIFF".ToCharArray());
                w.Write(36 + dataBytes);
                w.Write("WAVE".ToCharArray());
                w.Write("fmt ".ToCharArray());
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(Rate);
                w.Write(Rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write("data".ToCharArray());
                w.Write(dataBytes);
                foreach (float s in samples) w.Write((short)(s * short.MaxValue));
                return ms.ToArray();
            }
        }
    }
}
