"""동물 손님(토끼, 단골 5종)이 함께 쓰는 동작 공식과 굽기, 미리보기. Tools/rabbit_rig.py와 Tools/regular_rig.py가 쓴다."""
import bpy, math, os
from math import sin, cos, pi, radians
from mathutils import Vector, Euler
S = lambda t: max(0, min(1, t)) ** 2 * (3 - 2 * max(0, min(1, t)))
FPS = 30

# ---- 동작 ---- 각 함수는 t(0~1)에서 {뼈: (회전 xyz°, 이동 xyz, 크기)}를 준다. 축은 모델 축이다.
# 회전: X- 앞쪽이 들림(팔은 앞으로), Y+ 왼쪽으로 기움, Z+ 왼쪽을 봄
rad = lambda t: 2 * pi * t
pulse = lambda t, at, w: max(0, 1 - ((t - at) / w) ** 2) ** 2 if abs(t - at) < w else 0
hold = lambda t, a, b, c, d: S((t - a) / (b - a)) * (1 - S((t - c) / (d - c)))
def breath(t, n=1, k=1):
    b = (1 - cos(rad(t) * n)) / 2 * k
    return {'Hips': ((0, 0, 0), (0, 0, 0), (1 - .008 * b, 1 + .02 * b, 1 - .008 * b)), 'Arm.L': ((0, -2.5 * b, 0),), 'Arm.R': ((0, 2.5 * b, 0),)}
def idle(t):
    l, r = pulse(t, .3, .07) + .7 * pulse(t, .42, .06), pulse(t, .74, .08)
    sway = sin(rad(t))
    return {**breath(t, 2), 'Head': ((1.5 * sin(rad(t) * 2 - .8), 1.8 * sway, 0),),
        'Ear.L': ((3 * sin(rad(t) - .5), 9 * l, 0),), 'EarTip.L': ((5 * sin(rad(t) - 1), 14 * l, 0),),
        'Ear.R': ((3 * sin(rad(t) - .5), -9 * r, 0),), 'EarTip.R': ((5 * sin(rad(t) - 1), -14 * r, 0),),
        'Tail': ((0, 0, 7 * sin(rad(t) * 2)),)}
STRIDE = .24
def walk(t):
    a = rad(t); lean = sin(a)      # + : 왼발에 무게
    out = {'Hips': ((2, 6.5 * lean, 4 * cos(a)), (.045 * lean, 0, .06 + .03 * -cos(2 * a)), 1),
        'Chest': ((0, -2 * lean, -3 * cos(a)),), 'Head': ((1.5 * sin(2 * a), -3.5 * lean, -1 * cos(a)),),
        'Tail': ((5 * sin(2 * a), 0, 13 * sin(a - .5)),)}
    for L, s, ph in (('.L', 1, 0), ('.R', -1, .5)):
        u = (t + ph) % 1           # 0~.5 디딤(뒤로 밀림), .5~1 내딛음
        if u < .5: y, z = -STRIDE + 4 * STRIDE * u, 0
        else:
            q = (u - .5) * 2; y, z = STRIDE - 2 * STRIDE * S(q), .15 * sin(pi * q)
        out['Foot' + L] = ((-110 * z, 0, 0), (0, y, z))
        out['Arm' + L] = ((-20 * cos(rad(u)), -5 * s, 0),)
        out['Ear' + L] = ((5 * cos(2 * a - .6), 3 * sin(a - .7), 0),); out['EarTip' + L] = ((9 * cos(2 * a - 1.3), 4 * sin(a - 1.2), 0),)
    return out
def wait(t):
    look = 30 * hold(t, .08, .18, .34, .44) - 30 * hold(t, .52, .62, .78, .88)
    perk = hold(t, .1, .18, .34, .42) + hold(t, .54, .62, .78, .86)
    tap = sum(pulse(t, .89 + .045 * i, .022) for i in range(2))
    r = {**breath(t, 2), 'Head': ((-3 * perk, .12 * look, look),), 'Chest': ((0, 0, look * .22),), 'Tail': ((0, 0, -look * .35),),
        'Foot.R': ((-13 * tap, 0, 0), (0, 0, .025 * tap))}
    for L, s in (('.L', 1), ('.R', -1)):
        r['Ear' + L] = ((-5 * perk + 2 * sin(rad(t) * 2), -2 * s * perk, 0),); r['EarTip' + L] = ((-8 * perk + 3 * sin(rad(t) * 2 - .6), 6 * pulse(t, .26 if s > 0 else .7, .04) * s, 0),)
    return r
