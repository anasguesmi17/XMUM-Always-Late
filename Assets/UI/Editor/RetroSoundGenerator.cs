using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Tools > XMUM UI > Generate Retro Sounds
// Synthesises every sound effect and the five music loops as 8-bit style WAV files (square, triangle
// and noise waves, like old game consoles). Everything is generated here, so there are no
// downloaded files and no licences to credit.
public static class RetroSoundGenerator
{
    public const string Folder = RetroUIKit.UiRoot + "Resources/XMUM Audio/";
    private const int Rate = 22050;

    private enum Wave { Square, Pulse, Triangle, Noise }

    [MenuItem("Tools/XMUM UI/Generate Retro Sounds", priority = 7)]
    public static void Generate()
    {
        Directory.CreateDirectory(Folder);

        // ----- Interface -----
        Save(RetroAudio.Select, Tone(Wave.Pulse, 880, 880, 0.045f, 0.22f));
        Save(RetroAudio.Press, Join(Tone(Wave.Square, 660, 660, 0.05f, 0.22f), Tone(Wave.Square, 990, 990, 0.08f, 0.22f)));
        Save(RetroAudio.Back, Tone(Wave.Square, 660, 330, 0.12f, 0.2f));
        Save(RetroAudio.Pop, Tone(Wave.Pulse, 523, 1046, 0.09f, 0.2f));
        Save(RetroAudio.Type, Tone(Wave.Pulse, 1200, 1200, 0.025f, 0.1f));
        Save(RetroAudio.Pause, Join(Tone(Wave.Square, 784, 784, 0.07f, 0.2f), Tone(Wave.Square, 523, 523, 0.12f, 0.2f)));
        Save(RetroAudio.Whoosh, Tone(Wave.Noise, 2000, 200, 0.35f, 0.18f));

        // ----- Gameplay feedback -----
        Save(RetroAudio.Coin, Join(Tone(Wave.Square, 988, 988, 0.07f, 0.2f), Tone(Wave.Square, 1319, 1319, 0.3f, 0.2f)));
        Save(RetroAudio.Warning, Join(
            Tone(Wave.Square, 440, 440, 0.11f, 0.2f), Tone(Wave.Square, 330, 330, 0.11f, 0.2f),
            Tone(Wave.Square, 440, 440, 0.11f, 0.2f), Tone(Wave.Square, 330, 330, 0.11f, 0.2f)));
        Save(RetroAudio.Collapse, Mix(Tone(Wave.Square, 400, 70, 0.7f, 0.2f), Tone(Wave.Noise, 600, 100, 0.7f, 0.08f)));
        Save(RetroAudio.Alarm, Alarm());

        // ----- World -----
        Save(RetroAudio.RainAmbience, Rain(6f));
        float[] ding = Mix(Bell(2093, 0.28f, 0.16f), Bell(3136, 0.28f, 0.08f));
        Save(RetroAudio.ScooterBell, Join(Cut(ding, 0.11f), ding));
        Save(RetroAudio.GooseHonk, Join(
            Tone(Wave.Pulse, 300, 430, 0.05f, 0.2f), Tone(Wave.Pulse, 430, 290, 0.13f, 0.2f), new float[Rate / 14],
            Tone(Wave.Pulse, 320, 460, 0.05f, 0.2f), Tone(Wave.Pulse, 460, 270, 0.2f, 0.2f)));
        Save(RetroAudio.PuddleSplash, Mix(Fade(Tone(Wave.Noise, 7000, 900, 0.3f, 0.24f)), Fade(Tone(Wave.Triangle, 420, 110, 0.14f, 0.2f))));

        // ----- Jingles -----
        Save(RetroAudio.Win, Melody(0.09f, Wave.Square, 0.2f, 72, 76, 79, 84, -1, -1, 79, 84, -1, -1, -1, -1));
        Save(RetroAudio.Lose, Melody(0.2f, Wave.Square, 0.2f, 67, 66, 65, 64, -1, -1, -1, 0));
        Save(RetroAudio.Victory, Mix(
            Melody(0.11f, Wave.Square, 0.18f, 72, 72, 72, 72, -1, 68, -1, 70, -1, 72, -1, 70, 72, -1, -1, -1, -1, -1),
            Melody(0.11f, Wave.Triangle, 0.25f, 48, -1, -1, -1, -1, 44, -1, 46, -1, 48, -1, -1, -1, -1, -1, -1, -1, -1)));

        // ----- Music loops -----
        Save("Music Menu", Song(100,
            lead: new[]
            {
                69, -1, 72, -1, 76, -1, 74, 72,   72, -1, 69, -1, 65, -1, 0, 0,
                67, -1, 72, -1, 76, -1, 79, -1,   74, -1, -1, -1, 71, -1, 0, 0,
                69, 72, 76, 72, 69, 72, 76, 79,   77, -1, 76, -1, 72, -1, 69, -1,
                71, -1, 74, -1, 79, -1, 77, 76,   74, -1, -1, -1, -1, -1, 0, 0,
            },
            roots: new[] { 45, 41, 48, 43, 45, 41, 43, 43 }, drums: false));

        Save("Music Level", Song(150,
            lead: new[]
            {
                76, -1, 79, 76, 74, -1, 71, -1,   72, -1, 76, 72, 71, -1, 67, -1,
                74, -1, 78, 74, 72, -1, 69, -1,   71, -1, 75, 78, 83, -1, -1, -1,
                76, 76, 79, 76, 83, -1, 81, 79,   79, -1, 76, -1, 72, -1, 76, 79,
                78, -1, 74, -1, 69, -1, 74, 78,   75, -1, 78, -1, 83, -1, -1, -1,
            },
            roots: new[] { 40, 36, 38, 35, 40, 36, 38, 35 }, drums: true));

        // Level 3: faster and in a minor key, for the last ride to the exam.
        Save("Music Exam", Song(176,
            lead: new[]
            {
                69, 69, 72, 69, 76, -1, 74, 72,   69, 69, 72, 69, 77, -1, 76, 74,
                67, 67, 71, 67, 74, -1, 72, 71,   68, -1, 71, -1, 76, -1, 80, -1,
                81, -1, 76, 72, 81, -1, 79, 76,   77, -1, 72, 69, 77, -1, 76, 72,
                74, 74, 77, 74, 81, -1, 79, 77,   76, -1, 80, -1, 83, -1, 80, 76,
            },
            roots: new[] { 45, 41, 43, 40, 45, 41, 38, 40 }, drums: true));

        // Level 4: slower, sneaking home through the dark in D minor.
        Save(RetroAudio.NightMusic, Song(122,
            lead: new[]
            {
                62, -1, 65, -1, 69, -1, 68, 69,   74, -1, -1, 72, 69, -1, 0, 0,
                65, -1, 70, -1, 74, -1, 73, 74,   73, -1, -1, -1, 69, -1, 64, -1,
                62, 65, 69, 65, 74, -1, 72, -1,   72, -1, 69, -1, 65, -1, 69, 72,
                70, -1, 67, -1, 62, -1, 67, 70,   69, -1, 73, -1, 76, -1, 0, 0,
            },
            roots: new[] { 38, 38, 34, 33, 38, 41, 43, 33 }, drums: false));

        // Level 5: a bright C major march for graduation day.
        Save(RetroAudio.GraduationMusic, Song(156,
            lead: new[]
            {
                72, -1, 72, 74, 76, -1, 79, -1,   79, -1, 77, 76, 74, -1, 71, -1,
                72, -1, 76, -1, 81, -1, 79, 76,   77, -1, 76, 74, 72, -1, 69, -1,
                72, 76, 79, 76, 84, -1, -1, 79,   83, -1, 81, 79, 74, -1, 79, -1,
                81, -1, 77, -1, 79, 81, 84, -1,   83, -1, 79, -1, 74, -1, 67, 71,
            },
            roots: new[] { 36, 43, 45, 41, 36, 43, 41, 43 }, drums: true));

        AssetDatabase.Refresh();
        Debug.Log("Retro sounds generated in " + Folder);
    }

