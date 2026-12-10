using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CancelBrawl.Beta;
using UnityEditor;
using UnityEngine;

/// <summary>Batch validation of the shipped ElevenLabs clips and actual runtime lookup.</summary>
public static class ElevenLabsAudioValidation
{
    public static void RunMusic()
    {
        AssetDatabase.Refresh();
        var lines = new List<string>();
        var loaded = new AudioClip[BrawlMusic.TrackCount];
        var musicField = typeof(BrawlAudio).GetField("musicClips", BindingFlags.NonPublic | BindingFlags.Static);
        var previous = musicField.GetValue(null);
        try
        {
            for (int track = 0; track < BrawlMusic.TrackCount; track++)
            {
                string path = "Assets/Resources/FunadosAudio/music-" + track + ".wav";
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (!importer) throw new Exception("Missing music: " + path);
                importer.forceToMono = true;
                var settings = importer.defaultSampleSettings;
                settings.preloadAudioData = true;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
                AudioClip original = Resources.Load<AudioClip>("FunadosAudio/music-" + track);
                AudioClip clip = BrawlMusic.BuildRecorded(track); loaded[track] = clip;
                if (!clip || clip == original || clip.channels != 1 || clip.frequency != BrawlMusic.Rate || clip.samples != BrawlMusic.LoopSamples(track) * 2)
                    throw new Exception("Invalid runtime music: " + track);
                var samples = new float[clip.samples];
                if (!clip.GetData(samples, 0)) throw new Exception("Unreadable music: " + track);
                double energy = 0; float peak = 0;
                foreach (float sample in samples)
                {
                    if (float.IsNaN(sample) || float.IsInfinity(sample)) throw new Exception("Non-finite music: " + track);
                    energy += sample * sample; peak = Mathf.Max(peak, Mathf.Abs(sample));
                }
                double rms = Math.Sqrt(energy / samples.Length);
                float seam = Mathf.Abs(samples[0] - samples[samples.Length - 1]);
                if (Math.Abs(rms - BrawlMusic.TargetRms) > BrawlMusic.TargetRms * .12f || peak > .901f || seam > .02f)
                    throw new Exception("Music level or seam failed: " + track);
                lines.Add(track + " " + BrawlMusic.Name(track) + " OK " + clip.length.ToString("0.00") + "s RMS=" + rms.ToString("0.000") + " seam=" + seam.ToString("0.00000"));
            }
            musicField.SetValue(null, loaded);
            for (int arena = 0; arena < BrawlArena.Count; arena++)
            {
                int track = BrawlMusic.ArenaTrack(arena);
                if (BrawlAudio.MusicClip(track) != loaded[arena + 1]) throw new Exception("Arena mapping failed: " + arena);
            }
            if (BrawlAudio.MusicClip(BrawlMusic.MenuTrack) != loaded[0]) throw new Exception("Menu mapping failed");
            lines.Add("PASS: nine imported music loops, runtime lookup, menu and eight arena mappings");
            Directory.CreateDirectory("Evidence/ElevenLabs-Music-2026-12-01");
            File.WriteAllLines("Evidence/ElevenLabs-Music-2026-12-01/unity-validation.txt", lines);
            Debug.Log(lines[lines.Count - 1]);
        }
        finally
        {
            musicField.SetValue(null, previous);
            foreach (AudioClip clip in loaded) if (clip) UnityEngine.Object.DestroyImmediate(clip);
        }
    }

    public static void Run()
    {
        AssetDatabase.Refresh();
        var kinds = new List<string>(BrawlSfxSynth.Kinds);
        for (int character = 0; character < BrawlVoices.CharacterCount; character++)
            for (int line = 0; line < BrawlVoices.LineCount; line++)
                kinds.Add(BrawlVoices.Kind((VoiceLine)line, character));
        MethodInfo lookup = typeof(BrawlAudio).GetMethod("Clip", BindingFlags.NonPublic | BindingFlags.Static);
        var lines = new List<string>();
        foreach (string kind in kinds)
        {
            string path = "Assets/Resources/FunadosAudio/" + kind + ".wav";
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (!importer) throw new Exception("Missing audio: " + path);
            importer.forceToMono = true;
            var settings = importer.defaultSampleSettings;
            settings.preloadAudioData = true;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            AudioClip asset = Resources.Load<AudioClip>("FunadosAudio/" + kind);
            AudioClip played = (AudioClip)lookup.Invoke(null, new object[] { kind });
            if (!asset || !played || played == asset || played.name != kind || played.samples != asset.samples)
                throw new Exception("Runtime lookup did not use an owned copy: " + kind);
            var samples = new float[played.samples * played.channels];
            if (!played.GetData(samples, 0)) throw new Exception("Cannot read: " + kind);
            float peak = 0; double energy = 0;
            foreach (float s in samples)
            {
                if (float.IsNaN(s) || float.IsInfinity(s)) throw new Exception("Invalid sample: " + kind);
                peak = Mathf.Max(peak, Mathf.Abs(s)); energy += s * s;
            }
            if (peak < .2f || peak > .901f || energy <= 0) throw new Exception("Invalid level: " + kind);
            lines.Add(kind + " OK " + played.length.ToString("0.000") + "s");
        }
        foreach (string kind in new[] { "hit-light", "hit-heavy", "hit-spike" })
        {
            AudioClip basic = (AudioClip)lookup.Invoke(null, new object[] { kind });
            int previous = basic.samples;
            for (int step = 1; step < BrawlAudio.ComboSteps; step++)
            {
                AudioClip pitched = (AudioClip)lookup.Invoke(null, new object[] { kind + "#" + step });
                int expected = Mathf.FloorToInt(basic.samples / BrawlAudio.ComboPitch(step));
                if (pitched.samples != expected || pitched.samples >= previous)
                    throw new Exception("Combo pitch failed: " + kind + "#" + step);
                previous = pitched.samples;
            }
        }
        lines.Add("PASS: 22 imported clips and 15 pitched combo variants");
        Directory.CreateDirectory("Evidence/ElevenLabs-2026-12-01");
        File.WriteAllLines("Evidence/ElevenLabs-2026-12-01/unity-validation.txt", lines);
        Debug.Log(lines[lines.Count - 1]);
    }
}
