using System;
using System.Collections.Generic;
using System.Linq;
using Audio.AmbientSubsystem;
using EFT.Interactive;
using EFT.Weather;
using Il2CppInterop.Runtime;
using TarkovSDK.Editor;
using UnityEngine;
using Clips = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.AudioClip>;

// Owned by one PassageSound99. Resolve the player's installed clips at scene
// load, never during an interaction. No exported sounds or files on disk.
internal sealed class PassageAudio : IDisposable
{
    readonly Dictionary<string, AudioClip> clips = new(StringComparer.Ordinal);
    // FMOD can request data again after the loading screen and audio resets.
    // Keep the backing bundles alive until Passage unloads.
    readonly List<AssetBundle> owned = new();
    readonly List<Action> restore = new();
    int missing;

    public void Dispose()
    {
        foreach (var undo in restore) undo();
        restore.Clear();
        foreach (var bundle in owned) if (bundle) bundle.Unload(true);
        owned.Clear();
        clips.Clear();
    }

    internal AudioClip this[string key] => clips.GetValueOrDefault(key);

    void Load(GameFiles files, int level, params string[] names)
    {
        var wanted = new HashSet<string>(names, StringComparer.Ordinal);
        try {
            var file = files.Get($"sharedassets{level}.assets");
            // Path IDs change between EFT builds. Only accept named AudioClips.
            foreach (var item in file.Objects.Values) {
                if (item.ClassId != 83) continue;
                var name = file.Read(item.PathId, "m_Name")?.Str("m_Name");
                if (name == null || !wanted.Contains(name)) continue;
                AssetBundle bundle = null;
                try {
                    var sound = GameAudio.Read(files, file, item.PathId);
                    if (sound?.Bank == null || sound.Name != name) continue;
                    // Let Unity load the original FMOD bank, including Vorbis.
                    var bytes = GameAudio.Bundle(sound, "CAB-" + Guid.NewGuid().ToString("N"));
                    if (bytes == null || !(bundle = AssetBundle.LoadFromMemory(bytes))) continue;
                    var asset = bundle.LoadAsset(GameAudio.AssetPath(sound), Il2CppType.Of<AudioClip>());
                    var clip = asset?.TryCast<AudioClip>();
                    if (!clip || clip.samples <= 0 || clip.loadState != AudioDataLoadState.Loaded) continue;
                    clip.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                    clips.Add(name, clip);
                    owned.Add(bundle);
                    bundle = null;
                    wanted.Remove(name);
                } catch (Exception e) {
                    Debug.LogWarning($"Passage audio {name}: {e.Message}");
                } finally {
                    if (bundle) bundle.Unload(true);
                }
                if (wanted.Count == 0) break;
            }
        } catch (Exception e) {
            Debug.LogWarning($"Passage audio sharedassets{level}: {e.Message}");
        }
        missing += wanted.Count;
        if (wanted.Count > 0) Debug.LogWarning("Passage audio unavailable: " + string.Join(", ", wanted));
    }

    static string[] Three(string prefix) => new[] { prefix + "_01", prefix + "_02", prefix + "_03" };
    void LoadDoors(GameFiles game)
    {
        for (int i = 1; i <= 2; i++) {
            var metal = $"metal_door_{i}_";
            Load(game, i == 1 ? 2 : 8, Three(metal + "open").Concat(Three(metal + "close")).ToArray());
            Load(game, i == 1 ? 2 : 30, Three(metal + "ruchka_down").Concat(Three(metal + "ruchka_up")).ToArray());
        }
        Load(game, 2, "doow_wood_break_fail", "door_kick_break1", "door_grate_hit");
        Load(game, 30, "door_wood_modern_open", "door_wood_modern_close", "door_warehouse_wood_squeak",
            "door_warehouse_wood_open", "door_warehouse_wood_close");
        Load(game, 39, "door_wood_old_open", "door_wood_old_close", "door_wood_old_squeak");
        Load(game, 552, "big_metal_thick_door_open_01", "big_metal_thick_door_close_01",
            "big_metal_thick_door_squeak_01", "big_metal_thick_door_squeak_02", "big_metal_thick_door_hit_01");
    }

