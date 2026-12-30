"""Migrate only the verified Passage 0.8.3 scene. The original bundle stays untouched."""
from collections import Counter
import hashlib
import UnityPy

SCENE = "BepInEx/plugins/CustomMapLoader/bundles/maps/passazh_scenes.bundle"
ORIGINAL = "90b99aa4b0e0b60b57f1ed5b18f038ec00a0ad6a47c1efbbcdbe336ab14aaf65"
# CML supplies the current native weather system through its render stack.
# These obsolete components cannot bind on 48982. Keep the SDK weather root,
# atmosphere, sun, wind, TOD, rain and all other scene objects and assets.
LEGACY = {"PaneSource37": 50, "WinterEventVisual": 1, "SnowWetRenderer": 1,
          "EFT.Rendering.Clouds.CloudController": 1, "EFT.Weather.TodLightSetter": 1,
          "EFT.Weather.WeatherController": 1}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def open_bundle(data):
    env = UnityPy.load(data)
    bundle, = env.files.values()
    return env, bundle, bundle.files["BuildPlayer-passazh"], bundle.files["BuildPlayer-passazh.sharedAssets"]


def migrate(data):
    require(hashlib.sha256(data).hexdigest() == ORIGINAL, "Scene changed, review the export")
    env, bundle, scene, shared = open_bundle(data)
    names = {}
    for key, obj in shared.objects.items():
        if obj.type.name == "MonoScript":
            script = obj.read()
            if script.m_AssemblyName == "Assembly-CSharp":
                names[key] = (script.m_Namespace + "." if script.m_Namespace else "") + script.m_ClassName
    removed = Counter()
    touched = {}
    deleted = set()
    for key, obj in list(scene.objects.items()):
        if obj.type.name != "MonoBehaviour":
            continue
        head = obj.parse_monobehaviour_head()
        ref = head.m_Script
        if ref.m_FileID != 1 or names.get(ref.m_PathID) not in LEGACY:
            continue
        kind = names[ref.m_PathID]
        owner = head.m_GameObject.m_PathID
        go = scene.objects[owner]
        fields = touched.setdefault(owner, go.read_typetree())
        links = fields["m_Component"]
        before_count = len(links)
        links[:] = [pair for pair in links if pair["component"] != {"m_FileID": 0, "m_PathID": key}]
        require(0 < len(links) == before_count - 1, "Missing owner link")
        removed[kind] += 1
        deleted.add(key)
        del scene.objects[key]
    require(removed == LEGACY, f"Unexpected legacy components {removed}")
    for owner, fields in touched.items():
        scene.objects[owner].save_typetree(fields)
    # Only inbound reference from a surviving component to a retired behaviour.
    rain = scene.objects[97031]
    rain_data = rain.read_typetree()
    require(rain_data["_snowWetRenderer"] == {"m_FileID": 0, "m_PathID": 97033}, "Snow renderer changed")
    rain_data["_snowWetRenderer"]["m_PathID"] = 0
    rain.save_typetree(rain_data)
    # The audio group's serialised GUID itself must not change.
    require(names[13510] == "GuidComponent", "Unexpected audio GUID type")
    guid = shared.objects[13510]
    definition = guid.read_typetree()
    definition["m_AssemblyName"] = "PerfectCulling.Shared"
    guid.save_typetree(definition)
    packed = bundle.save(packer="lz4")
    # Verify the finished bundle, including geometry, resources, light and audio data.
    env2, result, after, assets = open_bundle(packed)
    for before, converted in ((scene, after), (shared, assets)):
        require(before.objects.keys() == converted.objects.keys(), "Object table changed")
        for key, prev in before.objects.items():
            current = converted.objects[key]
            expected = prev.data if prev.data is not None else prev.get_raw_data()
            require(prev.type == current.type and expected == current.get_raw_data(),
                    f"Corrupt object {key}")
    require(result.files["BuildPlayer-passazh.resource"].bytes == bundle.files["BuildPlayer-passazh.resource"].bytes,
            "Streamed data changed")
    for owner in touched:
        for link in after.objects[owner].read_typetree()["m_Component"]:
            ref = link["component"]
            require(ref["m_FileID"] or ref["m_PathID"] not in deleted, "Dangling component")
    require(after.objects[90473].read_typetree()["serializedGuid"] == scene.objects[90473].read_typetree()["serializedGuid"],
            "Spatial audio identity changed")
    require(assets.objects[13510].read().m_AssemblyName == "PerfectCulling.Shared", "Missing GUID remap")
    print("Scene migrated and verified", len(after.objects), len(assets.objects), hashlib.sha256(packed).hexdigest())
    return packed
