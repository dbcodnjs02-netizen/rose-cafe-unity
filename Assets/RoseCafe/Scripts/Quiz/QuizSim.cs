using System;
using System.Collections.Generic;
using System.Linq;

namespace RoseCafe.Quiz
{
    // 가상 플레이어 시뮬레이터 (북카페 타이쿤 sim/simulate.cjs를 그대로 옮김)
    //
    // 같은 가상 플레이어에게 서로 다른 출제 방식으로 책 추천 문제를 내고,
    // 정해진 문제 수가 끝났을 때 플레이어가 책을 몇 권이나 기억하는지 비교한다.
    // 난수(mulberry32)와 그 난수를 쓰는 순서가 웹과 같아서, 같은 시드면 웹과 같은 결과가 나온다.

    /// <summary>시드가 같으면 같은 난수열 (mulberry32, JS와 비트 단위로 같다)</summary>
    public static class SimRng
    {
        public static Func<double> Make(uint seed)
        {
            uint a = seed;
            return () =>
            {
                unchecked
                {
                    a += 0x6D2B79F5;
                    uint t = a;
                    t = (t ^ (t >> 15)) * (t | 1);
                    t ^= t + (t ^ (t >> 7)) * (t | 61);
                    return (t ^ (t >> 14)) / 4294967296.0;
                }
            };
        }
    }

    /// <summary>가상 플레이어 규칙 (에이전트를 만들기 전에 웹에서 먼저 정해 커밋한 값)</summary>
    public class LearnerParams
    {
        public double recallCorrect = .97, sameGenreWeight = 3, encode = .5, firstStab = 8, growth = 2;
        public LearnerParams With(Action<LearnerParams> change) { var p = (LearnerParams)MemberwiseClone(); change(p); return p; }
    }

    /// <summary>
    /// 가상 플레이어 (학습자 모델)
    /// - 책마다 "기억했는지"와 "기억 안정도(stab, 문제 수 단위)"를 가진다.
    /// - 지금 떠올릴 확률 = 기억했으면 exp(-(지난 문제 수) / stab), 아니면 0.
    /// - 떠올리면 97% 확률로 정답. 못 떠올리면 보기 중에서 찍는다 (손님이 말한 장르와 같은 책을 3배 더 잘 고른다).
    /// - 정답을 알게 되면(맞혔거나, 틀린 뒤 정답을 보여 줬거나) 배운다. 틀렸는데 정답을 못 보면 배우지 못한다.
    /// </summary>
    public class Learner
    {
        class Mem { public bool learned; public double stab; public int last; }
        readonly Dictionary<string, Mem> mem = new Dictionary<string, Mem>();
        readonly Func<double> r;
        readonly LearnerParams prm;
        public Learner(Func<double> r, LearnerParams prm) { this.r = r; this.prm = prm; }

        public int Seen => mem.Count;
        public double RecallP(string title, int t) => mem.TryGetValue(title, out var m) && m.learned ? Math.Exp(-(t - m.last) / m.stab) : 0;

        public struct Answer { public string picked; public bool recalled; public double p; }

        public Answer Respond(Question q, string genre, int t)
        {
            double p = RecallP(q.want, t);
            if (r() < p && r() < prm.recallCorrect) return new Answer { picked = q.want, recalled = true, p = p };
            var weights = q.options.Select(title => QuizData.GenreOf(title) == genre ? prm.sameGenreWeight : 1).ToList();
            double x = r() * weights.Sum();
            for (int i = 0; i < q.options.Count; i++)
            {
                x -= weights[i];
                if (x <= 0) return new Answer { picked = q.options[i], recalled = false, p = p };
            }
            return new Answer { picked = q.options[q.options.Count - 1], recalled = false, p = p };
        }

        public void Learn(Question q, Answer res, int t, bool revealed)
        {
            if (!mem.TryGetValue(q.want, out var m)) mem[q.want] = m = new Mem { last = t };
            bool correct = res.picked == q.want;
            if (correct && res.recalled) m.stab *= 1 + prm.growth * (1 - res.p);
            else if (correct || revealed)
            {
                if (!m.learned && r() < prm.encode) { m.learned = true; m.stab = prm.firstStab; }
            }
            m.last = t;
        }

        /// <summary>지금 시험을 보면 떠올릴 책 수의 기댓값 (49권 기준)</summary>
        public double Known(int t) => QuizData.Books.Sum(b => RecallP(b.title, t));
    }