def order(t):
    k = hold(t, .04, .24, .74, .97); w = k * sin(rad(t) * 4)
    r = {'Hips': ((4 * k, 0, 0), (0, 0, .02 * k)), 'Chest': ((3 * k, -3 * k, 5 * k),), 'Head': ((-7 * k, 7 * k + 1.5 * w, 0),),
        'Arm.R': ((-112 * k, 9 * w, 10 * k), (0, -.05 * k, .02 * k)), 'Arm.L': ((-12 * k, 0, 0),), 'Tail': ((0, 0, 11 * w),)}
    for L, s in (('.L', 1), ('.R', -1)): r['Ear' + L] = ((3 * k, 3 * w, 0),); r['EarTip' + L] = ((7 * k, 5 * w, 0),)
    return r
def happy(t):
    # 웅크림 → 폴짝 → 착지 → 작게 한 번 더
    air = lambda a, b: max(0, sin(pi * (t - a) / (b - a))) if a < t < b else 0
    h = .30 * air(.16, .48) + .15 * air(.56, .82)
    crouch = pulse(t, .1, .1) + .9 * pulse(t, .52, .06) + .5 * pulse(t, .87, .07)
    up = hold(t, .1, .24, .76, .96)
    vel = (.30 * cos(pi * (t - .16) / .32) / .3 if .16 < t < .48 else .5 * cos(pi * (t - .56) / .26) if .56 < t < .82 else 0)
    r = {'Root': ((0, 0, 0), (0, 0, h)), 'Hips': ((0, 3 * up * sin(rad(t) * 2), 0), (0, 0, 0), (1 + .05 * crouch, 1 - .09 * crouch, 1 + .05 * crouch)),
        'Head': ((-6 * up + 5 * crouch, 0, 0),), 'Tail': ((0, 0, 16 * up * sin(rad(t) * 5)),)}
    for L, s in (('.L', 1), ('.R', -1)):
        r['Arm' + L] = ((-62 * up, -26 * s * up, 0),)
        r['Ear' + L] = ((-11 * vel, 5 * s * up, 0),); r['EarTip' + L] = ((-19 * vel, 7 * s * up, 0),)
        r['Foot' + L] = ((70 * h, 0, 0),)
    return r
def leave(t):
    # 꾸벅 인사하고 제자리에서 총총 돌아선다. 도는 각도는 나갈 방향에 맞춰 게임이 준다.
    bow = pulse(t, .16, .16); k = hold(t, .18, .32, .85, 1); a = rad(t * 2)
    r = {'Hips': ((7 * bow, 5 * k * sin(a), 0), (0, 0, .045 * k)), 'Chest': ((5 * bow, 0, 0),), 'Head': ((12 * bow, -3 * k * sin(a), 0),), 'Tail': ((0, 0, 12 * k * sin(a)),)}
    for L, s in (('.L', 1), ('.R', -1)):
        z = .1 * k * max(0, -s * sin(a))
        r['Foot' + L] = ((-90 * z, 0, 0), (0, 0, z)); r['Arm' + L] = ((-14 * bow - 8 * k * s * sin(a), -6 * s * k, 0),)
        r['Ear' + L] = ((9 * bow, 5 * k * sin(a - .6), 0),); r['EarTip' + L] = ((15 * bow, 8 * k * sin(a - 1.1), 0),)
    return r
def sit(t):
    r = breath(t, 2)
    r['Head'] = ((2 * sin(rad(t)), 4 * sin(rad(t)), 7 * sin(rad(t))),); r['Tail'] = ((-14, 0, 5 * sin(rad(t) * 2)), (0, -.04, .05))
    for L, s, p in (('.L', 1, 0), ('.R', -1, pi)):
        r['Foot' + L] = ((-38 + 7 * sin(rad(t) * 2 + p), 0, 5 * s), (0, -.06, .1)); r['Arm' + L] = ((-20, 0, 0),)
        r['Ear' + L] = ((3 * sin(rad(t) - .5), 0, 0),); r['EarTip' + L] = ((6 * sin(rad(t) - 1), 8 * s * pulse(t, .35 if s > 0 else .8, .05), 0),)
    return r
def disappointed(t):
    # 귀와 어깨가 처지고 고개를 숙인 채 천천히 한 번 젓는다
    k = hold(t, .03, .28, .72, .98); no = k * sin(rad(t) * 2)
    r = {'Hips': ((3 * k, 0, 0), (0, 0, 0), (1 + .02 * k, 1 - .035 * k, 1 + .02 * k)), 'Chest': ((4 * k, 0, 0),), 'Head': ((15 * k, 0, 9 * no),), 'Tail': ((9 * k, 0, 0),)}
    for L, s in (('.L', 1), ('.R', -1)):
        r['Ear' + L] = ((8 * k, 7 * s * k, 0),); r['EarTip' + L] = ((17 * k, 10 * s * k, 0),); r['Arm' + L] = ((9 * k, 3 * s * k, 0),)
    return r
