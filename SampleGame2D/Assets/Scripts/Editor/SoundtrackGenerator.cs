using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;

namespace SampleGame2D.Editor
{
    /// <summary>
    /// Generates a 100% pitch-stable, calm, peaceful fantasy acoustic soundtrack.
    /// Pure acoustic harp/guitar fingerpicking + warm cello strings in D Major.
    /// Zero vibrato, zero LFO pitch modulation, zero warble.
    /// Menu: Tools > Generate Soundtrack
    /// </summary>
    public static class SoundtrackGenerator
    {
        [MenuItem("Tools/SampleGame2D/Development/Generate Soundtrack", false, 51)]
        public static void GenerateSoundtrack()
        {
            string dir = "Assets/Audio/Music";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            GeneratePeacefulTheme(Path.Combine(dir, "peaceful_ruins_theme.wav"));
            GeneratePeacefulTheme(Path.Combine(dir, "dark_ruins_theme.wav"));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=#00FF00><b>[SoundtrackGenerator] Generated 100% pitch-stable peaceful acoustic soundtrack!</b></color>");
        }

        private static void GeneratePeacefulTheme(string wavPath)
        {
            int sampleRate = 44100;
            int durationSeconds = 32; // 32-second seamless loop
            int numSamples = sampleRate * durationSeconds;
            short channels = 2;
            short bitsPerSample = 16;
            int byteRate = sampleRate * channels * (bitsPerSample / 8);
            short blockAlign = (short)(channels * (bitsPerSample / 8));
            int dataSize = numSamples * blockAlign;

            using (var stream = File.Create(wavPath))
            using (var writer = new BinaryWriter(stream))
            {
                // RIFF header
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(dataSize + 36);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));

                // fmt chunk
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1); // PCM
                writer.Write(channels);
                writer.Write(sampleRate);
                writer.Write(byteRate);
                writer.Write(blockAlign);
                writer.Write(bitsPerSample);

