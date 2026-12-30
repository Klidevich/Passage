using EFT;
using EFT.Weather;
using RenderStackStructure.PbrSkyStructure;
using RenderStackStructure.StaticSkyStructure;
using UnityEngine;
using UnityEngine.SceneManagement;

// The caster visibility data is directional. Factory Day supplies this
// direction natively. Only the older outdoor fallback needs a local profile.
internal sealed class PassageDynamicSky
{
    Sky_Rs owner;
    StaticSky factory;
    PbrSky sky;
    PbrSkyProfile original, local;
    float originalRotation, rotation;
    bool reported;

    internal static Sky_Rs ForScene(Scene scene)
    {
        if (!scene.isLoaded || !PassageTime.Here(scene.name) || !TODSkyProvider.IsAvailable)
            return null;
        var provider = TODSkyProvider.Instance?.TryCast<Sky_Rs>();
        return provider && provider.gameObject.scene == scene && provider.isActiveAndEnabled ? provider : null;
    }

    static Vector3 Direction(Cycle cycle, Planet planet, SunParameters sun, float heading)
    {
        var common = new CommonValues(cycle, planet);
        var values = new SunValues(ref common, sun, heading);
        return SkyUtils.OrbitalToLocal(values.Sun_theta, values.Sun_phi);
    }

    // Solve once using the live profile's date and native solar model. The
    // level's geographic offset changes, not the clock shown to the player.
    static bool TryFit(PbrSky pbr, out Planet planet, out float heading)
    {
        var profile = pbr.Profile;
        var source = profile.Planet;
        var date = pbr.VolumeValue.Baseline.Cycle;
        var cycle = new Cycle(PassageTime.Minutes / 60f, date.Month, date.Day, date.Year);
        planet = new Planet { _latitude = source.Latitude, _longitude = source.Longitude, _utc = source.Utc };
        heading = pbr.LevelRotation;
        var target = FixedSky100.Direction;
        var sun = profile.Sun;
        float lo = source.Longitude, hi = lo + 90f;
        for (int i = 0; i < 21; i++)
        {
            planet._longitude = (lo + hi) * .5f;
            if (Direction(cycle, planet, sun, heading).y > target.y) lo = planet.Longitude;
            else hi = planet.Longitude;
        }
        var dir = Direction(cycle, planet, sun, heading);
        heading -= Mathf.DeltaAngle(Quaternion.LookRotation(-dir).eulerAngles.y, FixedSky100.Rotation.eulerAngles.y);
        return (Direction(cycle, planet, sun, heading) - target).sqrMagnitude < 1e-8f;
    }

    internal Light Bind(Scene scene)
    {
        var provider = ForScene(scene);
        if (!provider || provider._sky == null) return null;
        var light = provider.LightObject;
        if (!light || light.gameObject.scene != scene || light.type != LightType.Directional) return null;
        var native = provider._sky.TryCast<StaticSky>();
        if (native != null)
        {
            if (native.Sun != light) return null;
            owner = provider;
            factory = native;
            PassageClimate.Log.LogInfo($"[Passage] native Factory Day light={light.name} sky={native.SkyDomeMaterial?.name} angle={light.transform.eulerAngles}");
            return light;
        }
        var pbr = provider._sky.TryCast<PbrSky>();
        if (pbr == null || !pbr.Profile || pbr.Sun != light) return null;
        if (!TryFit(pbr, out var planet, out var heading)) return null;

        original = pbr.Profile;
        originalRotation = pbr.LevelRotation;
        local = Object.Instantiate<PbrSkyProfile>(original);
        local._planet = planet;
        owner = provider;
        sky = pbr;
        rotation = heading;
        pbr._Profile_k__BackingField = local;
        pbr.LevelRotation = rotation;
        PassageClimate.Log.LogInfo($"[Passage] Dynamic Sky bound to {light.name} longitude={planet.Longitude:F4} rotation={heading:F4}");
        return light;
    }

    internal bool Factory => factory != null;
    internal bool Bound => Factory || sky != null;
    internal bool Aligned(Light light)
    {
        if (Factory)
            return owner && owner.isActiveAndEnabled && owner.LightObject == light &&
                owner._sky?.Pointer == factory.Pointer && factory.Sun == light;
        if (!owner || !owner.isActiveAndEnabled || !local || sky.Profile != local ||
            owner.LightObject != light || owner._sky?.Pointer != sky.Pointer) return false;
        // The native renderer must actually have consumed the new profile.
        if ((owner.SunDirection - FixedSky100.Direction).sqrMagnitude > 1e-7f) return false;
        if (!reported)
        {
            reported = true;
            PassageClimate.Log.LogInfo("[Passage] Dynamic Sky direction matches caster visibility");
        }
        return true;
    }

    internal void Release()
    {
        if (sky != null && local && sky.Profile == local)
        {
            sky._Profile_k__BackingField = original;
            if (sky.LevelRotation == rotation) sky.LevelRotation = originalRotation;
        }
        if (local) Object.Destroy(local);
        local = original = null;
        sky = null;
        factory = null;
        owner = null;
        reported = false;
    }
}
