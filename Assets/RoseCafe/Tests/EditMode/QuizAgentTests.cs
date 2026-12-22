using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RoseCafe.Quiz;
using UnityEngine;

namespace RoseCafe.Tests
{
    /// <summary>Bestseller 에이전트(웹 agent.js를 옮긴 것)와 단골 후보, 직원 규칙</summary>
    public class QuizAgentTests
    {
        static Court CourtIn(Dictionary<int, Court> d, int id) => d.TryGetValue(id, out var c) ? c : null;

        [Test] public void 데이터는_웹과_같다_책49권_후보50명()
        {
            Assert.AreEqual(49, QuizData.Books.Length);
            Assert.AreEqual(50, QuizData.Candidates.Length);
            Assert.AreEqual(6, QuizData.Genres.Length);
            foreach (var b in QuizData.Books) Assert.IsTrue(QuizData.Talk.ContainsKey(b.title), b.title);
            foreach (var c in QuizData.Candidates) Assert.AreEqual(c.pref, QuizData.GenreOf(c.answer), c.name);
        }

        [Test] public void 시뮬레이션이_웹_결과를_그대로_재현한다()
        {
            // 웹 sim/results.md (제출본): 3.7 / 7.5 / 8.6권, 같은 시드 짝 23/30
            double Mean(string key) => QuizSim.Run(QuizSim.Conditions.First(c => c.key == key)).Average(r => r.known);
            Assert.AreEqual(3.7, Mean("p1"), .05);
            Assert.AreEqual(7.5, Mean("p1r"), .05);
            Assert.AreEqual(8.6, Mean("ag"), .05);
            var ag = QuizSim.Run(QuizSim.Conditions.First(c => c.key == "ag"));
            var p1r = QuizSim.Run(QuizSim.Conditions.First(c => c.key == "p1r"));
            Assert.AreEqual(23, Enumerable.Range(0, 30).Count(i => ag[i].known > p1r[i].known));
            Assert.AreEqual(.55, ag.Average(r => r.accuracy), .005);
        }

        [Test] public void AC1_문제_300개_동안_모든_결정에_이유가_남는다()
        {
            var st = BookAgent.CreateState(); var r = SimRng.Make(3); var court = new Dictionary<int, Court>(); int decisions = 0;
            for (int t = 1; t <= 300; t++)
            {
                var unmet = QuizData.Candidates.Where(c => !(court.TryGetValue(c.id, out var x) && x.hits >= 3)).ToList();
                if (unmet.Count == 0) break;
                var reg = BookAgent.ChooseCandidate(unmet, id => CourtIn(court, id), st, t, r);
                if (!court.TryGetValue(reg.id, out var ct)) court[reg.id] = ct = new Court { id = reg.id };
                var q = BookAgent.MakeQuestion(reg, ct, st, t, r);
                decisions += 2;
                Assert.Greater(st.log[0].text.Length, 10); Assert.Greater(st.log[1].text.Length, 10);
                Assert.IsNotEmpty(q.why);
                CollectionAssert.Contains(unmet, reg);
                Assert.AreEqual(reg.pref, QuizData.GenreOf(q.want));
                Assert.AreEqual(4, q.options.Distinct().Count()); CollectionAssert.Contains(q.options, q.want);
                bool ok = r() < .6;
                BookAgent.Observe(st, q, ok ? q.want : q.options.First(x => x != q.want), ok, t, reg.name);
                if (ok) { ct.hits++; ct.books.Add(q.want); }
            }
            Assert.GreaterOrEqual(decisions, 200);
        }

        [Test] public void 틀린_책은_곧_다시_나오고_헷갈린_책이_보기에_들어간다()
        {
            var st = BookAgent.CreateState(); var r = SimRng.Make(5);
            var reg = QuizData.Candidates.First(x => x.pref == "추리"); var ct = new Court { id = reg.id };
            var q = BookAgent.MakeQuestion(reg, ct, st, 1, r);
            var wrong = q.options.First(x => x != q.want);
            BookAgent.Observe(st, q, wrong, false, 1);
            var q2 = BookAgent.MakeQuestion(reg, ct, st, 2, r);
            BookAgent.Observe(st, q2, q2.want, true, 2); ct.hits++; ct.books.Add(q2.want);
            var q3 = BookAgent.MakeQuestion(reg, ct, st, 3, r);
            Assert.AreEqual(q.want, q3.want);
            CollectionAssert.Contains(q3.options, wrong);
            StringAssert.Contains("복습 차례", q3.why);
            StringAssert.Contains(wrong, q3.why);
            Assert.AreNotEqual(q.clue, q3.clue, "지난번과 다른 단서");
        }

