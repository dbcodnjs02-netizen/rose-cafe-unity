"""UI 그림을 그린다: python3 Tools/make_ui.py Assets/RoseCafe/UI/Sprites"""
import sys, math
from pathlib import Path
from PIL import Image, ImageDraw
out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
K = 4
def canvas(n): im = Image.new('RGBA', (n * K, n * K), (255, 255, 255, 0)); return im, ImageDraw.Draw(im)
def save(im, name): im.resize((im.width // K, im.height // K), Image.LANCZOS).save(out / (name + '.png'))
W = (255, 255, 255, 255); BR = (110, 74, 56, 255)
s = lambda *v: [x * K for x in v]
im, d = canvas(96); d.rounded_rectangle(s(1, 1, 95, 95), 40 * K, fill=W); save(im, 'Round')
im, d = canvas(96); d.ellipse(s(1, 1, 95, 95), fill=W); save(im, 'Circle')
def poly(d, pts, c): d.polygon([(x * K, y * K) for x, y in pts], fill=c)
im, d = canvas(96)                                                  # 금화
d.ellipse(s(8, 8, 88, 88), fill=(214, 150, 48, 255)); d.ellipse(s(8, 4, 88, 84), fill=(255, 205, 92, 255)); d.ellipse(s(20, 16, 76, 72), fill=(246, 183, 66, 255))
d.arc(s(34, 28, 62, 58), 20, 340, fill=(255, 238, 190, 255), width=7 * K); save(im, 'Coin')
im, d = canvas(96)                                                  # 보석
poly(d, [(26, 16), (70, 16), (90, 40), (48, 86), (6, 40)], (240, 128, 160, 255)); poly(d, [(26, 16), (34, 40), (6, 40)], (255, 176, 196, 255))
poly(d, [(26, 16), (70, 16), (62, 40), (34, 40)], (255, 204, 216, 255)); poly(d, [(34, 40), (62, 40), (48, 86)], (247, 150, 176, 255)); save(im, 'Gem')
im, d = canvas(96)                                                  # 퀘스트
d.rounded_rectangle(s(20, 10, 76, 86), 8 * K, fill=W); d.rounded_rectangle(s(34, 4, 62, 20), 6 * K, fill=BR)
for k, y in enumerate((34, 50, 66)):
    d.ellipse(s(28, y - 4, 36, y + 4), fill=(240, 150, 120, 255)); d.rounded_rectangle(s(42, y - 3, 68 - 6 * (k % 2), y + 3), 3 * K, fill=BR)
save(im, 'Quest')
im, d = canvas(96)                                                  # 꾸미기(의자와 화분 대신 붓)
d.line(s(78, 14, 46, 50), fill=BR, width=13 * K); d.ellipse(s(71.5, 7.5, 84.5, 20.5), fill=BR)
poly(d, [(38, 44), (52, 58), (42, 68), (28, 54)], (255, 224, 160, 255)); d.ellipse(s(14, 50, 44, 82), fill=W); poly(d, [(18, 60), (34, 52), (40, 72), (10, 88)], W); save(im, 'Brush')
im, d = canvas(96)                                                  # 상점
for i in range(4): d.pieslice(s(10 + 19 * i, 28, 29 + 19 * i, 50), 0, 180, fill=W if i % 2 else (255, 190, 196, 255))
for i in range(4): d.rectangle(s(10 + 19 * i, 14, 29 + 19 * i, 39), fill=W if i % 2 else (255, 190, 196, 255))
d.rectangle(s(16, 52, 80, 84), fill=W); d.rounded_rectangle(s(24, 58, 42, 84), 3 * K, fill=BR); d.rounded_rectangle(s(50, 58, 73, 74), 3 * K, fill=(150, 214, 196, 255)); save(im, 'Store')
im, d = canvas(96)                                                  # 회전
d.arc(s(16, 16, 80, 80), -60, 215, fill=W, width=11 * K); poly(d, [(46, 4), (82, 14), (56, 40)], W); save(im, 'Rotate')
im, d = canvas(96); d.line(s(18, 50, 40, 72, 78, 24), fill=W, width=14 * K, joint='curve')
for x, y in ((18, 50), (78, 24)): d.ellipse(s(x - 7, y - 7, x + 7, y + 7), fill=W)
save(im, 'Check')
im, d = canvas(96)
for a, b in (((24, 24), (72, 72)), ((72, 24), (24, 72))):
    d.line(s(*a, *b), fill=W, width=13 * K)
    for x, y in (a, b): d.ellipse(s(x - 6.5, y - 6.5, x + 6.5, y + 6.5), fill=W)
save(im, 'Close')
im, d = canvas(96); d.rounded_rectangle(s(12, 20, 84, 40), 6 * K, fill=W); d.rounded_rectangle(s(18, 44, 78, 82), 6 * K, fill=W); d.rounded_rectangle(s(36, 52, 60, 60), 4 * K, fill=BR); save(im, 'Box')
im, d = canvas(96)
poly(d, [(48 + (40 if i % 2 == 0 else 19) * math.sin(i * math.pi / 5), 50 - (40 if i % 2 == 0 else 19) * math.cos(i * math.pi / 5)) for i in range(10)], W); save(im, 'Star')
# 서가: 펼친 책
im, d = canvas(96)
poly(d, [(8, 26), (46, 20), (46, 80), (8, 84)], W); poly(d, [(50, 20), (88, 26), (88, 84), (50, 80)], W)
for y in (36, 48, 60): d.line(s(16, y, 38, y - 3), fill=BR, width=3 * K); d.line(s(58, y - 3, 80, y), fill=BR, width=3 * K)
save(im, 'Book')
# 하트와 단골 도감(발바닥)
im, d = canvas(96)
poly(d, [(48 + 2.55 * 16 * math.sin(t) ** 3, 44 - 2.55 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))) for t in [k * math.pi / 60 for k in range(120)]], W); save(im, 'Heart')
im, d = canvas(96)
d.ellipse(s(26, 44, 70, 84), fill=W)
for x, y, w in ((8, 34, 18), (27, 12, 19), (50, 12, 19), (70, 34, 18)): d.ellipse(s(x, y, x + w, y + w * 1.35), fill=W)
save(im, 'Paw')
im, d = canvas(96)                                                  # 노트 (Bestseller 노트: 책갈피 달린 공책)
d.rounded_rectangle(s(18, 8, 80, 88), 8 * K, fill=W); d.rectangle(s(18, 8, 30, 88), fill=(236, 214, 200, 255))
for y in (32, 46, 60): d.rounded_rectangle(s(38, y - 3, 70, y + 3), 3 * K, fill=BR)
poly(d, [(58, 8), (72, 8), (72, 30), (65, 24), (58, 30)], (240, 128, 120, 255)); save(im, 'Note')
im, d = canvas(96)                                                  # 직원 (앞치마)
d.line(s(34, 10, 30, 30), fill=W, width=7 * K); d.line(s(62, 10, 66, 30), fill=W, width=7 * K)
d.rounded_rectangle(s(28, 26, 68, 46), 6 * K, fill=W); poly(d, [(24, 42), (72, 42), (80, 88), (16, 88)], W)
d.rounded_rectangle(s(36, 58, 60, 74), 4 * K, fill=(150, 214, 196, 255)); d.line(s(14, 46, 82, 46), fill=W, width=6 * K); save(im, 'Staff')
