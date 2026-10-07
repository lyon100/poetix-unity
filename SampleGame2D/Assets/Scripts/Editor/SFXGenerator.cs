using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;

namespace SampleGame2D.Editor
{
    /// <summary>
    /// Synthesizes crisp, subtle, satisfying sound effects for dialogue, choices, coins, and items.
    /// Pure acoustic physical synthesis with NO harsh or scary tones.
    /// Menu: Tools > Generate SFX
    /// </summary>
    public static class SFXGenerator
    {
        [MenuItem("Tools/SampleGame2D/Development/Generate SFX", false, 50)]
        public static void GenerateAllSFX()
        {
            string dir = "Assets/Audio/SFX";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            GenerateDialogueOpen(Path.Combine(dir, "dialogue_open.wav"));
            GenerateDialogueClose(Path.Combine(dir, "dialogue_close.wav"));
            GenerateDialogueNext(Path.Combine(dir, "dialogue_next.wav"));
            GenerateChoiceHover(Path.Combine(dir, "choice_hover.wav"));
            GenerateGoldChange(Path.Combine(dir, "gold_change.wav"));
            GenerateItemReceived(Path.Combine(dir, "item_received.wav"));
            GenerateTypewriterBlip(Path.Combine(dir, "typewriter_blip.wav"));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=#00FF00><b>[SFXGenerator] All interactive sound effects generated successfully!</b></color>");
        }

        private static void GenerateDialogueOpen(string path)
        {
            // Clean, subtle tactile page turn / light click (0.18s)
            WriteWav(path, 0.18f, (t, dt) =>
            {
                double click = Math.Sin(2.0 * Math.PI * 920.0 * t) * Math.Exp(-t * 60.0) * 0.50
                             + Math.Sin(2.0 * Math.PI * 1840.0 * t) * Math.Exp(-t * 90.0) * 0.25
                             + Math.Sin(2.0 * Math.PI * 320.0 * t) * Math.Exp(-t * 35.0) * 0.25;
                double swish = Math.Sin(2.0 * Math.PI * 580.0 * t * (1.0 - t * 2.0)) * Math.Exp(-t * 22.0) * 0.18;
                return (float)Math.Tanh(click + swish);
            });
        }

        private static void GenerateDialogueClose(string path)
        {
            // Soft parchment fold / gentle page close (0.15s)
            WriteWav(path, 0.15f, (t, dt) =>
            {
                double click = Math.Sin(2.0 * Math.PI * 480.0 * t) * Math.Exp(-t * 40.0) * 0.45
                             + Math.Sin(2.0 * Math.PI * 240.0 * t) * Math.Exp(-t * 25.0) * 0.35;
                return (float)Math.Tanh(click);
            });
        }

        private static void GenerateDialogueNext(string path)
        {
            // Crisp subtle page tick / typewriter tap (0.07s)
            WriteWav(path, 0.07f, (t, dt) =>
            {
                double tick = Math.Sin(2.0 * Math.PI * 1400.0 * t) * Math.Exp(-t * 90.0) * 0.55
                            + Math.Sin(2.0 * Math.PI * 750.0 * t) * Math.Exp(-t * 70.0) * 0.35;
                return (float)Math.Tanh(tick);
            });
        }

        private static void GenerateTypewriterBlip(string path)
        {
            // Soft, warm speech chirp / dialogue blip (0.035s)
            WriteWav(path, 0.035f, (t, dt) =>
            {
                double blip = Math.Sin(2.0 * Math.PI * 520.0 * t) * Math.Exp(-t * 140.0) * 0.45
                            + Math.Sin(2.0 * Math.PI * 1040.0 * t) * Math.Exp(-t * 180.0) * 0.25;
                return (float)Math.Tanh(blip);
            });
        }

        private static void GenerateChoiceHover(string path)
        {
            // Soft wooden button hover tick (0.05s)
            WriteWav(path, 0.05f, (t, dt) =>
            {
                double tick = Math.Sin(2.0 * Math.PI * 1650.0 * t) * Math.Exp(-t * 110.0) * 0.40
                            + Math.Sin(2.0 * Math.PI * 2400.0 * t) * Math.Exp(-t * 140.0) * 0.20;
                return (float)Math.Tanh(tick);
            });
        }

        private static void GenerateGoldChange(string path)
        {
            // Crisp metallic coin clinks (3 coins in rapid succession, 0.40s)
            WriteWav(path, 0.40f, (t, dt) =>
            {
                double[] coinTimes = { 0.0, 0.065, 0.14 };
                double[] coinFreqs = { 3136.0, 3729.0, 4698.0 };
                double val = 0.0;
                for (int i = 0; i < 3; i++)
                {
                    double ct = coinTimes[i];
                    double cf = coinFreqs[i];
                    if (t >= ct)
                    {
                        double cdt = t - ct;
                        double decay = Math.Exp(-cdt * 26.0);
                        val += (Math.Sin(2.0 * Math.PI * cf * cdt) * 0.60
                              + Math.Sin(2.0 * Math.PI * (cf * 1.48) * cdt) * 0.25
                              + Math.Sin(2.0 * Math.PI * (cf * 2.22) * cdt) * 0.15) * decay * 0.35;
                    }
                }
                return (float)Math.Tanh(val);
            });
        }

        private static void GenerateItemReceived(string path)
        {
            // Joyful fantasy acoustic harp/celesta fanfare chime (D5 -> F#5 -> A5 -> D6, 0.65s)
            WriteWav(path, 0.65f, (t, dt) =>
            {
                double[] times = { 0.0, 0.08, 0.16, 0.24 };
                double[] freqs = { 587.33, 739.99, 880.00, 1174.66 };
                double val = 0.0;
                for (int i = 0; i < 4; i++)
                {
                    double st = times[i];
                    double f = freqs[i];
                    if (t >= st)
                    {
                        double sdt = t - st;
                        double decay = Math.Exp(-sdt * 7.0);
                        val += (Math.Sin(2.0 * Math.PI * f * sdt) * 0.65
                              + Math.Sin(2.0 * Math.PI * (f * 2.0) * sdt) * 0.25
                              + Math.Sin(2.0 * Math.PI * (f * 3.0) * sdt) * 0.10) * decay * 0.28;
                    }
                }
                return (float)Math.Tanh(val);
            });
        }

        private static void WriteWav(string path, float duration, Func<double, double, float> sampleFunc)
        {
            int sampleRate = 44100;
            int numSamples = (int)(sampleRate * duration);
            short channels = 1;
            short bitsPerSample = 16;
            int byteRate = sampleRate * channels * (bitsPerSample / 8);
            short blockAlign = (short)(channels * (bitsPerSample / 8));
            int dataSize = numSamples * blockAlign;

            using (var stream = File.Create(path))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(dataSize + 36);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));

                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write(channels);
                writer.Write(sampleRate);
                writer.Write(byteRate);
                writer.Write(blockAlign);
                writer.Write(bitsPerSample);

                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);

                for (int i = 0; i < numSamples; i++)
                {
                    double t = (double)i / sampleRate;
                    float s = sampleFunc(t, 1.0 / sampleRate);
                    s = Mathf.Clamp(s, -1.0f, 1.0f);
                    writer.Write((short)(s * 30000));
                }
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
    }
}
