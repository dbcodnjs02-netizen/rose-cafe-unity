"""토끼 손님 3종(Rabbit_Trio_V2.blend)을 뼈대와 동작이 있는 공통 메시 하나로 묶어 Unity용 FBX로 내보낸다.
원본 .blend와 텍스처는 읽기만 한다. 면, UV, 플랫 셰이딩은 바꾸지 않고 뼈 가중치만 더한다. 꼬리만 몸에 붙게 0.2 앞으로 옮긴다.
  RABBIT_SRC=<rabbit-retopology/V2> RABBIT_OUT=<저장소>/Assets/RoseCafe/Models/Characters/Rabbit RABBIT_BLEND=<저장할 .blend>
  blender -b --factory-startup --python-exit-code 1 -P Tools/rabbit_rig.py     (Blender MCP의 execute_blender_code로도 실행된다)
모델 단위: 원본 그대로 (키 2.74), 앞 -Y, 위 +Z, 왼쪽 +X, 발바닥 z=0.
"""
import bpy, hashlib, json, os, shutil, sys
sys.path.insert(0, os.path.join(os.environ['RABBIT_OUT'].split('/Assets/')[0], 'Tools'))
import animal_motion as motion
SRC, OUT, BLEND = os.environ['RABBIT_SRC'], os.environ['RABBIT_OUT'], os.environ['RABBIT_BLEND']
NAMES = ['Chestnut', 'Pebble', 'Vanilla']
src = os.path.join(SRC, 'Rabbit_Trio_V2.blend')
sha = lambda p: hashlib.sha256(open(p, 'rb').read()).hexdigest()
before = sha(src)
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=src)
sc = bpy.context.scene
parts = ['Head', 'Body', 'Ear.L', 'Ear.R', 'Hand.L', 'Hand.R', 'Foot.L', 'Foot.R', 'Tail']
for p in parts:  # 세 마리가 정말 같은 메시를 쓰는지
    assert len({bpy.data.objects[f'{n} • {p}'].data.name for n in NAMES}) == 1, p

# ---- 뼈대 ----
S = motion.S
bones = {  # 이름: (머리, 꼬리, 부모)
    'Root': ((0, 0, 0), (0, 0, .2), None),
    'Hips': ((0, .04, .2), (0, .04, .72), 'Root'),
    'Chest': ((0, .03, .72), (0, 0, 1.25), 'Hips'),
    'Head': ((0, 0, 1.25), (0, 0, 1.95), 'Chest'),
    'Tail': ((.18, .46, .45), (.36, .9, .5), 'Hips')}
for s, L in ((1, '.L'), (-1, '.R')):
    bones['Ear' + L] = ((.21 * s, .02, 2.02), (.25 * s, .13, 2.36), 'Head')
    bones['EarTip' + L] = ((.25 * s, .13, 2.36), (.28 * s, .33, 2.72), 'Ear' + L)
    bones['Arm' + L] = ((.46 * s, -.19, 1.2), (.64 * s, -.4, .68), 'Chest')
    bones['Foot' + L] = ((.38 * s, -.12, .16), (.38 * s, -.6, .1), 'Root')
for c in list(sc.collection.children): sc.collection.children.unlink(c)
work = bpy.data.collections.new('Rabbit Rig'); sc.collection.children.link(work)
arm = bpy.data.objects.new('RabbitRig', bpy.data.armatures.new('RabbitRig')); work.objects.link(arm)
bpy.context.view_layer.objects.active = arm; arm.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for n, (h, t, p) in bones.items():
    e = arm.data.edit_bones.new(n); e.head, e.tail = h, t; e.roll = 0
    if p: e.parent = arm.data.edit_bones[p]
bpy.ops.object.mode_set(mode='OBJECT')

def weights(part, co):
    if part == 'Body':
        k = S((co.z - .45) / .65); return {'Hips': 1 - k, 'Chest': k}
    if part.startswith('Ear'):
        L = part[-2:]; k = S((co.z - 2.18) / .34); return {'Ear' + L: 1 - k, 'EarTip' + L: k}
    if part.startswith('Hand'): return {'Arm' + part[-2:]: 1}
    if part == 'Whiskers': return {'Head': 1}
    return {part: 1}

# ---- 공통 메시: 파츠를 복사해 하나로 합친다 ----
copies = []
quads = 0
for p in parts + ['Whiskers']:
    o = bpy.data.objects['Chestnut • ' + p]
    if o.type == 'CURVE':
        o.data = o.data.copy(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        for l in list(me.uv_layers): me.uv_layers.remove(l)
        me.uv_layers.new(name='Coat UV')
    else:
        me = o.data.copy(); quads += len(me.polygons)
        assert not any(f.use_smooth for f in me.polygons) and not o.modifiers, p
        me.materials.clear(); me.materials.append(bpy.data.materials['Chestnut | 2048'])
    if p == 'Tail':  # 원본은 꼬리가 몸에서 0.1쯤 떨어져 있어 뒤에서 보면 떠 보인다. 모양은 두고 자리만 붙인다.
        for v in me.vertices: v.co.y -= .2
    c = bpy.data.objects.new('part ' + p, me); work.objects.link(c); copies.append(c)
    for v in me.vertices:
        for b, w in weights(p, v.co).items():
            if w > 0: (c.vertex_groups.get(b) or c.vertex_groups.new(name=b)).add([v.index], w, 'REPLACE')
bpy.ops.object.select_all(action='DESELECT')
for c in copies: c.select_set(True)
bpy.context.view_layer.objects.active = copies[0]
bpy.ops.object.join()
body = copies[0]; body.name = body.data.name = 'Rabbit'
assert quads == 674 and len(body.material_slots) == 2, (quads, len(body.material_slots))
body.material_slots[0].material.name = 'RabbitCoat'; body.material_slots[1].material.name = 'RabbitWhiskers'
body.parent = arm
mod = body.modifiers.new('Armature', 'ARMATURE'); mod.object = arm

# ---- 동작과 내보내기 (Tools/animal_motion.py) ----
report = motion.bake(arm, body, motion.CLIPS)
rest = [v.co.copy() for v in body.data.vertices]
motion.export_fbx(arm, body, os.path.join(OUT, 'Rabbit.fbx'))
for n in NAMES:
    shutil.copyfile(os.path.join(SRC, 'textures', n + '.png'), os.path.join(OUT, f'Rabbit_{n}.png'))
tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
json.dump({'source': 'Rabbit_Trio_V2.blend', 'sha256': before, 'height': round(max(v.z for v in rest), 4), 'quads': quads, 'tris': tris,
    'walk_units_per_second': round(4 * motion.STRIDE / (motion.CLIPS['Walk'][1] / motion.FPS), 4), 'clips': report}, open(os.path.join(OUT, 'Rabbit.json'), 'w'), indent=1)
os.makedirs(os.path.dirname(BLEND), exist_ok=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True, copy=True)
assert sha(src) == before, '원본이 바뀌었다'

if os.environ.get('ANIMAL_SHOTS'): motion.preview(arm, motion.CLIPS, os.environ['ANIMAL_SHOTS'], 'Rabbit_', os.environ.get('ANIMAL_ONLY', '').split(',') if os.environ.get('ANIMAL_ONLY') else None)
print('RABBIT EXPORT OK', quads, 'quads', tris, 'tris')