        [Test] public void 깨진_에이전트_기록이_있어도_시작할_수_있다()
        {
            var st = JsonUtility.FromJson<AgentState>("{\"t\":5,\"books\":[{\"title\":\"\"},{\"title\":\"1984\",\"box\":2}],\"log\":[]}");
            st = BookAgent.Normalize(st);
            Assert.AreEqual(1, st.books.Count);
            Assert.IsNotNull(st.books[0].confused); Assert.IsNotNull(st.books[0].okClues);
            Assert.IsNotNull(BookAgent.Normalize(null));
        }

        [Test] public void 서로_다른_책을_세_번_맞히면_단골이_되고_다시_후보로_오지_않는다()
        {
            var desk = new QuizDesk(null, null, null, SimRng.Make(9));
            var who = desk.Choose(null);
            Assert.NotNull(who); Assert.AreEqual("candidate", desk.Agent.log[0].type);
            QuizResult res = default;
            for (int i = 0; i < 3; i++) { var q = desk.Ask(who, out int t); res = desk.Answer(who, q, t, q.want, 2); Assert.IsTrue(res.ok); }
            Assert.IsTrue(res.joined); Assert.AreEqual(3, res.hits); Assert.Greater(res.gems, 0);
            Assert.AreEqual(3, desk.Find(who.id).books.Distinct().Count(), "같은 후보에게는 맞힌 책을 다시 묻지 않는다");
            for (int i = 0; i < 40; i++) Assert.AreNotEqual(who.id, desk.Choose(null).id);
            // 틀리면 보상이 없고 진행도도 그대로
            var other = desk.Choose(null); var q2 = desk.Ask(other, out int t2);
            var miss = desk.Answer(other, q2, t2, q2.options.First(x => x != q2.want), 2);
            Assert.IsFalse(miss.ok); Assert.AreEqual(0, miss.coins); Assert.AreEqual(0, miss.hits);
        }

