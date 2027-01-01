"""Apply the Passage door-yard revision to the native Unity 6 scene at packaging."""
import hashlib
from pathlib import Path
import shutil
import struct
import zlib

import UnityPy

# The two meshes with the same name are distinct variants. Keep both and
# preserve the mesh bindings authored for the window and its collider.
PANES = {'ОК049|1:14|glass': (474, 108), 'ОК121|2:21|glass': (476, 108),
         'ОК053|1:17|glass': (463, 180)}
TILES = {(0, -2), (1, -2), (-2, 1)}
DATA = Path(__file__).resolve().parents[2] / 'Data' / 'yard160.bin'


def tile_key(data):
    signature, version, x, z = struct.unpack_from('<4i', data)
    if (signature, version) != (1145979222, 16):
        raise ValueError('Unexpected Unity 6 navigation format')
    return x, z


def read_tiles():
    data = zlib.decompress(DATA.read_bytes())
    tiles = {}
    while data:
        size, previous, stamp = struct.unpack_from('<I32s16s', data)
        body, data = data[52:52 + size], data[52 + size:]
        if len(body) != size:
            raise ValueError('Truncated tile')
        tiles[tile_key(body)] = previous, stamp, body
    if set(tiles) != TILES:
        raise ValueError('Unexpected L7 / bus stop tiles')
    return tiles


def package(source, destination):
    env = UnityPy.load(str(source))
    panes = {k: [] for k in PANES}
    for obj in env.objects:
        if obj.type.name == 'Mesh' and (key := obj.peek_name()) in panes:
            panes[key].append(obj)
    for name, pair in panes.items():
        broken, intact = PANES[name]
        if len(pair) != 2:
            raise ValueError('Unexpected pane pair ' + name)
        counts = sorted(o.read().m_VertexData.m_VertexCount for o in pair)
        if counts != [intact, broken]:
            raise ValueError('Expected both intact and broken glass for ' + name)

    # These three tiles were baked from the final stair, duct and van colliders.
    # Require the correct base before reusing them. Other tiles stay untouched.
    nav, = [o for o in env.objects if o.type.name == 'NavMeshData']
    tree = nav.read_typetree()
    tiles = read_tiles()
    changed = False
    for tile in tree['m_NavMeshTiles']:
        old = bytes(tile['m_MeshData'])
        key = tile_key(old)
        if key not in tiles:
            continue
        previous, stamp, body = tiles.pop(key)
        if old != body and hashlib.sha256(old).digest() != previous:
            raise ValueError('Rebake yard navigation for changed source ' + str(key))
        tile_hash = {f'bytes[{i}]': v for i, v in enumerate(stamp)}
        if old != body or tile['m_Hash'] != tile_hash:
            tile['m_MeshData'] = list(body)
            tile['m_Hash'] = tile_hash
            changed = True
    if tiles:
        raise ValueError('Missing source tile')
    if changed:
        nav.save_typetree(tree)
        destination.write_bytes(env.file.save(packer='lz4'))
    else:
        shutil.copyfile(source, destination)
