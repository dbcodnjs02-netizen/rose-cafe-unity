/* =========================================================
 * Bookstair에서 새로 넣은 책 다섯 권 — 짧은 판
 *
 * 다섯 권 모두 단골 후보 퀴즈에 나오는 책이고, 저작권이 끝난 원작이다.
 *   이상한 나라의 앨리스(1865), 오만과 편견(1813), 셜록 홈즈의 모험 「빨간 머리 연맹」(1891),
 *   프랑켄슈타인(1818), 소크라테스의 변명(기원전 4세기)
 * 장면 글은 원작의 줄거리를 바탕으로 새로 썼다. 원문이나 기존 번역문을 옮긴 것이 아니다.
 *
 * 형식은 북카페 타이쿤 books.js와 같다(책 한 권 = 선택 순간 5개, 숨은 장면 1개, 감정 선택 2번).
 * 인물(CAST)과 배경(BACKGROUNDS)도 art.js와 같은 방식이고, 옷(OUTFITS)은 장면에만 쓴다.
 * Tools/export_books.cjs와 Tools/export_story_art.sh가 타이쿤의 두 권과 함께 읽는다.
 * ========================================================= */
(function (root, factory) {
  const api = factory();
  if (typeof module === 'object' && module.exports) module.exports = api;
  else root.ExtraBooks = api;
})(globalThis, function () {
  'use strict';

  /* ── 그림 도구 (art.js와 같은 모양) ── */
  const INK = '#3e2723';
  const svg = (w, h, body, fit = 'xMidYMax meet') => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" preserveAspectRatio="${fit}" aria-hidden="true"><g stroke="${INK}" stroke-width="3" stroke-linejoin="round" stroke-linecap="round">${body}</g></svg>`;
  const rect = (x, y, w, h, fill, extra = '') => `<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="${fill}" ${extra}/>`;
  const path = (d, fill = 'none', extra = '') => `<path d="${d}" fill="${fill}" ${extra}/>`;
  const ell = (x, y, rx, ry, fill, extra = '') => `<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" fill="${fill}" ${extra}/>`;
  const NO = 'stroke="none"';
  const thin = (c, w = 2) => `stroke="${c}" stroke-width="${w}"`;
  const times = (n, f) => Array.from({ length: n }, (_, i) => f(i)).join('');
  const scene = (body) => svg(800, 420, body, 'xMidYMax slice');
  const cloud = (x, y, s) => path(`M${x} ${y}q${6 * s}-${24 * s} ${30 * s}-${18 * s}q${16 * s}-${24 * s} ${40 * s}-${2 * s}q${26 * s} 0 ${22 * s} ${20 * s}z`, '#fffdf6', NO);
  const tree = (x, y, s, leaf = '#4f8a5b', trunk = '#7d5b41') => rect(x - 9 * s, y - 60 * s, 18 * s, 60 * s, trunk) + ell(x, y - 92 * s, 46 * s, 48 * s, leaf) + path(`M${x - 22 * s} ${y - 96 * s}q10 ${-16 * s} 24 ${-10 * s}`, 'none', thin('#fff6', 4));
  const flower = (x, y, c) => path(`M${x} ${y}v16`, 'none', thin('#3f7a48', 3)) + times(5, (i) => ell(x + 7 * Math.cos(i * 1.257), y + 7 * Math.sin(i * 1.257), 5, 5, c, thin(INK, 1.5))) + ell(x, y, 3.5, 3.5, '#fcefb4', thin(INK, 1.5));
  const heart = (x, y, s, c) => path(`M${x} ${y + 10 * s}q${-14 * s}-${10 * s} ${-12 * s}-${20 * s}q${4 * s}-${8 * s} ${12 * s}-${2 * s}q${8 * s}-${6 * s} ${12 * s} ${2 * s}q${2 * s} ${10 * s}-${12 * s} ${20 * s}z`, c, thin(INK, 2));
  const column = (x, top, h, c = '#f3ead6') => rect(x - 22, top + 14, 44, h - 14, c) + rect(x - 30, top, 60, 16, c) + rect(x - 30, top + h, 60, 12, c) + times(3, (i) => path(`M${x - 12 + i * 12} ${top + 18}V${top + h - 2}`, 'none', thin('#cbbd9e', 2)));
  const windowPane = (x, y, w, h, sky, frame = '#fffaf3') => rect(x, y, w, h, sky) + path(`M${x + w / 2} ${y}V${y + h}M${x} ${y + h / 2}H${x + w}`, 'none', thin(frame, 5)) + rect(x - 6, y + h, w + 12, 10, frame);
  const floorBoards = (c, line) => rect(0, 310, 800, 110, c) + path('M0 345H800M0 383H800M130 310V345M420 345V383M610 310V345M240 383V420M700 383V420', 'none', thin(line, 2));
  const fireplace = (x) => rect(x, 190, 150, 120, '#a5533f') + rect(x + 30, 226, 90, 84, '#3a2a24') + path(`M${x + 50} 306q14-40 26-6q8-30 22 6z`, '#f3a64a') + rect(x - 10, 180, 170, 14, '#6e4f38');
  const mountains = (c1, c2, snow) => path('M0 300L150 120L270 260L400 90L560 270L680 150L800 280V420H0Z', c1) + path('M330 170L400 90L470 170L440 160L410 178L380 158Z', snow, NO) + path('M110 168L150 120L190 168L165 160L148 172Z', snow, NO) + path('M640 196L680 150L720 196L700 190L682 200Z', snow, NO) + path('M0 330L200 260L420 320L620 250L800 320V420H0Z', c2);

  /* ── 배경 (800 × 420, 아래 110이 바닥) ── */
  const BACKGROUNDS = {
    // 이상한 나라의 앨리스
    'alice-bank': () => scene(rect(0, 0, 800, 420, '#cfe9f2', NO) + cloud(120, 80, 1.4) + cloud(520, 60, 1.2) + path('M0 260Q260 220 520 250T800 236V420H0Z', '#9fd39a') + path('M0 300Q400 280 800 300V330Q400 312 0 330Z', '#8fc3dc') + tree(130, 300, 1.6, '#5f9e6a') + rect(0, 330, 800, 90, '#86c482', NO) + ell(620, 344, 46, 16, '#3a2a24') + path('M574 344q46-30 92 0', 'none', thin('#5f4430', 4)) + flower(300, 360, '#fffaf3') + flower(450, 372, '#f7d154') + flower(720, 366, '#fffaf3')),
    'alice-hole': () => scene(rect(0, 0, 800, 420, '#4a3428', NO) + rect(160, 0, 480, 420, '#6b4c38', NO) + times(3, (i) => rect(180, 40 + i * 120, 120, 70, '#8a6446') + rect(500, 70 + i * 120, 120, 70, '#8a6446')) + times(3, (i) => ell(214, 92 + i * 120, 14, 18, '#f3a64a') + ell(260, 94 + i * 120, 12, 16, '#d6e9f7') + rect(530, 110 + i * 120, 22, 30, '#f3ead6') + rect(570, 104 + i * 120, 18, 36, '#a5533f')) + times(8, (i) => path(`M${330 + i * 20} ${30 + (i % 3) * 60}v60`, 'none', thin('#a08066', 3))) + ell(400, 400, 200, 40, '#3a2a24', NO)),
    'alice-hall': () => scene(rect(0, 0, 800, 420, '#d9c6e0', NO) + rect(0, 0, 800, 24, '#7a5f8a') + times(5, (i) => rect(40 + i * 140, 90, 80, 220, '#8a6446') + ell(104 + i * 140, 210, 6, 6, '#f0c541')) + rect(640, 60, 160, 250, '#b0607a') + path('M660 60q10 120 0 250M700 60q-10 120 0 250M740 60q10 120 0 250M780 60q-10 120 0 250', 'none', thin('#8a4060', 3)) + rect(710, 262, 40, 48, '#5a3d2b') + ell(742, 288, 3, 3, '#f0c541') + floorBoards('#a98560', '#7d5b41') + path('M300 250h200v10H300z', '#dfeef6') + path('M320 260v50M480 260v50', 'none', thin('#9fb8c6', 6)) + path('M392 240l8-8l8 8l-8 4z', '#f0c541')),
    'alice-forest': () => scene(rect(0, 0, 800, 420, '#a9cfa0', NO) + times(6, (i) => rect(20 + i * 140, 0, 34, 320, i % 2 ? '#6a5140' : '#5c4636')) + times(6, (i) => ell(40 + i * 150, 30 + (i % 2) * 20, 120, 60, i % 2 ? '#4f8a5b' : '#5f9e6a', NO)) + rect(0, 310, 800, 110, '#7fb36f', NO) + path('M560 330q30-50 70 0z', '#d8504a') + times(4, (i) => ell(576 + i * 14, 318 - (i % 2) * 6, 4, 4, '#fffaf3', NO)) + rect(592, 330, 12, 22, '#f3ead6') + rect(96, 190, 10, 130, '#8a6446') + path('M106 200h70l14 14l-14 14h-70z', '#f3ead6') + path('M96 240h-70l-14 14l14 14h70z', '#f3ead6') + path('M120 214h44M40 254h44', 'none', thin('#8a6446', 3))),
    'alice-tea': () => scene(rect(0, 0, 800, 420, '#fde9d8', NO) + cloud(560, 70, 1.3) + path('M80 250V140l90-60l90 60v110z', '#f3d9b1') + path('M70 146l100-74l100 74', '#a5533f') + path('M120 84q-10-50 14-60q10 30-2 60M212 84q10-50-14-60q-10 30 2 60', '#c48a52') + rect(0, 250, 800, 170, '#9fd39a', NO) + rect(250, 268, 520, 22, '#fffaf3') + path('M250 290h520l-10 20H260z', '#f3b9b4') + path('M290 310v40M730 310v40', 'none', thin('#8a6446', 6)) + times(6, (i) => path(`M${300 + i * 80} 268q-4-18 12-18h16q14 0 10 18z`, i % 2 ? '#8fa8d8' : '#fffaf3')) + path('M640 268q-2-34 30-34q30 0 28 34z', '#f0c541') + path('M698 246q16 0 10 14', 'none', thin(INK, 3))),
    'alice-court': () => scene(rect(0, 0, 800, 420, '#f6e6d4', NO) + times(8, (i) => rect(i * 100, 0, 50, 310, '#efd2c0', NO)) + rect(0, 0, 800, 26, '#b8323a') + path('M320 310V150q80-60 160 0v160z', '#b8323a') + rect(350, 180, 100, 130, '#d8504a') + heart(400, 120, 2.2, '#d8504a') + rect(560, 220, 220, 90, '#8a6446') + times(4, (i) => heart(600 + i * 50, 196, 1.2, '#d8504a')) + times(5, (i) => heart(60 + i * 50, 70, 1, '#d8504a')) + floorBoards('#c98f7c', '#a5533f')),
    // 오만과 편견
    'pride-ball': () => scene(rect(0, 0, 800, 420, '#f3dcc0', NO) + times(3, (i) => windowPane(80 + i * 260, 70, 120, 190, '#3a4660')) + path('M400 0v40', 'none', thin('#c9901a', 3)) + path('M340 60q60 30 120 0', 'none', thin('#c9901a', 4)) + times(5, (i) => ell(340 + i * 30, 62 + (i % 2 ? 8 : 0), 5, 9, '#fcefb4', NO)) + rect(0, 310, 800, 110, '#b8885e') + path('M0 340H800M0 380H800', 'none', thin('#9a6e48', 2)) + times(8, (i) => path(`M${50 + i * 100} 310l40 110`, 'none', thin('#9a6e48', 2)))),
    'pride-town': () => scene(rect(0, 0, 800, 420, '#dce8ef', NO) + cloud(200, 70, 1.3) + times(4, (i) => { const x = 20 + i * 200, c = ['#e6d3b3', '#c9b0a0', '#d8c8a8', '#cbb79c'][i]; return path(`M${x - 10} 150L${x + 80} 96L${x + 170} 150Z`, '#7a5f5a') + rect(x, 150, 160, 160, c) + rect(x + 20, 180, 40, 46, '#dfe7ea') + rect(x + 100, 180, 40, 46, '#dfe7ea') + rect(x + 64, 240, 34, 70, '#5a3d2b'); }) + rect(0, 310, 800, 110, '#b5a690') + path('M0 350H800M0 390H800', 'none', thin('#9a8c76', 2))),
    'pride-parlor': () => scene(rect(0, 0, 800, 420, '#e7d8c4', NO) + rect(0, 0, 800, 22, '#8a6446') + windowPane(540, 70, 160, 170, '#bcd8e6') + path('M520 60q20 120 0 200h30q-10-100 0-200zM720 60q-20 120 0 200h-30q10-100 0-200z', '#b0607a') + fireplace(90) + rect(110, 120, 110, 50, '#f3ead6') + path('M300 300v-60q0-20 20-20h160q20 0 20 20v60z', '#8fa8d8') + rect(290, 280, 220, 30, '#6f88b8') + floorBoards('#a98560', '#7d5b41')),
    'pride-estate': () => scene(rect(0, 0, 800, 420, '#d8ecf4', NO) + cloud(90, 70, 1.4) + cloud(600, 50, 1.2) + path('M0 220Q400 170 800 220V300H0Z', '#9fd39a') + rect(220, 120, 360, 130, '#e6d3b3') + path('M200 120L400 60L600 120Z', '#8a7a6a') + times(8, (i) => rect(240 + i * 42, 150, 22, 34, '#dfe7ea')) + rect(374, 196, 52, 54, '#7d5b41') + tree(110, 260, 1.2, '#5f9e6a') + tree(700, 262, 1.3, '#4f8a5b') + rect(0, 270, 800, 50, '#8fc3dc', NO) + path('M260 290h280', 'none', thin('#fffaf3', 3)) + rect(0, 310, 800, 110, '#86c482', NO)),
    'pride-garden': () => scene(rect(0, 0, 800, 420, '#fde9d0', NO) + ell(640, 110, 60, 60, '#fff3c9', NO) + path('M0 250Q400 210 800 250V420H0Z', '#9fd39a') + path('M320 420L380 250H420L480 420Z', '#d8c39a') + times(6, (i) => ell(40 + i * 50, 260, 34, 26, '#5f9e6a')) + times(6, (i) => ell(520 + i * 50, 262, 34, 26, '#5f9e6a')) + flower(140, 330, '#f3b9b4') + flower(240, 360, '#fffaf3') + flower(600, 340, '#f3b9b4') + flower(700, 370, '#f7d154')),
    // 셜록 홈즈의 모험
    'holmes-room': () => scene(rect(0, 0, 800, 420, '#a5866a', NO) + rect(0, 0, 800, 22, '#5a3d2b') + windowPane(520, 60, 170, 180, '#b9bfc2') + ell(600, 140, 70, 30, '#d6dadb', `${NO} opacity=".7"`) + fireplace(70) + rect(110, 120, 80, 50, '#efe6d0') + rect(330, 70, 140, 230, '#6e4f38') + times(4, (i) => rect(340, 80 + i * 56, 120, 44, ['#a5533f', '#4f5d8a', '#4f8a5b', '#c9901a'][i])) + path('M240 300v-50q0-30 30-30h20q30 0 30 30v50z', '#7a2f2a') + floorBoards('#7d5b41', '#5a3d2b')),
    'holmes-street': () => scene(rect(0, 0, 800, 420, '#b9bdbf', NO) + ell(200, 80, 260, 50, '#cfd2d3', `${NO} opacity=".8"`) + rect(60, 90, 300, 220, '#8a4a3a') + times(6, (i) => path(`M60 ${110 + i * 34}H360`, 'none', thin('#6e3a2e', 2))) + rect(90, 140, 120, 100, '#e8dcb8') + rect(240, 200, 70, 110, '#3e3a3a') + path('M360 120h60', 'none', thin(INK, 4)) + times(3, (i) => ell(400 + (i - 1) * 16, 140 + (i === 1 ? 14 : 0), 10, 10, '#f0c541')) + rect(460, 110, 300, 200, '#6a6460') + times(2, (i) => rect(490 + i * 140, 150, 90, 80, '#e8dcb8')) + rect(720, 120, 10, 190, '#3e3a3a') + ell(725, 112, 16, 18, '#fcefb4') + rect(0, 310, 800, 110, '#8f8a86') + path('M0 330H800', 'none', thin('#6f6a66', 3))),
    'holmes-vault': () => scene(rect(0, 0, 800, 420, '#3e3a3a', NO) + times(4, (i) => path(`M${i * 220 - 20} 310V140q110-110 220 0v170`, 'none', thin('#5a5450', 10))) + times(12, (i) => rect(20 + (i % 6) * 130, 60 + Math.floor(i / 6) * 90, 110, 40, '#4a4442', thin('#5a5450', 2))) + times(3, (i) => rect(520 + i * 70, 240 - (i % 2) * 40, 64, 70 + (i % 2) * 40, '#8a6446')) + times(3, (i) => path(`M${520 + i * 70} ${264 - (i % 2) * 40}h64`, 'none', thin('#5a3d2b', 3))) + rect(0, 310, 800, 110, '#55504c') + times(8, (i) => path(`M${i * 110} 310v110`, 'none', thin('#46423f', 2))) + path('M300 352h120', 'none', thin('#2a2626', 4))),
    // 프랑켄슈타인
    'frank-lab': () => scene(rect(0, 0, 800, 420, '#5c5550', NO) + times(10, (i) => rect((i % 5) * 170, Math.floor(i / 5) * 80, 160, 70, '#665e58', thin('#4e4844', 2))) + windowPane(560, 50, 150, 190, '#2b3040') + path('M630 70l-20 50h20l-24 60', 'none', thin('#fcefb4', 4)) + rect(120, 250, 300, 24, '#8a6446') + path('M140 274v36M400 274v36', 'none', thin('#5a3d2b', 8)) + times(3, (i) => rect(160 + i * 40, 216, 14, 34, '#f3ead6') + path(`M${167 + i * 40} 206c6 6 4 10 0 10c-4 0-6-4 0-10z`, '#f7b94a')) + times(4, (i) => rect(300 + i * 26, 214 + (i % 2) * 8, 18, 36 - (i % 2) * 8, ['#8fc3a8', '#c9a0d8', '#f3a64a', '#8fa8d8'][i])) + ell(200, 260, 140, 80, '#f3c76a', `${NO} opacity=".12"`) + floorBoards('#4e4844', '#3e3a3a')),
    'frank-geneva': () => scene(rect(0, 0, 800, 420, '#4a4f6a', NO) + mountains('#5f6680', '#4f7a6a', '#e6e9f0') + path('M520 40l-24 60h22l-30 70', 'none', thin('#fcefb4', 4)) + rect(0, 300, 800, 40, '#6f88b8', NO) + times(5, (i) => rect(60 + i * 90, 236, 60, 64, '#c9b79c') + path(`M${54 + i * 90} 236l36-30l36 30z`, '#6e5a5a')) + rect(0, 340, 800, 80, '#6a7a5e', NO)),
    'frank-alps': () => scene(rect(0, 0, 800, 420, '#c9dbe6', NO) + cloud(560, 60, 1.6) + mountains('#9fb1c2', '#dfe8ee', '#fffaf3') + path('M0 320Q400 290 800 320V420H0Z', '#eef4f8') + path('M100 360l60-10M300 380l80-14M560 370l90-12', 'none', thin('#b9cbd8', 4))),
    'frank-hut': () => scene(rect(0, 0, 800, 420, '#3e3a44', NO) + times(9, (i) => path(`M${i * 100} 0V310`, 'none', thin('#4e4854', 6))) + windowPane(560, 70, 160, 150, '#1f2433') + ell(640, 120, 26, 26, '#fcefb4', NO) + rect(100, 240, 320, 22, '#6e4f38') + path('M120 262v48M400 262v48', 'none', thin('#4a3428', 8)) + path('M180 240q60-40 160 0', '#9a948e') + rect(140, 214, 14, 26, '#f3ead6') + ell(260, 250, 160, 90, '#f3c76a', `${NO} opacity=".1"`) + floorBoards('#4a4040', '#3a3232')),
    'frank-ice': () => scene(rect(0, 0, 800, 420, '#9fb4c6', NO) + ell(620, 90, 50, 50, '#f3f6f8', NO) + path('M0 300L120 240L240 290L380 230L520 280L660 220L800 270V420H0Z', '#e6eef4') + path('M440 300V60', 'none', thin('#5a3d2b', 8)) + path('M440 80h-120l120 120z', '#f3ead6') + path('M300 300h300l-30 40H330z', '#6e4f38') + rect(0, 330, 800, 90, '#f3f6f8', NO) + path('M80 360l70-8M620 380l90-10', 'none', thin('#c4d4e0', 4))),
    // 소크라테스의 변명
    'soc-court': () => scene(rect(0, 0, 800, 420, '#d8ecf4', NO) + cloud(160, 70, 1.4) + path('M60 110L400 40L740 110Z', '#f3ead6') + rect(60, 110, 680, 20, '#e6dcc4') + times(5, (i) => column(120 + i * 140, 130, 150)) + times(3, (i) => rect(0, 300 + i * 18, 800, 18, i % 2 ? '#d8cbb0' : '#e6dcc4', thin('#cbbd9e', 2))) + rect(0, 354, 800, 66, '#cbbd9e', NO)),
    'soc-dusk': () => scene(rect(0, 0, 800, 420, '#f3b98a', NO) + ell(620, 250, 70, 70, '#fde3b4', NO) + path('M60 110L400 40L740 110Z', '#e6cfae') + rect(60, 110, 680, 20, '#d8c0a0') + times(5, (i) => column(120 + i * 140, 130, 150, '#e6cfae')) + times(3, (i) => rect(0, 300 + i * 18, 800, 18, i % 2 ? '#c9ad8a' : '#d8c0a0', thin('#b89c7a', 2))) + rect(0, 354, 800, 66, '#b89c7a', NO)),
  };

  /* ── 장면에만 쓰는 옷 ── */
  const coat = (id, color, inner, pants, shoes = '#2a2224') => ({ id, top: { kind: 'cardigan', color, inner }, bottom: { kind: 'pants', color: pants }, shoes: { kind: 'sneaker', color: shoes } });
  const gown = (id, color, ribbon, more = {}) => ({ id, top: { kind: 'dress', color, puff: true, ribbon, ...more }, shoes: { kind: 'maryjane', color: '#8a6446' }, socks: true });
  const OUTFITS = [
    gown('st-queen', '#c8323c', '#f0c541', { tiered: true }),
    gown('st-regency', '#eef2f8', '#8fa8d8', { collar: true }),
    gown('st-muslin', '#f6e2c8', '#c98f7c'),
    gown('st-toga', '#f3ead6', '#c9b79c'),
    coat('st-hatter', '#5a4a7a', '#f6efe2', '#3e3a4a'),
    coat('st-gent', '#2f3442', '#fffaf3', '#2f3442'),
    coat('st-redcoat', '#b8323a', '#fffaf3', '#f3ead6'),
    coat('st-tweed', '#7a6a55', '#fffaf3', '#5a4e40'),
    coat('st-plain', '#4a4440', '#e8dcc8', '#3e3a3a'),
    coat('st-sea', '#2f3f6e', '#fffaf3', '#2f3f6e'),
    coat('st-rags', '#5c5a4a', '#8a8470', '#4a4838', '#3a3628'),
  ];

  /* ── 등장인물 ── */
  const human = (gender, hairStyle, hairColor, outfit, more = {}) => ({ species: 'human', gender, skin: '#fde6dc', eyes: 'round', mouth: 'smile', hairStyle, hairColor, outfit, hat: 'none', ...more });
  const plush = (species, skin, color, more = {}) => ({ species, skin, gender: 'm', eyes: 'dot', mouth: 'smile', outfit: 'apron', hair: '#3b2a22', color, ...more });
  const bottle = svg(80, 120, rect(30, 10, 20, 22, '#c9a0d8') + path('M24 32h32l10 30v46q0 8-8 8H22q-8 0-8-8V62z', '#d6e9f7') + rect(16, 70, 48, 26, '#fffaf3') + path('M24 80h32M24 88h22', 'none', thin('#a5533f', 2)));
  const paper = svg(110, 130, path('M10 10h90v110H10z', '#fffaf3') + path('M24 30h62M24 46h62M24 62h48M24 78h62M24 94h40', 'none', thin('#7d5b41', 3)) + ell(80, 108, 12, 8, '#b8323a'));
  const letter = svg(120, 90, path('M8 14h104v66H8z', '#fffaf3') + path('M8 14l52 38l52-38', 'none') + ell(60, 52, 10, 8, '#b0607a'));
  const CAST = {
    // 앨리스
    rabbit: { name: '하얀 토끼', look: plush('rabbit', '#fffaf3', '#c9a0d8', { eyes: 'round', mouth: 'open' }) },
    cheshire: { name: '체셔 고양이', look: plush('cat', '#c9a0d8', '#f3b9b4', { eyes: 'smile', mouth: 'cat' }) },
    hatter: { name: '모자 장수', look: human('m', 'shadow', '#a0623a', 'st-hatter', { hat: 'cowboy', mouth: 'open' }) },
    hare: { name: '삼월 토끼', look: plush('rabbit', '#c48a52', '#9fd8b0', { eyes: 'sparkle', mouth: 'open' }) },
    queen: { name: '하트 여왕', look: human('f', 'bun', '#2a2224', 'st-queen', { mouth: 'open', eyes: 'round' }) },
    sister: { name: '언니', look: human('f', 'long', '#d9a85a', 'st-muslin', { eyes: 'smile' }) },
    bottle: { name: '“나를 마셔요” 병', svg: () => bottle },
    // 오만과 편견
    jane: { name: '제인', look: human('f', 'bun', '#d9a85a', 'st-regency', { eyes: 'smile' }) },
    darcy: { name: '다아시', look: human('m', 'dandy', '#2a2224', 'st-gent', { mouth: 'dot' }) },
    wickham: { name: '위컴', look: human('m', 'regent', '#7a4a30', 'st-redcoat', { eyes: 'smile' }) },
    letter: { name: '다아시의 편지', svg: () => letter },
    // 셜록 홈즈
    holmes: { name: '셜록 홈즈', look: human('m', 'slick', '#2a2224', 'st-tweed', { mouth: 'dot' }) },
    wilson: { name: '윌슨 씨', look: human('m', 'shortperm', '#d0502a', 'st-plain', { skin: '#f8d8c4' }) },
    clay: { name: '점원', look: human('m', 'pomade', '#4a3428', 'st-plain', { eyes: 'smile' }) },
    banker: { name: '메리웨더 씨', look: human('m', 'parted', '#9a8f84', 'st-gent', { mouth: 'open' }) },
    notice: { name: '연맹 해산 공고', svg: () => paper },
    // 프랑켄슈타인
    creature: { name: '그', look: human('m', 'shadow', '#2a2224', 'st-rags', { skin: '#c9d1b8', eyes: 'droopy', mouth: 'dot' }) },
    elizabeth: { name: '엘리자베스', look: human('f', 'longperm', '#d9a85a', 'st-regency', { eyes: 'round' }) },
    walton: { name: '월턴 선장', look: human('m', 'ivy', '#7a4a30', 'st-sea') },
    // 소크라테스의 변명
    meletus: { name: '멜레토스', look: human('m', 'gyle', '#2a2224', 'st-toga', { mouth: 'open' }) },
    crito: { name: '크리톤', look: human('m', 'parted', '#e7e2da', 'st-toga', { eyes: 'droopy' }) },
  };

  /* ── 책 ── */
  const alice = {
    id: 'alice',
    title: '이상한 나라의 앨리스',
    author: '루이스 캐럴',
    year: 1865,
    play: '환상극',
    role: '하얀 토끼를 따라 굴에 떨어진 아이',
    color: '#7a6fb0',
    intro: '시계를 든 토끼를 따라갔다가, 몸이 커졌다 작아지는 뒤죽박죽 나라를 헤맨다.',
    notice: '',
    pages: 3,
    hud: 'map',
    places: ['강둑', '굴 아래 복도', '숲', '모자 장수의 정원', '여왕의 법정'],
    emotions: ['호기심', '당혹감', '자신감'],
    themes: { '낯선 나라': '굴 아래, 말도 규칙도 뒤죽박죽인 나라를 헤매요', 재판: '판결부터 내리고 증거는 나중에 보는 엉터리 재판이에요' },
    mood: '나른한 오후 풀밭에서 졸다가, 작은 굴 속으로 한없이 떨어지는 장면',
    start: 'a1',
    scenes: {
      a1: {
        title: '강둑의 오후', bg: 'alice-bank', fx: '', hud: { place: 0 },
        cast: [['sister', 14, { face: 'idle' }], ['me', 34], ['rabbit', 58, { face: 'talk' }]],
        spots: { hole: { x: 70, y: 74, w: 18, h: 14 } },
        lines: [
          ['', '언니 옆에서 책을 들여다보다 졸음이 쏟아진다. 그림도 대화도 없는 책이다.'],
          ['rabbit', '큰일 났다, 큰일 났어! 늦겠어!'],
          ['', '조끼를 입은 하얀 토끼가 주머니에서 시계를 꺼내 보더니 뛰어간다.'],
          ['', '토끼가 울타리 밑 커다란 굴로 쏙 들어간다.'],
        ],
        prompt: '어떻게 할까?',
        memory: '조끼 입은 토끼가 시계를 보며 굴로 뛰어들었다',
        ask: '심심한 오후에 이상한 걸 보고 앞뒤 생각 없이 따라가 버리는 이야기가 읽고 싶어요.',
        choices: [
          { kind: 'path', label: '토끼를 따라 굴로 뛰어든다', target: 'rabbit', to: 'a2' },
          { kind: 'path', label: '굴 속을 들여다본다', target: 'hole', tag: '굴', to: 'a1b' },
          { kind: 'break', label: '다시 책을 읽는다', target: 'sister', text: '책장을 넘기자 글자가 모두 토끼 발자국으로 바뀐다. 고개를 드니 토끼가 또 시계를 꺼내 보고 있다.' },
        ],
      },
      a1b: {
        title: '끝없는 굴', hidden: true, bg: 'alice-hole', fx: '', hud: { place: 0 },
        cast: [['me', 50, { face: 'worried' }]],
        lines: [
          ['', '몸을 기울이자 발이 미끄러진다. 굴은 우물처럼 곧장 아래로 꺼진다.'],
          ['', '당신은 천천히, 아주 천천히 떨어진다. 벽 찬장에 잼 병이 보인다.'],
          ['', '“오렌지 마멀레이드.” 집어 보니 빈 병이다.'],
          ['me', '이러다 지구 반대편까지 떨어지는 거 아냐?'],
        ],
        next: 'a2',
        memory: '천천히 떨어지며 벽 찬장의 빈 잼 병을 집어 보았다',
        ask: '어딘가로 아주 오래 떨어지면서 별생각을 다 하게 되는, 그런 장면이 나오는 책 있을까요?',
      },
      a2: {
        title: '작은 문', bg: 'alice-hall', fx: '', hud: { place: 1 },
        cast: [['me', 28], ['bottle', 50, { bottom: 30, size: 7 }]],
        spots: { door: { x: 86, y: 60, w: 10, h: 16 } },
        lines: [
          ['', '쿵. 긴 복도에 문이 잔뜩 있지만 모두 잠겨 있다.'],
          ['', '커튼 뒤에서 손바닥만 한 문을 찾았다. 그 너머로 눈부신 정원이 보인다.'],
          ['', '하지만 당신은 너무 크다. 유리 탁자에 병이 하나 놓였다.'],
          ['', '꼬리표에 “나를 마셔요”라고 쓰여 있다.'],
        ],
        prompt: '정원에 들어가려면?',
        memory: '“나를 마셔요” 병을 마시고 손바닥만 한 문 앞에 섰다',
        ask: '들어가고 싶은 곳이 있는데 제 몸이 안 맞았어요. 커졌다 작아졌다 하면서 애쓰는 이야기를 찾아요.',
        choices: [
          { kind: 'path', label: '병을 마신다', target: 'bottle', tag: '병', to: 'a3' },
          { kind: 'break', label: '문을 억지로 비틀어 연다', target: 'door', tag: '작은 문', text: '손잡이가 엿가락처럼 늘어났다가 처음 모양으로 돌아간다. 문은 여전히 손바닥만 하다.' },
        ],
      },
      a3: {
        title: '나무 위의 고양이', bg: 'alice-forest', fx: '', hud: { place: 2 },
        cast: [['me', 34], ['cheshire', 66, { bottom: 30, size: 15, face: 'happy' }]],
        spots: { right: { x: 18, y: 44, w: 12, h: 10 }, left: { x: 0, y: 54, w: 12, h: 10 } },
        lines: [
          ['', '줄었다 늘었다를 몇 번 하고 나서야, 당신은 숲에 닿았다.'],
          ['me', '여기서 어느 길로 가야 하나요?'],
          ['cheshire', '어디로 가고 싶은지에 따라 다르지.'],
          ['me', '어디든 상관없어요. 어딘가에만 닿으면요.'],
          ['cheshire', '그럼 어느 길로 가도 돼. 오래 걷기만 하면.'],
          ['', '고양이가 꼬리부터 사라진다. 웃음만 허공에 남는다.'],
        ],
        prompt: '어느 쪽으로 갈까?',
        memory: '웃는 고양이가 꼬리부터 사라지고 웃음만 남았다',
        ask: '길을 물었더니 어디로 가고 싶냐고 되묻는 이상한 친구가 나오는 책이요. 마지막엔 웃음만 남고 사라져요.',
        choices: [
          { kind: 'path', label: '모자 장수가 사는 쪽', target: 'right', tag: '모자 장수', to: 'a4' },
          { kind: 'path', label: '삼월 토끼가 사는 쪽', target: 'left', tag: '삼월 토끼', to: 'a4' },
          { kind: 'break', label: '고양이를 따라 나무에 오른다', target: 'cheshire', text: '나뭇가지를 잡는 순간 나무도 꼬리부터 사라진다. 당신은 다시 두 표지판 앞에 서 있다.' },
        ],
      },
      a4: {
        title: '끝나지 않는 차 모임', bg: 'alice-tea', fx: '', hud: { place: 3 },
        cast: [['me', 22], ['hatter', 52, { face: 'talk' }], ['hare', 76, { size: 16 }]],
        lines: [
          ['hatter', '자리 없어! 자리 없어!'],
          ['', '긴 식탁은 텅 비었는데, 둘은 한쪽 끝에 몰려 앉아 있다.'],
          ['hatter', '까마귀와 책상이 닮은 까닭은?'],
          ['me', '…정답이 뭔데요?'],
          ['hatter', '나도 몰라. 시간이랑 싸운 뒤로 여기는 늘 여섯 시야.'],
        ],
        prompt: '지금 내 속마음은…',
        memory: '답 없는 수수께끼를 내는 모자 장수의 차 모임에 앉았다',
        ask: '답이 없는 수수께끼만 내고 늘 같은 시간에 멈춰 있는 차 모임 이야기, 그런 책이 있다고 들었어요.',
        choices: [
          { kind: 'emotion', emotion: '호기심', label: '이 사람들, 대체 뭘 하는 걸까?', to: 'a5', text: '찻잔을 옮겨 앉는 규칙이 궁금해진다.' },
          { kind: 'emotion', emotion: '당혹감', label: '말이 하나도 안 통해.', to: 'a5', text: '대답할 때마다 질문이 하나씩 늘어난다.' },
          { kind: 'emotion', emotion: '자신감', label: '이런 엉터리 모임은 내가 먼저 떠날래.', to: 'a5', text: '당신은 찻잔을 내려놓고 일어선다.' },
        ],
      },
      a5: {
        title: '여왕의 법정', bg: 'alice-court', fx: '', hud: { place: 4 },
        cast: [['queen', 28, { face: 'angry' }], ['me', 56, { face: 'worried' }], ['rabbit', 80, { face: 'talk' }]],
        lines: [
          ['rabbit', '하트 여왕님 납시오! 과자 도둑 재판을 시작합니다!'],
          ['queen', '판결부터 하고, 증거는 나중에!'],
          ['', '그사이 당신의 몸이 슬금슬금 다시 커진다.'],
          ['queen', '저 아이의 목을 베라!'],
        ],
        prompt: '지금 내 속마음은…',
        memory: '판결부터 하라는 여왕 앞에서 몸이 다시 커졌다',
        ask: '말도 안 되는 재판에서 무서운 어른한테 처음으로 맞서는 장면이 있는 책을 찾고 있어요.',
        choices: [
          { kind: 'emotion', emotion: '자신감', label: '당신들은 카드 한 벌일 뿐이야!', to: 'a6', text: '말하는 순간 목소리가 법정을 가득 채운다.' },
          { kind: 'emotion', emotion: '당혹감', label: '왜 다들 이게 이상한 줄 모르지?', to: 'a6', text: '배심원 도마뱀이 열심히 받아 적는다.' },
          { kind: 'emotion', emotion: '호기심', label: '이 나라는 끝까지 이렇게 굴러갈까?', to: 'a6', text: '카드 병정들이 일제히 당신을 돌아본다.' },
        ],
      },
      a6: {
        title: '언니의 무릎', bg: 'alice-bank', fx: '', hud: { place: 0 },
        cast: [['sister', 40, { face: 'talk' }], ['me', 62, { face: 'happy' }]],
        lines: [
          ['', '카드가 한꺼번에 날아올라 당신에게 쏟아진다.'],
          ['sister', '{name}, 일어나. 꽤 오래 잤구나.'],
          ['', '얼굴에 떨어진 건 나뭇잎이었다. 당신은 꿈 이야기를 들려준다.'],
        ],
        next: 'end',
        memory: '깨어 보니 언니 무릎이었고, 쏟아진 카드는 나뭇잎이었다',
      },
    },
    emotionAsks: {
      '호기심+당혹감': '하나도 이해가 안 되는데 이상하게 자꾸 더 보고 싶은 기분이에요.',
      '호기심+자신감': '처음 보는 곳이 궁금했는데, 헤매다 보니 제 목소리도 커졌어요.',
      '당혹감+자신감': '다들 말이 안 통해서 답답했는데, 결국엔 제가 먼저 할 말을 했어요.',
    },
  };

  const pride = {
    id: 'pride',
    title: '오만과 편견',
    author: '제인 오스틴',
    year: 1813,
    play: '연애극',
    role: '롱번 베넷가의 둘째 딸',
    color: '#b0607a',
    intro: '무도회에서 들은 한마디 때문에 한 신사를 오해하고, 편지 한 통으로 다시 알아 간다.',
    notice: '',
    pages: 3,
    hud: 'map',
    places: ['메리턴 무도회장', '메리턴 거리', '헌스퍼드 목사관', '펨벌리', '롱번'],
    emotions: ['자존심', '부끄러움', '설렘'],
    themes: { 첫인상: '무도회에서 들은 한마디로 사람을 다 안다고 믿었어요', 편지: '편지 한 통에 오해가 하나씩 풀려요' },
    mood: '촛불 켠 무도회장, 음악 사이로 누군가의 차가운 한마디가 들리는 장면',
    start: 'p1',
    scenes: {
      p1: {
        title: '메리턴 무도회', bg: 'pride-ball', fx: 'glow', hud: { place: 0 },
        cast: [['me', 26], ['jane', 44, { face: 'talk' }], ['darcy', 76]],
        lines: [
          ['', '무도회장이 술렁인다. 연 수입이 만 파운드라는 신사가 왔다.'],
          ['jane', '{name}, 저분이 다아시 씨래. 아직 한 번도 춤을 안 추셨대.'],
          ['darcy', '참을 만은 하군. 하지만 내 마음이 움직일 만큼은 아니야.'],
          ['', '분명히 들렸다. 당신 이야기다.'],
        ],
        prompt: '어떻게 할까?',
        memory: '무도회에서 다아시가 나를 두고 "참을 만은 하다"고 했다',
        ask: '처음 만난 자리에서 저를 깎아내리는 말을 엿들었어요. 그 사람이랑 자꾸 엮이게 되는 이야기가 있을까요?',
        choices: [
          { kind: 'path', label: '친구들에게 웃으며 이야기해 버린다', target: 'jane', to: 'p2' },
          { kind: 'path', label: '다아시를 가만히 지켜본다', target: 'darcy', to: 'p1b' },
          { kind: 'break', label: '다아시에게 춤을 청한다', text: '손을 내밀자 음악이 거꾸로 흐른다. 정신을 차리면 다시 그 한마디가 들리기 직전이다.' },
        ],
      },
      p1b: {
        title: '창가의 시선', hidden: true, bg: 'pride-ball', fx: 'glow', hud: { place: 0 },
        cast: [['me', 30], ['darcy', 70]],
        lines: [
          ['', '다아시는 아무와도 말을 섞지 않는다. 그런데 눈길이 자꾸 이쪽에 머문다.'],
          ['', '당신이 돌아보면, 그는 곧장 창밖을 본다.'],
          ['me', '흠잡을 데를 찾는 거겠지.'],
        ],
        next: 'p2',
        memory: '다아시의 눈길이 자꾸 나에게 머물렀지만 흠을 찾는 줄 알았다',
        ask: '저를 싫어하는 줄 알았던 사람이 사실은 자꾸 저를 보고 있었대요. 그런 오해가 나오는 책 있나요?',
      },
      p2: {
        title: '위컴의 이야기', bg: 'pride-town', fx: '', hud: { place: 1 },
        cast: [['me', 32], ['wickham', 62, { face: 'talk' }]],
        lines: [
          ['wickham', '다아시 말입니까? 그 사람이 제 몫의 유산을 가로챘지요.'],
          ['', '상냥한 장교 위컴은 말솜씨가 좋다. 이야기가 귀에 쏙쏙 들어온다.'],
          ['wickham', '오만한 사람이에요. 다들 아는 일이죠.'],
        ],
        prompt: '위컴의 말을…',
        memory: '상냥한 위컴에게서 다아시가 유산을 가로챘다는 말을 들었다',
        ask: '말 잘하는 사람이 들려준 이야기를 그대로 믿어 버렸어요. 나중에 진실을 알게 되는 이야기를 읽고 싶어요.',
        choices: [
          { kind: 'path', label: '그대로 믿는다', target: 'wickham', to: 'p3' },
          { kind: 'break', label: '다아시에게 직접 따지러 간다', text: '문을 박차고 나서자 거리가 접힌 편지처럼 닫힌다. 위컴이 다시 같은 말을 시작한다.' },
        ],
      },
      p3: {
        title: '뜻밖의 청혼', bg: 'pride-parlor', fx: '', hud: { place: 2 },
        cast: [['me', 30, { face: 'worried' }], ['darcy', 64, { face: 'talk' }]],
        lines: [
          ['darcy', '애써 봤지만 소용없습니다. 당신을 몹시 사랑합니다.'],
          ['darcy', '집안 차이를 생각하면 이성에 어긋나는 일인 줄 알지만.'],
          ['', '청혼인지 모욕인지 모를 말이다. 위컴의 이야기가 떠오른다.'],
        ],
        prompt: '어떻게 답할까?',
        memory: '집안 차이를 늘어놓는 다아시의 청혼을 받았다',
        ask: '좋아한다는 고백을 받았는데 오히려 자존심이 상했어요. 그런 고백 장면이 있는 소설을 찾아요.',
        choices: [
          { kind: 'path', label: '청혼을 거절한다', target: 'darcy', to: 'p4' },
          { kind: 'break', label: '청혼을 받아들인다', text: '“네”라고 말하는 순간 방이 텅 빈다. 촛불이 다시 켜지고, 그가 같은 말을 처음부터 시작한다.' },
        ],
      },
      p4: {
        title: '편지 한 통', bg: 'pride-garden', fx: '', hud: { place: 2 },
        cast: [['me', 40, { face: 'worried' }], ['letter', 62, { bottom: 24, size: 9 }]],
        lines: [
          ['', '다음 날 아침, 다아시가 편지를 건네고 말없이 떠난다.'],
          ['', '위컴은 유산 대신 돈을 받아 다 써 버렸다. 다아시의 어린 여동생과 몰래 달아나려 했다.'],
          ['', '당신은 편지를 두 번, 세 번 읽는다.'],
          ['me', '나는 지금까지 나 자신도 몰랐구나.'],
        ],
        prompt: '지금 내 속마음은…',
        memory: '다아시의 편지로 위컴의 거짓을 알고, 나를 다시 보게 됐다',
        ask: '편지 한 통을 읽고 제가 얼마나 잘못 판단했는지 깨달았어요. 그런 마음이 담긴 책이 있을까요?',
        choices: [
          { kind: 'emotion', emotion: '부끄러움', label: '남을 판단하던 내가 제일 눈이 멀었어.', to: 'p5', text: '얼굴이 화끈거린다.' },
          { kind: 'emotion', emotion: '자존심', label: '그래도 그 무례한 청혼은 용서 못 해.', to: 'p5', text: '편지를 접는 손에 힘이 들어간다.' },
          { kind: 'emotion', emotion: '설렘', label: '그 사람이 이렇게까지 솔직할 줄은 몰랐어.', to: 'p5', text: '마지막 줄을 한 번 더 읽는다.' },
        ],
      },
      p5: {
        title: '펨벌리', bg: 'pride-estate', fx: '', hud: { place: 3 },
        cast: [['me', 30], ['darcy', 62, { face: 'happy' }]],
        lines: [
          ['', '여름 여행길에 들른 아름다운 저택 펨벌리. 다아시의 집이다.'],
          ['', '하인들은 그를 다정한 주인이라고 입을 모은다.'],
          ['darcy', '와 주셔서 기쁩니다. 동생에게도 소개하고 싶어요.'],
          ['', '그의 말투가 달라졌다. 아니, 당신의 귀가 달라졌는지도 모른다.'],
        ],
        prompt: '지금 내 속마음은…',
        memory: '펨벌리에서 다시 만난 다아시가 달라져 있었다',
        ask: '다시 만난 사람이 전혀 다르게 보였어요. 그 사람이 변한 건지 제가 변한 건지 모르겠는 이야기요.',
        choices: [
          { kind: 'emotion', emotion: '설렘', label: '이 사람 옆에 서 있는 게 좋아.', to: 'p6', text: '정원 길이 짧게 느껴진다.' },
          { kind: 'emotion', emotion: '부끄러움', label: '그때 내가 한 말을 기억하고 있을까.', to: 'p6', text: '당신은 자꾸 연못만 바라본다.' },
          { kind: 'emotion', emotion: '자존심', label: '먼저 마음을 보이지는 않을 거야.', to: 'p6', text: '당신은 인사만 단정하게 건넨다.' },
        ],
      },
      p6: {
        title: '두 번째 고백', bg: 'pride-garden', fx: '', hud: { place: 4 },
        cast: [['me', 38, { face: 'happy' }], ['darcy', 60, { face: 'happy' }]],
        lines: [
          ['darcy', '제 마음은 그때와 같습니다. 당신 마음이 변했다면 말해 주세요.'],
          ['me', '변했어요. 첫인상이 전부라고 믿던 저도요.'],
          ['', '오만도 편견도 아침 안개처럼 걷힌다.'],
        ],
        next: 'end',
        memory: '두 번째 고백에 이번에는 그렇다고 답했다',
      },
    },
    emotionAsks: {
      '자존심+부끄러움': '제가 틀렸다는 걸 알았는데, 그래도 먼저 숙이기는 싫은 마음이에요.',
      '자존심+설렘': '자꾸 마음이 가는데, 처음에 들은 말 때문에 쉽게 인정이 안 돼요.',
      '부끄러움+설렘': '오해했던 게 미안해서 얼굴이 빨개지는데, 그 사람이 다시 좋아 보여요.',
    },
  };

  const holmes = {
    id: 'holmes',
    title: '셜록 홈즈의 모험',
    author: '아서 코난 도일',
    year: 1892,
    play: '추리극',
    role: '홈즈의 친구이자 사건 기록자 (「빨간 머리 연맹」 편)',
    color: '#4f5d6e',
    intro: '빨간 머리 남자만 뽑던 수상한 일자리가 사라졌다. 그 뒤에 숨은 계획을 쫓는다.',
    notice: '',
    pages: 3,
    hud: 'day',
    times: ['토요일 아침', '한낮', '밤 열 시', '자정', '새벽'],
    emotions: ['호기심', '긴장감', '감탄'],
    themes: { 수수께끼: '하찮아 보이는 일자리 뒤에 숨은 계획을 풀어요' },
    mood: '안개 낀 도시, 벽난로 앞 파이프 연기 속에서 이상한 의뢰를 듣는 장면',
    start: 'h1',
    scenes: {
      h1: {
        title: '베이커가 221B', bg: 'holmes-room', fx: '', hud: { time: 0 },
        cast: [['me', 22], ['holmes', 44], ['notice', 60, { bottom: 26, size: 8 }], ['wilson', 78, { face: 'worried' }]],
        lines: [
          ['wilson', '제 머리가 이렇게 빨간 덕분에 일자리를 얻었지 뭡니까.'],
          ['', '전당포 주인 윌슨 씨. 빨간 머리 연맹이 매주 사 파운드를 줬다고 한다.'],
          ['wilson', '백과사전을 베끼는 일이었는데, 오늘 아침 연맹이 사라졌어요.'],
          ['holmes', '{name}, 자네라면 무엇부터 보겠나?'],
        ],
        prompt: '무엇을 살펴볼까?',
        memory: '빨간 머리만 뽑던 연맹이 하루아침에 사라졌다는 의뢰를 들었다',
        ask: '말도 안 되게 좋은 일자리가 갑자기 사라졌대요. 그 뒤에 무슨 꿍꿍이가 있었는지 파헤치는 이야기 없을까요?',
        choices: [
          { kind: 'path', label: '연맹의 해산 공고를 읽는다', target: 'notice', tag: '공고', to: 'h2' },
          { kind: 'path', label: '윌슨 씨의 손과 소매를 본다', target: 'wilson', to: 'h1b' },
          { kind: 'break', label: '장난이라며 돌려보낸다', text: '윌슨 씨가 모자를 쓰고 나가자 방의 시계가 거꾸로 돈다. 문이 다시 열리고, 빨간 머리가 들어온다.' },
        ],
      },
      h1b: {
        title: '소매의 반들거림', hidden: true, bg: 'holmes-room', fx: '', hud: { time: 0 },
        cast: [['me', 26], ['holmes', 48, { face: 'talk' }], ['wilson', 76, { face: 'worried' }]],
        lines: [
          ['', '오른손이 왼손보다 크다. 오래 몸을 쓰는 일을 했다는 뜻이다.'],
          ['', '오른쪽 소매 끝이 반들반들하다. 요즘 글을 많이 쓴 사람의 소매다.'],
          ['holmes', '훌륭하네. 보는 것과 관찰하는 것은 다르지.'],
        ],
        next: 'h2',
        memory: '의뢰인의 손과 소매만 보고 지나온 일을 짐작했다',
        ask: '탐정이 손님 소매만 보고도 무슨 일을 하는지 맞히는 장면이 나오는 책을 찾아요.',
      },
      h2: {
        title: '전당포 앞', bg: 'holmes-street', fx: '', hud: { time: 1 },
        cast: [['me', 24], ['holmes', 42], ['clay', 72, { face: 'talk' }]],
        spots: { pave: { x: 34, y: 78, w: 22, h: 12 } },
        lines: [
          ['', '홈즈는 지팡이로 전당포 앞 보도를 두세 번 두드린다.'],
          ['clay', '길을 물으시려고요? 오른쪽으로 세 번째, 왼쪽으로 네 번째요.'],
          ['', '싹싹한 점원이다. 반값 월급에 일한다는 바로 그 사람이다.'],
          ['holmes', '나는 그의 얼굴보다 바지 무릎을 보고 싶었네.'],
        ],
        prompt: '어디를 볼까?',
        memory: '반값 월급에 일한다는 점원의 바지 무릎이 닳아 있었다',
        ask: '친절한 직원이 사실 수상했어요. 탐정은 얼굴보다 바지 무릎을 봤대요. 그런 책 있나요?',
        choices: [
          { kind: 'path', label: '점원의 바지 무릎을 본다', target: 'clay', to: 'h3' },
          { kind: 'path', label: '두드린 보도에 귀를 댄다', target: 'pave', tag: '보도', to: 'h3' },
          { kind: 'break', label: '점원을 그 자리에서 붙잡는다', text: '“무슨 증거로요?” 점원이 웃는다. 눈을 깜빡이자 당신은 다시 보도 위에 서 있다.' },
        ],
      },
      h3: {
        title: '은행의 지하 금고', bg: 'holmes-vault', fx: 'glow', hud: { time: 2 },
        cast: [['me', 26], ['holmes', 46, { face: 'talk' }], ['banker', 70, { face: 'worried' }]],
        spots: { crates: { x: 64, y: 50, w: 28, h: 26 } },
        lines: [
          ['', '밤 열 시. 전당포 뒤 은행의 지하 금고에 금화 상자가 쌓여 있다.'],
          ['banker', '이 금화를 노리는 자가 있다는 겁니까?'],
          ['holmes', '전당포 지하에서 이쪽으로 굴을 팠을 겁니다. 오늘 밤이지요.'],
          ['holmes', '등불을 가리게. 이제부터는 어둠 속에서 기다려야 하네.'],
        ],
        prompt: '어디에 숨을까?',
        memory: '불 꺼진 은행 금고에서 금화 상자 뒤에 숨어 기다렸다',
        ask: '깜깜한 금고에서 숨죽이고 범인을 기다리는 장면이 있는 책이요. 손에 땀이 나는 이야기를 원해요.',
        choices: [
          { kind: 'path', label: '금화 상자 뒤에 숨는다', target: 'crates', tag: '상자', to: 'h4' },
          { kind: 'break', label: '등불을 켠 채 기다린다', text: '불빛이 바닥 틈으로 새어 나간다. 발소리가 멀어지고, 시계가 다시 밤 열 시를 친다.' },
        ],
      },
      h4: {
        title: '바닥의 틈', bg: 'holmes-vault', fx: '', hud: { time: 3 },
        cast: [['me', 24, { face: 'worried' }], ['holmes', 44], ['clay', 72, { face: 'angry' }]],
        lines: [
          ['', '한 시간 넘게 흘렀을까. 바닥 돌 틈에서 가느다란 빛이 샌다.'],
          ['', '돌이 들리고, 하얀 손이 올라온다. 이어서 낯익은 얼굴.'],
          ['holmes', '거기까지네, 존 클레이.'],
          ['clay', '…완벽했는데. 빨간 머리 연맹까지 만들었는데.'],
        ],
        prompt: '지금 내 속마음은…',
        memory: '바닥 틈에서 올라온 점원은 은행털이 존 클레이였다',
        ask: '어둠 속에서 바닥 틈이 열리고 범인이 올라오는 순간, 숨이 멎는 장면이 나오는 책이요.',
        choices: [
          { kind: 'emotion', emotion: '긴장감', label: '심장 소리가 들킬 것 같았어.', to: 'h5', text: '권총을 쥔 손이 아직도 떨린다.' },
          { kind: 'emotion', emotion: '감탄', label: '정말 홈즈 말대로야.', to: 'h5', text: '홈즈는 아무렇지 않게 수갑을 채운다.' },
          { kind: 'emotion', emotion: '호기심', label: '연맹은 대체 왜 만든 걸까?', to: 'h5', text: '당신은 수첩을 꺼내 질문부터 적는다.' },
        ],
      },
      h5: {
        title: '새벽의 설명', bg: 'holmes-room', fx: '', hud: { time: 4 },
        cast: [['me', 30], ['holmes', 58, { face: 'happy' }]],
        lines: [
          ['holmes', '연맹은 윌슨 씨를 날마다 몇 시간씩 가게에서 떼어 놓을 미끼였네.'],
          ['holmes', '보도를 두드린 건 굴이 가게 앞이 아니라 뒤로 났는지 보려던 거고.'],
          ['holmes', '닳은 무릎은 몇 주 동안 굴을 판 흔적이었지.'],
        ],
        prompt: '지금 내 속마음은…',
        memory: '연맹은 의뢰인을 가게에서 떼어 놓으려는 미끼였다',
        ask: '처음엔 우스운 사건 같았는데 하나하나 맞아떨어지는 설명을 듣고 소름이 돋는 이야기가 좋아요.',
        choices: [
          { kind: 'emotion', emotion: '감탄', label: '하찮은 단서가 다 이어져 있었어.', to: 'h6', text: '당신은 오늘 밤을 처음부터 다시 떠올린다.' },
          { kind: 'emotion', emotion: '호기심', label: '다음 사건은 또 뭘까.', to: 'h6', text: '창밖 거리의 사람들이 모두 사연 있어 보인다.' },
          { kind: 'emotion', emotion: '긴장감', label: '하루만 늦었어도 금화는 사라졌겠지.', to: 'h6', text: '식은 차를 한 모금 마신다.' },
        ],
      },
      h6: {
        title: '사건 기록', bg: 'holmes-room', fx: '', hud: { time: 4 },
        cast: [['me', 34, { face: 'happy' }], ['holmes', 60]],
        lines: [
          ['holmes', '내 삶은 따분함에서 벗어나려는 긴 몸부림이지.'],
          ['holmes', '이런 작은 사건들이 그걸 조금 도와준다네.'],
          ['', '당신은 수첩 맨 위에 적는다. 「빨간 머리 연맹」.'],
        ],
        next: 'end',
        memory: '홈즈는 작은 사건이 따분함을 덜어 준다고 했다',
      },
    },
    emotionAsks: {
      '호기심+긴장감': '궁금해서 계속 따라가는데, 들킬까 봐 숨도 크게 못 쉬는 이야기요.',
      '호기심+감탄': '왜 그런지 궁금했던 게 하나씩 풀리면서 우와 소리가 나오는 이야기요.',
      '긴장감+감탄': '손에 땀을 쥐다가 마지막에 모든 게 맞아떨어지는 순간이 좋았어요.',
    },
  };

  const frank = {
    id: 'frank',
    title: '프랑켄슈타인',
    author: '메리 셸리',
    year: 1818,
    play: '비극',
    role: '생명을 만든 젊은 과학자',
    color: '#5e6b5a',
    intro: '죽은 것에 생명을 불어넣은 밤, 그 존재가 무서워 버리고 달아난다.',
    notice: '몸을 이어 붙였다는 서술과, 가족이 죽는 일이 짧게 나와요.',
    pages: 3,
    hud: 'map',
    places: ['잉골슈타트', '제네바', '몽블랑의 빙하', '외딴섬', '북극의 얼음'],
    emotions: ['죄책감', '두려움', '연민'],
    themes: { 외로움: '만들어지고 버려진 존재가 짝을 찾아요', 창조: '만든 사람이 만든 것을 책임지지 않아요' },
    mood: '폭풍우 치는 밤, 촛불 아래 실험대 위에서 노란 눈이 천천히 뜨이는 장면',
    start: 'f1',
    scenes: {
      f1: {
        title: '십일월의 밤', bg: 'frank-lab', fx: 'rain-door', hud: { place: 0 },
        cast: [['me', 30, { face: 'worried' }], ['creature', 64, { size: 23 }]],
        spots: { door: { x: 4, y: 30, w: 14, h: 46 } },
        lines: [
          ['', '이 년을 바쳤다. 실험대 위의 몸은 당신이 이어 붙여 만든 것이다.'],
          ['', '빗소리 속에서 촛불이 거의 다 탔을 때, 노란 눈이 천천히 뜨인다.'],
          ['', '고르고 골라 만든 얼굴이, 숨을 쉬자 끔찍하게 일그러진다.'],
        ],
        prompt: '어떻게 할까?',
        memory: '이 년 동안 만든 존재가 노란 눈을 떴다',
        ask: '오래 공들여 만든 것이 완성된 순간 오히려 무서워졌어요. 그런 이야기를 읽고 싶어요.',
        choices: [
          { kind: 'path', label: '방을 뛰쳐나간다', target: 'door', tag: '문', to: 'f2' },
          { kind: 'path', label: '그를 가만히 바라본다', target: 'creature', to: 'f1b' },
          { kind: 'break', label: '그를 안아 주고 이름을 지어 준다', text: '“너는…” 이름을 부르려는 순간 촛불이 꺼진다. 다시 불이 켜지면 그 눈이 또 처음으로 뜨인다.' },
        ],
      },
      f1b: {
        title: '내민 손', hidden: true, bg: 'frank-lab', fx: 'rain-door', hud: { place: 0 },
        cast: [['me', 30, { face: 'worried' }], ['creature', 58, { size: 23, face: 'talk' }]],
        lines: [
          ['', '그가 당신을 내려다본다. 손을 내밀며 무언가 중얼거린다.'],
          ['', '웃는 것 같기도 하다. 당신은 그 손이 무서워 뒷걸음질 친다.'],
          ['', '문을 닫고 도망친다. 마당을 서성이며 날이 밝기만 기다린다.'],
        ],
        next: 'f2',
        memory: '그가 나에게 손을 내밀었지만 무서워 뒷걸음쳤다',
        ask: '누군가 저에게 손을 내밀었는데 무서워서 그 손을 뿌리쳤어요. 그런 순간이 나오는 책 있을까요?',
      },
      f2: {
        title: '제네바의 번개', bg: 'frank-geneva', fx: 'rain', hud: { place: 1 },
        cast: [['me', 32, { face: 'worried' }], ['elizabeth', 64, { face: 'worried' }]],
        lines: [
          ['elizabeth', '{name}, 어린 윌리엄이 숲에서 숨진 채 발견됐어요.'],
          ['', '번개가 산마루를 밝힌다. 그 빛 속에 거인의 그림자가 스친다.'],
          ['', '그다. 당신은 안다. 그런데 하녀 쥐스틴이 범인으로 몰린다.'],
        ],
        prompt: '어떻게 할까?',
        memory: '동생이 숨지고 무고한 쥐스틴이 몰렸는데 진실을 말하지 못했다',
        ask: '진짜 이유를 아는 사람은 저뿐인데, 말하지 못해서 다른 사람이 대신 벌을 받았어요. 그런 무거운 책을 찾아요.',
        choices: [
          { kind: 'path', label: '아무도 믿지 않을 거라며 입을 다문다', to: 'f3' },
          { kind: 'break', label: '법정에서 모든 것을 털어놓는다', text: '“제가 그것을 만들었습니다.” 웃음소리와 함께 종이가 하얗게 바랜다. 당신은 다시 번개 속에 서 있다.' },
        ],
      },
      f3: {
        title: '빙하 위의 만남', bg: 'frank-alps', fx: 'wind', hud: { place: 2 },
        cast: [['me', 30, { face: 'worried' }], ['creature', 64, { size: 23, face: 'talk' }]],
        lines: [
          ['creature', '나는 처음엔 선했소. 불행이 나를 이렇게 만들었지.'],
          ['creature', '오두막 가족을 몰래 도우며 말과 글을 배웠소. 그들은 나를 보고 비명을 질렀소.'],
          ['creature', '나와 같은 짝을 만들어 주시오. 그러면 사람 곁을 영영 떠나겠소.'],
        ],
        prompt: '어떻게 답할까?',
        memory: '빙하 위에서 그가 외로움을 털어놓고 짝을 만들어 달라고 했다',
        ask: '외로워서 나쁜 일을 저지른 존재가 자기 이야기를 털어놓는 장면이 있는 책을 찾고 있어요.',
        choices: [
          { kind: 'path', label: '만들어 주겠다고 약속한다', target: 'creature', to: 'f4' },
          { kind: 'break', label: '등을 돌려 빙하를 내려간다', text: '얼음이 갈라지는 소리와 함께 길이 사라진다. 돌아보면 그가 다시 처음 말을 꺼내려 한다.' },
        ],
      },
      f4: {
        title: '부서진 짝', bg: 'frank-hut', fx: '', hud: { place: 3 },
        cast: [['me', 34, { face: 'worried' }], ['creature', 78, { size: 23, bottom: 30 }]],
        lines: [
          ['', '외딴섬의 오두막. 두 번째 몸이 거의 다 되어 간다.'],
          ['', '창밖에 그가 서 있다. 달빛 아래, 기다리는 얼굴이다.'],
          ['', '둘이 함께 사람을 미워하게 되면? 당신은 그 몸을 부숴 버린다.'],
          ['creature', '당신의 결혼식 날 밤, 내가 찾아가겠소.'],
        ],
        prompt: '지금 내 속마음은…',
        memory: '짝을 부수자 그가 결혼식 날 밤에 찾아오겠다고 했다',
        ask: '약속을 깨 버렸는데, 그게 옳았는지 끝까지 모르겠어요. 그런 고민이 담긴 책 있을까요?',
        choices: [
          { kind: 'emotion', emotion: '두려움', label: '이제 무슨 일이 일어날까.', to: 'f5', text: '바람이 창문을 두드릴 때마다 몸이 굳는다.' },
          { kind: 'emotion', emotion: '죄책감', label: '약속을 지켰어야 했나.', to: 'f5', text: '부서진 조각을 바다에 버리며 손이 떨린다.' },
          { kind: 'emotion', emotion: '연민', label: '그 얼굴, 정말 기다리고 있었는데.', to: 'f5', text: '창밖의 발자국이 오래 지워지지 않는다.' },
        ],
      },
      f5: {
        title: '얼음 위의 배', bg: 'frank-ice', fx: 'wind', hud: { place: 4 },
        cast: [['me', 30, { face: 'worried' }], ['walton', 62, { face: 'talk' }]],
        lines: [
          ['', '엘리자베스마저 잃고, 당신은 그를 쫓아 북극까지 왔다.'],
          ['walton', '얼음에 갇힌 이 배에서 선생님 이야기를 들은 건 저뿐입니다.'],
          ['me', '나처럼 하지 마시오. 지식이 꼭 행복을 주지는 않소.'],
        ],
        prompt: '지금 내 속마음은…',
        memory: '북극의 배 위에서 월턴 선장에게 지난 일을 모두 털어놓았다',
        ask: '모든 걸 잃고 맨 끝까지 쫓아간 사람이 마지막에 남긴 충고가 나오는 책을 읽고 싶어요.',
        choices: [
          { kind: 'emotion', emotion: '죄책감', label: '모두 내가 만든 불행이었어.', to: 'f6', text: '당신은 눈을 감는다.' },
          { kind: 'emotion', emotion: '두려움', label: '그는 아직도 어딘가에 있어.', to: 'f6', text: '얼음 너머 어둠이 움직이는 것 같다.' },
          { kind: 'emotion', emotion: '연민', label: '그도 나만큼 외로웠겠지.', to: 'f6', text: '처음 내민 손이 떠오른다.' },
        ],
      },
      f6: {
        title: '마지막 인사', bg: 'frank-ice', fx: 'wind', hud: { place: 4 },
        cast: [['creature', 46, { size: 23 }], ['walton', 74, { face: 'worried' }]],
        lines: [
          ['', '당신은 끝내 일어나지 못한다. 그날 밤, 그가 선실에 들어온다.'],
          ['creature', '나를 만든 이가 떠났으니, 이제 나도 사라지겠소.'],
          ['', '그는 얼음 뗏목에 올라 어둠 속으로 멀어진다.'],
        ],
        next: 'end',
        memory: '그는 만든 이가 떠나자 얼음 너머로 사라졌다',
      },
    },
    emotionAsks: {
      '죄책감+두려움': '제 잘못으로 생긴 일이 언제 다시 저를 찾아올지 몰라 무서운 마음이에요.',
      '죄책감+연민': '제가 외면한 상대가 사실은 얼마나 외로웠을지 생각하면 마음이 무거워요.',
      '두려움+연민': '무섭기도 한데, 이상하게 그 존재가 불쌍해서 미워할 수가 없어요.',
    },
  };

  const socrates = {
    id: 'socrates',
    title: '소크라테스의 변명',
    author: '플라톤',
    year: -399,
    yearText: 'BC 399',
    play: '법정극',
    role: '사형 재판에 선 일흔 살 철학자',
    color: '#a08a5a',
    intro: '아테네 법정에서, 젊은이를 망쳤다는 죄로 고발된 채 스스로를 변론한다.',
    notice: '사형 판결이 나와요.',
    pages: 3,
    hud: 'day',
    times: ['재판 아침', '변론', '첫 표결', '형량', '해 질 녘'],
    emotions: ['신념', '담담함', '아쉬움'],
    themes: { 재판: '죽을 수도 있는 재판에서 생각을 굽히지 않아요' },
    mood: '돌기둥이 늘어선 법정에서 수백 명의 시민 앞에 홀로 선 장면',
    start: 'c1',
    scenes: {
      c1: {
        title: '오백 명의 배심원', bg: 'soc-court', fx: '', hud: { time: 0 },
        cast: [['me', 38, { face: 'worried' }], ['meletus', 70, { face: 'talk' }]],
        lines: [
          ['', '아테네 법정. 오백 명의 시민이 돌계단에 앉아 당신을 본다.'],
          ['meletus', '이자는 나라의 신을 믿지 않고, 젊은이들을 타락시켰습니다!'],
          ['', '당신은 일흔 살이다. 법정에 선 것은 처음이다.'],
        ],
        prompt: '어떻게 변론을 시작할까?',
        memory: '오백 명의 시민 앞에서 젊은이를 망쳤다는 고발을 들었다',
        ask: '평생 처음 수많은 사람 앞에 서서 제가 한 일을 변명해야 했어요. 그런 장면이 나오는 책 있을까요?',
        choices: [
          { kind: 'path', label: '꾸밈없이 말하겠다고 한다', to: 'c2' },
          { kind: 'path', label: '델포이 신탁 이야기를 꺼낸다', to: 'c1b' },
          { kind: 'break', label: '눈물로 동정을 구한다', text: '당신이 울며 매달리자 돌기둥이 하나씩 기운다. 눈을 뜨면 고발문 낭독이 처음부터 들린다.' },
        ],
      },
      c1b: {
        title: '신탁의 뜻', hidden: true, bg: 'soc-court', fx: '', hud: { time: 1 },
        cast: [['me', 42, { face: 'talk' }], ['meletus', 72]],
        lines: [
          ['me', '친구가 델포이에 가서 물었소. 소크라테스보다 지혜로운 이가 있느냐고.'],
          ['me', '신은 없다고 했소. 나는 그 뜻을 알려고 지혜롭다는 이들을 찾아다녔소.'],
          ['', '그들은 모르면서 안다고 믿었다. 당신은 모른다는 것을 알았다.'],
        ],
        next: 'c2',
        memory: '신탁의 뜻을 찾다가, 모른다는 걸 아는 것이 지혜임을 알았다',
        ask: '나는 아무것도 모른다는 걸 안다, 그 말이 나오는 책이 궁금해요.',
      },
      c2: {
        title: '멜레토스에게 묻다', bg: 'soc-court', fx: '', hud: { time: 1 },
        cast: [['me', 36, { face: 'talk' }], ['meletus', 70, { face: 'worried' }]],
        lines: [
          ['me', '멜레토스, 그럼 젊은이를 낫게 만드는 이는 누구요?'],
          ['meletus', '법률입니다. 아니, 여기 배심원 모두입니다.'],
          ['me', '아테네 사람 모두가 이롭게 하는데, 나 하나만 해롭게 한다?'],
          ['', '배심원석에서 웃음이 터진다. 멜레토스의 얼굴이 붉어진다.'],
        ],
        prompt: '다음은?',
        memory: '질문 몇 개로 고발인 멜레토스의 말이 앞뒤가 안 맞음을 보였다',
        ask: '말싸움에서 화내지 않고 질문만으로 상대가 스스로 모순을 드러내게 하는 장면을 읽고 싶어요.',
        choices: [
          { kind: 'path', label: '질문을 이어 간다', target: 'meletus', to: 'c3' },
          { kind: 'break', label: '멜레토스를 비웃는다', text: '웃음소리가 커질수록 글자가 흐려진다. 당신은 다시 첫 질문 앞에 서 있다.' },
        ],
      },
      c3: {
        title: '서른 표', bg: 'soc-court', fx: '', hud: { time: 2 },
        cast: [['me', 38], ['crito', 66, { face: 'worried' }]],
        lines: [
          ['', '유죄 280표, 무죄 220표. 서른 표만 달랐어도 풀려났다.'],
          ['', '이제 당신이 스스로 받을 벌을 제안할 차례다.'],
          ['crito', '벌금을 내겠다고 하게. 돈은 우리가 모으겠네.'],
        ],
        prompt: '무엇을 제안할까?',
        memory: '서른 표 차이로 유죄가 났고, 스스로 받을 벌을 제안해야 했다',
        ask: '아슬아슬한 차이로 결과가 갈렸어요. 그다음에 무엇을 고를지가 남은 이야기요.',
        choices: [
          { kind: 'path', label: '나라에서 밥을 먹여 달라고 한다', to: 'c4' },
          { kind: 'path', label: '친구들이 모은 벌금을 말한다', target: 'crito', to: 'c4' },
          { kind: 'break', label: '아테네를 떠나겠다고 한다', text: '“떠나겠소.” 말하자 돌계단이 바다로 변한다. 돌아보면 배심원들이 다시 표를 세고 있다.' },
        ],
      },
      c4: {
        title: '사형 판결', bg: 'soc-court', fx: '', hud: { time: 3 },
        cast: [['me', 40], ['meletus', 72, { face: 'happy' }]],
        lines: [
          ['', '두 번째 표결. 더 많은 표가 사형에 모인다.'],
          ['me', '이제 떠날 시간이오. 나는 죽으러, 여러분은 살러.'],
          ['me', '어느 쪽이 더 나은지는 신만이 아시오.'],
        ],
        prompt: '지금 내 속마음은…',
        memory: '사형 판결 뒤에 "나는 죽으러, 여러분은 살러" 간다고 말했다',
        ask: '끝이 정해진 순간에도 담담하게 작별 인사를 건네는 사람이 나오는 책을 찾아요.',
        choices: [
          { kind: 'emotion', emotion: '신념', label: '나는 부끄러운 일을 하지 않았다.', to: 'c5', text: '당신은 고개를 든다.' },
          { kind: 'emotion', emotion: '담담함', label: '죽음은 긴 잠이거나 먼 여행이겠지.', to: 'c5', text: '숨이 고르게 내쉬어진다.' },
          { kind: 'emotion', emotion: '아쉬움', label: '젊은이들과 더 이야기하고 싶었는데.', to: 'c5', text: '돌계단 끝의 낯익은 얼굴들을 본다.' },
        ],
      },
      c5: {
        title: '무죄에 표를 던진 이들에게', bg: 'soc-dusk', fx: '', hud: { time: 4 },
        cast: [['me', 36, { face: 'talk' }], ['crito', 64, { face: 'worried' }]],
        lines: [
          ['me', '내 안의 목소리는 오늘 한 번도 나를 말리지 않았소.'],
          ['me', '그러니 이 일은 나쁜 일이 아닐 것이오.'],
          ['crito', '그래도 나는… 자네를 잃고 싶지 않네.'],
        ],
        prompt: '지금 내 속마음은…',
        memory: '마음속 목소리가 말리지 않았으니 나쁜 일이 아니라고 했다',
        ask: '마음속 목소리가 말리지 않았으니 괜찮다고 믿는 사람, 그런 신념을 다룬 책이 궁금해요.',
        choices: [
          { kind: 'emotion', emotion: '신념', label: '옳다고 믿은 길이니 후회는 없어.', to: 'c6', text: '노을이 돌기둥을 붉게 물들인다.' },
          { kind: 'emotion', emotion: '담담함', label: '모두 각자의 길로 가는 것뿐이야.', to: 'c6', text: '당신은 크리톤의 어깨를 두드린다.' },
          { kind: 'emotion', emotion: '아쉬움', label: '친구를 두고 가는 게 마음에 걸려.', to: 'c6', text: '크리톤의 눈가가 젖어 있다.' },
        ],
      },
      c6: {
        title: '마지막 부탁', bg: 'soc-dusk', fx: '', hud: { time: 4 },
        cast: [['me', 40], ['crito', 66]],
        lines: [
          ['me', '내 아들들이 자라서 덕보다 돈을 아끼거든, 나처럼 꾸짖어 주시오.'],
          ['', '당신은 천천히 법정을 걸어 나간다.'],
        ],
        next: 'end',
        memory: '아들들이 덕보다 돈을 아끼면 꾸짖어 달라고 부탁했다',
      },
    },
    emotionAsks: {
      '신념+담담함': '끝이 정해졌는데도 제가 옳다고 믿는 걸 조용히 지키는 마음이에요.',
      '신념+아쉬움': '후회는 없지만, 남겨 두고 가는 사람들 생각에 마음이 쓰여요.',
      '담담함+아쉬움': '받아들이려고 하는데, 더 하고 싶은 이야기가 남아 있는 기분이에요.',
    },
  };

  const BOOKS = [alice, pride, holmes, frank, socrates];
  const background = (id) => (BACKGROUNDS[id] ? BACKGROUNDS[id]() : '');
  const figure = (id) => (CAST[id] && CAST[id].svg ? CAST[id].svg() : null);
  return { BOOKS, CAST, BACKGROUNDS, OUTFITS, background, figure };
});
