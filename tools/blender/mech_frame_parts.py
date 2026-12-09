"""
機体本体（頭部・胴体・腕・脚）のパーツを、共通リグ rig_mech にスキニングしたメッシュとして作るスクリプト（#68、#272）

パーツは箱の組み合わせ（プロトタイプ用）。箱ごとに 1 本のボーンへウェイト 100% で割り当てる。
メッシュはアーマチュアの子にせず、Armature モディファイアだけで rig_mech を参照する
（子にすると rig_mech の FBX にパーツのメッシュが入ってしまうため）。
座標は Blender の単位（m）、Z 上、機体の正面は -Y、機体の左は +X。機体の全高は 8 m（頭頂 約 8.05 m）。

関節の位置は下の「関節の位置」の定数にまとめ、ボーン（apply_rig_joints）と箱の座標の両方をそこから決める。
寸法の目安は仕様書 docs/spec/アートディレクション.md の「シルエット」。
light / heavy も同じ関節を共有し、装甲の太さと大きさで差をつける（肩アーマーとすねの差を最も大きくする）。

使い方（Blender MCP の execute_blender_code など。rig_mech があるシーンで実行する）:
  import sys, importlib
  sys.path.insert(0, r"<リポジトリ>/tools/blender")
  import mech_frame_parts as mp
  importlib.reload(mp)
  mp.apply_rig_joints()          # rig_mech のボーンを関節の位置に合わせる（休止姿勢）
  mp.build_all()                 # PARTS のパーツをすべて作り直す
  mp.build_part("head_standard") # 1 つだけ作り直す
"""

import bpy

RIG_NAME = "rig_mech"

MATERIAL_COLORS = {
    "Mat_Main":     ((0.42, 0.45, 0.48, 1.0), None),
    "Mat_Sub":   ((0.12, 0.13, 0.15, 1.0), None),
    "Mat_Light":    ((0.10, 0.80, 1.00, 1.0), 3.0),
    "Mat_Thruster": ((1.00, 0.45, 0.10, 1.0), 3.0),
}

# ── 関節の位置（休止姿勢、左側 = +X） ──────────────────────
# 胴体（中心線上の高さ）。待機姿勢（idle）では腰が約 0.18 m 下がるので、休止姿勢はその分だけ高くしてある
HIPS_Z = 4.1        # 腰（股関節と同じ高さ。待機姿勢で約 3.9 m）
SPINE_Z = 4.7
CHEST_Z = 5.5
NECK_Z = 6.7
HEAD_Z = 7.1
HEAD_END_Z = 7.9
TOP_Z = 8.2         # 頭頂（休止姿勢。待機姿勢で約 8.05 m）

# 腕: 肩のボーンが胴体の中から腕の軸まで横に伸び、腕は軸の上を真下へ伸びる
# 待機姿勢では腕が外へ 15 度開くので、腕の軸は肩アーマーの中心より内側に置く
SHOULDER_IN_X = 0.9  # 肩のボーンの付け根
ARM_X = 2.65         # 腕の軸（肩関節）
ARMOR_IN_X = 1.85    # 肩アーマーの内側の端（胴体の外）
SHOULDER_Z = 6.4
ELBOW_Z = 5.1
WRIST_Z = 3.95
HAND_END_Z = 3.45

# 脚: 股関節から足首まで、少し外へ開いて伸びる（待機姿勢で足の間隔が約 ±1.85 m になる）
HIP_X = 1.2
KNEE_X = 1.35
ANKLE_X = 1.5
KNEE_Z = 2.2
ANKLE_Z = 0.5
TOE_Y = -0.8         # 足のボーンの先（前方）
TOE_Z = 0.1


