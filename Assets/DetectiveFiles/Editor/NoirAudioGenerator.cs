using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DetectiveFiles.Editor
{
    public static class NoirAudioGenerator
    {
        const string Folder = "Assets/DetectiveFiles/Resources/Audio";
        const int Rate = 22050;

        [MenuItem("Detective Files/Generate Noir Audio")]
        public static void GenerateFromMenu()
        {
            Generate(true);
        }

        [InitializeOnLoadMethod]
        static void EnsureAudioExists()
        {
            Generate(false);
        }

        public static void Generate(bool overwrite)
        {
            Directory.CreateDirectory(Folder);
            var wrote = false;
            wrote |= Write(overwrite, "ambient_study", LoopStudy());
            wrote |= Write(overwrite, "ambient_corridor", LoopCorridor());
            wrote |= Write(overwrite, "ambient_terrace", LoopTerrace());
            wrote |= Write(overwrite, "sfx_ui_tap", SfxTap());
            wrote |= Write(overwrite, "sfx_card_flip", SfxCardFlip());
            wrote |= Write(overwrite, "sfx_pin_glint", SfxPinGlint());
            wrote |= Write(overwrite, "sfx_evidence_logged", SfxLogged());
            wrote |= Write(overwrite, "sfx_uv_toggle", SfxUv());
            wrote |= Write(overwrite, "sfx_device_beep", SfxBeep());
            wrote |= Write(overwrite, "sfx_vault_unlock", SfxUnlock());
            wrote |= Write(overwrite, "sfx_vault_error", SfxError());
            wrote |= Write(overwrite, "sfx_contradiction", SfxContradiction());
            wrote |= Write(overwrite, "sfx_link_valid", SfxLinkValid());
            wrote |= Write(overwrite, "sfx_link_invalid", SfxLinkInvalid());
            wrote |= Write(overwrite, "sfx_timeline_verified", SfxTimeline());
            wrote |= Write(overwrite, "sfx_case_verdict", SfxVerdict());
            if (!wrote)
                return;

            AssetDatabase.Refresh();
            foreach (var file in Directory.GetFiles(Folder, "*.wav"))
                ConfigureImporter(file.Replace('\\', '/'), file.Contains("ambient_"));
            AssetDatabase.SaveAssets();
        }

        static bool Write(bool overwrite, string id, float[] samples)
        {
            var path = Folder + "/" + id + ".wav";
            if (!overwrite && File.Exists(path))
                return false;
            File.WriteAllBytes(path, EncodeWav(samples, Rate));
            return true;
        }

        static void ConfigureImporter(string path, bool ambient)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null)
                return;

            importer.forceToMono = true;
            importer.loadInBackground = false;
            var settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = ambient ? 0.5f : 0.6f;
            settings.loadType = ambient
                ? AudioClipLoadType.CompressedInMemory
                : AudioClipLoadType.DecompressOnLoad;
            settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            settings.sampleRateOverride = Rate;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        static float[] LoopStudy()
        {
            var buf = new float[Rate * 5];
            Rain(buf, 0.18f, 0.07f, 1103, 0.012f);
            Hum(buf, 56f, 0.045f);
            Hum(buf, 112f, 0.02f);
            MakeLoop(buf, Rate / 5);
            return Normalize(buf, 0.28f);
        }

        static float[] LoopCorridor()
        {
            var buf = new float[Rate * 5];
            Rain(buf, 0.08f, 0.04f, 2201, 0.004f);
            Hum(buf, 48f, 0.05f);
            Drips(buf, 720f, 0.09f, 3);
            MakeLoop(buf, Rate / 5);
            return Normalize(buf, 0.26f);
        }

        static float[] LoopTerrace()
        {
            var buf = new float[Rate * 6];
            Rain(buf, 0.32f, 0.12f, 7741, 0.02f);
            Wind(buf, 0.16f);
            MakeLoop(buf, Rate / 4);
            return Normalize(buf, 0.32f);
        }

        static float[] SfxTap()
        {
            var buf = new float[(int)(Rate * 0.09f)];
            Click(buf, 1900f, 0.22f, 0.012f);
            NoiseBurst(buf, 0.06f, 0.008f);
            return Normalize(buf, 0.22f);
        }

        static float[] SfxCardFlip()
        {
            var buf = new float[(int)(Rate * 0.22f)];
            NoiseBurst(buf, 0.18f, 0.16f);
            return Normalize(buf, 0.2f);
        }

        static float[] SfxPinGlint()
        {
            var buf = new float[(int)(Rate * 0.4f)];
            Tone(buf, 880f, 0.22f, 0.12f);
            Tone(buf, 1320f, 0.16f, 0.16f);
            return Normalize(buf, 0.28f);
        }

        static float[] SfxLogged()
        {
            var buf = new float[(int)(Rate * 0.28f)];
            Click(buf, 140f, 0.28f, 0.03f);
            Tone(buf, 220f, 0.16f, 0.12f);
            return Normalize(buf, 0.3f);
        }

        static float[] SfxUv()
        {
            var buf = new float[(int)(Rate * 0.12f)];
            Tone(buf, 2100f, 0.14f, 0.04f);
            Click(buf, 900f, 0.1f, 0.01f);
            return Normalize(buf, 0.18f);
        }

        static float[] SfxBeep()
        {
            var buf = new float[(int)(Rate * 0.08f)];
            Tone(buf, 760f, 0.2f, 0.05f);
            return Normalize(buf, 0.2f);
        }

        static float[] SfxUnlock()
        {
            var buf = new float[(int)(Rate * 0.55f)];
            Tone(buf, 262f, 0.2f, 0.18f);
            Tone(buf, 392f, 0.18f, 0.22f, (int)(Rate * 0.12f));
            return Normalize(buf, 0.3f);
        }

        static float[] SfxError()
        {
            var buf = new float[(int)(Rate * 0.22f)];
            Tone(buf, 128f, 0.28f, 0.16f);
            NoiseBurst(buf, 0.12f, 0.08f);
            return Normalize(buf, 0.24f);
        }

        static float[] SfxContradiction()
        {
            var buf = new float[(int)(Rate * 0.72f)];
            Tone(buf, 110f, 0.28f, 0.45f);
            Tone(buf, 131f, 0.22f, 0.4f);
            Tone(buf, 156f, 0.18f, 0.35f);
            return Normalize(buf, 0.34f);
        }

        static float[] SfxLinkValid()
        {
            var buf = new float[(int)(Rate * 0.2f)];
            Tone(buf, 330f, 0.26f, 0.08f);
            Tone(buf, 494f, 0.16f, 0.1f, (int)(Rate * 0.04f));
            return Normalize(buf, 0.24f);
        }

        static float[] SfxLinkInvalid()
        {
            var buf = new float[(int)(Rate * 0.18f)];
            Tone(buf, 86f, 0.3f, 0.12f);
            NoiseBurst(buf, 0.08f, 0.05f);
            return Normalize(buf, 0.22f);
        }

        static float[] SfxTimeline()
        {
            var buf = new float[(int)(Rate * 0.85f)];
            Tone(buf, 196f, 0.22f, 0.4f);
            Tone(buf, 247f, 0.18f, 0.38f, (int)(Rate * 0.08f));
            Tone(buf, 294f, 0.16f, 0.34f, (int)(Rate * 0.16f));
            return Normalize(buf, 0.32f);
        }

        static float[] SfxVerdict()
        {
            var buf = new float[(int)(Rate * 1.05f)];
            Tone(buf, 98f, 0.3f, 0.6f);
            Tone(buf, 147f, 0.22f, 0.5f);
            Tone(buf, 196f, 0.18f, 0.4f, (int)(Rate * 0.12f));
            Tone(buf, 294f, 0.12f, 0.35f, (int)(Rate * 0.28f));
            return Normalize(buf, 0.36f);
        }

        static void Rain(float[] buf, float amount, float tone, int seed, float drip)
        {
            float lp = 0f;
            var n = seed;
            for (var i = 0; i < buf.Length; i++)
            {
                n = n * 1664525 + 1013904223;
                var white = ((n >> 16) & 65535) / 32768f - 1f;
                lp += 0.09f * (white - lp);
                buf[i] += lp * amount;
                if (tone > 0f)
                    buf[i] += Mathf.Sin(i * 0.012f) * tone * 0.04f;
                if (drip > 0f && (n & 2047) < 3)
                {
                    var amp = drip * (0.6f + ((n >> 8) & 255) / 512f);
                    var len = 70 + (n & 31);
                    for (var k = 0; k < len && i + k < buf.Length; k++)
                        buf[i + k] += amp * Mathf.Exp(-k / 16f) * (((n >> 9) & 1) == 0 ? 1f : -1f);
                }
            }
        }

        static void Wind(float[] buf, float amount)
        {
            float lp = 0f;
            var n = 9181;
            for (var i = 0; i < buf.Length; i++)
            {
                n = n * 1664525 + 1013904223;
                var white = ((n >> 16) & 65535) / 32768f - 1f;
                lp += 0.02f * (white - lp);
                var swell = 0.55f + 0.45f * Mathf.Sin(i * 6.28f / buf.Length);
                buf[i] += lp * amount * swell;
            }
        }

        static void Hum(float[] buf, float hz, float amp)
        {
            for (var i = 0; i < buf.Length; i++)
                buf[i] += Mathf.Sin(i * 6.2831853f * hz / Rate) * amp;
        }

        static void Drips(float[] buf, float hz, float amp, int count)
        {
            for (var d = 0; d < count; d++)
            {
                var start = (d + 1) * buf.Length / (count + 1);
                for (var k = 0; k < Rate / 6 && start + k < buf.Length; k++)
                {
                    var env = Mathf.Exp(-k / (Rate * 0.05f));
                    buf[start + k] += Mathf.Sin(k * 6.2831853f * hz / Rate) * amp * env;
                }
            }
        }

        static void Tone(float[] buf, float hz, float amp, float seconds, int offset = 0)
        {
            var len = Mathf.Min(buf.Length - offset, Mathf.RoundToInt(seconds * Rate));
            for (var i = 0; i < len; i++)
            {
                var env = Mathf.Exp(-i / (Rate * Mathf.Max(0.04f, seconds * 0.45f)));
                buf[offset + i] += Mathf.Sin(i * 6.2831853f * hz / Rate) * amp * env;
            }
        }

        static void Click(float[] buf, float hz, float amp, float seconds)
        {
            Tone(buf, hz, amp, seconds);
        }

        static void NoiseBurst(float[] buf, float seconds, float amp)
        {
            var n = 44021;
            var len = Mathf.Min(buf.Length, Mathf.RoundToInt(seconds * Rate));
            float lp = 0f;
            for (var i = 0; i < len; i++)
            {
                n = n * 1664525 + 1013904223;
                var white = ((n >> 16) & 65535) / 32768f - 1f;
                lp += 0.2f * (white - lp);
                buf[i] += lp * amp * Mathf.Exp(-i / (Rate * 0.08f));
            }
        }

        static void MakeLoop(float[] buf, int fade)
        {
            fade = Mathf.Clamp(fade, 64, buf.Length / 4);
            for (var i = 0; i < fade; i++)
            {
                var t = i / (float)fade;
                var start = buf[i];
                var end = buf[buf.Length - fade + i];
                buf[i] = end * (1f - t) + start * t;
            }
        }

        static float[] Normalize(float[] buf, float peak)
        {
            var max = 0.0001f;
            for (var i = 0; i < buf.Length; i++)
                max = Mathf.Max(max, Mathf.Abs(buf[i]));
            var gain = peak / max;
            for (var i = 0; i < buf.Length; i++)
                buf[i] *= gain;
            return buf;
        }

        static byte[] EncodeWav(float[] samples, int rate)
        {
            var dataLen = samples.Length * 2;
            using (var stream = new MemoryStream(44 + dataLen))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataLen);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(dataLen);
                for (var i = 0; i < samples.Length; i++)
                {
                    var v = Mathf.Clamp(samples[i], -1f, 1f);
                    writer.Write((short)Mathf.RoundToInt(v * 32767f));
                }

                return stream.ToArray();
            }
        }
    }
}
