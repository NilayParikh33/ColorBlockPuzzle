using System;
using System.IO;
using System.Text;

namespace PrismBlocks.EditorTools
{
    /// <summary>
    /// Synthesizes PRISM BLOCKS' original sound effects (no third-party audio, no licensing questions).
    /// Pure C# with no Unity dependency so it can be verified outside the editor.
    /// Order of <see cref="Names"/> matches the Sfx enum and SoundBank.SetClips.
    /// </summary>
    public static class ProceduralAudioGenerator
    {
        public const int SampleRate = 44100;

        public static readonly string[] Names =
            { "click", "pickup", "place", "invalid", "clear", "spectrum", "refraction", "charged", "gameover", "newbest" };

        public static float[] Generate(string name)
        {
            switch (name)
            {
                case "click": return Finish(Click());
                case "pickup": return Finish(PickUp());
                case "place": return Finish(Place());
                case "invalid": return Finish(Invalid());
                case "clear": return Finish(Chord(new[] { 1046.5, 1318.5, 1568.0 }, 0.045, 0.52, 0.18));
                case "spectrum": return Finish(Spectrum());
                case "refraction": return Finish(Refraction());
                case "charged": return Finish(Chord(new[] { 1568.0, 2093.0 }, 0.11, 0.55, 0.2));
                case "gameover": return Finish(Chord(new[] { 784.0, 659.3, 523.3 }, 0.18, 0.95, 0.3));
                case "newbest": return Finish(NewBest());
                default: throw new ArgumentException("Unknown sound: " + name);
            }
        }

        // ---------------------------------------------------------------- sounds

        private static float[] Click()
        {
            float[] b = Buffer(0.04);
            AddTone(b, 0, 1900, 0.04, 0.6, 0.008, 0);
            AddNoise(b, 0, 0.006, 0.25, 7);
            return b;
        }

        private static float[] PickUp()
        {
            float[] b = Buffer(0.09);
            AddGlide(b, 0, 560, 920, 0.09, 0.55, 0.035);
            return b;
        }

        private static float[] Place()
        {
            float[] b = Buffer(0.16);
            AddGlide(b, 0, 210, 185, 0.16, 0.8, 0.035);
            AddGlide(b, 0, 420, 370, 0.12, 0.35, 0.025);
            AddGlide(b, 0, 630, 555, 0.08, 0.15, 0.018);
            AddNoise(b, 0, 0.008, 0.3, 3);
            return b;
        }

        private static float[] Invalid()
        {
            float[] b = Buffer(0.22);
            AddTone(b, 0, 196, 0.1, 0.5, 0.05, 0.2);
            AddTone(b, 0.09, 147, 0.13, 0.5, 0.06, 0.2);
            return b;
        }

        private static float[] Spectrum()
        {
            double[] notes = { 1046.5, 1174.7, 1318.5, 1568.0, 1760.0, 2093.0, 2349.3 };
            float[] b = Buffer(1.0);
            for (int i = 0; i < notes.Length; i++) AddBell(b, i * 0.045, notes[i], 0.6, 0.45, 0.22);
            // Shimmer tail.
            int start = (int)(0.3 * SampleRate);
            for (int i = start; i < b.Length; i++)
            {
                double t = (i - start) / (double)SampleRate;
                double env = Math.Exp(-t / 0.25) * 0.12;
                b[i] += (float)(env * Math.Sin(2 * Math.PI * 3136 * t) * (0.5 + 0.5 * Math.Sin(2 * Math.PI * 14 * t)));
            }
            return b;
        }