def bone_layout():
    """各ボーンの休止姿勢の (head, tail)。右（_R）は左の X を反転する"""
    left = {
        "Root": ((0, 0, 0), (0, 0, 0.6)),
        "Hips": ((0, 0, HIPS_Z), (0, 0, SPINE_Z)),
        "Spine": ((0, 0, SPINE_Z), (0, 0, CHEST_Z)),
        "Chest": ((0, 0, CHEST_Z), (0, 0, NECK_Z)),
        "Neck": ((0, 0, NECK_Z), (0, 0, HEAD_Z)),
        "Head": ((0, 0, HEAD_Z), (0, 0, HEAD_END_Z)),
        "Shoulder_L": ((SHOULDER_IN_X, 0, SHOULDER_Z), (ARM_X, 0, SHOULDER_Z)),
        "UpperArm_L": ((ARM_X, 0, SHOULDER_Z), (ARM_X, 0, ELBOW_Z)),
        "LowerArm_L": ((ARM_X, 0, ELBOW_Z), (ARM_X, 0, WRIST_Z)),
        "Hand_L": ((ARM_X, 0, WRIST_Z), (ARM_X, 0, HAND_END_Z)),
        "UpperLeg_L": ((HIP_X, 0, HIPS_Z), (KNEE_X, 0, KNEE_Z)),
        "LowerLeg_L": ((KNEE_X, 0, KNEE_Z), (ANKLE_X, 0, ANKLE_Z)),
        "Foot_L": ((ANKLE_X, 0, ANKLE_Z), (ANKLE_X, TOE_Y, TOE_Z)),
    }
    layout = dict(left)
    for name, (h, t) in left.items():
        if name.endswith("_L"):
            layout[name[:-2] + "_R"] = ((-h[0], h[1], h[2]), (-t[0], t[1], t[2]))
    return layout


def apply_rig_joints(rig_name=RIG_NAME):
    """rig_mech の休止姿勢のボーンを bone_layout() に合わせる（ロールは保つ）。動かした本数を返す"""
    rig = bpy.data.objects.get(rig_name)
    if rig is None or rig.type != "ARMATURE":
        raise ValueError(f"アーマチュア {rig_name} がありません")
    view_layer = bpy.context.view_layer
    prev_active = view_layer.objects.active
    view_layer.objects.active = rig
    moved = 0
    with bpy.context.temp_override(active_object=rig, object=rig):
        bpy.ops.object.mode_set(mode="EDIT")
        try:
            edit_bones = rig.data.edit_bones
            for name, (head, tail) in bone_layout().items():
                b = edit_bones.get(name)
                if b is None:
                    continue
                roll = b.roll
                b.head = head
                b.tail = tail
                b.roll = roll
                moved += 1
        finally:
            bpy.ops.object.mode_set(mode="OBJECT")
    view_layer.objects.active = prev_active
    return moved


# ── 箱 ─────────────────────────────────────────

def box(center, size, bone, mat="Mat_Main", top=(1.0, 1.0)):
    """箱 1 つ。top は上面（+Z 側）の X・Y の縮尺（台形にしてデザインに差をつける）"""
    return dict(center=center, size=size, bone=bone, mat=mat, top=top)


def mirror(boxes):
    """左（+X）の箱を右（-X）に反転し、ボーン名の _L を _R にする"""
    result = []
    for b in boxes:
        cx, cy, cz = b["center"]
        result.append(dict(b, center=(-cx, cy, cz), bone=b["bone"].replace("_L", "_R")))
    return result


def _mid(a, b):
    return (a + b) * 0.5


# 部位の中心（箱の位置の基準）
UPPER_ARM_Z = _mid(SHOULDER_Z, ELBOW_Z)
LOWER_ARM_Z = _mid(ELBOW_Z, WRIST_Z)
HAND_Z = _mid(WRIST_Z, HAND_END_Z)
THIGH_X, THIGH_Z = _mid(HIP_X, KNEE_X), _mid(HIPS_Z, KNEE_Z)
SHIN_X = _mid(KNEE_X, ANKLE_X)


def _shoulder_armor(width, depth, height, lift, bone="Shoulder_L", top=(0.85, 0.9)):
    """肩アーマー。内側の端を胴体の外（ARMOR_IN_X）にそろえ、外へ広げる。lift は肩関節からの中心の高さ"""
    return box((ARMOR_IN_X + width * 0.5, 0, SHOULDER_Z + lift), (width, depth, height), bone, top=top)


def _shin_armor(width, depth, height, bottom, top=(1.0, 1.0)):
    """すねの装甲。下端の高さ bottom から height だけ上へ伸ばす"""
    return box((SHIN_X, 0, bottom + height * 0.5), (width, depth, height), "LowerLeg_L", top=top)


