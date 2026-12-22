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
    }
}
