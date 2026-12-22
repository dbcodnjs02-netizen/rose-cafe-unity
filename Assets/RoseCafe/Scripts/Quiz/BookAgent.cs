using System;
using System.Collections.Generic;
using System.Linq;

namespace RoseCafe.Quiz
{
    // =========================================================
    // Bestseller 에이전트: 책 추천 문제를 내는 출제자 (북카페 타이쿤 agent.js를 그대로 옮김)
    //
    // 플레이어는 손님 이야기를 듣고 직접 책을 고른다.
    // 에이전트는 플레이어가 무엇을 알고 무엇을 헷갈리는지 기록해 두고, 단골 후보가 올 때마다 정한다.
    //   1) 어느 후보를 보낼지 (그 후보의 장르에 복습할 책이 있는지)
    //   2) 그 후보가 어떤 책 이야기를 꺼낼지 (복습 · 새 책 · 확인)
    //   3) 줄거리와 느낀 점 중 어떤 단서로 말할지
    //   4) 보기 4권에 어떤 오답을 넣을지 (헷갈렸던 책 · 최근 정답률에 맞춘 난이도)
    // 결정마다 이유를 log에 남긴다.
    //
    // 웹과 같은 결정을 하도록 난수를 쓰는 순서까지 agent.js와 같게 했다 (QuizSim이 웹 시뮬레이션 결과를 그대로 재현한다).
    // UnityEngine을 쓰지 않는다: Unity 밖(dotnet)에서도 돌려 볼 수 있다.
    // =========================================================

    [Serializable] public class Confusion { public string title; public int count; }

    /// <summary>책 한 권의 기억 기록. box는 라이트너 상자 단계(0~4), due는 다시 낼 차례(문제 번호).</summary>
    [Serializable]
    public class BookMemory
    {
        public string title;
        public int seen, ok, wrong, box, last, due;
        public List<string> okClues = new List<string>();
        public string lastClue = "";
        public List<Confusion> confused = new List<Confusion>();
    }

    /// <summary>결정 기록 한 줄. type: candidate(누구를 보냈나) / question(무엇을 물었나) / result(답이 어땠나)</summary>
    [Serializable]
    public class AgentLog
    {
        public int t;
        public string type, who, text, want, clue, kind;
        public bool ok;
    }

    [Serializable]
    public class AgentState
    {
        public int v = BookAgent.Version, t, sinceNew;
        public List<BookMemory> books = new List<BookMemory>();
        public List<bool> recent = new List<bool>();
        public List<AgentLog> log = new List<AgentLog>();
        /// <summary>동물 단골 담당 (RegularAgent): 방문 수와 책마다의 기억</summary>
        public int rt;
        public List<RegularMemory> regulars = new List<RegularMemory>();
        /// <summary>독서 코치(ReadingCoach)가 마지막으로 권한 것 (책id:장면id)</summary>
        public string coach = "";
    }

    /// <summary>문제 하나: 정답(want), 단서(plot 줄거리 / feel 느낀 점), 보기 4권, 종류(new/review/check/wait), 이유</summary>
    public class Question
    {
        public string want, clue, kind, why;
        public List<string> options = new List<string>();
    }

    public static class BookAgent
    {
        public const int Version = 1;
        /// <summary>기억 단계별 다음 복습까지의 문제 수 (라이트너 상자)</summary>
        public static readonly int[] Interval = { 2, 5, 12, 25, 50 };
        /// <summary>이 단계 이상이면 '확실히 아는 책'</summary>
        public const int MasteredBox = 3;
        /// <summary>복습·확인 문제가 이만큼 이어지면 새 책을 하나 끼워 넣는다 (아는 책 수를 넓히려고)</summary>
        public const int NewEvery = 3;
        public const int LogMax = 60, RecentMax = 10;

        public static AgentState CreateState() => new AgentState();

