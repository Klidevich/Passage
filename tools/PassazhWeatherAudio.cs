using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class PassazhWeatherAudio
{
    const string Prefix = "Passazh ";

    // RoomPrecipitationCalculator interpolates floor to ceiling by listener height.
    // Retail examples include Factory's underground rooms (~.20) and Customs'
    // first-floor halls (.24-.49) and thin-roofed garages (.70-.85).
    static Vector2 Range(string name)
    {
        if (!name.StartsWith(Prefix, StringComparison.Ordinal) || name.Length <= Prefix.Length)
            throw new InvalidDataException("Unknown acoustic room " + name);
        switch (name[Prefix.Length])
        {
            case 'b': return new Vector2(.18f, .25f); // cellar and tunnels
            case '1': return new Vector2(.34f, .54f); // another storey above
            case '2': return new Vector2(.48f, .70f);
            case 'a': return new Vector2(.56f, .76f); // single-storey annexes
            case 'r': return new Vector2(.64f, .82f); // enclosed rooftop rooms
            default: throw new InvalidDataException("Unknown acoustic room " + name);
        }
    }

    // EFT overwrites AudioSource.volume during crossfades. Trim the map's
    // disposable import copies instead, preserving their GUIDs and importer
    // settings. Always derive them from the originals, even on a repeated build.
    internal static readonly string[] OutdoorBeds =
        { "Day", "Night", "WindOutdoor", "RainOutdoorLight", "RainOutdoorMedium", "RainOutdoorHeavy" };
    internal static void TrimOutdoor(string clip)
    {
        if (Array.IndexOf(OutdoorBeds, clip) < 0) throw new ArgumentOutOfRangeException(nameof(clip));
        string file = "Assets/Passage/Sound/" + clip + ".wav";
        string source = Path.GetFullPath(Path.Combine(Application.dataPath, "../../..", file));
        string target = Path.GetFullPath(Path.Combine(Application.dataPath, "..", file));
        if (!target.EndsWith(Path.Combine(".build", "Unity", file.Replace('/', Path.DirectorySeparatorChar)),
                             StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected a disposable Passazh build project");
        byte[] wav = File.ReadAllBytes(source);
        // The six authored loops are canonical little-endian 16-bit mono PCM.
        if (wav.Length < 46 || (wav.Length & 1) != 0 ||
            BitConverter.ToInt32(wav, 0) != 0x46464952 || BitConverter.ToInt32(wav, 8) != 0x45564157 ||
            BitConverter.ToInt32(wav, 12) != 0x20746d66 || BitConverter.ToInt32(wav, 16) != 16 ||
            BitConverter.ToInt16(wav, 20) != 1 || BitConverter.ToInt16(wav, 22) != 1 ||
            BitConverter.ToInt16(wav, 34) != 16 || BitConverter.ToInt32(wav, 36) != 0x61746164 ||
            BitConverter.ToInt32(wav, 40) != wav.Length - 44)
            throw new InvalidDataException("Unexpected Passazh WAV layout " + file);
        // Lower the complete outdoor bed by 6 dB relative to the previous
        // mix, retaining the existing 6 dB offset for high wind.
        double gainDb = clip == "WindOutdoor" ? -15.0 : -9.0;
        double gain = Math.Pow(10, gainDb / 20);
        for (int i = 44; i < wav.Length; i += 2)
        {
            int sample = (int)Math.Round(BitConverter.ToInt16(wav, i) * gain);
            wav[i] = unchecked((byte)sample);
            wav[i + 1] = unchecked((byte)(sample >> 8));
        }
        File.WriteAllBytes(target, wav);
        AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
    }

    public static void Apply(Scene scene)
    {
        int indoor = 0;
        foreach (var room in scene.GetRootGameObjects().SelectMany(
                     root => root.GetComponentsInChildren<SpatialAudioRoom>(true)))
        {
            if (room.Outdoor) continue;
            Vector2 range = Range(room.name);
            var data = room.AmbientData;
            data.UseVolumeRange = true;
            data.PrecipitationVolumeRange = range;
            data.PrecipitationVolume = (range.x + range.y) * .5f;
            EditorUtility.SetDirty(room);
            indoor++;
        }
        if (indoor == 0) throw new InvalidDataException("Missing Passazh indoor acoustic rooms");
        foreach (string clip in OutdoorBeds)
            TrimOutdoor(clip);
        Debug.Log($"PASSAZH WEATHER indoorRanges={indoor} outdoorClips=6 outdoorGainDb=-9 windOutdoorDb=-15");
    }
}
