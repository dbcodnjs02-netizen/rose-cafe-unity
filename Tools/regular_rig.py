"""단골 동물 5종(regular-customers/models/characters/*.blend)에 동작을 붙여 Unity용 FBX로 내보낸다.
원본 .blend와 텍스처는 읽기만 한다. 메시, UV, 플랫 셰이딩, 뼈와 가중치는 원본 그대로이고, 파츠만 하나로 합친다.
토끼와 뼈대가 달라 토끼 클립을 직접 재생할 수는 없으므로, 같은 동작 공식(animal_motion)을 이 뼈대로 옮겨 굽는다.
  REGULAR_SRC=<regular-customers/models> REGULAR_OUT=<저장소>/Assets/RoseCafe/Models/Characters/Regulars REGULAR_BLEND=<작업 .blend 폴더> [REGULAR_ONLY=Bear,Cat]
  blender -b --factory-startup --python-exit-code 1 -P Tools/regular_rig.py     (Blender MCP의 execute_blender_code로도 실행된다)
"""
import bpy, hashlib, json, os, shutil, sys
SRC, OUT, BLEND = os.environ['REGULAR_SRC'], os.environ['REGULAR_OUT'], os.environ['REGULAR_BLEND']
sys.path.insert(0, os.path.join(OUT.split('/Assets/')[0], 'Tools'))
import animal_motion as motion
from animal_motion import sin, cos, pi, rad, pulse, hold
sha = lambda p: hashlib.sha256(open(p, 'rb').read()).hexdigest()
for d in (OUT, BLEND): os.makedirs(d, exist_ok=True)

# 꼬리: 평소에 흔드는 폭(°)과 한 번 재생하는 동안 흔드는 횟수, 앉을 때 옆으로 돌리는 각도(등받이를 피한다)
STYLE = {'Bear': dict(amp=5, idle=1, walk=1, side=0, ear=.25), 'Cat': dict(amp=13, idle=1, walk=1, side=62), 'Fox': dict(amp=8, idle=1, walk=1, side=62),
         'Wolf': dict(amp=5, idle=1, walk=1, side=62), 'Puppy': dict(amp=22, idle=6, walk=2, side=55)}

def retarget(fn, clip, st, tails):
    """토끼 뼈 이름의 자세를 단골 뼈대로 옮긴다: Hips+Chest→Body, Ear+EarTip→Ear, Tail→Tail.01~03"""
    def add(a, b, k=1): return tuple(x + y * k for x, y in zip(a, b))
    def out(t):
        p = fn(t); zero = (0, 0, 0)
        g = lambda n, i, d: (p[n][i] if n in p and len(p[n]) > i else d)
        q = {'Body': (add(g('Hips', 0, zero), g('Chest', 0, zero)), g('Hips', 1, zero), g('Hips', 2, 1))}
        for n in ('Root', 'Head', 'Arm.L', 'Arm.R', 'Foot.L', 'Foot.R'):
            if n in p: q[n] = p[n]
        for L in ('.L', '.R'): q['Ear' + L] = (tuple(x * st.get('ear', .8) for x in add(g('Ear' + L, 0, zero), g('EarTip' + L, 0, zero), .45)),)   # 귀가 머리에 파묻히지 않게
        n = st['walk'] if clip == 'Walk' else st['idle']; loops = clip in ('Idle', 'Walk', 'Wait', 'Sit')
        amp = st['amp'] if loops else st['amp'] * hold(t, 0, .2, .8, 1)
        for i in range(tails):
            wag = amp * sin(rad(t) * n - .7 * i) * (1 if i == 0 else .8)
            r = (0, 0, wag)
            if i == 0: r = add(r, g('Tail', 0, zero), .5)
            if clip == 'Sit' and st['side']: r = add(r, (-10 if i == 0 else 0, 0, -st['side'] if i == 0 else -12))
            q['Tail.%02d' % (i + 1)] = (r,)
        return q
    return out

def tail_wave(tails, f): return {'Tail.%02d' % (i + 1): (f(i),) for i in range(tails)}
def bear(t, n):      # 느긋하게 몸을 좌우로 흔든다
    k = hold(t, 0, .12, .88, 1); s = k * sin(rad(t) * 2)
    return {'Body': ((0, 7 * s, 3 * s), (.05 * s, 0, .012 * abs(s))), 'Head': ((3 * k, 5 * k * sin(rad(t) * 2 - .5), 0),), 'Arm.L': ((-6 * s, -6 * k, 0),), 'Arm.R': ((6 * s, 6 * k, 0),),
        'Ear.L': ((3 * s, 0, 0),), 'Ear.R': ((-3 * s, 0, 0),), **tail_wave(n, lambda i: (0, 0, 9 * s))}
def cat(t, n):       # 새침하게 고개를 돌리고 꼬리를 살랑거린다
    k = hold(t, 0, .15, .85, 1)
    return {'Body': ((0, 1.5 * k * sin(rad(t) * 2), 0),), 'Head': ((-6 * k, 4 * k, 17 * k),), 'Ear.L': ((0, 7 * pulse(t, .55, .05), 0),), 'Ear.R': ((0, -7 * pulse(t, .62, .05), 0),),
        **tail_wave(n, lambda i: (0, (16 + 7 * i) * k * sin(rad(t) * 3 - 1.0 * i), (13 + 6 * i) * k * sin(rad(t) * 3 - 1.0 * i)))}
