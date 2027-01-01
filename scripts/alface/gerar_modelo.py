#!/usr/bin/env python3
"""Gera o modelo da alface cortada: a malha (Lettuce_Chopped.asset) e a textura dela.

O Undercooked tem o desenho da alface, mas nunca teve o modelo 3D. Este foi feito do zero, com o
mesmo jeito do tomate e da cebola cortados: a cabeça inteira em fatias separadas, poucos
polígonos, umas 0,75 unidades de lado. As cores são as do ícone IconLettuce.

Uso, na raiz do repositório (precisa de numpy e Pillow):  python3 scripts/alface/gerar_modelo.py

Para trocar por um modelo melhor: importe o arquivo no Unity e arraste a malha e o material para
Assets/Resources/IngredientData_Lettuce.asset. O resto do jogo não muda.
"""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image

MESH = Path("Assets/Art/Lettuce/Lettuce_Chopped.asset")
TEXTURE = Path("Assets/Art/Lettuce/LettuceTexture.png")

# Folha, folha escura, talo claro, miolo.
PALETTE = [(106, 177, 29), (74, 138, 20), (168, 222, 92), (214, 245, 150)]
LEAF, DARK, STEM, CORE = range(4)

SIDES = 24
FRILLS = 6  # ondas da folha em volta da fatia
# Posição no eixo X, espessura, raio, inclinação em graus.
SLICES = [
    (-0.320, 0.055, 0.235, 14),
    (-0.185, 0.075, 0.340, 7),
    (-0.020, 0.080, 0.375, -3),
    (0.150, 0.075, 0.345, 5),
    (0.305, 0.055, 0.240, -10),
]


