"""Rose_Bistro.blend -> Unity용 FBX. 원본은 열기만 하고 저장하지 않는다.

  blender -b --factory-startup -P export_game.py -- <starter13 폴더> <Assets/RoseCafe 폴더>

- 색은 메시가 똑같은 컬러 버전(Rose_Riverside.blend)의 재질 이름에서 가져온다.
- 80 Ink(모서리 선), 90 Studio(촬영용 바닥/조명/카메라)는 내보내지 않는다.
- 모든 색은 팔레트 텍스처 한 장(Palette.png)의 칸을 UV로 가리킨다.
- 축: Blender (x, y, z) -> Unity (x, z, y). 미터 단위 그대로.
"""
import bpy, bmesh, sys, json, math, hashlib
from pathlib import Path
from mathutils import Vector, Matrix
from math import pi, sin, cos, sqrt

SRC, OUT = [Path(a) for a in sys.argv[sys.argv.index('--') + 1:][:2]]
BLEND = SRC / 'Bistro' / 'Rose_Bistro.blend'
sha = hashlib.sha256(BLEND.read_bytes()).hexdigest()

# ---------------------------------------------------------------- 1. 색 찾기
bpy.ops.wm.open_mainfile(filepath=str(SRC / 'Riverside' / 'Rose_Riverside.blend'))
base = lambda n: n.split('.')[0] if n.split('.')[-1].isdigit() else n
srgb = lambda c: tuple(max(0., min(1., v)) ** (1 / 2.2) for v in c[:3])
COLOR = {base(m.name): srgb(m.diffuse_color) for m in bpy.data.materials}
OLD = {o.name: [base(m.name) for m in o.data.materials] for o in bpy.context.scene.objects if o.type == 'MESH'}

def hexc(h): return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
for pair in '''wallBistro:FFF1D6 wallFlorist:FFEDE0 wallGelato:FFF3CF wallEspresso:F8EFDC
roofA1:D9785A roofA2:CF6C50 roofA3:E28A69 roofA4:C9624A
roofB1:DD8A72 roofB2:D07A64 roofB3:E69A82 roofB4:C76F5B
roofC1:E5825E roofC2:D97250 roofC3:EC9672 roofC4:CF6847
roofD1:CE7658 roofD2:C2694D roofD3:DB8767 roofD4:B95F45
awnMint:9BDCC3 mintDeep:6DBFA3 pinkSoft:FBB4BE pinkDeep:EE93A2 gelatoTrim:E48B86
navySign:3E5A66 cloud:FFFAF0 pewterWarm:C9BCA8 bronzeWarm:B98A55 herb:8DB36A herb2:A7C77C terracotta:D98B68
waterDeep:2E93A3 waterA:5DC3C6 waterB:6CCBC9 waterC:52B8C2 waterD:7FD5CF waterSide:3AA2AE foamW:E9FFFA
stepStone:E2D2BC stepEdge:CDB99F hullNavy:35607A hullMint:8FD6C4 sailCoral:F59A8C deckWood:D9A066 rope:8A6A4F
fWood:D69C66 fWoodDark:A9714A fCream:FFF3DE fMint:A5DEC8 fPink:F8B9BE fSteel:C9D2D3 fDark:4B4340 fGold:E9BC62 fMarble:FBF4EA
kRed:E2604F kRedDark:B9473C kBlue:4F86B8 kGreen:5FA27C kYellow:F4C04E kInk:3B3A44 kPole:B9B4AA kPoleDark:8E8A84 kWire:56545C
kRoof:7FB596 kRoofEdge:E6DFD0 kTank:F0C863 kTankB:7FB0D2 kBrick:C98468 kBrick2:BE7660 kAptA:EFE6D8 kAptB:E3DCD2 kAptBand:9DBFCB kGlass:8FB4C2 kHill:A3C08C kHill2:8DB27C kAsphalt:B8B2A8 kLine:F7EFD9'''.split():
    n, h = pair.split(':'); COLOR[n] = hexc(h)
# 진한 유리·금속을 낮 장면에 맞게 조금 밝힌다
COLOR.update(glassBlue=hexc('5E93A6'), glassSky=hexc('84B7BF'), glassLight=hexc('BFE0D2'), glass=hexc('DDF2F2'),
             tile=hexc('F3DDBB'), tile2=hexc('EDD3AC'), tile3=hexc('F0D8B4'), tile4=hexc('F6E4C8'), tip=hexc('C3D070'),
             lacquer=hexc('3F5560'), iron=hexc('4A5A64'), black=hexc('4A5A64'), cleat=hexc('46596A'), mooring=hexc('46596A'), wet=hexc('8C9C95'))

# ---------------------------------------------------------------- 2. 원본 장면
bpy.ops.wm.open_mainfile(filepath=str(BLEND))
S = bpy.context.scene
bpy.context.view_layer.update()
cam = S.camera
camera = dict(pos=[cam.location.x, cam.location.z, cam.location.y],
              elevation=90 - math.degrees(cam.rotation_euler.x), azimuth=-math.degrees(cam.rotation_euler.z),
              ortho_width=cam.data.ortho_scale, aspect=S.render.resolution_x / S.render.resolution_y)

