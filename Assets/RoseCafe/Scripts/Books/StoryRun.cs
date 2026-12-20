using System;
using System.Collections.Generic;
using System.Linq;

namespace RoseCafe
{
    /// <summary>책 속에 한 번 들어가 있는 동안의 진행. 저장할 수 있는 단순한 값이라 앱을 껐다 켜도 이어서 읽는다.</summary>
    [Serializable]
    public class StoryRun
    {
        public string bookId;
        public string node;
        public int line;
        public int pages;
        public int money;
        public List<string> seen = new List<string>();
        public List<string> emotions = new List<string>();
        public List<string> torn = new List<string>();
        public bool hasAside;
        public string asideKind, asideText, asideEmotion;
        /// <summary>"" 진행 중, "done" 끝까지 겪음, "torn" 페이지가 모두 찢어짐</summary>
        public string over = "";
        public bool IsOver => !string.IsNullOrEmpty(over);
    }

    /// <summary>한 권에 대한 서가 기록. 끝까지 못 가도 본 장면과 감정 조각은 남는다.</summary>
    [Serializable]
    public class BookRecord
    {
        public string bookId;
        public int level, runs;
        public List<string> scenes = new List<string>();
        public List<string> emotions = new List<string>();
    }

    public struct StoryView
    {
        public StoryScene scene;
        public string who, text;
        public bool hasAside;
        public bool choosing;
    }

    public struct SettleResult
    {
        public BookRecord record;
        public bool gained;
        public List<string> newScenes, newEmotions;
    }

    /// <summary>
    /// 이야기 진행 규칙. 북카페 타이쿤의 story.js를 그대로 옮겼다 (화면을 모르는 함수들).
    /// 선택 세 종류: 과정(path)은 장면만 바뀌고, 감정(emotion)은 조각을 얻고, 이탈(break)은 페이지가 찢어지고 같은 장면으로 돌아온다.
    /// 퍼즐의 틀린 답(try)은 힌트만 준다.
    /// </summary>
    public static class StoryEngine
    {
        static void Enter(BookDefinition book, string id, StoryRun run)
        {
            run.node = id;
            run.line = 0;
            run.money += book.Scene(id).money;
            if (!run.seen.Contains(id)) run.seen.Add(id);
        }

        public static StoryRun Create(BookDefinition book)
        {
            var run = new StoryRun { bookId = book.id, pages = book.pages };
            Enter(book, book.start, run);
            return run;
        }

        /// <summary>지금 화면에 보일 것: 방금 한 선택의 반응이 먼저, 그다음 장면의 글</summary>
        public static StoryView Now(BookDefinition book, StoryRun run)
        {
            var sc = book.Scene(run.node);
            bool last = run.line >= sc.lines.Count - 1;
            var l = sc.lines[run.line];
            return new StoryView { scene = sc, who = l.who, text = l.text, hasAside = run.hasAside, choosing = !run.hasAside && last && sc.HasChoices };
        }

        /// <summary>다음 줄로. 선택할 때는 넘어가지 않는다</summary>
        public static void Next(BookDefinition book, StoryRun run)
        {
            if (run.IsOver) return;
            var sc = book.Scene(run.node);
            if (run.hasAside) ClearAside(run);
            else if (run.line < sc.lines.Count - 1) run.line++;
            else if (sc.next == "end") run.over = "done";
            else if (!string.IsNullOrEmpty(sc.next)) Enter(book, sc.next, run);
        }

        public static bool IsTorn(StoryRun run, int i) => run.torn.Contains($"{run.node}:{i}");