                // data chunk
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);

                // 4 Chords (8 seconds each) in D Major: D -> G -> Bm -> A
                double[][] chordsArp = new double[][]
                {
                    // 0-8s: D Major (D3, A3, D4, F#4, A4, D5, A4, F#4)
                    new double[] { 146.83, 220.00, 293.66, 369.99, 440.00, 587.33, 440.00, 369.99 },
                    // 8-16s: G Major (G2, D3, G3, B3, D4, G4, D4, B3)
                    new double[] { 98.00, 146.83, 196.00, 246.94, 293.66, 392.00, 293.66, 246.94 },
                    // 16-24s: B minor (B2, F#3, B3, D4, F#4, B4, F#4, D4)
                    new double[] { 123.47, 185.00, 246.94, 293.66, 369.99, 493.88, 369.99, 293.66 },
                    // 24-32s: A Major (A2, E3, A3, C#4, E4, A4, E4, C#4)
                    new double[] { 110.00, 164.81, 220.00, 277.18, 329.63, 440.00, 329.63, 277.18 }
                };

                // Warm Cello/Viola Sustained Chords (100% pitch stable, pure tones, no vibrato)
                double[][] stringsHarmony = new double[][]
                {
                    // Measure 1-2 (0-8s over D): D3 + F#4 + A4
                    new double[] { 0.5, 146.83, 7.2, 0.16 },
                    new double[] { 1.0, 369.99, 6.5, 0.18 },
                    new double[] { 2.0, 440.00, 5.5, 0.15 },

                    // Measure 3-4 (8-16s over G): G2 + D4 + B4
                    new double[] { 8.5, 98.00, 7.2, 0.16 },
                    new double[] { 9.0, 293.66, 6.5, 0.18 },
                    new double[] { 10.0, 493.88, 5.5, 0.15 },

                    // Measure 5-6 (16-24s over Bm): B2 + D4 + F#4
                    new double[] { 16.5, 123.47, 7.2, 0.16 },
                    new double[] { 17.0, 293.66, 6.5, 0.18 },
                    new double[] { 18.0, 369.99, 5.5, 0.15 },

                    // Measure 7-8 (24-32s over A): A2 + C#4 + E4
                    new double[] { 24.5, 110.00, 7.2, 0.16 },
                    new double[] { 25.0, 277.18, 6.5, 0.18 },
                    new double[] { 26.0, 329.63, 5.5, 0.15 }
                };

                // High Celesta / Bell Accents on chord changes
                double[][] chimes = new double[][]
                {
                    new double[] { 0.1, 1174.66, 2.0 }, // D6
                    new double[] { 8.1, 987.77, 2.0 },  // B5
                    new double[] { 16.1, 1479.98, 2.0 },// F#6
                    new double[] { 24.1, 1108.73, 2.0 } // C#6
                };

                double pluckInterval = 0.50; // 64 plucks in 32 seconds
                int totalPlucks = (int)(durationSeconds / pluckInterval);

                for (int i = 0; i < numSamples; i++)
                {
                    double t = (double)i / sampleRate;

                    // 1. Acoustic Harp / Guitar Fingerpicking Layer (Pure constant frequencies)
                    double luteL = 0.0;
                    double luteR = 0.0;

                    for (int p = 0; p < totalPlucks; p++)
                    {
                        double tStart = p * pluckInterval;
                        double dt = t - tStart;
                        if (dt < 0) dt = (t + durationSeconds) - tStart;

                        if (dt >= 0 && dt < 2.0)
                        {
                            int chordIdx = (int)(tStart / 8.0) % 4;
                            int noteInChord = p % 8;
                            double freq = chordsArp[chordIdx][noteInChord];
                            double pan = -0.25 + (noteInChord / 7.0) * 0.50;
                            double gain = (noteInChord == 0) ? 0.28 : 0.20;

                            double decay1 = Math.Exp(-dt * 3.5);
                            double decay2 = Math.Exp(-dt * 6.0);
                            double decay3 = Math.Exp(-dt * 10.0);

                            // Pure acoustic harmonics (NO vibrato or pitch shifting)
                            double sHarm = Math.Sin(2.0 * Math.PI * freq * dt) * decay1 * 0.70
                                         + Math.Sin(2.0 * Math.PI * (freq * 2.0) * dt) * decay2 * 0.24
                                         + Math.Sin(2.0 * Math.PI * (freq * 3.0) * dt) * decay3 * 0.06;

                            // Wood soundboard resonance
                            double woodRes = Math.Sin(2.0 * Math.PI * 220.0 * dt) * Math.Exp(-dt * 7.0) * 0.05;
                            double totalPluck = (sHarm + woodRes) * gain;

                            luteL += totalPluck * (0.5 - pan);
                            luteR += totalPluck * (0.5 + pan);
                        }
                    }

                    // 2. Warm Cello / Viola Harmony Layer (Pure, stable sustained tones)
                    double stringsL = 0.0;
                    double stringsR = 0.0;

                    foreach (var sm in stringsHarmony)
                    {
                        double sStart = sm[0];
                        double sFreq = sm[1];
                        double sDur = sm[2];
                        double sGain = sm[3];

                        double dt = t - sStart;
                        if (dt < 0) dt = (t + durationSeconds) - sStart;

                        if (dt >= 0 && dt < sDur)
                        {
                            double attack = Math.Min(1.0, dt / 0.6);
                            double release = Math.Min(1.0, (sDur - dt) / 0.8);
                            double env = Math.Pow(Math.Sin(attack * Math.PI * 0.5), 2) * Math.Pow(Math.Sin(release * Math.PI * 0.5), 2);

                            // Pure constant frequency (100% pitch stable)
                            double sig = (Math.Sin(2.0 * Math.PI * sFreq * dt) * 0.70
                                        + Math.Sin(2.0 * Math.PI * (sFreq * 2.0) * dt) * 0.22
                                        + Math.Sin(2.0 * Math.PI * (sFreq * 3.0) * dt) * 0.08) * env * sGain;

                            stringsL += sig * 0.55;
                            stringsR += sig * 0.50;
                        }
                    }

                    // 3. Acoustic Double Bass Root Support
                    int curChord = (int)(t / 8.0) % 4;
                    double rootFreq = chordsArp[curChord][0];
                    double tChord = t % 8.0;
                    double bassEnv = Math.Exp(-tChord * 0.30);
                    double bass = (Math.Sin(2.0 * Math.PI * (rootFreq * 0.5) * t) * 0.75
                                 + Math.Sin(2.0 * Math.PI * rootFreq * t) * 0.25) * bassEnv * 0.16;

                    // 4. Celesta Accents
                    double chimeVal = 0.0;
                    foreach (var ch in chimes)
                    {
                        double cStart = ch[0];
                        double cFreq = ch[1];
                        double cDur = ch[2];
                        double dt = t - cStart;
                        if (dt < 0) dt = (t + durationSeconds) - cStart;

                        if (dt >= 0 && dt < cDur)
                        {
                            double cDecay = Math.Exp(-dt * 4.2);
                            chimeVal += Math.Sin(2.0 * Math.PI * cFreq * dt) * cDecay * 0.05;
                        }
                    }

                    // Master stereo mix
                    double finalL = luteL + stringsL + bass * 0.5 + chimeVal * 0.6;
                    double finalR = luteR + stringsR + bass * 0.5 + chimeVal * 0.4;

                    finalL = Math.Tanh(finalL * 1.5) * 0.78;
                    finalR = Math.Tanh(finalR * 1.5) * 0.78;

                    writer.Write((short)(finalL * 30000));
                    writer.Write((short)(finalR * 30000));
                }
            }

            AssetDatabase.ImportAsset(wavPath, ImportAssetOptions.ForceUpdate);
        }
    }
}
