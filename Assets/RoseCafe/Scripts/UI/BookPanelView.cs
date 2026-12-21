using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>
    /// 서가(모은 책), 책 속 장면, 끝난 뒤의 결과를 보여 준다. 화면은 시작할 때 코드로 만든다.
    /// 그림은 아직 없다: 장면 제목, 시간·장소 표시, 등장인물 이름표, 글, 선택지만 있다.
    /// </summary>
    public partial class BookPanelView : RuntimePanel
    {

        GameRoot game;
        BookShelf shelf;
        RectTransform shelfPanel, shelfRows, noticePanel, storyPanel, resultPanel;
        Text shelfTitle, noticeTitle, noticeBody;
        Button noticeEnter;
        BookDefinition pending;
        // 결과
        Text resultTitle, resultStars, resultBody;
        Button resultClose;

        public bool ShelfOpen => shelfPanel && shelfPanel.gameObject.activeSelf;
        public bool StoryOpen => storyPanel && storyPanel.gameObject.activeSelf;
        public bool ResultOpen => resultPanel && resultPanel.gameObject.activeSelf;
        public bool NoticeOpen => noticePanel && noticePanel.gameObject.activeSelf;
        public bool AnyOpen => ShelfOpen || StoryOpen || ResultOpen || NoticeOpen;
        public Button NoticeEnter => noticeEnter;
        public Button ResultClose => resultClose;
        public string ResultTitle => resultTitle.text;
        public Button FirstEnterButton => shelfRows && shelfRows.childCount > 0 ? shelfRows.GetChild(0).Find("Enter")?.GetComponent<Button>() : null;
        public Button EnterButton(BookDefinition b) => shelfRows.Find(b.id)?.Find("Enter")?.GetComponent<Button>();

        public void Initialize(GameRoot root)
        {
            game = root;
            shelf = root.Shelf;
            Build();
            CloseAll();
        }

        // ── 열고 닫기 ──
        public void OpenShelf()
        {
            CloseAll();
            RefreshShelf();
            shelfPanel.gameObject.SetActive(true);
        }

        public void CloseAll()
        {
            foreach (var p in new[] { shelfPanel, noticePanel, storyPanel, resultPanel }) p.gameObject.SetActive(false);
        }

        void TryEnter(BookDefinition b)
        {
            bool fresh = shelf.Run == null || shelf.Run.bookId != b.id;
            if (fresh && shelf.Run != null) { ShowNotice(b, "읽던 책이 있어요", $"「{shelf.RunBook.title}」을 아직 덮어 두었어요. 새 책에 들어가면 그 책의 진행은 사라져요. 본 장면과 감정 조각은 남아요."); return; }
            if (fresh && !string.IsNullOrEmpty(b.notice)) { ShowNotice(b, "들어가기 전에", b.notice); return; }
            Enter(b);
        }

        void ShowNotice(BookDefinition b, string title, string body)
        {
            pending = b;
            noticeTitle.text = title;
            noticeBody.text = body;
            noticePanel.gameObject.SetActive(true);
        }

        void Enter(BookDefinition b)
        {
            CloseAll();
            shelf.Enter(b);
            storyPanel.gameObject.SetActive(true);
            RefreshStory();
        }

        void Step(System.Action act)
        {
            act();
            if (shelf.Run == null) return;
            if (shelf.Run != null && shelf.Run.IsOver) { ShowResult(shelf.RunBook, shelf.Finish()); return; }
            RefreshStory();
        }

        // ── 서가 ──
        void RefreshShelf()
        {
            shelfTitle.text = $"서가 · 모은 책 {shelf.CollectedCount}/{shelf.Books.Count}";
            foreach (Transform c in shelfRows) Destroy(c.gameObject);
            shelfRows.DetachChildren();
            foreach (var b in shelf.Books) BookRow(b);
        }

        void BookRow(BookDefinition b)
        {
            var rec = shelf.Record(b);
            var p = StoryEngine.Progress(b, rec);
            var row = Rect(b.id, shelfRows, new Vector2(1240, 196));
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 196;
            Img(row, Paper);
            var cover = Rect("Cover", row, new Vector2(118, 168), new Vector2(0, .5f), new Vector2(18, 0)); Img(cover, b.Tint);
            Label("Year", cover, b.year.ToString(), 24, Color.white, new Vector2(110, 40)).rectTransform.anchoredPosition = new Vector2(0, -52);
            Label("Title", row, b.title, 42, Brown, new Vector2(700, 56), TextAnchor.MiddleLeft).rectTransform.anchoredPosition = new Vector2(-120, 52);
            Label("Meta", row, $"{b.author} · {b.year} · {b.play}", 27, Soft, new Vector2(700, 36), TextAnchor.MiddleLeft).rectTransform.anchoredPosition = new Vector2(-120, 8);
            var progress = rec == null ? "아직 들어가 보지 않았어요" : $"숨은 장면 {p.hidden}/{p.hiddenAll} · 감정 조각 {p.emotions}/{p.emotionsAll} · {rec.runs}번 들어감";
            Label("Progress", row, progress, 27, Brown, new Vector2(700, 36), TextAnchor.MiddleLeft).rectTransform.anchoredPosition = new Vector2(-120, -36);
            Label("Stars", row, Stars(shelf.Level(b)), 34, Butter, new Vector2(700, 40), TextAnchor.MiddleLeft).rectTransform.anchoredPosition = new Vector2(-120, -74);
            bool reading = shelf.Run != null && shelf.Run.bookId == b.id;
            var enter = Pill("Enter", row, reading ? "이어 읽기" : "들어가기", reading ? Butter : Coral, new Vector2(230, 90));
            Place(enter, new Vector2(1, .5f), new Vector2(-28, 0));
            enter.onClick.AddListener(() => TryEnter(b));
        }

        static string Stars(int level) => level > 0 ? new string('★', level) + new string('☆', 3 - level) : "☆☆☆  (끝까지 겪으면 ★1)";

        // ── 결과 ──
        void ShowResult(BookDefinition b, FinishResult? finished)
        {
            CloseAll();
            var f = finished.Value; var r = f.result;
            resultTitle.text = f.done ? (r.gained ? $"「{b.title}」, 서가에 꽂았어요" : "다시 한번 끝까지 겪었어요") : "페이지가 모두 찢어져 책 밖으로 나왔어요";
            resultStars.text = r.record.level > 0 ? Stars(r.record.level) : "";
            var hidden = r.newScenes.Where(id => b.Scene(id).hidden).Select(id => b.Scene(id).title).ToList();
            var p = StoryEngine.Progress(b, r.record);
            resultBody.text =
                (f.done ? "" : "이번에는 책을 얻지 못했어요. 본 장면과 감정 조각은 남아 있어요.\n") +
                $"새로 얻은 감정 조각: {(r.newEmotions.Count > 0 ? string.Join(", ", r.newEmotions) : "없음")}\n" +
                $"새로 본 숨은 장면: {(hidden.Count > 0 ? string.Join(" / ", hidden) : "없음")}\n" +
                $"지금까지 숨은 장면 {p.hidden}/{p.hiddenAll} · 감정 조각 {p.emotions}/{p.emotionsAll}" +
                (f.xp > 0 ? $"\n경험치 +{f.xp}" : "");
            resultPanel.gameObject.SetActive(true);
        }

        // ── 화면 만들기 ──
        void Build()
        {
            // 서가
            shelfPanel = Dim("Shelf");
            var sbox = Rect("Box", shelfPanel, new Vector2(1320, 900)); Img(sbox, Cream);
            shelfTitle = Label("Title", sbox, "", 50, Brown, new Vector2(1000, 70)); shelfTitle.rectTransform.anchoredPosition = new Vector2(0, 380);
            Label("Sub", sbox, "책 속에 들어가 끝까지 겪으면 서가에 꽂혀요. 원작을 벗어나면 페이지가 찢어져요.", 28, Soft, new Vector2(1200, 40)).rectTransform.anchoredPosition = new Vector2(0, 322);
            shelfRows = Rect("Rows", sbox, new Vector2(1240, 600)); shelfRows.anchoredPosition = new Vector2(0, -20);
            var v = shelfRows.gameObject.AddComponent<VerticalLayoutGroup>(); v.spacing = 22; v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = v.childControlHeight = false; v.childForceExpandWidth = v.childForceExpandHeight = false;
            var close = Pill("Close", sbox, "닫기", Grey, new Vector2(200, 80)); Place(close, new Vector2(.5f, 0), new Vector2(0, 36));
            close.onClick.AddListener(CloseAll);

            // 들어가기 전 안내
            noticePanel = Dim("Before Entering");
            var nbox = Rect("Box", noticePanel, new Vector2(860, 440)); Img(nbox, Cream);
            noticeTitle = Label("Title", nbox, "", 46, Brown, new Vector2(760, 64)); noticeTitle.rectTransform.anchoredPosition = new Vector2(0, 150);
            noticeBody = Label("Body", nbox, "", 32, Soft, new Vector2(740, 170)); noticeBody.horizontalOverflow = HorizontalWrapMode.Wrap; noticeBody.rectTransform.anchoredPosition = new Vector2(0, 30);
            var back = Pill("Back", nbox, "돌아가기", Grey, new Vector2(230, 86)); Place(back, new Vector2(.5f, 0), new Vector2(-130, 40));
            back.onClick.AddListener(() => noticePanel.gameObject.SetActive(false));
            noticeEnter = Pill("Enter", nbox, "들어가기", Coral, new Vector2(230, 86)); Place(noticeEnter, new Vector2(.5f, 0), new Vector2(130, 40));
            noticeEnter.onClick.AddListener(() => { if (pending) Enter(pending); });

            BuildStory();

            // 결과
            resultPanel = Dim("Result");
            var rbox = Rect("Box", resultPanel, new Vector2(1000, 640)); Img(rbox, Cream);
            resultTitle = Label("Title", rbox, "", 46, Brown, new Vector2(920, 70)); resultTitle.rectTransform.anchoredPosition = new Vector2(0, 230);
            resultStars = Label("Stars", rbox, "", 54, Butter, new Vector2(600, 70)); resultStars.rectTransform.anchoredPosition = new Vector2(0, 156);
            resultBody = Label("Body", rbox, "", 32, Brown, new Vector2(880, 260)); resultBody.horizontalOverflow = HorizontalWrapMode.Wrap; resultBody.rectTransform.anchoredPosition = new Vector2(0, -10);
            resultClose = Pill("Close", rbox, "서가로 돌아가기", Mint, new Vector2(340, 90)); Place(resultClose, new Vector2(.5f, 0), new Vector2(0, 40));
            resultClose.onClick.AddListener(OpenShelf);
        }

    }
}
