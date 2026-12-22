using System.Collections.Generic;
using System.Linq;
using RoseCafe.Quiz;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>
    /// Bestseller 노트: 에이전트가 본 것과 정한 것 (북카페 타이쿤 도감의 'Bestseller 노트' 탭).
    /// 왼쪽: 만난 책 · 확실히 아는 책 · 복습할 책 · 최근 정답률, 단골이 된 후보, 오답 노트(헷갈린 짝).
    /// 오른쪽: 결정 기록 (최근순). 누구를 보냈는지, 무엇을 왜 물었는지, 답이 어땠는지.
    /// </summary>
    public class AgentNoteView : RuntimePanel
    {
        GameRoot game;
        readonly List<Text> stats = new List<Text>();
        Text joinedText, reviewText, emptyLog;
        RectTransform logContent;
        ScrollRect logScroll;
        readonly List<Text> logLines = new List<Text>();
        Button close;

        public bool Visible => gameObject.activeSelf;
        public Button CloseButton => close;
        /// <summary>화면에 보이는 글 전부 (테스트에서 본다)</summary>
        public string AllText => string.Join("\n", stats.Select(t => t.text).Concat(new[] { joinedText.text, reviewText.text, emptyLog.gameObject.activeSelf ? emptyLog.text : "" }).Concat(logLines.Where(t => t.gameObject.activeSelf).Select(t => t.text)));

        public void Initialize(GameRoot root) { game = root; Build(); gameObject.SetActive(false); }
        public void Open() { gameObject.SetActive(true); Refresh(); }
        public void Close() => gameObject.SetActive(false);

        void Refresh()
        {
            var quiz = game.Customers.Quiz;
            var st = quiz.Agent;
            var sm = BookAgent.Summarize(st, QuizData.Books.Length);
            stats[0].text = $"{sm.met} / {sm.total}"; stats[1].text = sm.mastered.ToString(); stats[2].text = sm.toReview.ToString();
            stats[3].text = sm.accuracy == null ? "-" : $"{Mathf.RoundToInt((float)sm.accuracy.Value * 100)}%";
            int asked = st.regulars.Sum(m => m.seen), right = st.regulars.Sum(m => m.ok);
            joinedText.text = $"단골이 된 후보  {quiz.Joined.Count} / {QuizData.Candidates.Length}명\n동물 단골 추천  {right} / {asked}번 맞힘";

            var notes = BookAgent.ReviewList(st).Take(5).ToList();
            reviewText.text = notes.Count == 0 ? "아직 틀린 책이 없어요." :
                string.Join("\n\n", notes.Select(n => $"<color=#66453A><b>「{n.title}」</b></color>{(n.mixedWith != null ? $"  ↔ 헷갈린 책 「{n.mixedWith}」" : "")}\n{QuizData.Talk[n.title].plot}"));

            var log = st.log.Take(30).ToList();
            emptyLog.gameObject.SetActive(log.Count == 0);
            emptyLog.text = "단골 후보나 동물 단골이 오면 기록이 쌓여요.";
            while (logLines.Count < log.Count) logLines.Add(LogLine());
            for (int i = 0; i < logLines.Count; i++)
            {
                bool on = i < log.Count; logLines[i].gameObject.SetActive(on);
                if (on) logLines[i].text = $"#{log[i].t}  {Tag(log[i])}  {log[i].text}";
            }
            Canvas.ForceUpdateCanvases();
            logScroll.verticalNormalizedPosition = 1;
        }

        static string Tag(AgentLog e) =>
            e.type == "regular" ? "<color=#C98E2E>[단골 이야기]</color>" :
            e.type == "coach" ? "<color=#3F8FA8>[독서 코치]</color>" :
            e.type == "regular-result" ? (e.ok ? "<color=#4F9E86>[단골 맞힘]</color>" : "<color=#D6564E>[단골 틀림]</color>") :
            e.type == "candidate" ? "<color=#8F7DC6>[보냄]</color>" :
            e.type == "question" ? "<color=#C98E2E>[문제]</color>" :
            e.ok ? "<color=#4F9E86>[맞힘]</color>" : "<color=#D6564E>[틀림]</color>";

        Text LogLine()
        {
            var t = Label("Line", logContent, "", 24, Brown, new Vector2(820, 40), TextAnchor.UpperLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.supportRichText = true;
            return t;
        }

        void Build()
        {
            Dim("Dim");
            var card = Rect("Card", root, new Vector2(1640, 960)); Img(card, Cream, true);
            Anchor(Label("Title", card, "Bestseller 노트", 48, Brown, new Vector2(600, 70)).rectTransform, new Vector2(.5f, 1), new Vector2(0, -24));
            var intro = Label("Intro", card, "Bestseller 에이전트는 점장님이 어떤 책을 알고 어떤 책을 헷갈리는지 기억해 두고, 다음 단골 후보와 동물 단골이 어떤 책 이야기를 할지 정해요.", 26, Soft, new Vector2(1500, 40));
            Anchor(intro.rectTransform, new Vector2(.5f, 1), new Vector2(0, -98));
            close = Pill("Close", card, "닫기", Coral, new Vector2(170, 76)); Place(close, new Vector2(1, 1), new Vector2(-34, -26)); close.onClick.AddListener(Close);

            // 왼쪽: 요약과 오답 노트
            var left = Rect("Left", card, new Vector2(640, 780), new Vector2(0, 1), new Vector2(50, -150));
            string[] names = { "만난 책", "확실히 아는 책", "복습할 책", "최근 정답률" };
            for (int i = 0; i < 4; i++)
            {
                var box = Rect("Stat " + i, left, new Vector2(305, 120), new Vector2(0, 1), new Vector2(i % 2 * 335, -(i / 2) * 136)); Img(box, Paper);
                var v = Label("Value", box, "", 46, Brown, new Vector2(300, 60)); Anchor(v.rectTransform, new Vector2(.5f, 1), new Vector2(0, -10));
                Anchor(Label("Name", box, names[i], 24, Soft, new Vector2(300, 36)).rectTransform, new Vector2(.5f, 0), new Vector2(0, 10));
                stats.Add(v);
            }
            joinedText = Label("Joined", left, "", 25, Brown, new Vector2(640, 68), TextAnchor.MiddleLeft); Anchor(joinedText.rectTransform, new Vector2(0, 1), new Vector2(4, -270));
            Anchor(Label("ReviewTitle", left, "오답 노트", 32, Brown, new Vector2(640, 48), TextAnchor.MiddleLeft).rectTransform, new Vector2(0, 1), new Vector2(4, -342));
            var reviewBox = Rect("Review", left, new Vector2(640, 380), new Vector2(0, 1), new Vector2(0, -396)); Img(reviewBox, Paper);
            reviewText = Label("Text", reviewBox, "", 23, Soft, new Vector2(600, 360), TextAnchor.UpperLeft); reviewText.horizontalOverflow = HorizontalWrapMode.Wrap; reviewText.verticalOverflow = VerticalWrapMode.Truncate; reviewText.supportRichText = true;

            // 오른쪽: 결정 기록 (스크롤)
            var right = Rect("Right", card, new Vector2(880, 780), new Vector2(1, 1), new Vector2(-50, -150));
            Anchor(Label("LogTitle", right, "에이전트 결정 기록 (최근순)", 32, Brown, new Vector2(880, 48), TextAnchor.MiddleLeft).rectTransform, new Vector2(0, 1), new Vector2(4, 0));
            var view = Rect("Viewport", right, new Vector2(880, 720), new Vector2(0, 1), new Vector2(0, -56)); Img(view, Paper, true);
            view.gameObject.AddComponent<RectMask2D>();
            logContent = Rect("Content", view, new Vector2(860, 0), new Vector2(.5f, 1), Vector2.zero);
            var v2 = logContent.gameObject.AddComponent<VerticalLayoutGroup>(); v2.spacing = 14; v2.padding = new RectOffset(20, 20, 18, 18);
            v2.childControlWidth = v2.childControlHeight = true; v2.childForceExpandWidth = true; v2.childForceExpandHeight = false;
            logContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            logScroll = view.gameObject.AddComponent<ScrollRect>(); logScroll.content = logContent; logScroll.viewport = view; logScroll.horizontal = false; logScroll.movementType = ScrollRect.MovementType.Clamped; logScroll.scrollSensitivity = 40;
            emptyLog = Label("Empty", view, "", 26, Soft, new Vector2(800, 60));
        }
    }
}