        [Test] public void 버전4_세이브는_에이전트와_직원_없이_읽히고_다시_저장할_수_있다()
        {
            var path = Path.Combine(Path.GetTempPath(), "rosecafe_quiz_v4.json");
            try
            {
                File.WriteAllText(path, "{\"version\":4,\"player\":{\"level\":3,\"experience\":5,\"gold\":700,\"gems\":2},\"layoutId\":\"cafe_13py\",\"served\":12,\"regulars\":[{\"id\":\"cat\",\"visits\":2,\"affinity\":30}]}");
                var d = new SaveService(path).Load();
                Assert.AreEqual((3, 700, 12, "cat"), (d.player.level, d.player.gold, d.served, d.regulars[0].id));
                Assert.AreEqual(0, d.agent.t); CollectionAssert.IsEmpty(d.agent.books); CollectionAssert.IsEmpty(d.courtship); CollectionAssert.IsEmpty(d.staff);
                // 에이전트 기록을 쌓아 저장하면 그대로 다시 읽힌다
                var desk = new QuizDesk(d.agent, d.courtship, d.quizRegulars, SimRng.Make(1));
                var who = desk.Choose(null); var q = desk.Ask(who, out int t); desk.Answer(who, q, t, q.want, 3);
                desk.Export(out d.agent, out d.courtship, out d.quizRegulars);
                d.staff.Add(new StaffSave { slot = 0, id = "s2" });
                Assert.IsTrue(new SaveService(path).Save(d));
                var back = new SaveService(path).Load();
                Assert.AreEqual(1, back.agent.books.Count); Assert.AreEqual(q.want, back.agent.books[0].title);
                Assert.AreEqual(3, back.agent.log.Count); Assert.AreEqual(1, back.courtship[0].hits);
                Assert.AreEqual("s2", back.staff[0].id);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Test] public void 직원_자리와_세이브_정리()
        {
            Assert.IsFalse(StaffRules.Open(0, 2)); Assert.IsTrue(StaffRules.Open(0, 3)); Assert.IsFalse(StaffRules.Open(2, 5)); Assert.IsTrue(StaffRules.Open(2, 6));
            var clean = StaffRules.Clean(new List<StaffSave> { new StaffSave { slot = 0, id = "s1" }, new StaffSave { slot = 0, id = "s2" }, new StaffSave { slot = 1, id = "s1" }, new StaffSave { slot = 9, id = "s3" }, new StaffSave { slot = 1, id = "nobody" }, null });
            Assert.AreEqual(1, clean.Count); Assert.AreEqual("s1", clean[0].id);
            Assert.AreEqual(6, StaffRules.Pool.Select(p => p.name).Distinct().Count());
        }
            // ── 동물 단골 담당 (RegularAgent) ──
        static List<ShelfChoice> Shelf(bool stranger = true)
        {
            var l = new List<ShelfChoice>
            {
                new ShelfChoice { key = "unsu", title = "운수 좋은 날", scenes = { "s1", "s2", "s3" }, feels = { "기쁨인데 불안", "미안함" } },
                new ShelfChoice { key = "oz", title = "오즈의 마법사", scenes = { "o1", "o2" }, feels = { "집이 그리움" } },
            };
            if (stranger) l.Add(new ShelfChoice { key = RegularAgent.None, title = "다른 책", scenes = { "x1" } });
            return l;
        }

        [Test] public void 동물_단골_틀린_책은_두_번_뒤_다른_단서로_다시_묻고_이유를_남긴다()
        {
            var st = BookAgent.CreateState(); var rnd = new System.Random(3); var shelf = Shelf();
            var first = RegularAgent.Plan(st, "루비님", shelf, rnd.NextDouble);
            Assert.AreNotEqual(RegularAgent.None, first.key, "처음에는 서가의 책부터");
            Assert.AreEqual("scene", first.clueKind); StringAssert.Contains("아직 동물 단골에게 물어본 적 없는 책", first.why);
            RegularAgent.Observe(st, first, "『다른 책』", false, "루비님");
            var mem = RegularAgent.Rec(st, first.key);
            Assert.AreEqual(0, mem.box); Assert.AreEqual(1, mem.confused[0].count);

            var second = RegularAgent.Plan(st, "모카님", shelf, rnd.NextDouble);
            Assert.AreNotEqual(first.key, second.key, "다음에는 아직 안 물어본 책");
            RegularAgent.Observe(st, second, null, true, "모카님");

            var third = RegularAgent.Plan(st, "루비님", shelf, rnd.NextDouble);
            Assert.AreEqual(first.key, third.key, "틀린 책이 두 번 뒤 돌아온다: " + third.why);
            Assert.AreEqual("emotion", third.clueKind, "틀렸을 때와 다른 단서로");
            StringAssert.StartsWith("복습 차례", third.why); StringAssert.Contains("헷갈림", third.why);
            Assert.AreEqual(5, st.log.Count(e => e.type.StartsWith("regular")), "이야기 3 + 결과 2");
        }

        [Test] public void 동물_단골_서가에_없는_책도_가끔_물어_정직한_거절을_확인한다()
        {
            var st = BookAgent.CreateState(); var rnd = new System.Random(7); var shelf = Shelf();
            var keys = new List<string>();
            for (int i = 0; i < 6; i++) { var p = RegularAgent.Plan(st, "단골", shelf, rnd.NextDouble); keys.Add(p.key); RegularAgent.Observe(st, p, null, true, "단골"); }
            Assert.AreNotEqual(RegularAgent.None, keys[0]); Assert.AreNotEqual(RegularAgent.None, keys[1]);
            CollectionAssert.Contains(keys, RegularAgent.None, "서가에 없는 책 이야기도 나온다: " + string.Join(",", keys));
            Assert.AreEqual(6, st.rt);
            // 같은 시드면 같은 결정
            var st2 = BookAgent.CreateState(); var rnd2 = new System.Random(7); var keys2 = new List<string>();
            for (int i = 0; i < 6; i++) { var p = RegularAgent.Plan(st2, "단골", shelf, rnd2.NextDouble); keys2.Add(p.key); RegularAgent.Observe(st2, p, null, true, "단골"); }
            CollectionAssert.AreEqual(keys, keys2);
        }

        [Test] public void 동물_단골_이야기는_에이전트가_정하고_세이브에_남는다()
        {
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/RoseCafe/Data/GameCatalog.asset");
            var books = catalog.books; var who = catalog.regulars[2];
            var owned = new Dictionary<string, BookRecord> { ["unsu"] = new BookRecord { bookId = "unsu", level = 1, scenes = { "s1" } }, ["oz"] = new BookRecord { bookId = "oz", level = 1 } };
            var st = BookAgent.CreateState();
            var ask = RegularTalk.Make(who, new RegularSave { id = who.customerId }, books, b => owned.TryGetValue(b.id, out var r) ? r : null, new System.Random(1), null, st);
            Assert.IsNotEmpty(ask.why); Assert.IsNotNull(ask.wantBookId); Assert.IsNotEmpty(ask.clue);
            Assert.AreEqual("regular", st.log[0].type);
            RegularTalk.Tell(st, ask, who, id => books.Find(b => b.id == id), ask.wantBookId, true);
            Assert.AreEqual(1, st.regulars.Count); Assert.AreEqual(1, st.regulars[0].ok);
            var back = BookAgent.Normalize(JsonUtility.FromJson<AgentState>(JsonUtility.ToJson(st)));
            Assert.AreEqual(1, back.rt); Assert.AreEqual(ask.wantBookId, back.regulars[0].key);
        }
            // ── 독서 코치 ──
        static List<ShelfBook> CoachShelf()
        {
            ShelfBook B(string id, string title, params string[] hidden)
            {
                var b = new ShelfBook { id = id, title = title };
                foreach (var sc in new[] { "s1", "s2", "s3" }.Concat(hidden)) { b.scenes.Add(sc); b.sceneTitles[sc] = id + "-" + sc; }
                foreach (var h in hidden) b.hidden.Add(h);
                return b;
            }
            return new List<ShelfBook> { B("unsu", "운수 좋은 날", "h"), B("oz", "오즈의 마법사", "h"), B("alice", "이상한 나라의 앨리스", "h"), B("holmes", "셜록 홈즈의 모험", "h") };
        }

        [Test] public void 독서_코치는_퀴즈에서_틀린_책을_먼저_권하고_이유를_남긴다()
        {
            var st = BookAgent.CreateState(); var shelf = CoachShelf();
            Assert.AreEqual("unsu", ReadingCoach.Advise(st, shelf).bookId, "기록이 없으면 서가 순서대로 안 읽은 책");
            st.books.Add(new BookMemory { title = "셜록 홈즈의 모험", seen = 2, wrong = 2, box = 0, confused = new List<Confusion> { new Confusion { title = "바스커빌가의 개", count = 2 } } });
            var tip = ReadingCoach.Advise(st, shelf);
            Assert.AreEqual("holmes", tip.bookId); Assert.AreEqual("quiz", tip.kind);
            StringAssert.Contains("2번 틀린", tip.why); StringAssert.Contains("바스커빌가의 개", tip.why);
            Assert.IsTrue(ReadingCoach.Note(st, tip)); Assert.IsFalse(ReadingCoach.Note(st, tip), "같은 권유는 한 번만 기록");
            Assert.AreEqual("coach", st.log[0].type); StringAssert.Contains("셜록 홈즈의 모험", st.log[0].text);
            shelf[3].level = 1; shelf[3].runs = 1; foreach (var sc in shelf[3].scenes) shelf[3].seen.Add(sc);
            Assert.AreNotEqual("holmes", ReadingCoach.Advise(st, shelf).bookId, "끝까지 읽은 뒤에는 다른 책");
        }

        [Test] public void 독서_코치는_동물_단골이_꺼낸_장면_중_못_본_장면을_짚어_준다()
        {
            var st = BookAgent.CreateState(); var shelf = CoachShelf();
            foreach (var b in shelf) { b.runs = 1; b.level = 1; b.seen.UnionWith(new[] { "s1", "s2", "s3" }); }
            st.regulars.Add(new RegularMemory { key = "oz", title = "오즈의 마법사", seen = 1, wrong = 1, asked = new List<string> { "s2", "h" } });
            var tip = ReadingCoach.Advise(st, shelf);
            Assert.AreEqual("oz", tip.bookId); Assert.AreEqual("h", tip.scene); Assert.AreEqual("regular-scene", tip.kind);
            StringAssert.Contains("oz-h", tip.why); StringAssert.Contains("숨은 장면", tip.why);
            shelf[1].seen.Add("h");
            var next = ReadingCoach.Advise(st, shelf);
            Assert.AreEqual("regular", next.kind, "장면은 다 봤지만 단골 추천에서 틀린 책");
            var back = BookAgent.Normalize(JsonUtility.FromJson<AgentState>(JsonUtility.ToJson(st)));
            Assert.AreEqual("", back.coach);
        }

        [Test] public void 동물_단골_보기는_세_권으로_줄이되_정답과_헷갈린_책을_넣는다()
        {
            var cat = UnityEditor.AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/RoseCafe/Data/GameCatalog.asset");
            var books = cat.books; Assert.GreaterOrEqual(books.Count, 7);
            var recs = books.ToDictionary(b => b.id, b => new BookRecord { bookId = b.id, level = 1, runs = 1, scenes = b.scenes.Select(s => s.id).ToList() });
            var st = BookAgent.CreateState();
            st.regulars.Add(new RegularMemory { key = "pride", title = "오만과 편견", seen = 1, wrong = 1, due = 0, confused = new List<Confusion> { new Confusion { title = "『프랑켄슈타인』", count = 1 } } });
            for (int seed = 0; seed < 20; seed++)
            {
                var a = BookAgent.Normalize(JsonUtility.FromJson<AgentState>(JsonUtility.ToJson(st)));
                var ask = RegularTalk.Make(cat.regulars[0], new RegularSave(), books, b => recs[b.id], new System.Random(seed), null, a);
                Assert.LessOrEqual(ask.options.Count, RegularTalk.MaxOptions);
                if (ask.wantBookId != null) CollectionAssert.Contains(ask.options, ask.wantBookId);
                if (ask.wantBookId == "pride") CollectionAssert.Contains(ask.options, "frank", "헷갈렸던 책을 보기에");
                CollectionAssert.AreEqual(books.Select(b => b.id).Where(ask.options.Contains), ask.options, "서가 순서");
            }
        }
    }
}
