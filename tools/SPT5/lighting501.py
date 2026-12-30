"""Check the serialized Unity 6 scene before packaging the Passage client."""
from collections import Counter

import UnityPy


def verify_lighting(path):
    seen = Counter()
    errors = Counter()
    with path.open('rb') as stream:
        if b'6000.5.7f1' not in stream.read(96):
            raise ValueError(f'Expected native Unity 6 scene: {path}')
    env = UnityPy.load(str(path))
    for obj in env.objects:
        kind = obj.type.name
        if kind == 'GameObject':
            raw = obj.get_raw_data()
            if b'SDK_RenderStack_' in raw or b'SDK_Weather' in raw:
                name = obj.read_typetree()['m_Name']
                if name == 'SDK_RenderStack_FactoryDay':
                    seen['profile'] += 1
                elif name.startswith(('SDK_RenderStack_', 'SDK_Weather')):
                    errors['other sky'] += 1
        elif kind == 'LightmapSettings':
            item = obj.read_typetree()
            seen['settings'] += 1
            if item['m_Lightmaps'] or item['m_LightProbes']['m_PathID']:
                errors['lightmaps or probes'] += 1
        elif kind == 'Light':
            item = obj.read_typetree()
            seen['lamps'] += 1
            if item['m_Lightmapping'] != 4 or item['m_BakingOutput']['isBaked']:
                errors['baked or mixed lamp'] += 1
            if item['m_Type'] == 1:
                errors['duplicate sun'] += 1
        elif kind in ('LightProbeGroup', 'LightProbes', 'LightingDataAsset'):
            errors[kind] += 1
        elif kind == 'ReflectionProbe':
            item = obj.read_typetree()
            if item['m_BakedTexture']['m_PathID'] or item['m_CustomBakedTexture']['m_PathID']:
                errors['baked reflection'] += 1
        elif kind.endswith('Renderer') and kind != 'CanvasRenderer':
            item = obj.read_typetree()
            if 'm_CastShadows' not in item:
                continue
            seen['casters'] += item['m_CastShadows'] != 0
            if any(0 <= item[key] < 65534 for key in ('m_LightmapIndex', 'm_LightmapIndexDynamic')):
                errors['renderer atlas index'] += 1
    if seen['settings'] != 1 or seen['profile'] != 1 or not seen['lamps'] or not seen['casters'] or errors:
        raise ValueError(f'Invalid Passage daylight export: {dict(seen)}, {dict(errors)}')
    return dict(seen)