def build():
    """Triângulos (n, 3, 3) e a cor de cada um."""
    rng = random.Random(4)
    triangles, colors = [], []

    def quad(a, b, c, d, color):
        triangles.extend([(a, b, c), (a, c, d)])
        colors.extend([color, color])

    for x, thickness, radius, tilt in SLICES:
        phase = rng.uniform(0, math.tau)

        def ring(scale, depth, ruffle, wave):
            """Um anel da fatia: "ruffle" ondula o raio e "wave" ondula a folha para os lados."""
            points = []
            for i in range(SIDES):
                angle = math.tau * i / SIDES
                frill = math.sin(FRILLS * angle + phase)
                r = radius * scale * (1 + ruffle * frill + 0.04 * math.sin(3 * angle + 2 * phase))
                px = depth + wave * math.cos(FRILLS * angle + phase)
                py, pz = r * math.cos(angle), r * math.sin(angle)
                t = math.radians(tilt)
                points.append((x + px * math.cos(t) - py * math.sin(t),
                               0.385 + px * math.sin(t) + py * math.cos(t), pz))
            return points

        half = thickness / 2
        left = ring(1.0, -half, 0.07, 0.03)
        right = ring(1.0, half, 0.07, 0.03)
        for i in range(SIDES):
            j = (i + 1) % SIDES
            quad(left[j], right[j], right[i], left[i], LEAF if i // 2 % 2 else DARK)

        for outer, side in ((left, -1), (right, 1)):
            middle = ring(0.72, side * half * 0.55, -0.05, 0.0)
            inner = ring(0.36, side * half * 0.95, 0.16, 0.0)
            center = tuple(np.mean(inner, axis=0))
            for i in range(SIDES):
                j = (i + 1) % SIDES
                order = (lambda a, b, c, d: (a, b, c, d)) if side > 0 else (lambda a, b, c, d: (d, c, b, a))
                quad(*order(outer[i], outer[j], middle[j], middle[i]), LEAF)
                quad(*order(middle[i], middle[j], inner[j], inner[i]), STEM)
                triangle = (inner[i], inner[j], center)
                triangles.append(triangle if side > 0 else triangle[::-1])
                colors.append(CORE)
    return np.array(triangles, dtype=np.float32), np.array(colors)


def write_texture():
    """Uma faixa por cor, larga o bastante para o filtro não misturar as vizinhas."""
    image = Image.new("RGB", (64, 64))
    for i, color in enumerate(PALETTE):
        image.paste(color, (16 * i, 0, 16 * (i + 1), 64))
    image.save(TEXTURE)


def write_mesh(triangles, colors):
    """Malha no formato de texto do Unity: posição, normal e UV de cada canto, sem compartilhar
    vértices, para cada face ficar com a sua própria luz."""
    normals = np.cross(triangles[:, 1] - triangles[:, 0], triangles[:, 2] - triangles[:, 0])
    normals /= np.linalg.norm(normals, axis=1, keepdims=True)
    count = len(triangles) * 3
    vertices = np.zeros((count, 8), dtype="<f4")
    vertices[:, 0:3] = triangles.reshape(-1, 3)
    vertices[:, 3:6] = np.repeat(normals, 3, axis=0)
    vertices[:, 6] = np.repeat((colors + 0.5) / len(PALETTE), 3)
    vertices[:, 7] = 0.5
    data = vertices.tobytes()
    low, high = vertices[:, :3].min(0), vertices[:, :3].max(0)
    center, extent = (low + high) / 2, (high - low) / 2

    def vector(v):
        return "{x: %.6g, y: %.6g, z: %.6g}" % tuple(v)

    channels = "".join(
        "    - stream: 0\n      offset: %d\n      format: 0\n      dimension: %d\n" % c
        for c in [(0, 3), (12, 3), (0, 0), (0, 0), (24, 2)] + [(0, 0)] * 9)
    MESH.write_text(f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!43 &4300000
Mesh:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: Lettuce_Chopped
  serializedVersion: 11
  m_SubMeshes:
  - serializedVersion: 2
    firstByte: 0
    indexCount: {count}
    topology: 0
    baseVertex: 0
    firstVertex: 0
    vertexCount: {count}
    localAABB:
      m_Center: {vector(center)}
      m_Extent: {vector(extent)}
  m_Shapes:
    vertices: []
    shapes: []
    channels: []
    fullWeights: []
  m_BindPose: []
  m_BoneNameHashes: 
  m_RootBoneNameHash: 0
  m_BonesAABB: []
  m_VariableBoneCountWeights:
    m_Data: 
  m_MeshCompression: 0
  m_IsReadable: 1
  m_KeepVertices: 1
  m_KeepIndices: 1
  m_IndexFormat: 0
  m_IndexBuffer: {np.arange(count, dtype="<u2").tobytes().hex()}
  m_VertexData:
    serializedVersion: 3
    m_VertexCount: {count}
    m_Channels:
{channels}    m_DataSize: {len(data)}
    _typelessdata: {data.hex()}
  m_CompressedMesh:
    m_Vertices:
      m_NumItems: 0
      m_Range: 0
      m_Start: 0
      m_Data: 
      m_BitSize: 0
    m_UV:
      m_NumItems: 0
      m_Range: 0
      m_Start: 0
      m_Data: 
      m_BitSize: 0
    m_Normals:
      m_NumItems: 0
      m_Range: 0
      m_Start: 0
      m_Data: 
      m_BitSize: 0
    m_Tangents:
      m_NumItems: 0
      m_Range: 0
      m_Start: 0
      m_Data: 
      m_BitSize: 0
    m_Weights:
      m_NumItems: 0
      m_Data: 
      m_BitSize: 0
    m_NormalSigns:
      m_NumItems: 0
      m_Data: 
      m_BitSize: 0
    m_TangentSigns:
      m_NumItems: 0
      m_Data: 
      m_BitSize: 0
    m_FloatColors:
      m_NumItems: 0
      m_Range: 0
      m_Start: 0
      m_Data: 
      m_BitSize: 0
    m_BoneIndices:
      m_NumItems: 0
      m_Data: 
      m_BitSize: 0
    m_Triangles:
      m_NumItems: 0
      m_Data: 
      m_BitSize: 0
    m_UVInfo: 0
  m_LocalAABB:
    m_Center: {vector(center)}
    m_Extent: {vector(extent)}
  m_MeshUsageFlags: 0
  m_CookingOptions: 30
  m_BakedConvexCollisionMesh: 
  m_BakedTriangleCollisionMesh: 
  m_MeshMetrics[0]: 1
  m_MeshMetrics[1]: 1
  m_MeshOptimizationFlags: 1
  m_StreamData:
    serializedVersion: 2
    offset: 0
    size: 0
    path: 
""", encoding="utf-8")


if __name__ == "__main__":
    MESH.parent.mkdir(parents=True, exist_ok=True)
    model, model_colors = build()
    write_texture()
    write_mesh(model, model_colors)
    print(len(model), "triângulos")