        /// <summary>저장된 값이 깨졌거나 비어 있어도 쓸 수 있게 고친다</summary>
        public static AgentState Normalize(AgentState st)
        {
            if (st == null) return CreateState();
            st.v = Version;
            st.books = (st.books ?? new List<BookMemory>()).Where(b => b != null && !string.IsNullOrEmpty(b.title)).ToList();
            foreach (var b in st.books)
            {
                b.okClues ??= new List<string>();
                b.confused = (b.confused ?? new List<Confusion>()).Where(c => c != null && !string.IsNullOrEmpty(c.title)).ToList();
                b.lastClue ??= "";
            }
            st.recent = st.recent ?? new List<bool>();
            if (st.recent.Count > RecentMax) st.recent = st.recent.Skip(st.recent.Count - RecentMax).ToList();
            st.log = (st.log ?? new List<AgentLog>()).Take(LogMax).ToList();
            st.regulars = (st.regulars ?? new List<RegularMemory>()).Where(m => m != null && !string.IsNullOrEmpty(m.key)).ToList();
            foreach (var m in st.regulars) { m.okClues ??= new List<string>(); m.asked ??= new List<string>(); m.confused ??= new List<Confusion>(); m.lastClue ??= ""; }
            st.coach ??= "";
            return st;
        }

        static BookMemory Rec(AgentState st, string title) => st.books.Find(b => b.title == title);
        static string NameOf(string title) => $"「{title}」";
        static List<string> TopConfused(BookMemory b) => b.confused.OrderByDescending(c => c.count).Select(c => c.title).ToList(); // 안정 정렬 (JS sort와 같다)
        static int Count(BookMemory b, string title) => b.confused.Find(c => c.title == title)?.count ?? 0;
        static int Round(double x) => (int)Math.Floor(x + .5); // JS Math.round

        public struct Priority { public double score; public string kind, why; }

        /// <summary>이 책을 지금 낼 이유가 얼마나 큰가</summary>
        public static Priority PriorityOf(AgentState st, string title, int t)
        {
            var b = Rec(st, title);
            if (b == null)
            {
                if (st.sinceNew >= NewEvery) return new Priority { score = 250, kind = "new", why = $"복습이 {st.sinceNew}번 이어져 새 책 소개" };
                return new Priority { score = 50, kind = "new", why = "아직 한 번도 안 나온 새 책" };
            }
            if (b.due <= t)
            {
                int late = t - b.due;
                if (b.box == 0)
                {
                    var mix = TopConfused(b).FirstOrDefault();
                    return new Priority { score = 100 + late + 20, kind = "review", why = $"복습 차례: 문제 {t - b.last}개 전에 틀림{(mix != null ? $" (헷갈린 책: {NameOf(mix)})" : "")}" };
                }
                return new Priority { score = 100 + late - b.box * 5, kind = "check", why = $"확인 차례: 맞힌 지 문제 {t - b.last}개 지남 (기억 {b.box}단계)" };
            }
            return new Priority { score = 10 - Math.Min(9, b.due - t) + (b.box >= MasteredBox ? -5 : 0), kind = "wait", why = $"복습까지 문제 {b.due - t}개 남음 (기억 {b.box}단계)" };
        }

        /// <summary>이 후보가 꺼낼 수 있는 책: 같은 장르에서 아직 이 후보에게 맞히지 않은 책</summary>
        static string[] BooksFor(Candidate reg, Court ct)
        {
            var pool = QuizData.Pool(reg.pref);
            var done = ct?.books ?? new List<string>();
            var left = pool.Where(t => !done.Contains(t)).ToArray();
            return left.Length > 0 ? left : pool;
        }

        class Pick { public string title; public Priority p; public double score; }

        static Pick BestBook(AgentState st, Candidate reg, Court ct, int t, Func<double> r)
        {
            Pick best = null;
            foreach (var title in BooksFor(reg, ct))
            {
                var p = PriorityOf(st, title, t);
                double score = p.score + r() * .5; // 같은 점수면 무작위
                if (best == null || score > best.score) best = new Pick { title = title, p = p, score = score };
            }
            return best;
        }

        static void PushLog(AgentState st, AgentLog e)
        {
            st.log.Insert(0, e);
            if (st.log.Count > LogMax) st.log.RemoveRange(LogMax, st.log.Count - LogMax);
        }