def _foot(width, length, height, y=-0.3, bone="Foot_L", mat="Mat_Main", top=(0.85, 0.9)):
    return box((ANKLE_X, y, height * 0.5), (width, length, height), bone, mat, top=top)


# ── パーツの定義（standard） ──────────────────────────

def _head_standard():
    # 幅 1.35 m・高さ 1.2 m。頭頂を TOP_Z にそろえる
    h = 1.2
    cz = TOP_Z - h * 0.5
    return [
        box((0, 0, cz), (1.35, 1.1, h), "Head", top=(0.85, 0.9)),
        box((0, -0.56, cz + 0.05), (0.95, 0.04, 0.2), "Head", "Mat_Light"),
        box((0.72, 0.1, cz), (0.1, 0.6, 0.5), "Head", "Mat_Sub", top=(1.0, 0.6)),
        box((-0.72, 0.1, cz), (0.1, 0.6, 0.5), "Head", "Mat_Sub", top=(1.0, 0.6)),
    ]


def _body_standard():
    # 胸の上面の幅 3.5 m。腰は股関節（±HIP_X）を覆う幅
    return [
        box((0, 0, NECK_Z + 0.15), (0.6, 0.6, 0.4), "Neck", "Mat_Sub"),
        box((0, 0, CHEST_Z + 0.6), (3.2, 1.8, 1.4), "Chest", top=(1.09, 1.0)),
        box((0, -0.91, CHEST_Z + 0.45), (1.2, 0.04, 0.5), "Chest", "Mat_Sub"),
        box((0, 0, SPINE_Z + 0.4), (1.6, 1.2, 0.8), "Spine", "Mat_Sub"),
        box((0, 0, HIPS_Z + 0.25), (2.6, 1.4, 0.8), "Hips", top=(1.05, 1.0)),
    ]


def _arm_left_standard():
    # 肩アーマー 1.7 × 2.2 m（外側の端 約 3.55 m）。上腕は細く、前腕は太い
    return [
        box((_mid(1.6, ARM_X), 0, SHOULDER_Z), (ARM_X - 1.6, 0.6, 0.6), "Shoulder_L", "Mat_Sub"),
        _shoulder_armor(1.7, 1.9, 2.2, 0.1),
        box((ARM_X, 0, UPPER_ARM_Z), (0.55, 0.55, 1.3), "UpperArm_L", "Mat_Sub"),
        box((ARM_X, 0, LOWER_ARM_Z + 0.03), (0.8, 0.85, 1.3), "LowerArm_L", top=(1.1, 1.1)),
        box((ARM_X, 0, HAND_Z), (0.55, 0.5, 0.5), "Hand_L", "Mat_Sub"),
    ]


def _leg_left_standard():
    # 太もも 幅 1.1 m、すねの装甲 2.1 × 2.7 m、足 幅 1.6 m
    return [
        box((THIGH_X, 0, THIGH_Z), (1.1, 1.1, 1.8), "UpperLeg_L", "Mat_Sub"),
        box((KNEE_X, -1.0, KNEE_Z + 0.4), (1.0, 0.3, 0.7), "LowerLeg_L"),
        _shin_armor(2.1, 1.9, 2.7, 0.45),
        _foot(1.6, 2.4, 0.35),
    ]


# light: 細身・軽装。heavy: 太く装甲が厚い。どちらも関節の位置（ボーン）は standard と同じ

def _head_light():
    # 細く縦長の頭部に、正面の単眼センサーと左右に開いたアンテナ
    h = 1.15
    cz = TOP_Z - 0.15 - h * 0.5
    return [
        box((0, 0, cz), (0.95, 1.0, h), "Head", top=(0.7, 0.8)),
        box((0, -0.5, cz + 0.05), (0.3, 0.06, 0.3), "Head", "Mat_Light"),
        box((0.32, 0.05, TOP_Z - 0.35), (0.06, 0.06, 0.7), "Head", "Mat_Sub", top=(0.5, 0.5)),
        box((-0.32, 0.05, TOP_Z - 0.35), (0.06, 0.06, 0.7), "Head", "Mat_Sub", top=(0.5, 0.5)),
    ]