    /// <summary>출제 방식: 누구를 보낼지, 어떤 문제를 낼지, 답을 보고 무엇을 기록할지</summary>
    public interface IQuizPolicy
    {
        string Name { get; }
        AgentState Init();
        Candidate ChooseCandidate(IReadOnlyList<Candidate> unmet, Dictionary<int, Court> courtship, AgentState st, int t, Func<double> r);
        Question MakeQuestion(Candidate reg, Court ct, AgentState st, int t, Func<double> r);
        void Observe(AgentState st, Candidate reg, Question q, string picked, bool ok, int t);
    }

    /// <summary>Project 1 그대로 (무작위): 웹 index.html의 단골 후보 등장 코드와 문제 만들기를 옮긴 것</summary>
    public class RandomPolicy : IQuizPolicy
    {
        public string Name => "Project 1 (무작위)";
        public AgentState Init() => null;
        static T Pick<T>(IList<T> arr, Func<double> r) => arr[(int)Math.Floor(r() * arr.Count) % arr.Count];

        public Candidate ChooseCandidate(IReadOnlyList<Candidate> unmet, Dictionary<int, Court> courtship, AgentState st, int t, Func<double> r)
        {
            var wooing = unmet.Where(reg => courtship.TryGetValue(reg.id, out var c) && c.hits > 0).ToList();
            return wooing.Count > 0 && r() < .6 ? Pick(wooing, r) : Pick(unmet.ToList(), r);
        }

        public Question MakeQuestion(Candidate reg, Court ct, AgentState st, int t, Func<double> r)
        {
            var pool = QuizData.Pool(reg.pref);
            var left = pool.Where(x => !ct.books.Contains(x)).ToList();
            string want = !ct.books.Contains(reg.answer) ? reg.answer : Pick(left.Count > 0 ? left : pool.ToList(), r);
            string clue = ct.hits % 2 == 0 ? "plot" : "feel";
            var same = BookAgent.ShuffleWith(pool.Where(x => x != want).ToList(), r).Take(1);
            var others = BookAgent.ShuffleWith(QuizData.Books.Where(b => b.genre != reg.pref).ToList(), r).Take(2).Select(b => b.title);
            var all = new List<string> { want }; all.AddRange(same); all.AddRange(others);
            return new Question { want = want, clue = clue, kind = "random", why = "", options = BookAgent.ShuffleWith(all, r) };
        }

        public void Observe(AgentState st, Candidate reg, Question q, string picked, bool ok, int t) { }
    }

    /// <summary>Bestseller 에이전트</summary>
    public class AgentPolicy : IQuizPolicy
    {
        public string Name => "Bestseller 에이전트";
        public AgentState Init() => BookAgent.CreateState();
        public Candidate ChooseCandidate(IReadOnlyList<Candidate> unmet, Dictionary<int, Court> courtship, AgentState st, int t, Func<double> r) =>
            BookAgent.ChooseCandidate(unmet, id => courtship.TryGetValue(id, out var c) ? c : null, st, t, r);
        public Question MakeQuestion(Candidate reg, Court ct, AgentState st, int t, Func<double> r) => BookAgent.MakeQuestion(reg, ct, st, t, r);
        public void Observe(AgentState st, Candidate reg, Question q, string picked, bool ok, int t) => BookAgent.Observe(st, q, picked, ok, t, reg.name);
    }

    public class SimResult
    {
        public double known, accuracy;
        public int seen, regulars;
        public List<(int t, double known)> curve = new List<(int, double)>();
    }

    public static class QuizSim
    {
        /// <summary>한 번 돌리기. steps: 책 추천 문제 수, reveal: 틀렸을 때 정답을 보여 주는지(비교 카드)</summary>
        public static SimResult RunOnce(IQuizPolicy policy, uint seed, int steps = 120, bool reveal = false, LearnerParams prm = null)
        {
            prm ??= new LearnerParams();
            var r = SimRng.Make(seed);
            var learner = new Learner(SimRng.Make(unchecked(seed * 7919 + 1)), prm);
            var courtship = new Dictionary<int, Court>();
            var regulars = new HashSet<int>();
            var st = policy.Init();
            int correct = 0;
            var res = new SimResult();
            for (int t = 1; t <= steps; t++)
            {
                var unmet = QuizData.Candidates.Where(c => !regulars.Contains(c.id)).ToList();
                if (unmet.Count == 0) break;
                var reg = policy.ChooseCandidate(unmet, courtship, st, t, r);
                if (!courtship.TryGetValue(reg.id, out var ct)) courtship[reg.id] = ct = new Court { id = reg.id };
                var q = policy.MakeQuestion(reg, ct, st, t, r);
                var ans = learner.Respond(q, reg.pref, t);
                bool ok = ans.picked == q.want;
                if (ok)
                {
                    correct++;
                    ct.hits++;
                    if (!ct.books.Contains(q.want)) ct.books.Add(q.want);
                    if (ct.hits >= QuizData.CourtNeed) regulars.Add(reg.id);
                }
                policy.Observe(st, reg, q, ans.picked, ok, t);
                learner.Learn(q, ans, t, reveal);
                if (t % 10 == 0) res.curve.Add((t, learner.Known(t)));
            }
            res.known = learner.Known(steps);
            res.seen = learner.Seen;
            res.accuracy = (double)correct / steps;
            res.regulars = regulars.Count;
            return res;
        }

