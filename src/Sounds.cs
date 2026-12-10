using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace StickiesClone
{
    /// <summary>
    /// Built-in alarm sounds. They are synthesised as ordinary WAV files on
    /// first use, so the app needs no audio files of its own and the list can
    /// be extended without touching the installer.
    /// </summary>
    public static class Sounds
    {
        public const string DefaultName = "Dong";

        public static readonly string[] Names = new string[]
        {
            "Dong", "Chime", "Bell", "Beep", "Digital", "Marimba", "Ping", "Alarm", "Soft"
        };

        private const int Rate = 22050;
        private static readonly object sync = new object();
        private static bool installed = false;

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern bool PlaySound(string sound, IntPtr module, uint flags);

        private const uint SND_FILENAME = 0x00020000;
        private const uint SND_ASYNC = 0x00000001;
        private const uint SND_LOOP = 0x00000008;
        private const uint SND_PURGE = 0x00000040;

        /// <summary>Built-in sounds plus any WAV imported into the Sounds folder.</summary>
        public static List<string> All()
        {
            EnsureInstalled();
            List<string> result = new List<string>();
            string[] files = Directory.GetFiles(AppPaths.SoundsDir, "*.wav");
            for (int i = 0; i < files.Length; i++)
            {
                string name = Path.GetFileNameWithoutExtension(files[i]);
                if (!result.Contains(name)) result.Add(name);
            }
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        /// <summary>Copies a WAV into the Sounds folder so it can travel with
        /// the profile and be selected by name.</summary>
        public static string Import(string source)
        {
            EnsureInstalled();
            string name = Path.GetFileNameWithoutExtension(source);
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            if (name.Length == 0) name = "Sound";
            string target = PathFor(name);
            if (string.Equals(Path.GetFullPath(source), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
                return name;
            File.Copy(source, target, true);
            return name;
        }

        public static string PathFor(string name)
        {
            return Path.Combine(AppPaths.SoundsDir, name + ".wav");
        }

        /// <summary>Writes any missing built-in sound. Safe to call often.</summary>
        public static void EnsureInstalled()
        {
            lock (sync)
            {
                if (installed) return;
                Directory.CreateDirectory(AppPaths.SoundsDir);
                for (int i = 0; i < Names.Length; i++)
                {
                    string path = PathFor(Names[i]);
                    if (File.Exists(path) && new FileInfo(path).Length > 1000) continue;
                    try { WriteSound(path, Names[i]); }
                    catch (Exception ex) { Log.Write("Could not create the " + Names[i] + " sound: " + ex.Message); }
                }
                installed = true;
            }
        }

        /// <summary>
        /// A stored alarm value may be a built-in name ("Dong"), a full path to
        /// a wave file, or empty (the default). Returns null when nothing usable
        /// is found, in which case the caller falls back to the system sound.
        /// </summary>
        public static string Resolve(string value)
        {
            EnsureInstalled();
            if (string.IsNullOrEmpty(value)) value = DefaultName;
            if (File.Exists(value)) return value;

            string name = Path.GetFileNameWithoutExtension(value.Trim());
            for (int i = 0; i < Names.Length; i++)
            {
                if (string.Equals(Names[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    string path = PathFor(Names[i]);
                    if (File.Exists(path)) return path;
                }
            }
            return null;
        }

        /// <summary>Plays a stored alarm value (built-in name or wave path).</summary>
        public static bool Play(string value, bool loop)
        {
            try
            {
                string path = Resolve(value);
                if (path == null) return false;
                uint flags = SND_FILENAME | SND_ASYNC;
                if (loop) flags |= SND_LOOP;
                return PlaySound(path, IntPtr.Zero, flags);
            }
            catch (Exception ex)
            {
                Log.Write("Could not play the alarm sound: " + ex.Message);
                return false;
            }
        }

        public static void Stop()
        {
            try { PlaySound(null, IntPtr.Zero, SND_PURGE); }
            catch { }
        }

        private static void WriteSound(string path, string name)
        {
            double[] buffer;
            switch (name)
            {
                case "Chime":
                    buffer = NewBuffer(1.25);
                    Add(buffer, 0.00, 0.45, 880.00, 0.42, 3.4, 3);
                    Add(buffer, 0.18, 0.50, 1174.66, 0.34, 3.2, 3);
                    Add(buffer, 0.36, 0.70, 1567.98, 0.26, 2.8, 4);
                    break;

                case "Bell":
                    buffer = NewBuffer(2.0);
                    Add(buffer, 0.00, 1.9, 660.00, 0.40, 1.9, 5);
                    Add(buffer, 0.00, 1.2, 1320.00, 0.20, 3.0, 3);
                    Add(buffer, 0.02, 0.7, 1980.00, 0.10, 4.0, 2);
                    break;

                case "Beep":
                    buffer = NewBuffer(0.75);
                    Add(buffer, 0.00, 0.13, 1000.00, 0.45, 3.0, 3);
                    Add(buffer, 0.22, 0.13, 1000.00, 0.45, 3.0, 3);
                    Add(buffer, 0.44, 0.20, 1000.00, 0.45, 3.0, 3);
                    break;

                case "Digital":
                    buffer = NewBuffer(0.85);
                    Add(buffer, 0.00, 0.10, 1400.00, 0.38, 2.0, 2);
                    Add(buffer, 0.13, 0.10, 1100.00, 0.38, 2.0, 2);
                    Add(buffer, 0.26, 0.10, 1400.00, 0.38, 2.0, 2);
                    Add(buffer, 0.39, 0.22, 1800.00, 0.38, 2.4, 2);
                    break;

                case "Marimba":
                    buffer = NewBuffer(1.35);
                    Add(buffer, 0.00, 0.38, 523.25, 0.40, 5.5, 3);
                    Add(buffer, 0.18, 0.38, 659.25, 0.38, 5.5, 3);
                    Add(buffer, 0.36, 0.38, 783.99, 0.36, 5.5, 3);
                    Add(buffer, 0.54, 0.60, 1046.50, 0.34, 4.5, 3);
                    break;

                case "Ping":
                    buffer = NewBuffer(0.55);
                    Add(buffer, 0.00, 0.50, 1760.00, 0.42, 7.0, 2);
                    Add(buffer, 0.00, 0.30, 880.00, 0.12, 6.0, 2);
                    break;

                case "Alarm":
                    buffer = NewBuffer(1.65);
                    for (int i = 0; i < 8; i++)
                    {
                        double freq = (i % 2 == 0) ? 880.00 : 660.00;
                        Add(buffer, i * 0.19, 0.17, freq, 0.36, 0.9, 3);
                    }
                    break;

                case "Soft":
                    buffer = NewBuffer(1.9);
                    Add(buffer, 0.00, 1.8, 440.00, 0.20, 1.3, 2);
                    Add(buffer, 0.00, 1.8, 554.37, 0.16, 1.3, 2);
                    Add(buffer, 0.00, 1.0, 659.25, 0.10, 1.8, 2);
                    break;

                default: // Dong
                    buffer = NewBuffer(2.1);
                    Add(buffer, 0.00, 2.0, 392.00, 0.50, 2.3, 5);
                    Add(buffer, 0.00, 1.1, 196.00, 0.22, 2.0, 2);
                    Add(buffer, 0.01, 0.5, 784.00, 0.12, 4.5, 2);
                    break;
            }

            WriteWav(path, buffer);
        }

        private static double[] NewBuffer(double seconds)
        {
            return new double[(int)(seconds * Rate)];
        }

        /// <summary>Adds a decaying harmonic tone to the buffer.</summary>
        private static void Add(double[] buffer, double startSeconds, double seconds,
            double frequency, double amplitude, double decay, int harmonics)
        {
            int start = (int)(startSeconds * Rate);
            int count = Math.Min((int)(seconds * Rate), buffer.Length - start);
            if (count <= 0) return;

            for (int i = 0; i < count; i++)
            {
                double t = (double)i / Rate;
                double attack = Math.Min(1.0, t / 0.006);
                double release = Math.Min(1.0, ((double)count - i) / (Rate * 0.03));
                double envelope = attack * release * Math.Exp(-decay * t);

                double value = 0.0;
                for (int h = 1; h <= harmonics; h++)
                {
                    value += Math.Sin(2.0 * Math.PI * frequency * h * t) / Math.Pow(h, 1.4);
                }
                buffer[start + i] += value * amplitude * envelope;
            }
        }

        private static void WriteWav(string path, double[] samples)
        {
            byte[] data = new byte[samples.Length * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                double v = samples[i];
                if (v > 1.0) v = 1.0;
                if (v < -1.0) v = -1.0;
                short s = (short)(v * 32000.0);
                data[i * 2] = (byte)(s & 0xFF);
                data[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
            }

            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (BinaryWriter w = new BinaryWriter(fs))
            {
                w.Write(new char[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + data.Length);
                w.Write(new char[] { 'W', 'A', 'V', 'E' });
                w.Write(new char[] { 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1);        // PCM
                w.Write((short)1);        // mono
                w.Write(Rate);
                w.Write(Rate * 2);        // byte rate
                w.Write((short)2);        // block align
                w.Write((short)16);       // bits per sample
                w.Write(new char[] { 'd', 'a', 't', 'a' });
                w.Write(data.Length);
                w.Write(data);
            }
        }

        /// <summary>Reads a whole wave file, used by the self-test.</summary>
        public static bool IsValidWave(string path)
        {
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length < 1000) return false;
                byte[] head = new byte[12];
                using (FileStream fs = File.OpenRead(path))
                {
                    if (fs.Read(head, 0, 12) != 12) return false;
                }
                return head[0] == 'R' && head[1] == 'I' && head[2] == 'F' && head[3] == 'F' &&
                       head[8] == 'W' && head[9] == 'A' && head[10] == 'V' && head[11] == 'E';
            }
            catch { return false; }
        }
    }
}