def _head_heavy():
    # 幅広で平たい頭部に、横長のバイザーと頬の装甲
    h = 1.0
    cz = TOP_Z - 0.1 - h * 0.5
    return [
        box((0, 0, cz), (1.6, 1.3, h), "Head", top=(0.8, 0.85)),
        box((0, -0.66, cz + 0.05), (1.3, 0.04, 0.15), "Head", "Mat_Light"),
        box((0.88, -0.15, cz - 0.15), (0.25, 0.9, 0.6), "Head", "Mat_Sub"),
        box((-0.88, -0.15, cz - 0.15), (0.25, 0.9, 0.6), "Head", "Mat_Sub"),
    ]


def _body_light():
    return [
        box((0, 0, NECK_Z + 0.15), (0.5, 0.5, 0.4), "Neck", "Mat_Sub"),
        box((0, 0, CHEST_Z + 0.65), (2.6, 1.5, 1.2), "Chest", top=(1.15, 1.05)),
        box((0, -0.77, CHEST_Z + 0.85), (1.6, 0.06, 0.2), "Chest", "Mat_Sub"),
        box((0, 0, SPINE_Z + 0.4), (1.1, 0.9, 0.8), "Spine", "Mat_Sub"),
        box((0, 0, HIPS_Z + 0.3), (2.3, 1.2, 0.6), "Hips", top=(1.1, 1.0)),
    ]


def _body_heavy():
    return [
        box((0, 0, NECK_Z + 0.15), (0.8, 0.8, 0.4), "Neck", "Mat_Sub"),
        box((0, 0, CHEST_Z + 0.55), (3.7, 2.2, 1.5), "Chest", top=(0.95, 0.9)),
        box((0, -1.15, CHEST_Z + 0.5), (2.2, 0.1, 0.9), "Chest", top=(1.1, 1.0)),
        box((0, 1.3, CHEST_Z + 0.6), (2.0, 0.5, 1.1), "Chest", "Mat_Sub"),
        box((0, 0, SPINE_Z + 0.4), (2.0, 1.5, 0.8), "Spine", "Mat_Sub"),
        box((0, 0, HIPS_Z + 0.2), (2.9, 1.7, 0.9), "Hips", top=(1.1, 1.0)),
    ]


def _arm_left_light():
    # 小さな肩アーマー。上腕・前腕とも細い
    return [
        box((_mid(1.3, ARM_X), 0, SHOULDER_Z), (ARM_X - 1.3, 0.45, 0.45), "Shoulder_L", "Mat_Sub"),
        _shoulder_armor(1.2, 1.2, 1.2, 0.15, top=(0.8, 0.9)),
        box((ARM_X, 0, UPPER_ARM_Z), (0.4, 0.4, 1.3), "UpperArm_L", "Mat_Sub"),
        box((ARM_X, 0, LOWER_ARM_Z + 0.03), (0.55, 0.6, 1.3), "LowerArm_L", top=(1.2, 1.2)),
        box((ARM_X, 0, HAND_Z), (0.45, 0.4, 0.45), "Hand_L", "Mat_Sub"),
    ]


def _arm_left_heavy():
    # 大きく張り出した肩アーマーと太い前腕
    return [
        box((_mid(1.8, ARM_X), 0, SHOULDER_Z), (ARM_X - 1.8, 0.8, 0.8), "Shoulder_L", "Mat_Sub"),
        _shoulder_armor(2.2, 2.4, 2.6, 0.2, top=(0.75, 0.85)),
        box((ARM_X, 0, UPPER_ARM_Z), (0.7, 0.7, 1.3), "UpperArm_L", "Mat_Sub"),
        box((ARM_X, 0, LOWER_ARM_Z + 0.03), (1.1, 1.15, 1.35), "LowerArm_L", top=(1.15, 1.1)),
        box((ARM_X, 0, HAND_Z), (0.65, 0.6, 0.55), "Hand_L", "Mat_Sub"),
    ]


def _leg_left_light():
    return [
        box((THIGH_X, 0, THIGH_Z), (0.8, 0.8, 1.8), "UpperLeg_L", "Mat_Sub"),
        box((KNEE_X, -0.75, KNEE_Z + 0.3), (0.7, 0.25, 0.5), "LowerLeg_L"),
        _shin_armor(1.4, 1.3, 2.3, 0.45, top=(1.2, 1.1)),
        _foot(1.2, 2.0, 0.3, y=-0.25),
    ]


