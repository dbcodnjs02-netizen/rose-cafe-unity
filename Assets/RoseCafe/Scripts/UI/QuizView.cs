using System.Collections.Generic;
using RoseCafe.Quiz;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>
    /// 단골 후보의 책 이야기 창 (북카페 타이쿤의 책 추천 미니게임).
    /// 위: 후보 이름과 직업, 손님이 말하는 줄거리 또는 느낀 점(제목은 말하지 않는다), 단골까지 남은 횟수.
    /// 가운데: 에이전트가 고른 보기 4권. 아래: Bestseller 메모(이 문제를 낸 이유).
    /// 답한 뒤: 손님의 반응과 보상. 틀렸으면 정답과 고른 책을 나란히 보여 준다(비교 카드).
    /// [음료 주문 받기]로 닫으면 손님이 음료를 주문한다.
    /// </summary>
    public class QuizView : RuntimePanel
    {
        [SerializeField] Sprite heart;

        GameRoot game;
        Customer customer;
        RectTransform choose, result, optionGrid, compare;
        Text nameText, jobText, talkText, clueKind, memoText, courtText, resultTitle, resultBody;
        Text rightTitle, rightBody, pickedTitle, pickedBody;
        Image rightChip, pickedChip;
        readonly List<Image> hearts = new List<Image>();
        readonly List<(string title, Button b)> options = new List<(string, Button)>();
        Button later, done;

        public bool Visible => gameObject.activeSelf;
        public bool ResultOpen => result.gameObject.activeSelf;
        public bool CompareOpen => compare.gameObject.activeSelf;
        public Customer Customer => customer;
        public string Talk => talkText.text;
        public string Memo => memoText.text;
        public string ResultTitle => resultTitle.text;
        public string ResultBody => resultBody.text;
        public IReadOnlyList<string> Options => options.ConvertAll(o => o.title);
        public Button OptionButton(string title) => options.Find(o => o.title == title).b;
        public Button LaterButton => later;
        public Button DoneButton => done;
        public QuizResult? Last { get; private set; }

        public void Initialize(GameRoot root) { game = root; Build(); gameObject.SetActive(false); }

        public void Show(Customer c)
        {
            customer = c;
            var who = c.Candidate; var q = c.Question;
            nameText.text = who.name;
            jobText.text = $"{who.job} · {who.pref} 좋아함";
            var (plot, feel) = QuizData.Talk[q.want];
            talkText.text = q.clue == "plot" ? $"“요즘 읽고 싶은 책이 있는데 제목이 생각이 안 나요… {plot}”" : $"“예전에 읽고 정말 좋았던 책이 있어요. {feel} 그 책을 다시 읽고 싶어요!”";
            clueKind.text = q.clue == "plot" ? "줄거리를 듣고 맞는 책을 골라 주세요" : "느낀 점을 듣고 맞는 책을 골라 주세요";
            memoText.text = "Bestseller 메모: " + q.why;
            ShowCourt(game.Customers.Quiz.Find(who.id)?.hits ?? 0);

            foreach (var o in options) Destroy(o.b.gameObject);
            options.Clear();
            foreach (var title in q.options)
            {
                var b = Pill("Option " + title, optionGrid, "", Paper, new Vector2(680, 104));
                var t = b.transform.Find("Title").GetComponent<Text>();
                t.text = title; t.color = Brown; t.fontSize = 32; t.rectTransform.sizeDelta = new Vector2(560, 96); t.rectTransform.anchoredPosition = new Vector2(30, 0);
                var chip = Rect("Genre", b.transform, new Vector2(40, 70), new Vector2(0, .5f), new Vector2(24, 0)); Img(chip, GenreColor(title)).pixelsPerUnitMultiplier = 5;
                string k = title; b.onClick.AddListener(() => Pick(k));
                options.Add((title, b));
            }
            Last = null;
            choose.gameObject.SetActive(true); result.gameObject.SetActive(false);
            later.gameObject.SetActive(true); done.gameObject.SetActive(false);
            gameObject.SetActive(true);
        }

        void ShowCourt(int hits)
        {
            for (int i = 0; i < hearts.Count; i++) hearts[i].color = i < hits ? Coral : new Color(.85f, .78f, .72f);
            courtText.text = hits >= QuizData.CourtNeed ? "단골 등록 완료!" : $"단골까지 {QuizData.CourtNeed - hits}번";
        }

        static Color GenreColor(string title) =>
            ColorUtility.TryParseHtmlString(QuizData.GenreColor[QuizData.GenreOf(title)], out var c) ? c : Color.gray;

        /// <summary>책을 고른다 = 답한다</summary>
        public void Pick(string title)
        {
            if (customer == null || customer.QuizDone) return;
            var q = customer.Question;
            var res = game.Customers.AnswerBook(customer, title);
            Last = res;
            ShowCourt(res.hits);
            if (res.ok)
            {
                resultTitle.text = res.joined ? $"“「{q.want}」! 점장님 추천이라면 믿고 읽을래요. 앞으로 자주 올게요!”" : $"“맞아요, 바로 「{q.want}」! 다음에 또 추천받으러 올게요.”";
                resultBody.text = (res.joined ? $"{customer.Candidate.name}님이 단골이 되었어요!   +{res.coins} 코인  +{res.gems} 보석" : $"+{res.coins} 코인") + $"   +{res.xp} 경험치";
            }
            else
            {
                resultTitle.text = $"“음… 「{title}」는 제가 찾던 책이 아니에요.”";
                resultBody.text = "이 손님(또는 같은 장르 손님)이 곧 다른 단서로 다시 물어볼 거예요.";
                Fill(rightTitle, rightBody, rightChip, "정답", q.want);
                Fill(pickedTitle, pickedBody, pickedChip, "내가 고른 책", title);
            }
            compare.gameObject.SetActive(!res.ok);
            choose.gameObject.SetActive(false); result.gameObject.SetActive(true);
            later.gameObject.SetActive(false); done.gameObject.SetActive(true);
        }

        void Fill(Text title, Text body, Image chip, string tag, string book)
        {
            var (plot, feel) = QuizData.Talk[book];
            title.text = $"{tag}  「{book}」  {QuizData.GenreOf(book)}";
            body.text = $"줄거리: {plot}\n느낀 점: {feel}";
            chip.color = GenreColor(book);
        }

        void Finish()
        {
            var c = customer;
            gameObject.SetActive(false); customer = null;
            if (c) game.Customers.FinishBookTalk(c); // 답했으면 음료 주문으로 이어진다
        }

        void Build()
        {
            Dim("Dim");
            var card = Rect("Card", root, new Vector2(1600, 960)); Img(card, Cream, true);
            // 위: 후보와 이야기
            var who = Rect("Who", card, new Vector2(340, 300), new Vector2(0, 1), new Vector2(50, -40)); Img(who, Paper);
            Anchor(Label("Tag", who, "단골 후보", 26, Soft, new Vector2(320, 40)).rectTransform, new Vector2(.5f, 1), new Vector2(0, -18));
            nameText = Label("Name", who, "", 50, Brown, new Vector2(320, 70)); Anchor(nameText.rectTransform, new Vector2(.5f, 1), new Vector2(0, -62));
            jobText = Label("Job", who, "", 26, Soft, new Vector2(320, 40)); Anchor(jobText.rectTransform, new Vector2(.5f, 1), new Vector2(0, -136));
            var hrow = Rect("Hearts", who, new Vector2(200, 50), new Vector2(.5f, 1), new Vector2(0, -190));
            for (int i = 0; i < QuizData.CourtNeed; i++) hearts.Add(Icon("Heart " + i, hrow, heart, Coral, new Vector2(46, 46), new Vector2(.5f, .5f), new Vector2((i - (QuizData.CourtNeed - 1) / 2f) * 60, 0)));
            courtText = Label("Court", who, "", 26, Soft, new Vector2(320, 40)); Anchor(courtText.rectTransform, new Vector2(.5f, 1), new Vector2(0, -246));

            var talkBox = Rect("Talk", card, new Vector2(1130, 300), new Vector2(1, 1), new Vector2(-50, -40)); Img(talkBox, Paper);
            talkText = Label("Text", talkBox, "", 34, Brown, new Vector2(1060, 220), TextAnchor.MiddleLeft); talkText.horizontalOverflow = HorizontalWrapMode.Wrap;
            talkText.rectTransform.anchoredPosition = new Vector2(0, 20);
            clueKind = Label("Clue", talkBox, "", 26, Soft, new Vector2(1060, 40), TextAnchor.MiddleLeft); Anchor(clueKind.rectTransform, new Vector2(.5f, 0), new Vector2(0, 14));

            // 가운데: 보기
            choose = Rect("Choose", card, new Vector2(1500, 360), new Vector2(.5f, 1), new Vector2(0, -370));
            Label("Ask", choose, "어떤 책을 추천할까요?", 32, Brown, new Vector2(600, 50), TextAnchor.MiddleLeft).rectTransform.anchoredPosition = new Vector2(-450, 150);
            optionGrid = Rect("Options", choose, new Vector2(1400, 240), new Vector2(.5f, 0), new Vector2(0, 10));
            var grid = optionGrid.gameObject.AddComponent<GridLayoutGroup>(); grid.cellSize = new Vector2(680, 104); grid.spacing = new Vector2(30, 24); grid.childAlignment = TextAnchor.MiddleCenter; grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2;
            later = Pill("Later", card, "나중에", Grey, new Vector2(220, 80)); Place(later, new Vector2(1, 0), new Vector2(-50, 40));
            later.onClick.AddListener(Finish);

            // 결과
            result = Rect("Result", card, new Vector2(1500, 400), new Vector2(.5f, 1), new Vector2(0, -360));
            resultTitle = Label("Title", result, "", 36, Brown, new Vector2(1440, 60)); resultTitle.horizontalOverflow = HorizontalWrapMode.Wrap; Anchor(resultTitle.rectTransform, new Vector2(.5f, 1), new Vector2(0, -6));
            resultBody = Label("Body", result, "", 28, Soft, new Vector2(1440, 44)); Anchor(resultBody.rectTransform, new Vector2(.5f, 1), new Vector2(0, -70));
            compare = Rect("Compare", result, new Vector2(1440, 260), new Vector2(.5f, 1), new Vector2(0, -122));
            Column(compare, -1, new Color(.89f, .95f, .91f), out rightTitle, out rightBody, out rightChip);
            Column(compare, 1, new Color(.98f, .89f, .89f), out pickedTitle, out pickedBody, out pickedChip);
            done = Pill("Done", card, "음료 주문 받기", Coral, new Vector2(320, 80)); Place(done, new Vector2(1, 0), new Vector2(-50, 40));
            done.onClick.AddListener(Finish);
            result.gameObject.SetActive(false); done.gameObject.SetActive(false);

            // 아래: Bestseller 메모
            var memo = Rect("Memo", card, new Vector2(1240, 100), new Vector2(0, 0), new Vector2(50, 30));
            memoText = Label("Text", memo, "", 24, Soft, new Vector2(1240, 100), TextAnchor.MiddleLeft); memoText.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>비교 카드의 한쪽 칸 (side: -1 왼쪽, 1 오른쪽)</summary>
        void Column(RectTransform parent, int side, Color back, out Text title, out Text body, out Image chip)
        {
            var box = Rect(side < 0 ? "Right" : "Picked", parent, new Vector2(705, 260), new Vector2(.5f, .5f), new Vector2(side * 367, 0)); Img(box, back);
            chip = Img(Rect("Chip", box, new Vector2(16, 44), new Vector2(0, 1), new Vector2(22, -20)), Color.gray); chip.pixelsPerUnitMultiplier = 8;
            title = Label("Title", box, "", 28, Brown, new Vector2(640, 44), TextAnchor.MiddleLeft); Anchor(title.rectTransform, new Vector2(0, 1), new Vector2(50, -20));
            body = Label("Body", box, "", 23, Soft, new Vector2(660, 180), TextAnchor.UpperLeft); body.horizontalOverflow = HorizontalWrapMode.Wrap; Anchor(body.rectTransform, new Vector2(0, 1), new Vector2(26, -74));
        }
    }
}