        public struct Condition { public string key, label; public IQuizPolicy policy; public bool reveal; }

        public static readonly Condition[] Conditions =
        {
            new Condition { key = "p1", label = "Project 1 (무작위, 틀리면 정답 안 알려 줌)", policy = new RandomPolicy(), reveal = false },
            new Condition { key = "p1r", label = "무작위 + 비교 카드(정답 보여 줌)", policy = new RandomPolicy(), reveal = true },
            new Condition { key = "ag", label = "에이전트 + 비교 카드", policy = new AgentPolicy(), reveal = true },
            new Condition { key = "ag0", label = "에이전트만 (비교 카드 없음)", policy = new AgentPolicy(), reveal = false },
        };

        public static List<SimResult> Run(Condition c, int seeds = 30, int steps = 120, LearnerParams prm = null) =>
            Enumerable.Range(1, seeds).Select(s => RunOnce(c.policy, (uint)s, steps, c.reveal, prm)).ToList();

        static double Mean(IEnumerable<double> xs) { var l = xs.ToList(); return l.Sum() / l.Count; }
        static double Sd(IEnumerable<double> xs) { var l = xs.ToList(); double m = Mean(l); return Math.Sqrt(Mean(l.Select(x => (x - m) * (x - m)))); }

        /// <summary>웹 sim/compare.cjs와 같은 표를 마크다운으로 만든다</summary>
        public static string Report(int seeds = 30, int steps = 120)
        {
            var results = Conditions.ToDictionary(c => c.key, c => Run(c, seeds, steps));
            var lines = new List<string>
            {
                "# 시뮬레이션 결과 (Unity C# 에이전트)", "",
                $"가상 플레이어 {seeds}명(시드 1~{seeds}), 책 추천 문제 {steps}개. 모든 조건이 같은 시드를 쓴다.", "",
                "| 조건 | 기억한 책(49권 중) | 만난 책 | 정답률 | 단골 수 |", "|---|---|---|---|---|",
            };
            foreach (var c in Conditions)
            {
                var rs = results[c.key];
                lines.Add($"| {c.label} | {Mean(rs.Select(x => x.known)):0.0} ± {Sd(rs.Select(x => x.known)):0.0} | {Mean(rs.Select(x => (double)x.seen)):0.0} | {Mean(rs.Select(x => x.accuracy)) * 100:0}% | {Mean(rs.Select(x => (double)x.regulars)):0.0} |");
            }
            int wins = Enumerable.Range(0, seeds).Count(i => results["ag"][i].known > results["p1r"][i].known);
            lines.Add("");
            lines.Add($"같은 시드 짝 비교: 에이전트+카드가 무작위+카드보다 더 많이 기억한 경우 {wins}/{seeds}");
            lines.Add("");
            lines.Add("## 민감도 (가상 플레이어 규칙을 바꿨을 때, 기억한 책 평균)");
            lines.Add("");
            lines.Add("| 바꾼 규칙 | Project 1 | 무작위+카드 | 에이전트+카드 |");
            lines.Add("|---|---|---|---|");
            var basic = new LearnerParams();
            var variants = new (string label, LearnerParams p)[]
            {
                ("기본값", basic),
                ("새로 기억할 확률 0.3", basic.With(p => p.encode = .3)),
                ("새로 기억할 확률 0.7", basic.With(p => p.encode = .7)),
                ("처음 기억 안정도 4문제", basic.With(p => p.firstStab = 4)),
                ("처음 기억 안정도 16문제", basic.With(p => p.firstStab = 16)),
                ("같은 장르 찍기 가중치 1", basic.With(p => p.sameGenreWeight = 1)),
            };
            foreach (var (label, p) in variants)
            {
                var row = new[] { "p1", "p1r", "ag" }.Select(k => Mean(Run(Conditions.First(c => c.key == k), seeds, steps, p).Select(x => x.known)).ToString("0.0"));
                lines.Add($"| {label} | {string.Join(" | ", row)} |");
            }
            return string.Join("\n", lines) + "\n";
        }
    }
}
