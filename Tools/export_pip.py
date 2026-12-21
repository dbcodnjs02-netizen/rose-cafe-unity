"""Pip(직접 모델링한 캐릭터)을 Unity용 FBX로 내보낸다. 원본 .blend는 읽기만 하고 저장하지 않는다.
  blender -b --factory-startup Pip_Walk.blend --python-exit-code 1 -P Tools/export_pip.py -- <저장소 경로>
- 모든 갈아입는 파츠(옷 4, 머리 4, 눈 4, 입 4)를 함께 넣고 Unity에서 켜고 끈다 (CharacterLook).
- 동작: 'Walk | In Place'(제자리 걷기, 28프레임)와 새로 만든 'Idle'(숨쉬기).
- 재질 이름과 색을 Pip.json에, 아틀라스를 Pip_Atlas.png로 같이 내보낸다. 다음에 Tools/pip_look.py로 Blender 화면 색을 굽는다.
"""
import bpy, json, os, sys, hashlib
repo = sys.argv[sys.argv.index('--') + 1]
out = os.path.join(repo, 'Assets/RoseCafe/Models/Characters')
src = bpy.data.filepath
digest = hashlib.sha256(open(src, 'rb').read()).hexdigest()

rig = bpy.data.objects['Duck | Walk Rig']
parts = [o for o in bpy.data.objects if o.type == 'MESH' and o.parent and o.parent.name.startswith('Pip |') and not o.name.startswith('Widget')]
# 드라이버로 숨긴 파츠를 모두 보이게
for o in parts:
    if o.animation_data:
        for d in list(o.animation_data.drivers):
            if d.data_path in ('hide_viewport', 'hide_render'): o.animation_data.drivers.remove(d)
    o.hide_viewport = o.hide_render = False
    o.hide_set(False)
rig.hide_viewport = rig.hide_render = False; rig.hide_set(False)
for c in bpy.data.collections: c.hide_viewport = c.hide_render = False
for l in bpy.context.view_layer.layer_collection.children: l.exclude = False; l.hide_viewport = False

# Idle: 휴식 자세에서 가슴과 머리가 아주 조금 오르내린다 (48프레임)
idle = bpy.data.actions.new('Idle')
rig.animation_data_create()
rig.animation_data.action = idle
bpy.context.view_layer.objects.active = rig
for f, lift in ((1, 0), (25, 1), (49, 0)):
    for name, amount in (('Chest', .018), ('Head', .012)):
        pb = rig.pose.bones[name]
        pb.rotation_mode = 'XYZ'
        pb.rotation_euler = (amount * lift, 0, 0)
        pb.keyframe_insert('rotation_euler', frame=f)
for pb in rig.pose.bones: pb.rotation_euler = (0, 0, 0)
idle.use_fake_user = True
# 내보낼 동작만 남긴다
for a in list(bpy.data.actions):
    if a.name not in ('Idle', 'Walk | In Place'): bpy.data.actions.remove(a)
rig.animation_data.action = bpy.data.actions['Walk | In Place']

mats = {}
for o in parts:
    for s in o.material_slots:
        m = s.material
        if not m or m.name in mats: continue
        bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        base = bsdf.inputs['Base Color']
        tex = bool(base.links and base.links[0].from_node.type == 'TEX_IMAGE')
        col = list(base.default_value) if not base.links else [1, 1, 1, 1]
        mats[m.name] = {'texture': tex, 'color': [round(x, 4) for x in col], 'roughness': round(bsdf.inputs['Roughness'].default_value, 3)}

img = bpy.data.images['Pip | Base Color 2048']
img.filepath_raw = os.path.join(out, 'Pip_Atlas.png'); img.file_format = 'PNG'; img.save()

bpy.ops.object.select_all(action='DESELECT')
for o in parts + [rig]: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out, 'Pip.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'},
    add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, axis_forward='-Z', axis_up='Y', apply_unit_scale=True, use_mesh_modifiers=True, mesh_smooth_type='FACE',
    use_armature_deform_only=True, path_mode='STRIP', embed_textures=False)
info = {'source': os.path.basename(src), 'sha256': digest, 'parts': sorted(o.name for o in parts),
        'materials': [dict(name=k, **v) for k, v in sorted(mats.items())],
        'tris': {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in parts}}
json.dump(info, open(os.path.join(out, 'Pip.json'), 'w'), ensure_ascii=False, indent=1)
assert hashlib.sha256(open(src, 'rb').read()).hexdigest() == digest, '원본이 바뀌었다'
print('PIP EXPORT OK', len(parts), 'parts', len(mats), 'materials')