    // ---------- Building blocks ----------

    // One note that slides from one pitch to another, with a short fade in/out so it never clicks.
    private static float[] Tone(Wave wave, float fromHz, float toHz, float seconds, float volume)
    {
        int count = Mathf.CeilToInt(seconds * Rate);
        var samples = new float[count];
        var random = new System.Random(count);
        double phase = 0;
        float noise = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float hz = Mathf.Lerp(fromHz, toHz, t);
            phase += hz / Rate;
            if (wave == Wave.Noise && (int)(phase * 2) != (int)((phase - hz / Rate) * 2))
                noise = (float)random.NextDouble() * 2f - 1f;
            samples[i] = Sample(wave, phase, noise) * volume * Envelope(i, count);
        }

        return samples;
    }

    private static float Sample(Wave wave, double phase, float noise)
    {
        double f = phase - Math.Floor(phase);
        switch (wave)
        {
            case Wave.Square: return f < 0.5 ? 1f : -1f;
            case Wave.Pulse: return f < 0.25 ? 1f : -1f;
            case Wave.Triangle: return (float)(f < 0.5 ? f * 4 - 1 : 3 - f * 4);
            default: return noise;
        }
    }

    private static float Envelope(int i, int count)
    {
        int attack = Mathf.Min(Rate / 200, count / 4);
        int release = Mathf.Min(Rate / 50, count / 3);
        if (i < attack)
            return i / (float)attack;
        if (i > count - release)
            return (count - i) / (float)release;
        return 1f;
    }

    // An alarm clock: four rapid "brrring" bursts.
    private static float[] Alarm()
    {
        var parts = new List<float[]>();
        for (int burst = 0; burst < 4; burst++)
        {
            for (int k = 0; k < 8; k++)
                parts.Add(Tone(Wave.Square, k % 2 == 0 ? 1568 : 1760, k % 2 == 0 ? 1568 : 1760, 0.04f, 0.16f));
            parts.Add(new float[Rate / 8]);
        }

        return Join(parts.ToArray());
    }

    // Steady rain: soft hiss plus random droplets. The end is blended into the start, so it loops without a click.
    private static float[] Rain(float seconds)
    {
        int count = Mathf.RoundToInt(seconds * Rate);
        int blend = Rate / 2;
        var random = new System.Random(305);
        var raw = new float[count + blend];
        float soft = 0f, deep = 0f;
        for (int i = 0; i < raw.Length; i++)
        {
            float noise = (float)random.NextDouble() * 2f - 1f;
            soft += (noise - soft) * 0.35f;
            deep += (noise - deep) * 0.04f;
            raw[i] = soft * 0.1f + deep * 0.22f;
        }

        var output = new float[count];
        for (int i = 0; i < count; i++)
        {
            float k = i < blend ? i / (float)blend : 1f;
            output[i] = i < blend ? raw[i] * Mathf.Sqrt(k) + raw[count + i] * Mathf.Sqrt(1f - k) : raw[i];
        }

        for (int drop = 0; drop < seconds * 14f; drop++)
        {
            float hz = random.Next(1400, 3200);
            float[] plip = Fade(Tone(Wave.Triangle, hz, hz * 0.6f, 0.03f, 0.03f + (float)random.NextDouble() * 0.04f));
            int start = random.Next(count);
            for (int s = 0; s < plip.Length; s++)
                output[(start + s) % count] += plip[s];
        }

        return output;
    }

    // A struck bell: a clean tone that rings out.
    private static float[] Bell(float hz, float seconds, float volume) =>
        Fade(Mix(Tone(Wave.Triangle, hz, hz, seconds, volume), Tone(Wave.Square, hz * 2f, hz * 2f, seconds, volume * 0.15f)));

    private static float[] Fade(float[] samples)
    {
        for (int i = 0; i < samples.Length; i++)
        {
            float left = 1f - i / (float)samples.Length;
            samples[i] *= left * left;
        }

        return samples;
    }

    private static float[] Cut(float[] samples, float seconds)
    {
        var part = new float[Mathf.Min(samples.Length, Mathf.RoundToInt(seconds * Rate))];
        for (int i = 0; i < part.Length; i++)
            part[i] = samples[i] * Mathf.Min(1f, (part.Length - i) / 60f);
        return part;
    }

    // Notes as MIDI numbers, one per step: 0 = rest, -1 = hold the previous note.
    private static float[] Melody(float step, Wave wave, float volume, params int[] notes)
    {
        int stepSamples = Mathf.RoundToInt(step * Rate);
        var output = new float[notes.Length * stepSamples];
        RenderVoice(output, notes, stepSamples, wave, volume);
        return output;
    }

    private static void RenderVoice(float[] output, int[] notes, int stepSamples, Wave wave, float volume)
    {
        for (int i = 0; i < notes.Length; i++)
        {
            if (notes[i] <= 0)
                continue;

            int length = 1;
            while (i + length < notes.Length && notes[i + length] == -1)
                length++;

            float hz = 440f * Mathf.Pow(2f, (notes[i] - 69) / 12f);
            float[] tone = Tone(wave, hz, hz, length * stepSamples / (float)Rate, volume);
            int start = i * stepSamples;
            for (int s = 0; s < tone.Length && start + s < output.Length; s++)
                output[start + s] += tone[s];
        }
    }

    // A looping tune: square-wave lead, triangle bass on every eighth note, optional noise drums.
    private static float[] Song(int bpm, int[] lead, int[] roots, bool drums)
    {
        int eighth = Mathf.RoundToInt(60f / bpm / 2f * Rate);
        var output = new float[lead.Length * eighth];
        RenderVoice(output, lead, eighth, Wave.Pulse, 0.13f);

        var bass = new int[lead.Length];
        for (int i = 0; i < bass.Length; i++)
            bass[i] = roots[i / 8 % roots.Length] + (i % 2 == 0 ? 0 : 12);
        RenderVoice(output, bass, eighth, Wave.Triangle, 0.2f);

        for (int i = 0; i < lead.Length; i++)
        {
            bool snare = drums && i % 4 == 2;
            float[] hit = Tone(Wave.Noise, snare ? 3000 : 9000, snare ? 1500 : 8000, snare ? 0.09f : 0.03f,
                snare ? 0.09f : drums ? 0.04f : 0.025f);
            int start = i * eighth;
            for (int s = 0; s < hit.Length && start + s < output.Length; s++)
                output[start + s] += hit[s];
        }

        return output;
    }

    private static float[] Join(params float[][] parts)
    {
        var all = new List<float>();
        foreach (float[] part in parts)
            all.AddRange(part);
        return all.ToArray();
    }

    private static float[] Mix(params float[][] parts)
    {
        int length = 0;
        foreach (float[] part in parts)
            length = Mathf.Max(length, part.Length);
        var output = new float[length];
        foreach (float[] part in parts)
            for (int i = 0; i < part.Length; i++)
                output[i] += part[i];
        return output;
    }

    // ---------- WAV file ----------

    private static void Save(string name, float[] samples)
    {
        string path = Folder + name + ".wav";
        using (var stream = new FileStream(path, FileMode.Create))
        using (var writer = new BinaryWriter(stream))
        {
            int bytes = samples.Length * 2;
            writer.Write(new[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + bytes);
            writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            writer.Write(16);
            writer.Write((short)1);       // PCM
            writer.Write((short)1);       // mono
            writer.Write(Rate);
            writer.Write(Rate * 2);       // bytes per second
            writer.Write((short)2);       // block align
            writer.Write((short)16);      // bits per sample
            writer.Write(new[] { 'd', 'a', 't', 'a' });
            writer.Write(bytes);
            foreach (float sample in samples)
                writer.Write((short)(Mathf.Clamp(sample, -1f, 1f) * short.MaxValue));
        }
    }
}
