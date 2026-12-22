using System;
using System.Collections.Generic;
using System.Linq;

namespace RoseCafe.Quiz
{
    /// <summary>동물 단골에게 한 추천의 기억: 책 하나(또는 '서가에 없는 책' 하나)마다</summary>
    [Serializable]
    public class RegularMemory
    {
        /// <summary>책 id, 또는 서가에 맞는 책이 없는 이야기면 RegularAgent.None</summary>
        public string key, title;
        public int seen, ok, wrong, box, last, due;
        /// <summary>맞힌 단서 종류 (scene 장면 / emotion 감정)</summary>
        public List<string> okClues = new List<string>();
        public string lastClue = "";
        /// <summary>이미 꺼낸 단서 (장면 id 또는 감정 문장)</summary>
        public List<string> asked = new List<string>();
        public List<Confusion> confused = new List<Confusion>();
    }

    /// <summary>오늘 꺼낼 수 있는 책 하나와 그 책의 단서들</summary>
    public class ShelfChoice
    {
        public string key, title;
        public List<string> scenes = new List<string>(), feels = new List<string>();
    }

    /// <summary>에이전트가 정한 오늘의 이야기: 어떤 책을, 어떤 단서(종류와 그 단서)로, 왜</summary>
    public class RegularPlan
    {
        public string key, title, clueKind, clue, kind, why;
    }

    /// <summary>
    /// Bestseller 에이전트의 동물 단골 담당. 단골 후보 퀴즈(BookAgent)와 같은 생각으로
    /// 플레이어가 서가의 어떤 책을 맞히고 헷갈리는지 지켜보다가, 다음 동물 단골이 어떤 책 이야기를 어떤 단서로 꺼낼지 정한다.
    /// 틀린 책은 곧 다시, 맞힌 책은 다른 단서로 확인하고, 아직 안 꺼낸 책과 단서를 먼저 낸다.
    /// '서가에 없는 책'도 하나의 항목으로 보고, 정직하게 거절할 줄 아는지 확인한다. 음료는 손님 기분이 정한다 (에이전트가 고르지 않는다).
    /// 시각 rt는 동물 단골 방문 수다 (단골 후보 문제 수 t와 따로 센다).
    /// </summary>
    public static class RegularAgent
    {
        public const string None = "none";
        public static readonly int[] Interval = { 2, 4, 8, 16, 32 };
        const int MaxBox = 4;

        public static RegularMemory Rec(AgentState st, string key) => st.regulars.Find(m => m.key == key);

        static string Name(ShelfChoice c) => c.key == None ? "서가에 없는 책" : $"『{c.title}』";

        public struct Priority { public double score; public string kind, why; }

        public static Priority PriorityOf(AgentState st, ShelfChoice c, int rt)
        {
            var m = Rec(st, c.key);
            if (m == null)
            {
                if (c.key == None) return rt >= 3
                    ? new Priority { score = 70, kind = "new", why = "서가에 없는 책 이야기를 정직하게 거절하는지 아직 안 봄" }
                    : new Priority { score = 5, kind = "wait", why = "서가에 없는 책 이야기 (처음 두 번은 서가의 책부터)" };
                return new Priority { score = 80, kind = "new", why = "아직 동물 단골에게 물어본 적 없는 책" };
            }
            if (m.due <= rt)
            {
                int late = rt - m.due;
                if (m.box == 0)
                {
                    var mix = m.confused.OrderByDescending(x => x.count).Select(x => x.title).FirstOrDefault();
                    return new Priority { score = 120 + late, kind = "review", why = $"복습 차례: {rt - m.last}번 전에 틀림{(mix != null ? $" ({mix}와 헷갈림)" : "")}" };
                }
                return new Priority { score = 100 + late - m.box * 5, kind = "check", why = $"확인 차례: 맞힌 지 {rt - m.last}번 지남 (기억 {m.box}단계)" };
            }
            return new Priority { score = 10 - Math.Min(9, m.due - rt), kind = "wait", why = $"다시 물을 때까지 {m.due - rt}번 남음 (기억 {m.box}단계)" };
        }

