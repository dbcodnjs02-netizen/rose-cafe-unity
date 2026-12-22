// 북카페 타이쿤 index.html의 책 추천 문제 데이터(책 49권, 줄거리·느낀 점, 단골 후보 50명)를
// Unity용 C# 파일(Assets/RoseCafe/Scripts/Quiz/QuizData.cs)로 옮긴다. 웹과 다른 데이터를 쓰지 않게 하려는 것.
//
// 실행: node Tools/export_quiz.cjs <북카페 타이쿤 index.html>
//   제출본 기준: git -C ../bookcafe-tycoon show main:index.html > /tmp/web.html && node Tools/export_quiz.cjs /tmp/web.html
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const src = process.argv[2];
if (!src) { console.error('사용법: node Tools/export_quiz.cjs <index.html>'); process.exit(1); }
const html = fs.readFileSync(src, 'utf8');
const code = html.match(/<script>([\s\S]*?)<\/script>/)[1].replace(/\bboot\(\);\s*$/, '');
const element = { getContext: () => null, addEventListener() {} };
const context = vm.createContext({
  document: { querySelector: () => element, addEventListener() {} },
  window: { addEventListener() {} },
  localStorage: { getItem: () => null, setItem() {} },
  console: { warn() {} },
  setInterval() {}, setTimeout() {},
  BookAgent: { createState: () => ({}) },
});
vm.runInContext(code, context);
const d = vm.runInContext('({ GENRES, GENRE_COLOR, BOOKS_BY_GENRE, BOOK_TALK, REGULARS, COURT_NEED })', context);

const q = (s) => JSON.stringify(String(s)); // C# 문자열로도 쓸 수 있는 따옴표·이스케이프
const out = [];
out.push('// 이 파일은 Tools/export_quiz.cjs가 북카페 타이쿤 index.html에서 만든다. 직접 고치지 말 것.');
out.push('using System.Collections.Generic;');
out.push('');
out.push('namespace RoseCafe.Quiz');
out.push('{');
out.push('    /// <summary>책 추천 문제 데이터: 장르, 책(장르별 순서 그대로), 책마다 손님이 말하는 줄거리와 느낀 점, 단골 후보</summary>');
out.push('    public static partial class QuizData');
out.push('    {');
out.push(`        public const int CourtNeed = ${d.COURT_NEED};`);
out.push(`        public static readonly string[] Genres = { ${d.GENRES.map(q).join(', ')} };`);
out.push(`        public static readonly Dictionary<string, string> GenreColor = new Dictionary<string, string> { ${d.GENRES.map((g) => `{ ${q(g)}, ${q(d.GENRE_COLOR[g])} }`).join(', ')} };`);
out.push('        public static readonly (string genre, string[] titles)[] BooksByGenre =');
out.push('        {');
for (const g of d.GENRES) out.push(`            (${q(g)}, new[] { ${d.BOOKS_BY_GENRE[g].map(q).join(', ')} }),`);
out.push('        };');
out.push('        /// <summary>제목 → (줄거리, 느낀 점). 손님은 제목을 말하지 않는다.</summary>');
out.push('        public static readonly Dictionary<string, (string plot, string feel)> Talk = new Dictionary<string, (string, string)>');
out.push('        {');
for (const g of d.GENRES) for (const t of d.BOOKS_BY_GENRE[g]) { const [p, f] = d.BOOK_TALK[t]; out.push(`            { ${q(t)}, (${q(p)}, ${q(f)}) },`); }
out.push('        };');
out.push('        public static readonly Candidate[] Candidates =');
out.push('        {');
for (const r of d.REGULARS) out.push(`            new Candidate(${r.id}, ${q(r.name)}, ${q(r.job)}, ${q(r.pref)}, ${q(r.answer)}),`);
out.push('        };');
out.push('    }');
out.push('}');

const dest = path.join(__dirname, '..', 'Assets', 'RoseCafe', 'Scripts', 'Quiz', 'QuizData.cs');
fs.mkdirSync(path.dirname(dest), { recursive: true });
fs.writeFileSync(dest, out.join('\n') + '\n');
const books = d.GENRES.reduce((n, g) => n + d.BOOKS_BY_GENRE[g].length, 0);
console.log(`책 ${books}권, 단골 후보 ${d.REGULARS.length}명 → ${path.relative(process.cwd(), dest)}`);