CLIPS = {'Idle': (idle, 96, True), 'Walk': (walk, 24, True), 'Wait': (wait, 132, True), 'Order': (order, 45, False),
         'Happy': (happy, 36, False), 'Disappointed': (disappointed, 54, False), 'Leave': (leave, 27, False), 'Sit': (sit, 96, True)}

def bake(arm, body, clips):
    """clips: {이름: (함수, 프레임 수, 반복)}. 동작마다 액션을 만들고 바닥 관통과 시작·끝 자세를 확인한다."""
    sc = bpy.context.scene; sc.render.fps = FPS
    arm.animation_data_create()
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
    def pose(p):
        unknown = set(p) - {b.name for b in arm.pose.bones}; assert not unknown, unknown
        for pb in arm.pose.bones:
            v = tuple(p.get(pb.name, ((0, 0, 0),))); v = v + ((0, 0, 0), 1)[len(v) - 1:]
            R = pb.bone.matrix_local.to_3x3(); I = R.inverted()
            pb.rotation_quaternion = (I @ Euler([radians(x) for x in v[0]]).to_matrix() @ R).to_quaternion()
            pb.location = I @ Vector(v[1])
            pb.scale = v[2] if isinstance(v[2], tuple) else (v[2],) * 3   # 뼈 축 (Y = 뼈 길이)
    report = {}
    rest = [v.co.copy() for v in body.data.vertices]
    for name, (fn, frames, loop) in clips.items():
        act = bpy.data.actions.new(name); act.use_fake_user = True; arm.animation_data.action = act
        low, high, jump, prev = 9, 0, 0, None
        for f in range(frames + 1):
            pose(fn((f % frames) / frames if loop else f / frames))
            for pb in arm.pose.bones:
                q = pb.rotation_quaternion
                if prev and q.dot(prev[pb.name]) < 0: pb.rotation_quaternion = -q
                for ch in ('rotation_quaternion', 'location', 'scale'): pb.keyframe_insert(ch, frame=f + 1)
            prev = {pb.name: pb.rotation_quaternion.copy() for pb in arm.pose.bones}
            sc.frame_set(f + 1)
            me = body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
            zs = [v.co.z for v in me.vertices]; low = min(low, min(zs)); high = max(high, max(zs))
            if f in (0, frames) and not loop: jump = max(jump, max((v.co - r).length for v, r in zip(me.vertices, rest)))
        report[name] = {'frames': frames, 'loop': loop, 'min_z': round(low, 4), 'max_z': round(high, 4), 'ends_off_rest': round(jump, 4)}
        print(name, report[name], flush=True)
        if name != 'Sit': assert low > -.012, f'{name}: 바닥 아래로 {low:.3f}'
        if not loop: assert jump < .06, f'{name}: 시작/끝 자세가 기본과 다르다 {jump:.3f}'
    pose({}); arm.animation_data.action = bpy.data.actions['Idle']; sc.frame_set(1)
    for a in list(bpy.data.actions):
        if a.name not in clips: bpy.data.actions.remove(a)
    return report

def export_fbx(arm, body, path):
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); body.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
        axis_forward='-Z', axis_up='Y', apply_unit_scale=True, mesh_smooth_type='FACE', use_armature_deform_only=False, path_mode='STRIP', embed_textures=False)

def preview(arm, clips, folder, prefix='', only=None, count=6):
    """동작마다 몇 장면을 찍는다. 화면 없는 환경에서도 그려지게 Cycles를 쓴다."""
    sc = bpy.context.scene; col = arm.users_collection[0]
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); col.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 3.7; cam.location = (-5, -9, 4); cam.rotation_euler = (Vector((0, 0, 1.45)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sun = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN')); col.objects.link(sun); sun.data.energy = 2.2; sun.rotation_euler = (radians(45), 0, radians(-50))
    world = sc.world or bpy.data.worlds.new('W'); sc.world = world; world.use_nodes = True; world.node_tree.nodes['Background'].inputs[1].default_value = .75
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 6; sc.cycles.max_bounces = 1; sc.cycles.use_denoising = False
    sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'; sc.view_settings.exposure = 0
    sc.render.resolution_x = sc.render.resolution_y = 260; sc.render.resolution_percentage = 100
    for name, (fn, frames, loop) in clips.items():
        if only and name not in only: continue
        arm.animation_data.action = bpy.data.actions[name]
        for i in range(count):
            sc.frame_set(1 + round(frames * i / count + (0 if loop else frames / (2 * count))))
            sc.render.filepath = os.path.join(folder, f'{prefix}{name}_{i}.png'); bpy.ops.render.render(write_still=True)