    internal AudioClip[] Get(params string[] keys) => keys.Select(k => this[k]).Where(c => c).ToArray();

    // These are the game's interaction slots, not additional AudioSources.
    // The WIO still decides timing, occlusion and who can hear each event.
    sealed class Set
    {
        readonly Clips open, shut, squeak, down, up;
        readonly AudioClip hit, breach;
        internal Set(PassageAudio bank, string prefix, string handle, string hinge = null)
        {
            bool gate = prefix == "big_metal_thick_door";
            bool metal = prefix.StartsWith("metal_door_", StringComparison.Ordinal);
            Clips List(params string[] names) => new(bank.Get(names));
            Clips Action(string verb) => metal ? List(Three(prefix + verb)) : List(prefix + verb + (gate ? "_01" : ""));
            open = Action("_open");
            shut = Action("_close");
            squeak = gate ? List(prefix + "_squeak_01", prefix + "_squeak_02")
                : metal ? List() : List((hinge ?? prefix) + "_squeak");
            down = List(Three(handle + "_ruchka_down"));
            up = List(Three(handle + "_ruchka_up"));
            hit = bank[gate ? prefix + "_hit_01" : metal ? "door_grate_hit" : "doow_wood_break_fail"];
            breach = gate || metal ? hit : bank["door_kick_break1"];
        }

        internal bool Bind(Door door)
        {
            if (open.Length == 0 || shut.Length == 0) return false;
            door.OpenSound = open;
            door.ShutSound = shut;
            door.SqueakSound = squeak;
            if (hit) door.HitClip = hit;
            if (breach) door.BreachSound = breach;
            var handle = door._handle;
            if (handle && down.Length > 0 && up.Length > 0) {
                handle.DownSound = down;
                handle.UpSound = up;
            }
            return true;
        }
    }

    string Doors(GameObject[] roots)
    {
        var modern = new Set(this, "door_wood_modern", "metal_door_2", "door_warehouse_wood");
        var old = new Set(this, "door_wood_old", "metal_door_1");
        var staff = new Set(this, "door_warehouse_wood", "metal_door_1");
        var steel = new Set(this, "metal_door_1", "metal_door_1");
        var enamel = new Set(this, "metal_door_2", "metal_door_2");
        var gate = new Set(this, "big_metal_thick_door", "metal_door_1");
        int found = 0, ready = 0;
        foreach (var go in roots)
        foreach (var door in go.GetComponentsInChildren<Door>(true)) {
            if (door.Id == null || !door.Id.StartsWith("passazh_", StringComparison.Ordinal)) continue;
            var parts = door.Id.Split('_');
            if (parts.Length < 3 || !int.TryParse(parts[2], out var id)) continue;
            // Keep both leaves of a pair on the same set. PZ service rooms
            // use wood, while the yard has steel doors and heavy gates.
            Set choice = parts[1] switch {
                "yard" when DoorFit160.IsGate(id) => gate,
                "yard" when DoorFinish161.PaintedEntry(id) => enamel,
                "yard" => steel,
                "service" => staff,
                "public" when DoorFinish161.DarkTimber(id) => old,
                "public" => modern,
                _ => null
            };
            if (choice == null) continue;
            found++;
            if (choice.Bind(door) || (parts[1] == "yard" ? steel : modern).Bind(door)) ready++;
        }
        return $"doors={ready}/{found}";
    }

