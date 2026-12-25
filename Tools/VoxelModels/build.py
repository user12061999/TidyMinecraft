"""Writes the voxel models as Unity meshes into Assets/_Game/Prefabs/Models.

    python Tools/VoxelModels/build.py [names]

Needs numpy and numba. Existing .meta files are kept, so prefabs and the ItemCatalog stay linked.
Models: items.py (things to collect), room.py (rooms and furniture), hud.py (chests, crates and shelf).
The level editor icons in Assets/_Game/Prefabs/Items are separate pictures.
"""
import re
import sys
from pathlib import Path

import numpy as np

import hud
import items
import room

FOLDER = Path(__file__).resolve().parents[2] / "Assets/_Game/Prefabs/Models"
MODELS = {**items.ALL, **room.ALL, **hud.ALL}


def number(x):
    text = np.format_float_positional(np.float32(x), unique=True, trim="-")
    return "0" if text == "-0" else text


def write(name, mesh, template):
    positions, normals, colors, triangles = mesh
    parts = positions.astype("<f4"), normals.astype("<f4"), np.clip(np.round(colors * 255), 0, 255).astype("u1")
    raw = np.concatenate([p.copy().view("u1").reshape(len(p), -1) for p in parts], 1)  # 12 + 12 + 4 bytes
    # Share identical vertices, in order of first use.
    _, first, shared = np.unique(raw, axis=0, return_index=True, return_inverse=True)
    order = np.argsort(first)
    rank = np.empty_like(order)
    rank[order] = np.arange(len(order))
    raw, triangles = raw[first[order]], rank[shared.reshape(-1)[triangles]]
    a, b, c = triangles.T
    triangles = triangles[(a != b) & (b != c) & (a != c)]
    assert len(raw) < 65536, f"{name} needs 32-bit indices"
    low, high = parts[0].min(0), parts[0].max(0)

    def vector(v):
        return "{x: %s, y: %s, z: %s}" % tuple(number(x) for x in v)
    text = template
    for pattern, value in (
            (r"m_Name: .*", f"m_Name: {name}"),
            (r"indexCount: \d+", f"indexCount: {triangles.size}"),
            (r"vertexCount: \d+", f"vertexCount: {len(raw)}"),
            (r"m_Center: \{[^}]*\}", f"m_Center: {vector((low + high) / 2)}"),
            (r"m_Extent: \{[^}]*\}", f"m_Extent: {vector((high - low) / 2)}"),
            (r"m_IndexBuffer: [0-9a-f]+", f"m_IndexBuffer: {triangles.astype('<u2').tobytes().hex()}"),
            (r"m_VertexCount: \d+", f"m_VertexCount: {len(raw)}"),
            (r"m_DataSize: \d+", f"m_DataSize: {raw.size}"),
            (r"_typelessdata: [0-9a-f]+", f"_typelessdata: {raw.tobytes().hex()}")):
        text, count = re.subn(pattern, value, text)
        assert count, f"The template has no {pattern}"
    (FOLDER / f"{name}.asset").write_text(text, encoding="utf8", newline="\r\n")
    print(f"{name:15} {len(raw):6} vertices {len(triangles):6} triangles")


if __name__ == "__main__":
    template = (FOLDER / "Apple.asset").read_text(encoding="utf8")
    for name in sys.argv[1:] or MODELS:
        write(name, MODELS[name](), template)