# 요청한 색: 크림 외벽, 테라코타 지붕, 민트/분홍 차양. (상점별: 원래 색 -> 새 색)
SHOP = {
 'Bistro':    dict(teal='wallBistro', deep='mintDeep', flame='roofA1', clay='roofA2', orange='roofA3', cornice='cornice', roof='roofA4'),
 'Rosette':   dict(pink='wallFlorist', rosewood='pinkDeep', lilac='roofB1', plum='roofB2', violet='roofB3', shellPink='pinkSoft', roof='roofB4'),
 'Gelateria': dict(butter='wallGelato', berry='gelatoTrim', watermelon='roofC1', flame='roofC3', orange='pinkSoft', roof='roofC2'),
 'Espresso':  dict(matcha2='wallEspresso', spruce='mintDeep', matcha='roofD1', jade='roofD2', roof='roofD3'),
}
ROOF = {'Espresso': dict(matcha2='roofD3')}
NEW = {  # 컬러 버전이 없는, 뒤에 새로 만든 부분
 'roof crest': ['chalk', 'cornice'], 'awning piping': ['chalk', 'cornice'], 'floral bracket': ['gilt'],
 'Raised walk': ['stoneEdge', 'chalk'],
}
CLAY = {
 'Brasserie': {'Pewter blue': 'mintDeep', 'Frost': 'cloud', 'Ink': 'navySign', 'Ivory blue': 'gilt'},
 'Bistro • BISTRO': {'Frost': 'cloud'}, 'Bistro • MENU': {'Frost': 'cloud'},
 'Service • covered': {'Pewter blue': 'bronzeWarm', 'Ivory blue': 'chalk'},
 'Service • dish': {'Pewter blue': 'bronzeWarm', 'Ivory blue': 'pewterWarm', 'Twilight': 'gilt', 'Frost': 'cloud'},
 'Service • silver': {'Frost': 'cloud'},
 'Bistro • striped': {'Pewter blue': 'awnMint', 'Ivory blue': 'chalk', 'Frost': 'cloud', 'Twilight': 'bronzeWarm'},
 'Bistro • window linen': {'Ivory blue': 'chalk', 'Frost': 'cloud', 'Pewter blue': 'awnMint'},
 'Bistro • supper': {'Pewter blue': 'oak', 'Ivory blue': 'chalk', 'Frost': 'cloud', 'Twilight': 'ruby'},
 'Bistro • menu stand': {'Pewter blue': 'oak', 'Twilight': 'wood', 'Ivory blue': 'chalk', 'Ink': 'navySign', 'Blue porcelain': 'bronzeWarm', 'Frost': 'cloud'},
 'Bistro • rosemary': {'Pewter blue': 'terracotta', 'Blue porcelain': 'herb2', 'Ivory blue': 'cornice', 'Frost': 'chalk', 'Periwinkle': 'herb'},
 'Lagoon • ceramic': {'Deep': 'waterSide', 'Drop': 'waterC', 'Bay': 'waterA', 'Gulf': 'waterB', 'Pool': 'waterD'},
 'Lagoon • light': {'Canvas': 'waterD', 'Spray': 'foamW'}, 'Swells': {'Spray': 'foamW'},
 'East quay • stonework': {'Pewter blue': 'granite3', 'Blue porcelain': 'path1', 'Ivory blue': 'path3', 'Periwinkle': 'stoneEdge'},
 'East quay • bronze': {'Pewter blue': 'mooring', 'Frost': 'gilt', 'Twilight': 'rope'},
 'East quay • harbor': {'Twilight': 'iron', 'Spray': 'lamp', 'Pewter blue': 'iron', 'Ivory blue': 'gilt'},
 'Shop to esplanade': {'Periwinkle': 'stepEdge', 'Ivory blue': 'stepStone', 'Twilight': 'iron', 'Pewter blue': 'granite2'},
 'Hull': {'Twilight': 'hullNavy', 'Azure': 'hullMint', 'Ivory blue': 'chalk', 'Frost': 'cloud', 'Blue porcelain': 'deckWood', 'Periwinkle': 'oak', 'Pewter blue': 'bronzeWarm'},
 'Mast': {'Twilight': 'rope', 'Pewter blue': 'deckWood', 'Frost': 'cloud'},
 'Wind': {'Frost': 'cloud', 'Azure': 'sailCoral', 'Periwinkle': 'hullMint', 'Ivory blue': 'chalk'},
}
def flowers(o):
    """꽃·잎 장식: 원본은 파란 계열 두 가지로 뭉쳐 있어 진한 쪽은 잎, 나머지는 꽃으로 나눈다."""
    out, leaf, bloom = [], iter(['leaf', 'olive', 'green', 'laurel', 'leaf', 'olive']), iter(['blush', 'peony', 'daisy'])
    for m in o.data.materials:
        n = base(m.name)
        out.append(next(leaf) if n == 'Pewter blue' else 'snow' if n == 'Ivory blue' else next(bloom))
    return out