    // Rewrite only Passage's serialized containers before the game's weather
    // player starts. The original controller keeps its crossfades and routing.
    string Atmosphere(GameFiles files, GameObject[] roots)
    {
        var system = roots.SelectMany(g => g.GetComponentsInChildren<AmbientAudioSystem>(true)).FirstOrDefault();
        var data = system ? system._ambientData : null;
        if (!data || !data.name.StartsWith("Passage-", StringComparison.Ordinal)) {
            Debug.LogWarning("Passage audio: no local weather profile");
            return "weather=absent";
        }
        Load(files, 397, "amb_autumn_late_city_day", "amb_autumn_late_city_night",
            "amb_summer_city_weak_wind", "amb_summer_city_mid_wind", "amb_summer_city_strong_wind");
        Load(files, 400, "amb_wind_indoor_loop");
        foreach (var clip in Resources.FindObjectsOfTypeAll<AudioClip>()) {
            if (clip && clip.name.StartsWith("amb_rain_", StringComparison.Ordinal))
                clips.TryAdd(clip.name, clip);
        }
        int days = 0, winds = 0, rains = 0;
        bool Pair(Audio.AmbientSubsystem.Data.EnvironmentSoundContainer pair, string inside, string outside)
        {
            if (pair == null || !this[inside] || !this[outside]) return false;
            var a = pair._indoorClip;
            var b = pair._outdoorClip;
            restore.Add(() => { pair._indoorClip = a; pair._outdoorClip = b; });
            pair._indoorClip = this[inside];
            pair._outdoorClip = this[outside];
            return true;
        }
        // PassageClimate forces autumn; the SDK scene uses the same beds
        // for every season slot, including the ones read before season init.
        var day = this["amb_autumn_late_city_day"];
        var night = this["amb_autumn_late_city_night"];
        foreach (var season in Enum.GetValues<ESeasonStatus>()) {
            var sky = data._dayTimeAmbientSeasonClips.GetValueOrDefault(season);
            if (sky != null && day && night) {
                var a = sky.DayAmbientClip;
                var b = sky.NightAmbientClip;
                restore.Add(() => { sky.DayAmbientClip = a; sky.NightAmbientClip = b; });
                sky.DayAmbientClip = day;
                sky.NightAmbientClip = night;
                days++;
            }
            var wind = data._windSoundStorage._seasonPrecipitations.GetValueOrDefault(season);
            foreach (var speed in Enum.GetValues<EWindSpeed>()) {
                string band = speed == EWindSpeed.Light ? "weak" : speed == EWindSpeed.Moderate ? "mid" : "strong";
                if (Pair(wind?.GetValueOrDefault(speed), "amb_wind_indoor_loop", $"amb_summer_city_{band}_wind")) winds++;
            }
            var rain = data._precipitationSoundStorageSo._storage._seasonPrecipitations.GetValueOrDefault(season);
            foreach (var level in new[] { ERainIntensity.Low, ERainIntensity.Med, ERainIntensity.High }) {
                var band = level == ERainIntensity.Low ? "weak" : level == ERainIntensity.Med ? "medium" : "strong";
                if (Pair(rain?.GetValueOrDefault(level), "amb_rain_indoor_" + band, "amb_rain_outdoor_" + band)) rains++;
            }
        }
        return $"day/night={days} wind={winds} rain={rains}";
    }

    internal string Install(GameObject root)
    {
        var time = Time.realtimeSinceStartup;
        var roots = root.scene.GetRootGameObjects().ToArray();
        string status = "";
        try {
            using var files = new GameFiles(Application.dataPath);
            LoadDoors(files);
            status = Doors(roots);
            Load(files, 15, "glass_break_big1", "glass_break_big2", "glass_break_big3");
            Load(files, 3, "amb_water_drips_fast");
            Load(files, 707, "amb_wind_from_glass_loop");
            Load(files, 404, "small_metal_creak_2", "small_metal_creak_5", "small_metal_creak_8");
            status += " " + Atmosphere(files, roots);
        } catch (Exception e) {
            Debug.LogWarning("Passage audio: " + e);
        }
        return $"Passage EFT audio {status} local={owned.Count} missing={missing} {Time.realtimeSinceStartup - time:F3}s";
    }
}