def fox(t, n):       # 귀를 번갈아 쫑긋거리며 고개를 갸웃한다
    k = hold(t, 0, .12, .88, 1)
    l = pulse(t, .2, .07) + pulse(t, .52, .07); r = pulse(t, .36, .07) + pulse(t, .68, .07)
    return {'Head': ((-3 * k, 9 * k * sin(rad(t)), 0),), 'Body': ((3 * k, 0, 0),), 'Ear.L': ((-9 * l, 17 * l, 0),), 'Ear.R': ((-9 * r, -17 * r, 0),),
        **tail_wave(n, lambda i: (0, 0, 9 * k * sin(rad(t) * 2 - .7 * i)))}
def wolf(t, n):      # 말없이 좌우를 천천히 살핀다
    look = 33 * hold(t, .05, .2, .38, .52) - 33 * hold(t, .5, .65, .82, .97); a = abs(look) / 33
    return {'Head': ((2 * a, 0, look),), 'Body': ((0, 0, look * .2),), 'Ear.L': ((-6 * a, -4 * a, 0),), 'Ear.R': ((-6 * a, 4 * a, 0),), **tail_wave(n, lambda i: (0, 0, -look * .16))}
def puppy(t, n):     # 온몸으로 꼬리를 신나게 흔든다
    k = hold(t, 0, .1, .9, 1); w = sin(rad(t) * 9)
    return {'Body': ((0, 2.5 * k * w, 5 * k * w), (0, 0, .025 * k * abs(sin(rad(t) * 5)))), 'Head': ((-5 * k, 6 * k * sin(rad(t) * 2), -4 * k * w),), 'Arm.L': ((-24 * k, 0, 0),), 'Arm.R': ((-24 * k, 0, 0),),
        'Ear.L': ((0, -7 * k * abs(sin(rad(t) * 5)), 0),), 'Ear.R': ((0, 7 * k * abs(sin(rad(t) * 5)), 0),), **tail_wave(n, lambda i: (0, 12 * k * sin(rad(t) * 9 - .5 * i), (34 - 8 * i) * k * sin(rad(t) * 9 - .5 * i)))}
TRAIT = {'Bear': (bear, 120), 'Cat': (cat, 105), 'Fox': (fox, 90), 'Wolf': (wolf, 120), 'Puppy': (puppy, 72)}

only = [x for x in os.environ.get('REGULAR_ONLY', '').split(',') if x] or list(STYLE)
for name in only:
    src = os.path.join(SRC, 'characters', name + '.blend'); before = sha(src)
    bpy.ops.wm.open_mainfile(filepath=src)
    sc = bpy.context.scene; arm = bpy.data.objects[name]
    assert arm.type == 'ARMATURE' and arm.location.length < 1e-6
    parts = [o for o in arm.children if o.type == 'MESH']
    quads = sum(len(o.data.polygons) for o in parts)
    work = bpy.data.collections.new('Rig'); sc.collection.children.link(work)
    copies = []
    for o in sorted(parts, key=lambda o: 'Whiskers' in o.name):   # 털이 0번, 수염이 1번 재질
        assert not any(f.use_smooth for f in o.data.polygons), o.name
        ink = 'Whiskers' in o.name; mat = o.material_slots[0].material
        c = o.copy(); c.data = o.data.copy(); work.objects.link(c)
        c.material_slots[0].link = 'DATA'; c.data.materials.clear(); c.data.materials.append(mat); copies.append(c)
    for c in list(sc.collection.children):
        if c != work: sc.collection.children.unlink(c)
    work.objects.link(arm)
    bpy.ops.object.select_all(action='DESELECT')
    for c in copies: c.select_set(True)
    bpy.context.view_layer.objects.active = copies[0]; bpy.ops.object.join()
    body = copies[0]; body.name = body.data.name = name + ' Body'
    assert len(body.data.polygons) == quads and len(body.data.uv_layers) == 1
    for s in body.material_slots: s.material.name = 'RegularWhiskers' if 'Whiskers' in s.material.name else 'RegularCoat'
    bones = [b.name for b in arm.data.bones]; tails = sum(b.startswith('Tail') for b in bones)
    clips = {n: (retarget(fn, n, STYLE[name], tails), fr, loop) for n, (fn, fr, loop) in motion.CLIPS.items()}
    fn, fr = TRAIT[name]; clips['Trait'] = ((lambda f: lambda t: f(t, tails))(fn), fr, False)
    print('==', name, flush=True)
    report = motion.bake(arm, body, clips)
    arm.name = 'Rig'
    motion.export_fbx(arm, body, os.path.join(OUT, name + '.fbx'))
    shutil.copyfile(os.path.join(SRC, 'textures', name + '.png'), os.path.join(OUT, name + '.png'))
    json.dump({'source': name + '.blend', 'sha256': before, 'height': round(max(v.co.z for v in body.data.vertices), 4), 'quads': quads, 'bones': bones,
        'whiskers': len(body.material_slots) == 2, 'walk_units_per_second': round(4 * motion.STRIDE / (clips['Walk'][1] / motion.FPS), 4), 'clips': report},
        open(os.path.join(OUT, name + '.json'), 'w'), indent=1)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND, name + '_Animated.blend'), compress=True, copy=True)
    assert sha(src) == before, '원본이 바뀌었다'
    if os.environ.get('ANIMAL_SHOTS'): motion.preview(arm, clips, os.environ['ANIMAL_SHOTS'], name + '_', [x for x in os.environ.get('ANIMAL_ONLY', '').split(',') if x] or None, int(os.environ.get('ANIMAL_COUNT', 6)))
    print('REGULAR EXPORT OK', name, quads, 'quads', len(bones), 'bones', flush=True)
