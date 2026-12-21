"""Blender 화면 색(AgX 등 장면의 보기 변환)을 Pip 색에 구워 Unity에서도 같은 색으로 보이게 한다.
  blender -b --factory-startup Pip_Walk.blend --python-exit-code 1 -P Tools/pip_look.py -- <저장소 경로>
Unity는 Pip에 톤매핑을 하지 않으므로, Blender가 '흰 빛 1.0 아래 이 색'을 화면에 어떻게 보여 주는지를
save_render(장면 색 관리 적용)로 구하고, 흰색이 흰색으로 남도록 밝기만 맞춰(Blender 스튜디오 조명이 더 밝다) Pip_Atlas_Look.png와 Pip_Look.json(재질별 sRGB 색)에 쓴다. 원본은 저장하지 않는다.
"""
import bpy, json, os, sys, hashlib
import numpy as np
repo = sys.argv[sys.argv.index('--') + 1]
out = os.path.join(repo, 'Assets/RoseCafe/Models/Characters')
src = bpy.data.filepath
digest = hashlib.sha256(open(src, 'rb').read()).hexdigest()
scene = bpy.context.scene
vs = scene.view_settings
print('VIEW', scene.display_settings.display_device, vs.view_transform, vs.look, vs.exposure, vs.gamma)
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.render.image_settings.color_depth = '8'

def to_linear(s):
    return np.where(s <= .04045, s / 12.92, ((s + .055) / 1.055) ** 2.4)

def to_srgb(l):
    return np.where(l <= .0031308, l * 12.92, 1.055 * np.power(np.maximum(l, 0), 1 / 2.4) - .055)

def save_srgb(rgba, w, h, path):
    img = bpy.data.images.new('look_out', w, h, alpha=True)
    img.colorspace_settings.name = 'sRGB'
    img.pixels.foreach_set(np.clip(rgba, 0, 1).astype(np.float32).ravel())
    img.filepath_raw = path; img.file_format = 'PNG'; img.save()
    bpy.data.images.remove(img)

def display(linear_rgba, w, h, path):
    """선형 색 → 장면 보기 변환을 거친 화면 색 PNG"""
    img = bpy.data.images.new('look_tmp', w, h, alpha=True, float_buffer=True)
    img.colorspace_settings.name = 'Linear Rec.709' if 'Linear Rec.709' in [c.name for c in bpy.types.ColorManagedInputColorspaceSettings.bl_rna.properties['name'].enum_items] else 'Linear'
    img.pixels.foreach_set(linear_rgba.astype(np.float32).ravel())
    img.save_render(path, scene=scene)
    bpy.data.images.remove(img)
    back = bpy.data.images.load(path)
    back.colorspace_settings.name = 'Non-Color'
    px = np.empty(w * h * 4, np.float32); back.pixels.foreach_get(px)
    bpy.data.images.remove(back)
    return px.reshape(h, w, 4)

tmp = os.path.join(bpy.app.tempdir, 'pip_look_tmp.png')
white = to_linear(display(np.ones((1, 1, 4), np.float32), 1, 1, tmp)[0, 0, :3])
print('WHITE', [round(float(x), 4) for x in to_srgb(white)])

def normalized(shown):
    """화면 색(sRGB) → 흰색=1이 되게 선형에서 나눈 뒤 다시 sRGB"""
    out = shown.copy(); out[..., :3] = to_srgb(np.minimum(to_linear(shown[..., :3]) / white, 1)); return out

# 1) 아틀라스
atlas = bpy.data.images['Pip | Base Color 2048']
w, h = atlas.size
atlas.colorspace_settings.name = 'Non-Color'  # 픽셀을 sRGB 부호값 그대로 읽는다
px = np.empty(w * h * 4, np.float32); atlas.pixels.foreach_get(px); px = px.reshape(h, w, 4)
lin = px.copy(); lin[..., :3] = to_linear(px[..., :3])
save_srgb(normalized(display(lin, w, h, tmp)), w, h, os.path.join(out, 'Pip_Atlas_Look.png'))

# 2) 단색 재질 (Pip.json의 색은 선형)
info = json.load(open(os.path.join(out, 'Pip.json')))
flat = [m for m in info['materials'] if not m['texture']]
row = np.array([[m['color'][0], m['color'][1], m['color'][2], 1] for m in flat], np.float32).reshape(1, len(flat), 4)
shown = normalized(display(row, len(flat), 1, tmp))[0]
look = {'source': os.path.basename(src), 'sha256': digest,
        'view': [scene.display_settings.display_device, vs.view_transform, vs.look, round(vs.exposure, 3), round(vs.gamma, 3)],
        'colors': [{'name': m['name'], 'color': [round(float(x), 4) for x in shown[i][:3]]} for i, m in enumerate(flat)]}
json.dump(look, open(os.path.join(out, 'Pip_Look.json'), 'w'), ensure_ascii=False, indent=1)
assert hashlib.sha256(open(src, 'rb').read()).hexdigest() == digest, '원본이 바뀌었다'
print('PIP LOOK OK', w, h, len(flat), 'colors')