        private static float[] Refraction()
        {
            float[] b = Buffer(0.65);
            // Rising glide = light bending.
            double phase = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = i / (double)SampleRate;
                double k = t / 0.65;
                double f = 320 * Math.Pow(4.0, k);
                phase += 2 * Math.PI * f / SampleRate;
                double env = Math.Sin(Math.PI * Math.Min(1, k * 1.15)) * 0.5;
                b[i] += (float)(env * (Math.Sin(phase) + 0.25 * Math.Sin(2 * phase)));
            }
            // Filtered-noise whoosh with sweeping cutoff.
            uint seed = 99;
            double low = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = i / (double)SampleRate;
                double k = t / 0.65;
                seed = seed * 1664525 + 1013904223;
                double white = (seed >> 8) / 8388608.0 - 1.0;
                double alpha = 0.02 + 0.25 * k;
                low += alpha * (white - low);
                double env = Math.Sin(Math.PI * k) * 0.35;
                b[i] += (float)(env * low);
            }
            return b;
        }

        private static float[] NewBest()
        {
            double[] notes = { 1046.5, 1318.5, 1568.0, 2093.0 };
            float[] b = Buffer(1.05);
            for (int i = 0; i < notes.Length; i++) AddBell(b, i * 0.11, notes[i], 0.55, 0.6, 0.25);
            AddBell(b, 0.44, 2637.0, 0.6, 0.25, 0.3);
            return b;
        }

        private static float[] Chord(double[] notes, double spacing, double length, double decay)
        {
            float[] b = Buffer(length);
            for (int i = 0; i < notes.Length; i++) AddBell(b, i * spacing, notes[i], length - i * spacing, 0.55, decay);
            return b;
        }

        // ---------------------------------------------------------------- building blocks

        private static float[] Buffer(double seconds) => new float[(int)(seconds * SampleRate)];

        /// <summary>Sine with optional 3rd harmonic, exponential decay.</summary>
        private static void AddTone(float[] b, double start, double freq, double length, double amp, double decay, double third)
        {
            int s0 = (int)(start * SampleRate);
            int n = (int)(length * SampleRate);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                double t = i / (double)SampleRate;
                double env = Math.Exp(-t / decay) * Attack(t);
                b[s0 + i] += (float)(amp * env * (Math.Sin(2 * Math.PI * freq * t) + third * Math.Sin(2 * Math.PI * 3 * freq * t)));
            }
        }

        private static void AddGlide(float[] b, double start, double f0, double f1, double length, double amp, double decay)
        {
            int s0 = (int)(start * SampleRate);
            int n = (int)(length * SampleRate);
            double phase = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                double t = i / (double)SampleRate;
                double f = f0 + (f1 - f0) * (t / length);
                phase += 2 * Math.PI * f / SampleRate;
                b[s0 + i] += (float)(amp * Math.Exp(-t / decay) * Attack(t) * Math.Sin(phase));
            }
        }

        /// <summary>Bell: fundamental plus inharmonic partials, like a soft glass chime.</summary>
        private static void AddBell(float[] b, double start, double freq, double length, double amp, double decay)
        {
            AddTone(b, start, freq, length, amp, decay, 0);
            AddTone(b, start, freq * 2.76, length, amp * 0.28, decay * 0.6, 0);
            AddTone(b, start, freq * 5.40, length, amp * 0.1, decay * 0.35, 0);
        }

        private static void AddNoise(float[] b, double start, double length, double amp, uint seed)
        {
            int s0 = (int)(start * SampleRate);
            int n = (int)(length * SampleRate);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                seed = seed * 1664525 + 1013904223;
                double white = (seed >> 8) / 8388608.0 - 1.0;
                b[s0 + i] += (float)(amp * white * (1.0 - i / (double)n));
            }
        }

        private static double Attack(double t) => Math.Min(1.0, t / 0.002);

        /// <summary>Normalize to -3 dBFS and fade the edges so clips never click.</summary>
        private static float[] Finish(float[] b)
        {
            float peak = 0f;
            foreach (float v in b) peak = Math.Max(peak, Math.Abs(v));
            float gain = peak > 0f ? 0.707f / peak : 1f;
            int fadeIn = (int)(0.002 * SampleRate);
            int fadeOut = Math.Min(b.Length / 4, (int)(0.015 * SampleRate));
            for (int i = 0; i < b.Length; i++)
            {
                float g = gain;
                if (i < fadeIn) g *= i / (float)fadeIn;
                int fromEnd = b.Length - 1 - i;
                if (fromEnd < fadeOut) g *= fromEnd / (float)fadeOut;
                b[i] *= g;
            }
            return b;
        }

        // ---------------------------------------------------------------- WAV

        public static byte[] ToWav(float[] samples)
        {
            using (var stream = new MemoryStream())
            using (var w = new BinaryWriter(stream))
            {
                int dataBytes = samples.Length * 2;
                w.Write(Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + dataBytes);
                w.Write(Encoding.ASCII.GetBytes("WAVE"));
                w.Write(Encoding.ASCII.GetBytes("fmt "));
                w.Write(16);
                w.Write((short)1);          // PCM
                w.Write((short)1);          // mono
                w.Write(SampleRate);
                w.Write(SampleRate * 2);    // byte rate
                w.Write((short)2);          // block align
                w.Write((short)16);         // bits per sample
                w.Write(Encoding.ASCII.GetBytes("data"));
                w.Write(dataBytes);
                foreach (float v in samples)
                {
                    float c = Math.Max(-1f, Math.Min(1f, v));
                    w.Write((short)(c * 32767));
                }
                w.Flush();
                return stream.ToArray();
            }
        }
    }
}