def _leg_left_heavy():
    # 太いすねと足首の装甲、大きな足
    return [
        box((THIGH_X, 0, THIGH_Z), (1.35, 1.35, 1.8), "UpperLeg_L", "Mat_Sub"),
        box((KNEE_X, -1.2, KNEE_Z + 0.4), (1.3, 0.35, 0.8), "LowerLeg_L"),
        _shin_armor(2.6, 2.3, 2.9, 0.55, top=(0.85, 0.9)),
        box((ANKLE_X, 0, 0.55), (1.8, 1.8, 0.35), "Foot_L", "Mat_Sub"),
        _foot(1.9, 2.8, 0.4, y=-0.35),
    ]


PARTS = {
    "head_standard": _head_standard,
    "head_light": _head_light,
    "head_heavy": _head_heavy,
    "body_standard": _body_standard,
    "body_light": _body_light,
    "body_heavy": _body_heavy,
}
for _variant, _arm, _leg in (("standard", _arm_left_standard, _leg_left_standard),
                             ("light", _arm_left_light, _leg_left_light),
                             ("heavy", _arm_left_heavy, _leg_left_heavy)):
    PARTS[f"arm_left_{_variant}"] = _arm
    PARTS[f"arm_right_{_variant}"] = (lambda f: lambda: mirror(f()))(_arm)
    PARTS[f"leg_left_{_variant}"] = _leg
    PARTS[f"leg_right_{_variant}"] = (lambda f: lambda: mirror(f()))(_leg)


# ── 作成 ───────────────────────────────────────

def get_material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    color, emission = MATERIAL_COLORS[name]
    mat.diffuse_color = color
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf is not None:
        bsdf.inputs["Base Color"].default_value = color
        if emission is not None:
            bsdf.inputs["Emission Color"].default_value = color
            bsdf.inputs["Emission Strength"].default_value = emission
    return mat


def _box_geometry(b, offset):
    cx, cy, cz = b["center"]
    sx, sy, sz = (s * 0.5 for s in b["size"])
    tx, ty = b["top"]
    verts = []
    for z, kx, ky in ((cz - sz, 1.0, 1.0), (cz + sz, tx, ty)):
        for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            verts.append((cx + x * sx * kx, cy + y * sy * ky, z))
    o = offset
    faces = [
        (o + 0, o + 3, o + 2, o + 1),  # 下
        (o + 4, o + 5, o + 6, o + 7),  # 上
        (o + 0, o + 1, o + 5, o + 4),
        (o + 1, o + 2, o + 6, o + 5),
        (o + 2, o + 3, o + 7, o + 6),
        (o + 3, o + 0, o + 4, o + 7),
    ]
    return verts, faces


def build_part(name, rig_name=RIG_NAME):
    """PARTS[name] のメッシュを作る（同じ名前のオブジェクトがあれば作り直す）"""
    rig = bpy.data.objects.get(rig_name)
    if rig is None or rig.type != "ARMATURE":
        raise ValueError(f"アーマチュア {rig_name} がありません")

    boxes = PARTS[name]()

    old = bpy.data.objects.get(name)
    if old is not None:
        old_mesh = old.data
        bpy.data.objects.remove(old, do_unlink=True)
        if old_mesh is not None and old_mesh.users == 0:
            bpy.data.meshes.remove(old_mesh)

    verts, faces, face_mats, groups = [], [], [], []
    mat_names = []
    for b in boxes:
        v, f = _box_geometry(b, len(verts))
        groups.append((b["bone"], list(range(len(verts), len(verts) + len(v)))))
        verts += v
        faces += f
        if b["mat"] not in mat_names:
            mat_names.append(b["mat"])
        face_mats += [mat_names.index(b["mat"])] * len(f)

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    for m in mat_names:
        mesh.materials.append(get_material(m))
    for poly, mi in zip(mesh.polygons, face_mats):
        poly.material_index = mi
    mesh.update()

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    for bone, indices in groups:
        vg = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
        vg.add(indices, 1.0, 'REPLACE')
    mod = obj.modifiers.new("Armature", 'ARMATURE')
    mod.object = rig
    return obj


def build_all(rig_name=RIG_NAME):
    return [build_part(n, rig_name).name for n in PARTS]