        /// <summary>1) 어느 단골 후보를 보낼지. court(id)는 그 후보와 쌓은 기록(없으면 null).</summary>
        public static Candidate ChooseCandidate(IReadOnlyList<Candidate> unmet, Func<int, Court> court, AgentState st, int? t, Func<double> r)
        {
            int now = t ?? st.t + 1;
            Candidate bestReg = null; Pick bestBook = null; double bestScore = 0;
            foreach (var reg in unmet)
            {
                var ct = court(reg.id);
                var b = BestBook(st, reg, ct, now, r);
                // 같은 책을 낼 수 있으면 단골에 가까운 후보를 먼저 (단골 등록이 늦어지지 않게)
                double score = b.score + (ct?.hits ?? 0) * .4;
                if (bestReg == null || score > bestScore) { bestReg = reg; bestBook = b; bestScore = score; }
            }
            if (bestReg == null) return null;
            PushLog(st, new AgentLog { t = now, type = "candidate", who = bestReg.name, text = $"{bestReg.name}님({bestReg.pref})을 보냄 — {NameOf(bestBook.title)} {bestBook.p.why}" });
            return bestReg;
        }

        public static double? RecentAccuracy(AgentState st)
        {
            if (st.recent.Count < 3) return null;
            return (double)st.recent.Count(x => x) / st.recent.Count;
        }

        /// <summary>2)~4) 문제 만들기</summary>
        public static Question MakeQuestion(Candidate reg, Court ct, AgentState st, int? t, Func<double> r)
        {
            int now = t ?? st.t + 1;
            var pick = BestBook(st, reg, ct, now, r);
            string want = pick.title;
            var b = Rec(st, want);
            var reasons = new List<string> { pick.p.why };

            // 3) 단서
            string clue = "plot";
            if (b == null) reasons.Add("처음이라 줄거리로");
            else if (b.okClues.Contains("plot") && !b.okClues.Contains("feel")) { clue = "feel"; reasons.Add("줄거리로는 맞혔으니 느낀 점으로 확인"); }
            else if (b.okClues.Contains("feel") && !b.okClues.Contains("plot")) { clue = "plot"; reasons.Add("느낀 점으로는 맞혔으니 줄거리로 확인"); }
            else if (!string.IsNullOrEmpty(b.lastClue)) { clue = b.lastClue == "plot" ? "feel" : "plot"; reasons.Add("지난번과 다른 단서로"); }

            // 4) 오답 보기
            var sameGenre = QuizData.Pool(reg.pref).Where(x => x != want).ToList();
            var wrongs = new List<string>();
            void Add(string x) { if (x != null && x != want && !wrongs.Contains(x) && wrongs.Count < 3) wrongs.Add(x); }
            // 헷갈렸던 책 (이 책을 다른 책으로 착각했거나, 다른 책 자리에 이 책을 골랐던 경우)
            var mixed = new List<string>();
            void Mix(string x) { if (!mixed.Contains(x)) mixed.Add(x); }
            if (b != null) foreach (var x in TopConfused(b)) Mix(x);
            foreach (var other in st.books) if (Count(other, want) > 0) Mix(other.title);
            var mixedList = mixed.Take(2).ToList();
            mixedList.ForEach(Add);
            if (mixedList.Count > 0) reasons.Add($"보기에 헷갈렸던 책 {string.Join("·", mixedList.Select(NameOf))} 넣음");
            // 최근 정답률로 같은 장르 오답 수를 정한다 (목표 60~80%)
            var acc = RecentAccuracy(st);
            int nSame = 1;
            if (acc != null && acc >= .8) nSame = 2;
            else if (acc != null && acc < .6) nSame = 0;
            int SameIn() => wrongs.Count(y => QuizData.GenreOf(y) == reg.pref);
            int sameIn = SameIn();
            foreach (var x in ShuffleWith(sameGenre, r)) { if (SameIn() >= Math.Max(nSame, sameIn)) break; Add(x); }
            if (acc != null) reasons.Add($"최근 정답률 {Round(acc.Value * 100)}% → 같은 장르 오답 {nSame}권");
            // 나머지는 다른 장르에서, 이미 만난 책을 먼저 (헷갈리기 쉬운 비교)
            var others = QuizData.Books.Where(x => x.genre != reg.pref).Select(x => x.title).ToList();
            var seenOthers = ShuffleWith(others.Where(x => Rec(st, x) != null).ToList(), r);
            var freshOthers = ShuffleWith(others.Where(x => Rec(st, x) == null).ToList(), r);
            foreach (var x in seenOthers.Concat(freshOthers)) Add(x);

            var all = new List<string> { want }; all.AddRange(wrongs);
            var q = new Question { want = want, clue = clue, kind = pick.p.kind, why = string.Join(" · ", reasons), options = ShuffleWith(all, r) };
            st.sinceNew = q.kind == "new" ? 0 : st.sinceNew + 1;
            PushLog(st, new AgentLog { t = now, type = "question", who = reg.name, want = want, clue = clue, kind = q.kind, text = $"{reg.name}님 → {NameOf(want)} ({(clue == "plot" ? "줄거리" : "느낀 점")}) · {q.why}" });
            return q;
        }

