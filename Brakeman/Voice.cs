using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Brakeman
{
    // The brakeman's recorded lines: Voice/<group>_<variant>.wav in the mod folder
    // (16-bit PCM WAV, mono). "cars5_a.wav" and "cars5_b.wav" are two ways of saying the same call;
    // one is picked at random each time, never the same one twice running.
    internal sealed class Voice
    {
        private readonly Dictionary<string, List<AudioClip>> _groups = new Dictionary<string, List<AudioClip>>();
        private readonly Dictionary<string, int> _last = new Dictionary<string, int>();
        private readonly System.Random _rng = new System.Random();

        internal int Count { get; private set; }

        internal static Voice Load(string modDirectory)
        {
            var v = new Voice();
            string dir = Path.Combine(modDirectory ?? "", "Voice");
            if (!Directory.Exists(dir))
            {
                ModEntry.Log?.Warning("Brakeman: no Voice folder at " + dir + "; using the panel instead.");
                return v;
            }
            foreach (string file in Directory.GetFiles(dir, "*.wav"))
            {
                try
                {
                    string name = Path.GetFileNameWithoutExtension(file);
                    int us = name.LastIndexOf('_');
                    string group = us > 0 ? name.Substring(0, us) : name;
                    AudioClip clip = ReadWav(file, "Brakeman_" + name);
                    if (!v._groups.TryGetValue(group, out List<AudioClip> list))
                        v._groups[group] = list = new List<AudioClip>();
                    list.Add(clip);
                    v.Count++;
                }
                catch (Exception e)
                {
                    ModEntry.Log?.Warning("Brakeman: skipped " + Path.GetFileName(file) + ": " + e.Message);
                }
            }
            ModEntry.Log?.Info($"Brakeman: {v.Count} voice lines in {v._groups.Count} calls.");
            return v;
        }

        internal bool Has(string group) => _groups.ContainsKey(group);

        internal AudioClip Pick(string group)
        {
            if (!_groups.TryGetValue(group, out List<AudioClip> list) || list.Count == 0)
                return null;
            int i = _rng.Next(list.Count);
            if (list.Count > 1 && _last.TryGetValue(group, out int last) && i == last)
                i = (i + 1) % list.Count;
            _last[group] = i;
            return list[i];
        }

        internal void Destroy()
        {
            foreach (List<AudioClip> list in _groups.Values)
                foreach (AudioClip c in list)
                    if (c != null)
                        UnityEngine.Object.Destroy(c);
            _groups.Clear();
        }

        // Minimal RIFF/WAVE reader for 16-bit PCM.
        private static AudioClip ReadWav(string path, string name)
        {
            byte[] b = File.ReadAllBytes(path);
            if (b.Length < 44 || b[0] != 'R' || b[1] != 'I' || b[2] != 'F' || b[3] != 'F' || b[8] != 'W' || b[9] != 'A')
                throw new InvalidDataException("not a WAV file");
            int channels = 0, rate = 0, bits = 0, dataAt = -1, dataLen = 0;
            int p = 12;
            while (p + 8 <= b.Length)
            {
                string id = System.Text.Encoding.ASCII.GetString(b, p, 4);
                int len = BitConverter.ToInt32(b, p + 4);
                int body = p + 8;
                if (id == "fmt ")
                {
                    int format = BitConverter.ToInt16(b, body);
                    if (format != 1)
                        throw new InvalidDataException("not PCM");
                    channels = BitConverter.ToInt16(b, body + 2);
                    rate = BitConverter.ToInt32(b, body + 4);
                    bits = BitConverter.ToInt16(b, body + 14);
                }
                else if (id == "data")
                {
                    dataAt = body;
                    dataLen = Math.Min(len, b.Length - body);
                    break;
                }
                p = body + len + (len & 1);
            }
            if (dataAt < 0 || bits != 16 || channels < 1 || rate <= 0)
                throw new InvalidDataException("need 16-bit PCM");

            int frames = dataLen / 2 / channels;
            var samples = new float[frames];
            for (int i = 0; i < frames; i++)
            {
                // Mix down to mono if needed.
                float sum = 0f;
                for (int c = 0; c < channels; c++)
                    sum += BitConverter.ToInt16(b, dataAt + (i * channels + c) * 2) / 32768f;
                samples[i] = sum / channels;
            }
            return Squelch.Clip(name, samples, rate);
        }
    }
}