def names(o, shop=None):
    if o.name in OLD and not o.name.startswith('Bistro'):
        got = list(OLD[o.name])
    else:
        key = next((k for k in NEW if k in o.name), None)
        if key: got = list(NEW[key])
        elif 'dormer planters' in o.name or 'flower beds' in o.name: got = flowers(o)
        else:
            key = next(k for k in CLAY if o.name.startswith(k))
            got = [CLAY[key][base(m.name)] for m in o.data.materials]
    if shop:
        mp = SHOP[shop]
        isroof = o.name.startswith(('Gables', 'Dormer'))
        res = []
        for i, n in enumerate(got):
            if shop == 'Espresso' and n == 'matcha2' and o.name.startswith('Gables'): n = 'roofD3'
            elif shop == 'Gelateria' and n == 'berry' and isroof: n = 'roofC2'
            elif shop in ('Bistro', 'Espresso', 'Rosette') and n in ('deep', 'spruce', 'rosewood') and o.name.startswith('Gables'): n = mp['roof']
            elif n == 'orange' and 'display' in o.name: n = 'orange'
            else: n = mp.get(n, n)
            res.append(n)
        if shop == 'Espresso' and o.name.startswith('Scalloped'): res = ['awnMint', 'cloud', 'bronzeWarm']
        elif o.name.startswith('Scalloped'): res = [res[0], 'cloud', 'bronzeWarm']
        got = res
    return got