        /// <summary>오늘의 이야기를 정하고 기록한다. choices에는 서가의 책과, 서가에 없는 책이 있으면 None 하나가 들어온다.</summary>
        public static RegularPlan Plan(AgentState st, string who, IList<ShelfChoice> choices, Func<double> r)
        {
            int rt = st.rt + 1; // 이번 방문 번호 (Observe가 기억하는 m.last와 같은 기준)
            ShelfChoice best = null; Priority bp = default; double bs = double.MinValue;
            foreach (var c in choices.Where(c => c.scenes.Count + c.feels.Count > 0))
            {
                var p = PriorityOf(st, c, rt);
                double s = p.score + r() * .5;
                if (s > bs) { best = c; bp = p; bs = s; }
            }
            if (best == null) return null;

            var m = Rec(st, best.key);
            string kind, clueWhy;
            bool hasScene = best.scenes.Count > 0, hasFeel = best.feels.Count > 0;
            if (m == null || m.seen == 0) { kind = hasScene ? "scene" : "emotion"; clueWhy = hasScene ? "처음이라 장면으로" : "감정 단서만 있어서"; }
            else
            {
                string other = m.lastClue == "scene" ? "emotion" : "scene";
                bool otherOk = other == "scene" ? hasScene : hasFeel;
                if (otherOk) { kind = other; clueWhy = m.box == 0 ? "틀렸을 때와 다른 단서로" : $"지난번 {KindName(m.lastClue)}(으)로 맞혔으니 {KindName(other)}(으)로 확인"; }
                else { kind = m.lastClue; clueWhy = $"{KindName(kind)} 단서만 있어서"; }
            }
            var pool = kind == "scene" ? best.scenes : best.feels;
            var fresh = pool.Where(x => m == null || !m.asked.Contains(x)).ToList();
            var from = fresh.Count > 0 ? fresh : pool;
            string clue = from[(int)Math.Floor(r() * from.Count) % from.Count];
            string why = $"{bp.why} · {clueWhy}{(fresh.Count > 0 && m != null && m.seen > 0 ? " · 아직 안 꺼낸 단서" : "")}";

            st.rt++;
            Push(st, new AgentLog { t = rt, type = "regular", who = who, want = best.key, clue = kind, kind = bp.kind, text = $"{who} → {Name(best)} ({KindName(kind)}) · {why}" });
            return new RegularPlan { key = best.key, title = best.title, clueKind = kind, clue = clue, kind = bp.kind, why = why };
        }

        static string KindName(string k) => k == "emotion" ? "감정" : "장면";

        /// <summary>추천 결과를 기억한다. picked는 고른 책 제목(없으면 '맞는 책 없음').</summary>
        public static void Observe(AgentState st, RegularPlan plan, string pickedTitle, bool ok, string who)
        {
            if (plan == null) return;
            int rt = st.rt;
            var m = Rec(st, plan.key);
            if (m == null) { m = new RegularMemory { key = plan.key, title = plan.title }; st.regulars.Add(m); }
            m.seen++; m.last = rt; m.lastClue = plan.clueKind;
            if (!m.asked.Contains(plan.clue)) m.asked.Add(plan.clue);
            string name = plan.key == None ? "서가에 없는 책" : $"『{plan.title}』";
            if (ok)
            {
                m.ok++; m.box = Math.Min(MaxBox, m.box + 1); m.due = rt + Interval[m.box];
                if (!m.okClues.Contains(plan.clueKind)) m.okClues.Add(plan.clueKind);
                Push(st, new AgentLog { t = rt, type = "regular-result", who = who, want = plan.key, ok = true, text = $"{name} {(plan.key == None ? "정직하게 거절" : "맞힘")} → 기억 {m.box}단계, {Interval[m.box]}번 뒤 다시 확인" });
            }
            else
            {
                m.wrong++; m.box = 0; m.due = rt + Interval[0];
                string p = string.IsNullOrEmpty(pickedTitle) ? "맞는 책 없음" : pickedTitle;
                var c = m.confused.Find(x => x.title == p);
                if (c == null) m.confused.Add(new Confusion { title = p, count = 1 }); else c.count++;
                Push(st, new AgentLog { t = rt, type = "regular-result", who = who, want = plan.key, ok = false, text = $"{name} 대신 {p} → {Interval[0]}번 뒤 다시 물음" });
            }
        }

        static void Push(AgentState st, AgentLog e)
        {
            st.log.Insert(0, e);
            if (st.log.Count > BookAgent.LogMax) st.log.RemoveRange(BookAgent.LogMax, st.log.Count - BookAgent.LogMax);
        }
    }
}
