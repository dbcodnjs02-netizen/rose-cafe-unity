// 북카페 타이쿤(bookcafe-tycoon)의 책 데이터를 Unity가 읽는 JSON으로 바꾼다. 원본 저장소는 읽기만 한다.
// Bookstair에서 새로 쓴 책(Tools/stories/extra_books.js)도 뒤에 붙인다.
//   node Tools/export_books.cjs [~/workspaces/bookcafe-tycoon]
const fs = require('fs'), path = require('path'), vm = require('vm');
const src = path.resolve(process.argv[2] || path.join(process.env.HOME, 'workspaces/bookcafe-tycoon'));
const load = (f) => { const ctx = { globalThis: {}, module: { exports: {} } }; ctx.globalThis = ctx; vm.runInNewContext(fs.readFileSync(path.resolve(src, f), 'utf8'), ctx); return ctx.module.exports; };
const extra = load(path.join(__dirname, 'stories/extra_books.js'));
const BOOKS = [...load('books.js').BOOKS, ...extra.BOOKS];
const CAST = { ...load('art.js').CAST, ...extra.CAST };
const out = BOOKS.map((b) => ({
  id: b.id, title: b.title, author: b.author, year: b.year, yearText: b.yearText || String(b.year), play: b.play, role: b.role, color: b.color,
  intro: b.intro, notice: b.notice || '', pages: b.pages, hud: b.hud, steps: b.hud === 'day' ? b.times : b.places,
  emotions: b.emotions, themes: Object.entries(b.themes || {}).map(([name, detail]) => ({ name, detail })), mood: b.mood || '', start: b.start,
  emotionAsks: Object.entries(b.emotionAsks || {}).map(([pair, line]) => ({ pair, line })),
  cast: [...new Set(Object.values(b.scenes).flatMap((s) => [...s.lines.map((l) => l[0]), ...(s.cast || []).map((c) => c[0])]))].filter((id) => id && id !== 'me').map((id) => ({ id, name: CAST[id].name })),
  scenes: Object.entries(b.scenes).map(([id, s]) => ({
    id, title: s.title, hidden: Boolean(s.hidden), prompt: s.prompt || '', memory: s.memory || '', ask: s.ask || '', money: s.money || 0, next: s.next || '',
    onStage: (s.cast || []).map((c) => c[0]),
    bg: s.bg || '', fx: s.fx || '',
    stage: (s.cast || []).map(([id, x, o = {}]) => ({ id, x, bottom: o.bottom ?? 5, size: o.size || 19, face: o.face || '' })),
    spots: Object.entries(s.spots || {}).map(([id, p]) => ({ id, x: p.x, y: p.y, w: p.w, h: p.h })),
    step: s.hud ? (b.hud === 'day' ? s.hud.time : s.hud.place) : 0, party: (s.hud && s.hud.party) || [],
    lines: s.lines.map(([who, text]) => ({ who, text })),
    choices: (s.choices || []).map((c) => ({ kind: c.kind, emotion: c.emotion || '', label: c.label, target: c.target || '', tag: c.tag || '', to: c.to || '', text: c.text || '' })),
  })),
}));
// 책마다 파일 하나: ProjectBuilder가 JsonUtility.FromJsonOverwrite로 BookDefinition 에셋에 그대로 덮어쓴다
const dir = path.join(__dirname, '../Assets/RoseCafe/Data/Books');
for (const f of fs.readdirSync(dir)) if (f.endsWith('.json')) fs.unlinkSync(path.join(dir, f));
for (const b of out) fs.writeFileSync(path.join(dir, `${b.id}.json`), JSON.stringify(b, null, 1) + '\n');
console.log(dir, out.map((b) => `${b.id}: ${b.title} ${b.scenes.length}장면`).join(', '));
