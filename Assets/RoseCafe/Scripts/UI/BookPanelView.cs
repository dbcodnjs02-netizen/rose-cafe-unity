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
    public class BookPanelView : MonoBehaviour
    {
        [SerializeField] Font font;
        [SerializeField] Sprite round;

        static readonly Color Cream = new Color(1f, .975f, .93f), Brown = new Color(.40f, .27f, .21f), Soft = new Color(.62f, .50f, .43f),
            Coral = new Color(.96f, .58f, .50f), Mint = new Color(.45f, .77f, .67f), Butter = new Color(.97f, .76f, .38f), Grey = new Color(.72f, .64f, .58f),
            Paper = new Color(.99f, .96f, .89f), TornRed = new Color(.86f, .36f, .33f);
        const int MaxChoices = 4;

        GameRoot game;
        BookShelf shelf;
        RectTransform root, shelfPanel, shelfRows, noticePanel, storyPanel, resultPanel;
        Text shelfTitle, noticeTitle, noticeBody;
        Button noticeEnter;
        BookDefinition pending;
        // 책 속
        Image storyBg;
        Text track, money, party, pages, sceneTitle, cast, who, line, prompt;
        Image box;
        Button nextButton, leaveButton;
        readonly List<Button> choiceButtons = new List<Button>();
        readonly List<Text> choiceLabels = new List<Text>();
        // 결과
        Text resultTitle, resultStars, resultBody;
        Button resultClose;

        public bool ShelfOpen => shelfPanel && shelfPanel.gameObject.activeSelf;
        public bool StoryOpen => storyPanel && storyPanel.gameObject.activeSelf;
        public bool ResultOpen => resultPanel && resultPanel.gameObject.activeSelf;
        public bool NoticeOpen => noticePanel && noticePanel.gameObject.activeSelf;
        public bool AnyOpen => ShelfOpen || StoryOpen || ResultOpen || NoticeOpen;
        public Button NextButton => nextButton;
        public Button LeaveButton => leaveButton;
        public Button NoticeEnter => noticeEnter;
        public Button ResultClose => resultClose;
        public string LineText => line.text;
        public string WhoText => who.text;
        public string ResultTitle => resultTitle.text;
        public IEnumerable<Button> VisibleChoices => choiceButtons.Where(b => b.gameObject.activeSelf);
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

        // ── 책 속 ──
        void RefreshStory()
        {
            var b = shelf.RunBook; var run = shelf.Run;
            var now = StoryEngine.Now(b, run); var sc = now.scene;
            storyBg.color = Color.Lerp(b.Tint, Color.black, .25f);
            int at = Mathf.Clamp(sc.step, 0, Mathf.Max(0, b.steps.Count - 1));
            track.text = b.steps.Count > 0 ? $"{(b.hud == "day" ? "지금" : "여기")}: {b.steps[at]} ({at + 1}/{b.steps.Count})" : "";
            money.text = b.hud == "day" ? $"번 돈 {Won(run.money)}" : "";
            party.text = b.hud == "map" && sc.party.Count > 0 ? "함께 걷는 친구: " + string.Join(", ", sc.party.Select(Name)) : "";
            pages.text = "남은 페이지 " + new string('■', Mathf.Max(0, run.pages)) + new string('□', Mathf.Max(0, b.pages - run.pages));
            sceneTitle.text = (sc.hidden ? "[숨은 장면] " : "") + sc.title;
            cast.text = string.Join("   ", sc.onStage.Select(Name));

            if (now.hasAside)
            {
                who.text = run.asideKind == "break" ? "원작에 없는 장면 · 페이지가 찢어졌어요" : !string.IsNullOrEmpty(run.asideEmotion) ? $"감정 조각 · {run.asideEmotion}" : run.asideKind == "try" ? "다시 생각해 보자" : "";
                who.color = run.asideKind == "break" ? TornRed : Brown;
                line.text = Say(run.asideText);
            }
            else
            {
                who.text = string.IsNullOrEmpty(now.who) ? "" : Name(now.who);
                who.color = Brown;
                line.text = Say(now.text);
            }
            box.color = now.hasAside && run.asideKind == "break" ? new Color(1f, .9f, .88f) : Cream;
            prompt.text = now.choosing ? sc.prompt : "";
            nextButton.gameObject.SetActive(!now.choosing);

            for (int i = 0; i < MaxChoices; i++)
            {
                bool show = now.choosing && i < sc.choices.Count;
                choiceButtons[i].gameObject.SetActive(show);
                if (!show) continue;
                var c = sc.choices[i]; bool torn = StoryEngine.IsTorn(run, i);
                choiceLabels[i].text = (c.Kind == ChoiceKind.Emotion ? $"“{c.label}”" : c.label) + (torn ? "  (찢어진 페이지)" : "");
                choiceButtons[i].interactable = !torn;
                choiceButtons[i].targetGraphic.color = c.Kind == ChoiceKind.Emotion ? new Color(.93f, .88f, .98f) : Paper;
            }
        }

        string Name(string id) => id == "me" ? game.Nickname : shelf.RunBook.CastNameOf(id);
        string Say(string text) => (text ?? "").Replace("{name}", game.Nickname);
        /// <summary>290 → "2원 90전" (운수 좋은 날의 돈 단위는 전)</summary>
        static string Won(int jeon) => jeon <= 0 ? "없음" : jeon >= 100 ? $"{jeon / 100}원" + (jeon % 100 > 0 ? $" {jeon % 100}전" : "") : $"{jeon}전";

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
            root = (RectTransform)transform;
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

            // 책 속
            storyPanel = Stretch("Story", root);
            storyBg = Img(storyPanel, Color.gray, true); storyBg.sprite = null;
            var top = Rect("Top", storyPanel, new Vector2(1820, 76), new Vector2(.5f, 1), new Vector2(0, -24)); Img(top, new Color(1, 1, 1, .9f));
            track = Label("Track", top, "", 30, Brown, new Vector2(520, 60), TextAnchor.MiddleLeft); Anchor(track.rectTransform, new Vector2(0, .5f), new Vector2(30, 0));
            money = Label("Money", top, "", 30, Brown, new Vector2(360, 60), TextAnchor.MiddleLeft); Anchor(money.rectTransform, new Vector2(0, .5f), new Vector2(570, 0));
            party = Label("Party", top, "", 28, Brown, new Vector2(720, 60), TextAnchor.MiddleLeft); Anchor(party.rectTransform, new Vector2(0, .5f), new Vector2(570, 0));
            pages = Label("Pages", top, "", 30, TornRed, new Vector2(360, 60), TextAnchor.MiddleRight); Anchor(pages.rectTransform, new Vector2(1, .5f), new Vector2(-30, 0));
            sceneTitle = Label("Scene", storyPanel, "", 64, Color.white, new Vector2(1600, 90)); sceneTitle.rectTransform.anchoredPosition = new Vector2(0, 300);
            Shadowed(sceneTitle);
            cast = Label("Cast", storyPanel, "", 34, new Color(1, 1, 1, .85f), new Vector2(1600, 50)); cast.rectTransform.anchoredPosition = new Vector2(0, 226);

            var dialog = Rect("Dialog", storyPanel, new Vector2(1820, 300), new Vector2(.5f, 0), new Vector2(0, 30));
            box = Img(dialog, Cream, true);
            who = Label("Who", dialog, "", 32, Brown, new Vector2(1000, 48), TextAnchor.MiddleLeft); Anchor(who.rectTransform, new Vector2(0, 1), new Vector2(40, -40));
            line = Label("Line", dialog, "", 40, Brown, new Vector2(1500, 150), TextAnchor.UpperLeft); line.horizontalOverflow = HorizontalWrapMode.Wrap;
            Anchor(line.rectTransform, new Vector2(0, 1), new Vector2(40, -150));
            prompt = Label("Prompt", dialog, "", 30, Soft, new Vector2(1500, 44), TextAnchor.MiddleLeft); Anchor(prompt.rectTransform, new Vector2(0, 0), new Vector2(40, 40));
            nextButton = Pill("Next", dialog, "다음 ▸", Mint, new Vector2(220, 84)); Place(nextButton, new Vector2(1, 0), new Vector2(-30, 30));
            nextButton.onClick.AddListener(() => Step(() => shelf.Next()));
            var tap = box.gameObject.AddComponent<Button>(); tap.transition = Selectable.Transition.None; tap.navigation = new Navigation { mode = Navigation.Mode.None };
            tap.onClick.AddListener(() => { if (nextButton.gameObject.activeSelf) Step(() => shelf.Next()); });

            var choices = Rect("Choices", storyPanel, new Vector2(1100, 420), new Vector2(.5f, 0), new Vector2(0, 350));
            var cv = choices.gameObject.AddComponent<VerticalLayoutGroup>(); cv.spacing = 16; cv.childAlignment = TextAnchor.LowerCenter;
            cv.childControlWidth = cv.childControlHeight = false; cv.childForceExpandWidth = cv.childForceExpandHeight = false;
            for (int i = 0; i < MaxChoices; i++)
            {
                int k = i;
                var b = Pill("Choice " + i, choices, "", Paper, new Vector2(1100, 86));
                var t = b.GetComponentInChildren<Text>(); t.color = Brown; t.fontSize = 34;
                b.onClick.AddListener(() => Step(() => shelf.Choose(k)));
                choiceButtons.Add(b); choiceLabels.Add(t);
            }
            leaveButton = Pill("Leave", storyPanel, "책 덮기", Grey, new Vector2(200, 72)); Place(leaveButton, new Vector2(0, 1), new Vector2(50, -120));
            leaveButton.onClick.AddListener(() => { shelf.Leave(); OpenShelf(); });

            // 결과
            resultPanel = Dim("Result");
            var rbox = Rect("Box", resultPanel, new Vector2(1000, 640)); Img(rbox, Cream);
            resultTitle = Label("Title", rbox, "", 46, Brown, new Vector2(920, 70)); resultTitle.rectTransform.anchoredPosition = new Vector2(0, 230);
            resultStars = Label("Stars", rbox, "", 54, Butter, new Vector2(600, 70)); resultStars.rectTransform.anchoredPosition = new Vector2(0, 156);
            resultBody = Label("Body", rbox, "", 32, Brown, new Vector2(880, 260)); resultBody.horizontalOverflow = HorizontalWrapMode.Wrap; resultBody.rectTransform.anchoredPosition = new Vector2(0, -10);
            resultClose = Pill("Close", rbox, "서가로 돌아가기", Mint, new Vector2(340, 90)); Place(resultClose, new Vector2(.5f, 0), new Vector2(0, 40));
            resultClose.onClick.AddListener(OpenShelf);
        }

        RectTransform Dim(string name)
        {
            var p = Stretch(name, root);
            Img(p, new Color(.25f, .16f, .12f, .45f), true).sprite = null;
            return p;
        }
        static RectTransform Stretch(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>();
            rt.SetParent(parent, false); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }
        static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2? anchor = null, Vector2? pos = null)
        {
            var rt = new GameObject(name, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor ?? new Vector2(.5f, .5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos ?? Vector2.zero;
            return rt;
        }
        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos; }
        static void Place(Button b, Vector2 anchor, Vector2 pos) => Anchor((RectTransform)b.transform, anchor, pos);
        Image Img(RectTransform rt, Color c, bool hit = false)
        {
            var i = rt.gameObject.AddComponent<Image>(); i.sprite = round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.3f; i.color = c; i.raycastTarget = hit;
            return i;
        }
        Text Label(string name, Transform parent, string text, int size, Color color, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(name, parent, box);
            var t = rt.gameObject.AddComponent<Text>(); t.font = font; t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.15f;
            return t;
        }
        static void Shadowed(Text t) { var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, .35f); s.effectDistance = new Vector2(0, -3); }
        Button Pill(string name, Transform parent, string title, Color color, Vector2 size)
        {
            var rt = Rect(name, parent, size);
            var bg = Img(rt, color, true);
            var t = Label("Title", rt, title, 34, color == Paper ? Brown : Color.white, size);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.navigation = new Navigation { mode = Navigation.Mode.None };
            var cb = b.colors; cb.pressedColor = new Color(.86f, .86f, .86f); cb.disabledColor = new Color(.8f, .8f, .8f, .5f); cb.fadeDuration = .06f; b.colors = cb;
            return b;
        }
    }
}
