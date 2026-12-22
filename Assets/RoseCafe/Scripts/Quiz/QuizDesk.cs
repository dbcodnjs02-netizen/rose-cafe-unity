using System;
using System.Collections.Generic;
using System.Linq;

namespace RoseCafe.Quiz
{
    /// <summary>책 추천 문제의 답을 확인한 결과</summary>
    public struct QuizResult
    {
        public bool ok;
        /// <summary>이번에 단골이 되었다 (CourtNeed번째 정답)</summary>
        public bool joined;
        public int hits, coins, gems, xp;
    }

    /// <summary>
    /// 단골 후보의 책 추천 문제를 맡는다 (북카페 타이쿤의 단골 후보 + Bestseller 에이전트).
    /// 누가 올지, 무엇을 물을지는 에이전트(BookAgent)가 정하고, 여기서는 기록과 보상을 맡는다.
    /// 서로 다른 책으로 CourtNeed번 맞히면 단골이 되어 더는 후보로 오지 않는다.
    /// UnityEngine을 쓰지 않는다.
    /// </summary>
    public class QuizDesk
    {
        public AgentState Agent { get; private set; }
        readonly List<Court> courtship;
        readonly List<int> joined;
        readonly Func<double> r;

        public QuizDesk(AgentState agent, List<Court> courtship, List<int> joined, Func<double> random)
        {
            Agent = BookAgent.Normalize(agent);
            this.courtship = (courtship ?? new List<Court>()).Where(c => c != null && QuizData.FindCandidate(c.id) != null).ToList();
            foreach (var c in this.courtship) c.books ??= new List<string>();
            this.joined = (joined ?? new List<int>()).Distinct().ToList();
            r = random ?? new Random().NextDouble;
        }

        public IReadOnlyList<Court> Courtship => courtship;
        public IReadOnlyList<int> Joined => joined;
        public bool IsJoined(int id) => joined.Contains(id);
        public Court Find(int id) => courtship.Find(c => c.id == id);
        public Court CourtOf(int id)
        {
            var c = Find(id);
            if (c == null) courtship.Add(c = new Court { id = id });
            return c;
        }

        /// <summary>다음 단골 후보: 아직 단골이 아니고 지금 매장에 없는 후보 중 에이전트가 고른다. 없으면 null.</summary>
        public Candidate Choose(ICollection<int> present)
        {
            var unmet = QuizData.Candidates.Where(c => !joined.Contains(c.id) && (present == null || !present.Contains(c.id))).ToList();
            return unmet.Count == 0 ? null : BookAgent.ChooseCandidate(unmet, Find, Agent, null, r);
        }

        /// <summary>이 후보가 할 이야기(문제). t는 문제 번호로, 답할 때 그대로 돌려준다.</summary>
        public Question Ask(Candidate who, out int t)
        {
            t = Agent.t + 1;
            return BookAgent.MakeQuestion(who, CourtOf(who.id), Agent, t, r);
        }

        /// <summary>
        /// 답을 확인하고 에이전트에 알린다. 맞히면 코인과 경험치, 단골이 되면 보너스.
        /// 보상: 맞힘 20 + 레벨×5 코인, 경험치 15 / 단골 등록 100 + 레벨×20 코인, 보석 3 (웹: 60+레벨×4, 200+레벨×10, 금 3을 Unity 물가에 맞춤)
        /// </summary>
        public QuizResult Answer(Candidate who, Question q, int t, string picked, int level)
        {
            bool ok = picked == q.want;
            BookAgent.Observe(Agent, q, picked, ok, t, who.name);
            var ct = CourtOf(who.id);
            var res = new QuizResult { ok = ok };
            if (ok)
            {
                ct.hits++;
                if (!ct.books.Contains(q.want)) ct.books.Add(q.want);
                res.xp = 15;
                if (ct.hits >= QuizData.CourtNeed && !joined.Contains(who.id))
                {
                    joined.Add(who.id);
                    res.joined = true;
                    res.coins = 100 + level * 20; res.gems = 3;
                }
                else res.coins = 20 + level * 5;
            }
            res.hits = ct.hits;
            return res;
        }

        public void Export(out AgentState agent, out List<Court> court, out List<int> regulars)
        {
            agent = Agent;
            court = courtship.Select(c => new Court { id = c.id, hits = c.hits, books = new List<string>(c.books) }).ToList();
            regulars = new List<int>(joined);
        }
    }
}
