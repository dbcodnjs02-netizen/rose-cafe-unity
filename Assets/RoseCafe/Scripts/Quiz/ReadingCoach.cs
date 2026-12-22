using System;
using System.Collections.Generic;
using System.Linq;

namespace RoseCafe.Quiz
{
    /// <summary>서가의 책 한 권을 코치가 볼 수 있게 줄인 것: 장면 목록, 숨은 장면, 플레이어가 본 장면, 별</summary>
    public class ShelfBook
    {
        public string id, title;
        public List<string> scenes = new List<string>();
        public HashSet<string> hidden = new HashSet<string>(), seen = new HashSet<string>();
        public Dictionary<string, string> sceneTitles = new Dictionary<string, string>();
        public int level, runs;
    }

    /// <summary>코치의 권유 하나: 어떤 책을(장면까지 정할 수 있으면 장면도), 무슨 근거로(kind), 왜</summary>
    public class ReadingTip
    {
        public string bookId, title, scene = "", sceneTitle = "", kind, why;
        public double score;
        public string Key => $"{bookId}:{scene}";
    }

    /// <summary>
    /// Bestseller 에이전트의 독서 코치 담당. 단골 후보 퀴즈(BookAgent)와 동물 단골(RegularAgent)이 남긴 기억을 보고
    /// 서가에서 다음에 읽을 책 한 권(가능하면 장면까지)을 이유와 함께 권한다.
    ///   1. 퀴즈에서 틀렸는데 서가에 있고 아직 끝까지 겪지 않은 책  ― 직접 겪으면 줄거리가 기억에 남는다
    ///   2. 동물 단골이 꺼낸 장면인데 아직 못 본 장면              ― 다음에 같은 이야기를 들으면 알아본다
    ///   3. 동물 단골 추천에서 헷갈린 책                          ― 다시 읽어 차이를 본다
    ///   4. 퀴즈에서 만났지만 안 읽은 책 → 안 읽은 책 → 끝까지 안 겪은 책 → 숨은 장면이 남은 책
    /// 같은 점수면 서가 순서대로 정한다 (난수를 쓰지 않는다).
    /// </summary>
    public static class ReadingCoach
    {
        public static List<ReadingTip> Rank(AgentState st, IList<ShelfBook> shelf)
        {
            st = BookAgent.Normalize(st);
            var tips = new List<ReadingTip>();
            for (int i = 0; i < shelf.Count; i++)
            {
                var b = shelf[i];
                double order = (shelf.Count - i) * .01; // 같은 점수면 서가 앞쪽
                var quiz = st.books.Find(m => m.title == b.title);
                var reg = st.regulars.Find(m => m.key == b.id);
                bool unread = b.runs == 0 && b.seen.Count == 0;

                if (quiz != null && quiz.wrong > 0 && b.level == 0)
                {
                    var top = quiz.confused.OrderByDescending(c => c.count).Select(c => c.title).FirstOrDefault();
                    tips.Add(Tip(b, "quiz", 100 + 10 * quiz.wrong + (quiz.box == 0 ? 10 : 0) + order,
                        $"단골 후보 퀴즈에서 {quiz.wrong}번 틀린 책{(top != null ? $" (「{top}」와 헷갈림)" : "")} · 직접 겪어 보면 줄거리가 남아요"));
                }
                if (reg != null)
                {
                    var missed = reg.asked.Where(a => b.scenes.Contains(a) && !b.seen.Contains(a)).ToList();
                    if (missed.Count > 0)
                    {
                        var sc = missed[0];
                        var t = Tip(b, "regular-scene", 90 + 10 * reg.wrong + order,
                            $"동물 단골이 꺼낸 장면 「{b.sceneTitles[sc]}」을 아직 못 봤어요{(reg.wrong > 0 ? $" · 단골 추천에서 {reg.wrong}번 틀림" : "")}{(b.hidden.Contains(sc) ? " · 숨은 장면이라 다른 선택지를 골라야 해요" : "")}");
                        t.scene = sc; t.sceneTitle = b.sceneTitles[sc];
                        tips.Add(t);
                    }
                    else if (reg.wrong > 0 && reg.box == 0)
                    {
                        var top = reg.confused.OrderByDescending(c => c.count).Select(c => c.title).FirstOrDefault();
                        tips.Add(Tip(b, "regular", 70 + 10 * reg.wrong + order,
                            $"동물 단골 추천에서 {reg.wrong}번 틀린 책{(top != null ? $" ({top}와 헷갈림)" : "")} · 다시 읽으면 차이가 보여요"));
                    }
                }
                if (unread && quiz != null) tips.Add(Tip(b, "quiz-met", 60 + order, "단골 후보 퀴즈에서 만났지만 아직 읽지 않은 책"));
                else if (unread) tips.Add(Tip(b, "new", 50 + order, "아직 들어가 보지 않은 책"));
                else if (b.level == 0) tips.Add(Tip(b, "unfinished", 40 + order, "끝까지 겪지 않은 책 · 끝까지 읽으면 서가에 꽂혀요"));
                else
                {
                    int left = b.hidden.Count(h => !b.seen.Contains(h));
                    if (left > 0) tips.Add(Tip(b, "hidden", 20 + left + order, $"숨은 장면이 {left}개 남은 책"));
                }
            }
            return tips.OrderByDescending(t => t.score).ToList();
        }

        /// <summary>지금 가장 권할 책 하나. 권할 것이 없으면 null.</summary>
        public static ReadingTip Advise(AgentState st, IList<ShelfBook> shelf) => Rank(st, shelf).FirstOrDefault();

        /// <summary>권유가 바뀌었을 때만 결정 기록에 남긴다 (서가를 열 때마다 같은 줄이 쌓이지 않게).</summary>
        public static bool Note(AgentState st, ReadingTip tip)
        {
            if (st == null || tip == null || st.coach == tip.Key) return false;
            st.coach = tip.Key;
            st.log.Insert(0, new AgentLog { t = st.t, type = "coach", want = tip.bookId, kind = tip.kind, text = $"독서 코치 → 『{tip.title}』{(tip.scene != "" ? $" 「{tip.sceneTitle}」" : "")} · {tip.why}" });
            if (st.log.Count > BookAgent.LogMax) st.log.RemoveRange(BookAgent.LogMax, st.log.Count - BookAgent.LogMax);
            return true;
        }

        static ReadingTip Tip(ShelfBook b, string kind, double score, string why) => new ReadingTip { bookId = b.id, title = b.title, kind = kind, score = score, why = why };
    }
}