        /// <summary>i번째 선택지를 고른다. 글을 끝까지 읽은 뒤에만 고를 수 있다</summary>
        public static void Choose(BookDefinition book, StoryRun run, int i)
        {
            if (run.IsOver || !Now(book, run).choosing) return;
            var choices = book.Scene(run.node).choices;
            if (i < 0 || i >= choices.Count || IsTorn(run, i)) return;
            var c = choices[i];
            switch (c.Kind)
            {
                case ChoiceKind.Break:
                    run.torn.Add($"{run.node}:{i}");
                    run.pages--;
                    SetAside(run, "break", c.text, "");
                    if (run.pages <= 0) run.over = "torn";
                    return;
                case ChoiceKind.Try:
                    SetAside(run, "try", c.text, "");
                    return;
            }
            if (c.Kind == ChoiceKind.Emotion && !run.emotions.Contains(c.emotion)) run.emotions.Add(c.emotion);
            Enter(book, c.to, run);
            if (!string.IsNullOrEmpty(c.text)) SetAside(run, c.kind, c.text, c.Kind == ChoiceKind.Emotion ? c.emotion : "");
        }

        static void SetAside(StoryRun run, string kind, string text, string emotion)
        {
            run.hasAside = true; run.asideKind = kind; run.asideText = text; run.asideEmotion = emotion;
        }
        static void ClearAside(StoryRun run) { run.hasAside = false; run.asideKind = run.asideText = run.asideEmotion = null; }

        /// <summary>이야기가 끝났을 때 서가 기록에 더한다</summary>
        public static SettleResult Settle(BookDefinition book, StoryRun run, BookRecord record)
        {
            var rec = record ?? new BookRecord { bookId = book.id };
            int before = rec.level;
            var newScenes = run.seen.Where(x => !rec.scenes.Contains(x)).ToList();
            var newEmotions = run.emotions.Where(x => !rec.emotions.Contains(x)).ToList();
            rec.runs++;
            rec.scenes.AddRange(newScenes);
            rec.emotions.AddRange(newEmotions);
            if (run.over == "done") rec.level = Math.Max(rec.level, 1); // ★2·★3은 다음 단계에서 연다
            return new SettleResult { record = rec, gained = before == 0 && rec.level > 0, newScenes = newScenes, newEmotions = newEmotions };
        }

        public static IEnumerable<string> HiddenScenes(BookDefinition book) => book.scenes.Where(s => s.hidden).Select(s => s.id);

        /// <summary>찾은 숨은 장면 / 전체, 감정 조각 / 전체</summary>
        public static (int hidden, int hiddenAll, int emotions, int emotionsAll) Progress(BookDefinition book, BookRecord rec)
        {
            var hidden = HiddenScenes(book).ToList();
            return (hidden.Count(id => rec != null && rec.scenes.Contains(id)), hidden.Count, rec?.emotions.Count ?? 0, book.emotions.Count);
        }

        /// <summary>저장된 진행이 깨졌으면 null</summary>
        public static StoryRun Normalize(BookDefinition book, StoryRun run)
        {
            if (book == null || run == null || book.Scene(run.node) == null) return null;
            var o = Create(book);
            int count = book.Scene(run.node).lines.Count;
            o.node = run.node;
            o.line = Math.Min(count - 1, Math.Max(0, run.line));
            o.money = run.money;
            o.seen = (run.seen ?? new List<string>()).Where(id => book.Scene(id) != null).Distinct().ToList();
            if (!o.seen.Contains(o.node)) o.seen.Add(o.node);
            o.emotions = (run.emotions ?? new List<string>()).Where(book.emotions.Contains).Distinct().ToList();
            bool IsBreak(string key)
            {
                var p = (key ?? "").Split(':');
                var sc = p.Length == 2 ? book.Scene(p[0]) : null;
                return sc != null && int.TryParse(p[1], out var i) && i >= 0 && i < sc.choices.Count && sc.choices[i].Kind == ChoiceKind.Break;
            }
            o.torn = (run.torn ?? new List<string>()).Where(IsBreak).Distinct().ToList();
            o.pages = book.pages - o.torn.Count;
            if (run.hasAside && run.asideText != null) SetAside(o, run.asideKind ?? "", run.asideText, book.emotions.Contains(run.asideEmotion) ? run.asideEmotion : "");
            o.over = o.pages <= 0 ? "torn" : run.over == "done" ? "done" : "";
            return o;
        }
    }
}