        /// <summary>플레이어의 답을 기록한다</summary>
        public static void Observe(AgentState st, Question q, string picked, bool ok, int? t, string who = "")
        {
            int now = t ?? st.t + 1;
            st.t = Math.Max(st.t, now);
            var b = Rec(st, q.want);
            if (b == null) { b = new BookMemory { title = q.want, last = now, due = now }; st.books.Add(b); }
            b.seen += 1;
            b.last = now;
            b.lastClue = q.clue;
            if (ok)
            {
                b.ok += 1;
                if (!b.okClues.Contains(q.clue)) b.okClues.Add(q.clue);
                b.due = now + Interval[Math.Min(b.box, Interval.Length - 1)];
                b.box = Math.Min(b.box + 1, Interval.Length - 1);
            }
            else
            {
                b.wrong += 1;
                b.box = 0;
                b.due = now + Interval[0];
                var c = b.confused.Find(x => x.title == picked);
                if (c == null) b.confused.Add(new Confusion { title = picked, count = 1 }); else c.count++;
            }
            st.recent.Add(ok);
            if (st.recent.Count > RecentMax) st.recent.RemoveAt(0);
            PushLog(st, new AgentLog
            {
                t = now, type = "result", ok = ok, who = who ?? "",
                text = ok ? $"{NameOf(q.want)} 맞힘 → 기억 {b.box}단계, 문제 {b.due - now}개 뒤 다시 확인"
                          : $"{NameOf(q.want)} 대신 {NameOf(picked)} 고름 → 문제 {b.due - now}개 뒤 다시 냄",
            });
        }

        public struct ReviewItem { public string title, mixedWith; public int wrong, due; }

        /// <summary>오답 노트: 아직 기억이 약한 틀린 책과 헷갈린 짝 (최근에 본 것부터)</summary>
        public static List<ReviewItem> ReviewList(AgentState st) =>
            st.books.Where(b => b.wrong > 0 && b.box < 2).OrderByDescending(b => b.last)
                .Select(b => new ReviewItem { title = b.title, mixedWith = TopConfused(b).FirstOrDefault(), wrong = b.wrong, due = b.due }).ToList();

        public struct Summary { public int met, mastered, toReview, total; public double? accuracy; }

        /// <summary>요약: 만난 책 · 확실히 아는 책 · 복습할 책</summary>
        public static Summary Summarize(AgentState st, int totalBooks) => new Summary
        {
            met = st.books.Count,
            mastered = st.books.Count(b => b.box >= MasteredBox),
            toReview = st.books.Count(b => b.box == 0 && b.wrong > 0),
            total = totalBooks,
            accuracy = RecentAccuracy(st),
        };

        public static List<T> ShuffleWith<T>(IList<T> arr, Func<double> r)
        {
            var a = new List<T>(arr);
            for (int i = a.Count - 1; i > 0; i--)
            {
                int j = (int)Math.Floor(r() * (i + 1));
                (a[i], a[j]) = (a[j], a[i]);
            }
            return a;
        }
    }
}