# ---------------------------------------------------------------- 3. 팔레트
GRID, order = 16, {}
def swatch(n):
    if n not in order: order[n] = len(order); assert n in COLOR, n
    i = order[n]; return ((i % GRID + .5) / GRID, (i // GRID + .5) / GRID)

# ---------------------------------------------------------------- 4. 합치기
def add(bm, o, cols, frame, keep=None):
    """기준 좌표(frame)로 옮긴 원본 메시를 bm에 더한다. 면 수는 원본 그대로다."""
    uv = bm.loops.layers.uv.verify()
    T = frame.inverted() @ o.matrix_world
    me = o.data; flip = T.determinant() < 0
    vs = {}
    for p in me.polygons:
        if keep and not keep(o.matrix_world @ p.center): continue
        loop = []
        for i in p.vertices:
            if i not in vs: vs[i] = bm.verts.new(T @ me.vertices[i].co)
            loop.append(vs[i])
        try: f = bm.faces.new(loop[::-1] if flip else loop)
        except ValueError: continue
        f.smooth = p.use_smooth
        q = swatch(cols[min(p.material_index, len(cols) - 1)])
        for l in f.loops: l[uv].uv = q

report = {}
root = bpy.data.collections.new('Export'); S.collection.children.link(root)
mat = bpy.data.materials.new('Palette')
TURN = Matrix.Rotation(pi, 4, 'Z')  # FBX를 Unity가 읽으면 (-x, z, -y)가 되므로 미리 반 바퀴 돌린다
def save(folder, name, parts):
    obs = []
    for sub, bm in parts:
        bm.transform(TURN)
        me = bpy.data.meshes.new(sub); bm.to_mesh(me); bm.free()
        me.set_sharp_from_angle(angle=math.radians(38))
        me.materials.append(mat)
        o = bpy.data.objects.new(sub, me); root.objects.link(o); obs.append(o)
    for o in bpy.context.view_layer.objects: o.select_set(False)
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    path = OUT / 'Models' / folder / (name + '.fbx'); path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='OFF', use_mesh_modifiers=False, bake_anim=False, add_leaf_bones=False)
    pts = [v.co for o in obs for v in o.data.vertices]
    tri = sum(len(p.vertices) - 2 for o in obs for p in o.data.polygons)
    report[name] = dict(tris=tri, min=[round(-max(p.x for p in pts), 3), round(min(p.z for p in pts), 3), round(-max(p.y for p in pts), 3)],
                        max=[round(-min(p.x for p in pts), 3), round(max(p.z for p in pts), 3), round(-min(p.y for p in pts), 3)])
    for o in obs: bpy.data.objects.remove(o, do_unlink=True)
def upos(v): return [round(v.x, 5), round(v.z, 5), round(v.y, 5)]
def rotfree(o):
    """회전·위치만 뺀 좌표(크기는 메시에 굽는다)"""
    l, r, s = o.matrix_world.decompose(); return Matrix.Translation(l) @ r.to_matrix().to_4x4()
def yaw(o): return round(-math.degrees(o.matrix_world.to_euler().z), 3)
by = {o.name: o for o in S.objects}
pick = lambda *pre: [o for o in S.objects if o.type == 'MESH' and o.name.startswith(pre) and not o.name.startswith('Ink')]
layout = dict(source=str(BLEND.name), sha256=sha, camera=camera, shops=[], props=[], pieces=[])

class Kit:
    def __init__(s): s.bm = bmesh.new(); s.uv = s.bm.loops.layers.uv.verify()
    def paint(s, fs, c, smooth=False):
        q = swatch(c)
        for f in fs:
            f.smooth = smooth
            for l in f.loops: l[s.uv].uv = q
    def box(s, x, y, z, w, d, h, c, bev=.012):
        r = bmesh.ops.create_cube(s.bm, size=1); vs = r['verts']
        for v in vs: v.co = Vector((x + v.co.x * w, y + v.co.y * d, z + h / 2 + v.co.z * h))
        fs = {f for v in vs for f in v.link_faces}
        s.paint(fs, c)
        if bev:
            g = bmesh.ops.bevel(s.bm, geom=list({e for f in fs for e in f.edges}), offset=bev, segments=1, affect='EDGES')
            s.paint(g['faces'], c)
    def cyl(s, x, y, z, r1, r2, h, c, n=12, smooth=True):
        r = bmesh.ops.create_cone(s.bm, cap_ends=True, segments=n, radius1=r1, radius2=r2, depth=h, matrix=Matrix.Translation((x, y, z + h / 2)))
        s.paint({f for v in r['verts'] for f in v.link_faces}, c, smooth)
    def text(s, t, size, M, c, depth=.012):
        """한글 글자를 메시로 만든다 (글꼴: UI/Fonts/Jua-Regular.ttf, OFL)"""
        cu = bpy.data.curves.new('t', 'FONT'); cu.body = t; cu.font = FONT; cu.size = size; cu.extrude = depth; cu.resolution_u = 2
        cu.align_x = cu.align_y = 'CENTER'
        o = bpy.data.objects.new('t', cu); S.collection.objects.link(o); bpy.context.view_layer.update()
        me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o, do_unlink=True)
        # 글꼴 줄 높이가 아니라 실제 글자 모양을 가운데에 맞춘다
        xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]
        me.transform(M @ Matrix.Translation((-(min(xs) + max(xs)) / 2, -(min(ys) + max(ys)) / 2, 0)))
        have = set(s.bm.faces); s.bm.from_mesh(me); s.paint(set(s.bm.faces) - have, c); bpy.data.meshes.remove(me)
    def beam(s, a, b, r, c, n=4):
        a, b = Vector(a), Vector(b); d = b - a
        s_ = bmesh.ops.create_cone(s.bm, cap_ends=True, segments=n, radius1=r, radius2=r, depth=d.length, matrix=Matrix.Translation((a + b) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4())
        s.paint({f for v in s_['verts'] for f in v.link_faces}, c)
FONT = bpy.data.fonts.load(str(OUT / 'UI' / 'Fonts' / 'Jua-Regular.ttf'))
FRONT = Matrix.Rotation(pi / 2, 4, 'X')
def face(yaw, *at): return Matrix.Translation(at) @ Matrix.Rotation(yaw, 4, 'Z') @ FRONT
def shop_sign(word, board, side):
    """세로 돌출간판. 정면 -Y, side 쪽 끝에 달린다."""
    k = Kit(); n = len(word); step = .36; h = n * step + .2; x, y, z = side * 2.12, -.62, 2.72
    k.box(x, y, z, .16, .56, h, 'cloud', .02); k.box(x, y, z + .05, .18, .47, h - .1, board, .015)
    for t in (.25, h - .25): k.box(x, -.22, z + t, .05, .36, .05, 'kPoleDark', 0)
    for i, ch in enumerate(word):
        for sgn in (-1, 1): k.text(ch, .40, face(sgn * pi / 2, x + sgn * .093, y, z + h - .1 - step * (i + .5)), 'cloud')
    return k.bm

# 상점 4곳: 몸체와 간판을 나눠 둔다
SIGN = ('Brasserie', 'Bistro • BISTRO', 'Service', 'Gelato • lattice', 'Café • porcelain', 'Cup •')
for shop, id, word, board, side in [('Bistro', 'Bistro', '경양식', 'kRed', -1), ('Rosette', 'Florist', '꽃집', 'kGreen', 1), ('Gelateria', 'Gelateria', '빙수', 'kBlue', -1), ('Espresso', 'CoffeeShop', '커피', 'kInk', 1)]:
    r = by[shop + ' | MOVE']; frame = rotfree(r)
    body, sign = bmesh.new(), bmesh.new()
    for o in r.children_recursive:
        if o.type != 'MESH' or o.name.startswith('Ink'): continue
        add(sign if o.name.startswith(SIGN) else body, o, names(o, shop), frame)
    parts = [('Body', body)]
    if len(sign.faces): parts.append(('Sign', sign))
    parts.append(('KoreanSign', shop_sign(word, board, side)))
    save('Shops', 'Shop_' + id, parts)
    layout['shops'].append(dict(id=id, pos=upos(r.matrix_world.translation), yaw=yaw(r)))

# 나무(꼭대기 잎과 화단 포함), 벤치, 가로등, 화분
beds = by['Street • flower beds']; bedcol = names(beds)
trees = pick('Linden'); centers = {t.name: t.matrix_world.translation.copy() for t in trees}
near = lambda c, t: (Vector((c.x, c.y)) - centers[t].xy).length < 2.6 and not any((Vector((c.x, c.y)) - Vector(q)).length < .5 for q in POTS)
POTS = [(-2.401, -5.99), (-2.551, 1.866), (7.746, 3.343), (-1.657, 3.154)]
for t, n in zip(sorted(trees, key=lambda o: o.name), ['Tree_A', 'Tree_B', 'Tree_Plaza']):
    bm = bmesh.new(); f = Matrix.Translation(centers[t.name])
    add(bm, t, names(t), f); add(bm, beds, bedcol, f, lambda c, t=t: near(c, t.name))
    save('Props', n, [(n, bm)]); layout['props'].append(dict(id=n, pos=upos(centers[t.name]), yaw=0))
for k, q in enumerate(POTS):
    inpot = lambda c, q=q: (Vector((c.x, c.y)) - Vector(q)).length < .5 and c.z < 1.2
    z = min((beds.matrix_world @ beds.data.vertices[i].co).z for p in beds.data.polygons if inpot(beds.matrix_world @ p.center) for i in p.vertices)
    if not k:
        bm = bmesh.new(); add(bm, beds, bedcol, Matrix.Translation((*q, z)), inpot); save('Props', 'Planter', [('Planter', bm)])
    layout['props'].append(dict(id='Planter', pos=upos(Vector((*q, z))), yaw=0))
for pre, n in [('Park bench', 'Bench'), ('Square • gas lamp', 'StreetLamp')]:
    for k, o in enumerate(sorted(pick(pre), key=lambda o: o.name)):
        if not k: bm = bmesh.new(); add(bm, o, names(o), rotfree(o)); save('Props', n, [(n, bm)])
        layout['props'].append(dict(id=n, pos=upos(o.matrix_world.translation), yaw=yaw(o)))

# 바닥·강·카페
I = Matrix.Identity(4)
def lump(folder, n, *pre):
    bm = bmesh.new(); got = pick(*pre); assert got, pre
    for o in got: add(bm, o, names(o), I)
    save(folder, n, [(n, bm)]); layout['pieces'].append(dict(id=n, folder=folder, objects=[o.name for o in got]))
lump('Environment', 'Env_Plaza', 'Town square', 'Raised walk', 'Masonry', 'Quay •', 'Bollards')
lump('Environment', 'Env_EastQuay', 'East quay')
lump('Environment', 'Env_Water', 'Lagoon • ceramic')
lump('Environment', 'Env_WaterGlints', 'Lagoon • light')
lump('Cafe', 'Cafe_Shell', 'Cutaway', 'Bonded', 'Hand set', 'Lantern railing')
lump('Cafe', 'Cafe_Floor', 'Honey limestone')
lump('Cafe', 'Cafe_Walls', 'Window wall', 'Kitchen wall', 'Garden window')
lump('Cafe', 'Cafe_Stairs', 'Staircase')
lump('Cafe', 'Cafe_Steps', 'Shop to esplanade')
y = by['Sail 01 | MOVE']; bm, sw = bmesh.new(), bmesh.new()
for o in y.children_recursive:
    if o.type == 'MESH' and not o.name.startswith('Ink'): add(sw if o.name.startswith('Swells') else bm, o, names(o), rotfree(y))
save('Props', 'Yacht', [('Boat', bm), ('Swells', sw)]); layout['props'].append(dict(id='Yacht', pos=upos(y.matrix_world.translation), yaw=yaw(y)))

# ---------------------------------------------------------------- 5. 테스트 가구 (정면 = -Y, 원점 = 바닥 가운데)
k = Kit()
k.cyl(0, 0, 0, .2, .17, .035, 'fWoodDark'); k.cyl(0, 0, .035, .04, .035, .66, 'fWoodDark', 8)
k.cyl(0, 0, .69, .31, .325, .03, 'fWood', 16); k.cyl(0, 0, .72, .325, .315, .025, 'fMarble', 16)
k.cyl(0, 0, .745, .045, .055, .07, 'fMint', 10); k.cyl(0, 0, .815, .02, .07, .07, 'herb', 7, False)
save('Furniture', 'Furn_Table', [('Table', k.bm)])
k = Kit()
for a in (-1, 1):
    k.box(a * .17, -.17, 0, .045, .045, .42, 'fWoodDark', .006); k.box(a * .17, .18, 0, .045, .045, .86, 'fWood', .006)
k.box(0, 0, .42, .42, .42, .045, 'fWood'); k.box(0, -.01, .465, .37, .35, .045, 'fPink', .016)
k.box(0, .18, .72, .38, .035, .13, 'fWood', .01); k.box(0, .18, .56, .34, .028, .06, 'fWood', .008)
save('Furniture', 'Furn_Chair', [('Chair', k.bm)])
k = Kit()
k.box(0, .02, 0, 1.92, .5, .08, 'fWoodDark'); k.box(0, .02, .08, 1.94, .54, .8, 'fCream')
for i in range(5): k.box((i - 2) * .376, -.262, .16, .31, .03, .62, 'fMint' if i % 2 == 0 else 'fMarble', .01)
k.box(0, 0, .88, 2.02, .63, .06, 'fWood', .016)
k.box(-.68, 0, .94, .34, .3, .03, 'fMarble'); k.cyl(-.68, 0, .97, .13, .1, .07, 'fWood', 10); k.box(.66, .02, .94, .25, .2, .13, 'fPink', .02); k.box(.66, -.07, 1.06, .22, .03, .12, 'fDark', .008)
save('Furniture', 'Furn_Counter', [('Counter', k.bm)])
k = Kit()
k.box(0, .02, 0, .56, .5, .07, 'fWoodDark'); k.box(0, .02, .07, .6, .54, .78, 'fCream'); k.box(0, -.26, .15, .48, .025, .58, 'fMint', .01)
k.box(0, 0, .85, .64, .62, .05, 'fWood', .014)
k.box(0, .05, .9, .5, .42, .06, 'fSteel'); k.box(0, .14, .96, .5, .24, .26, 'fPink', .02); k.box(0, .04, 1.2, .54, .44, .12, 'fPink', .022); k.box(0, -.185, 1.22, .34, .012, .05, 'fGold', .004)
for a in (-.12, .12):
    k.cyl(a, -.06, 1.13, .035, .045, .07, 'fSteel', 8); k.box(a, -.16, 1.135, .03, .14, .025, 'fDark', .005); k.cyl(a, -.06, .96, .03, .042, .06, 'cloud', 8)
for i in range(3): k.cyl((i - 1) * .15, .08, 1.32, .045, .055, .07, 'cloud', 8)
save('Furniture', 'Furn_CoffeeMachine', [('CoffeeMachine', k.bm)])

# ---------------------------------------------------------------- 5-b. 한국 도시 (원본에 없는 추가분, 묶음째 끌 수 있다)
layout['korea'] = []
def city(n, k, *places):
    save('Korea', n, [(n, k.bm)])
    for x, y, z, w in places: layout['korea'].append(dict(id=n, pos=[x, z, y], yaw=w))
k = Kit()  # 전봇대
k.cyl(0, 0, 0, .13, .085, 6.6, 'kPole', 10)
for i in range(4): k.cyl(0, 0, .35 + i * .22, .136, .134, .11, 'kYellow' if i % 2 == 0 else 'kInk', 10)
k.box(0, 0, 6.15, 1.3, .09, .09, 'kPoleDark', 0); k.box(0, 0, 5.6, .95, .08, .08, 'kPoleDark', 0)
for x in (-.58, -.2, .2, .58): k.cyl(x, 0, 6.24, .045, .03, .14, 'cloud', 6)
k.cyl(.3, .0, 4.75, .19, .19, .55, 'kPoleDark', 10); k.box(-.17, 0, 2.1, .2, .26, .42, 'kRoofEdge', .01); k.box(.02, -.15, 1.35, .24, .02, .34, 'cloud', 0)
for z in (2.9, 3.4, 3.9): k.box(0, 0, z, .42, .04, .04, 'kPoleDark', 0)
P1, P2 = (-3.72, -2.18, -.49), (3.19, 4.55, -.49)
city('UtilityPole', k, (*P1, -45), (*P2, -45))
k = Kit()  # 전선: 두 전봇대 사이와 건물 쪽
def wire(a, b, sag, n=9):
    a, b = Vector(a), Vector(b); q = [a.lerp(b, i / n) - Vector((0, 0, sag * 4 * (i / n) * (1 - i / n))) for i in range(n + 1)]
    for u, v in zip(q, q[1:]): k.beam(u, v, .014, 'kWire', 3)
d = Vector((1, -1, 0)).normalized()
for off, h, sag in ((-.58, 5.87, .55), (.0, 5.87, .75), (.58, 5.87, .62), (-.35, 5.15, .95), (.3, 5.15, 1.1)):
    wire(Vector(P1[:2] + (0,)) + d * off + Vector((0, 0, h)), Vector(P2[:2] + (0,)) + d * off + Vector((0, 0, h)), sag)
for a, b in ((P1, (-4.4, -4.9, 4.45)), (P1, (-4.4, .3, 4.8)), (P2, (.7, 5.1, 4.75)), (P2, (6.0, 5.1, 4.45))): wire((a[0], a[1], 5.2), b, .35, 6)
city('PowerLines', k, (0, 0, 0, 0))
k = Kit()  # 포장마차
for x in (-.82, .82):
    for y in (-.5, .5): k.cyl(x, y, 0, .03, .03, 2.0, 'cloud', 6)
    k.cyl(x * .8, .34, 0, .2, .2, .08, 'kInk', 10)
k.box(0, .1, .3, 1.6, .85, .5, 'kRed'); k.box(0, .05, .8, 1.72, 1.0, .06, 'fSteel'); k.box(0, -.34, .42, 1.3, .02, .28, 'cloud', 0)
k.text('떡볶이 어묵', .23, face(0, 0, -.365, .56), 'kRedDark')
for i in range(8): k.box(-.8 + i * .2286, -.02, 2.0, .2286, 1.3, .07, 'kRed' if i % 2 == 0 else 'cloud', 0)
for i in range(8): k.box(-.8 + i * .2286, -.67, 1.82, .2286, .03, .2, 'kRed' if i % 2 == 0 else 'cloud', 0)
k.box(0, .6, .8, 1.66, .02, 1.2, 'pinkSoft', 0)
k.box(-.42, .0, .86, .58, .5, .09, 'fSteel'); k.box(-.42, .0, .93, .5, .42, .03, 'kRed', 0)
for i in range(5): k.box(-.6 + i * .09, .04 * (i % 2), .955, .05, .18, .04, 'cloud', 0)
k.box(.4, .0, .86, .56, .5, .14, 'fSteel'); k.box(.4, .0, .98, .48, .42, .03, 'kTank', 0)
for i in range(4): k.cyl(.24 + i * .1, .02, .98, .008, .008, .34, 'fWood', 4); k.box(.24 + i * .1, .02, 1.06, .05, .05, .1, 'oak', 0)
for x in (-.5, 0, .5): k.cyl(x, -1.02, 0, .13, .11, .34, 'kBlue', 8); k.cyl(x, -1.02, .34, .15, .15, .04, 'kBlue', 8)
k.cyl(.0, -.3, 1.72, .07, .07, .1, 'lamp', 8)
city('Pojangmacha', k, (10.55, -.1, -1.1, 0))
k = Kit()  # 배달 스쿠터
for x in (-.52, .52):
    r = bmesh.ops.create_cone(k.bm, cap_ends=True, segments=14, radius1=.21, radius2=.21, depth=.11, matrix=Matrix.Translation((x, 0, .21)) @ FRONT)
    k.paint({f for v in r['verts'] for f in v.link_faces}, 'kInk')
k.box(.02, 0, .22, .62, .26, .09, 'awnMint', .02); k.box(-.36, 0, .3, .5, .3, .3, 'awnMint', .05); k.box(-.3, 0, .6, .5, .26, .08, 'kInk', .02)
k.box(.4, 0, .26, .1, .36, .56, 'awnMint', .03); k.beam((.5, 0, .25), (.36, 0, 1.0), .035, 'fSteel', 6); k.beam((.36, -.3, 1.0), (.36, .3, 1.0), .025, 'kInk', 6); k.box(.46, 0, .84, .08, .14, .12, 'lamp', .01)
k.box(-.56, 0, .68, .42, .44, .4, 'kRed', .025); k.text('배달', .24, face(0, -.56, -.228, .88), 'cloud')
city('DeliveryScooter', k, (1.2, -8.85, -1.1, 0))
k = Kit()  # 우체통
k.box(0, 0, 0, .34, .3, .08, 'kInk'); k.box(0, 0, .08, .44, .38, .95, 'kRed', .03); k.box(0, 0, 1.0, .48, .42, .1, 'kRedDark', .03); k.box(0, -.2, .8, .3, .02, .05, 'kInk', 0)
k.text('우체통', .13, face(0, 0, -.197, .55), 'cloud')
city('PostBox', k, (6.1, -8.75, -1.1, 0))

# 건물 뒤 도시: 빌라(초록 방수 옥상, 물탱크), 아파트, 산과 타워
def villa(w, d, floors, brick, tank):
    k = Kit(); h = floors * 1.5; k.box(0, 0, 0, w, d, h, brick, 0)
    k.box(0, 0, h, w + .12, d + .12, .3, 'kRoofEdge', 0); k.box(0, 0, h + .3, w - .16, d - .16, .03, 'kRoof', 0)
    k.box(-w * .22, d * .12, h + .3, w * .34, d * .42, .95, 'kRoofEdge', 0); k.box(-w * .22, d * .12, h + 1.25, w * .38, d * .48, .08, 'kRoof', 0)
    k.cyl(w * .24, d * .05, h + .33, .42, .4, .62, tank, 10); k.cyl(w * .24, d * .05, h + .95, .4, .16, .12, tank, 10)
    for f in range(floors):
        for side in range(4):
            L, M = (w, d) if side % 2 == 0 else (d, w); n = max(2, int(L / 1.25))
            for i in range(n):
                u = (i + .5) / n * L - L / 2; a = side * pi / 2; off = M / 2
                for ww, hh, o, c in ((.66, .82, .02, 'cloud'), (.54, .7, .04, 'kGlass')):
                    x, y = u * cos(a) + (off + o / 2) * sin(a), u * sin(a) - (off + o / 2) * cos(a)
                    k.box(x, y, f * 1.5 + .45 + (.82 - hh) / 2, ww if side % 2 == 0 else o, o if side % 2 == 0 else ww, hh, c, 0)
        k.box(0, 0, f * 1.5 + 1.42, w + .05, d + .05, .07, 'kRoofEdge', 0)
    return k
def apart(w, d, floors, no, wall):
    k = Kit(); h = floors * 1.05; k.box(0, 0, 0, w, d, h, wall, 0); k.box(0, 0, h, w * .3, d * .7, .7, 'kAptB', 0); k.box(0, 0, h, w + .08, d + .08, .12, 'cloud', 0)
    n = int(w / .95)
    for f in range(floors):
        for sgn in (-1, 1):
            k.box(0, sgn * (d / 2 + .01), f * 1.05 + .38, w - .5, .03, .52, 'kGlass', 0); k.box(0, sgn * (d / 2 + .03), f * 1.05 + .14, w - .4, .06, .2, 'kAptBand' if f > floors - 4 else 'cloud', 0)
            for i in range(n + 1): k.box(-w / 2 + .25 + i * (w - .5) / n, sgn * (d / 2 + .03), f * 1.05 + .38, .09, .07, .52, wall, 0)
    for sgn in (-1, 1): k.text(no, .95, face(sgn * pi / 2, sgn * (w / 2 + .012), 0, h - 1.3), 'kBlue')
    return k
G = -1.1
k = Kit()  # 뒷골목 바닥
for x, y, w, d in ((-10.95, 2.15, 4.9, 22.6), (1.12, 11.4, 19.15, 4.1)):
    k.box(x, y, -2.5, w, d, 1.36, 'stoneEdge', 0); k.box(x, y, -1.14, w, d, .04, 'kAsphalt', 0)
for i in range(13): k.box(-8.95, -8 + i * 1.35, G, .09, .7, .012, 'kLine', 0)
for i in range(11): k.box(-6.5 + i * 1.5, 9.7, G, .75, .09, .012, 'kLine', 0)
city('BackStreet', k, (0, 0, 0, 0))
city('Villa_A', villa(3.0, 3.1, 5, 'kBrick', 'kTank'), (-11.1, -6.4, G, 0))
city('Villa_B', villa(3.3, 3.0, 6, 'kBrick2', 'kTankB'), (-11.1, -2.5, G, 0), (5.2, 11.6, G, 0))
city('Villa_C', villa(3.2, 2.9, 5, 'kAptA', 'kTank'), (9.0, 11.6, G, 0))
city('Apartment_101', apart(4.6, 2.5, 13, '101', 'kAptA'), (-11.3, 2.4, G, 90))
city('Apartment_102', apart(4.8, 2.5, 12, '102', 'kAptB'), (.2, 11.7, G, 0))
k = Kit()  # 산과 타워
for x, y, r, h, c in ((0, 0, 3.3, 5.2, 'kHill'), (-1.2, -.8, 2.2, 3.4, 'kHill2'), (1.2, .5, 2.1, 3.8, 'kHill2')): k.cyl(x, y, 0, r, r * .28, h, c, 9, False)
k.cyl(0, 0, 5.1, .75, .7, .5, 'cloud', 12); k.cyl(0, 0, 5.6, .26, .2, 6.0, 'cloud', 10)
k.cyl(0, 0, 11.3, .3, .78, .35, 'kPole', 14); k.cyl(0, 0, 11.65, .8, .8, .45, 'kGlass', 14); k.cyl(0, 0, 12.1, .84, .7, .16, 'cloud', 14); k.cyl(0, 0, 12.26, .55, .5, .4, 'kGlass', 12); k.cyl(0, 0, 12.66, .56, .3, .14, 'cloud', 12)
k.cyl(0, 0, 12.8, .13, .1, 1.5, 'kRed', 6); k.cyl(0, 0, 14.3, .08, .06, 1.3, 'cloud', 6); k.cyl(0, 0, 15.6, .05, .02, 1.2, 'kRed', 6)
bmesh.ops.scale(k.bm, vec=(1, 1, .84), verts=k.bm.verts)
city('TowerHill', k, (-10.2, 10.4, G, 0))

# ---------------------------------------------------------------- 6. 팔레트 저장
CELL = 8; W = GRID * CELL
img = bpy.data.images.new('Palette', W, W); px = [1.] * (W * W * 4)
for n, i in order.items():
    for yy in range(CELL):
        for xx in range(CELL):
            o = ((i // GRID * CELL + yy) * W + i % GRID * CELL + xx) * 4; px[o:o + 3] = COLOR[n]
img.pixels = px; img.filepath_raw = str(OUT / 'Textures' / 'Palette.png'); img.file_format = 'PNG'; img.save()
layout['models'] = report; layout['palette'] = order
(OUT / 'Data' / 'SceneLayout.json').write_text(json.dumps(layout, ensure_ascii=False, indent=1), encoding='utf8')
assert hashlib.sha256(BLEND.read_bytes()).hexdigest() == sha
print('COLORS', len(order), 'TOTAL TRIS', sum(v['tris'] for v in report.values()))
for n, v in report.items(): print(n, v)
