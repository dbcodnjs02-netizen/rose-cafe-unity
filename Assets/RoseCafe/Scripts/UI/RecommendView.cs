using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>
    /// 단골의 이야기를 듣고 책과 음료를 추천하는 창.
    /// 위: 단골 얼굴, 이름, 오늘의 고민(책 단서)과 기분(음료 단서). 아래: 내 서가의 책 + "아직 맞는 책이 없어요", 음료 6가지.
    /// [추천하기] 뒤에는 단골의 반응과 받은 돈을 보여 주고, 틀렸으면 찾던 이야기가 무엇이었는지 알려 준다.
    /// </summary>
    public class RecommendView : RuntimePanel
    {
        [SerializeField] Sprite heart;

        GameRoot game;
        Customer customer;
        RectTransform card, choose, result, bookRow, drinkRow;
        Image face;
        RectTransform affinityFill;
        Text nameText, jobText, affinityText, talkText, memoText, resultTitle, resultBody;
        Button submit, close, honest;
        readonly List<(string id, Button b)> books = new List<(string, Button)>();
        readonly List<(string id, Button b)> drinks = new List<(string, Button)>();
        string pickedBook; bool bookPicked; string pickedDrink;

        public bool Visible => gameObject.activeSelf;
        public bool ResultOpen => result.gameObject.activeSelf;
        public Customer Customer => customer;
        public Button SubmitButton => submit;
        public Button CloseButton => close;
        public Button HonestButton => honest;
        public Button BookButton(string id) => books.Find(x => x.id == id).b;
        public Button DrinkButton(string id) => drinks.Find(x => x.id == id).b;
        public int BookCount => books.Count;
        public string AffinityText => affinityText.text;
        public string Talk => talkText.text;
        public string Memo => memoText.text;
        public string ResultTitle => resultTitle.text;
        public string ResultBody => resultBody.text;
        public RecommendResult? Last { get; private set; }

        public void Initialize(GameRoot root)
        {
            game = root;
            Build();
            gameObject.SetActive(false);
        }

        public void Show(Customer c)
        {
            customer = c;
            var r = c.Regular; var ask = c.Ask;
            var rec = game.Customers.RecordOf(r);
            face.sprite = r.profileImage;
            nameText.text = r.characterName;
            jobText.text = $"{game.Customers.Regulars.LevelInfo(r).title} · {(rec.visits <= 1 ? "첫" : rec.visits + "번째")} 방문";
            ShowAffinity(rec.affinity);
            string hello = game.Customers.Regulars.Greeting(r, null);
            talkText.text = $"{hello}{(ask.special ? "\n<color=#F59480>★ 특별 주문</color>" : "")}\n\n<color=#66453A><b>“{ask.clue}”</b></color>\n\n{ask.moodLine}";
            memoText.text = string.IsNullOrEmpty(ask.why) ? "" : "Bestseller 메모: " + ask.why;

            foreach (var x in books) Destroy(x.b.gameObject);
            books.Clear();
            foreach (var id in ask.options)
            {
                var b = game.Shelf.Find(id);
                var btn = BookButtonFor(b);
                string k = id; btn.onClick.AddListener(() => PickBook(k));
                books.Add((id, btn));
            }
            honest.transform.SetAsLastSibling();
            foreach (var (id, b) in drinks) // 아직 열리지 않은 음료는 레벨만 보인다
            {
                int need = game.Catalog.DrinkLevel(id); bool open = game.Profile.Level >= need;
                b.interactable = open; b.transform.Find("Title").GetComponent<Text>().text = open ? CafeMenu.FindDrink(id).name : "Lv." + need;
                b.transform.Find("Cup").GetComponent<Image>().color = open ? Color.white : new Color(.5f, .42f, .38f, .45f);
            }
            pickedBook = null; bookPicked = false; pickedDrink = null;
            Last = null;
            choose.gameObject.SetActive(true); result.gameObject.SetActive(false);
            Refresh();
            gameObject.SetActive(true);
        }

        void ShowAffinity(int affinity)
        {
            affinityText.text = $"Lv.{game.Customers.Regulars.Settings.LevelOf(affinity)}   친밀도 {affinity} / {RegularBook.MaxAffinity}";
            Gauge(affinityFill, affinity / (float)RegularBook.MaxAffinity);
        }

        public void PickBook(string id) { pickedBook = id; bookPicked = true; Refresh(); }
        public void PickDrink(string id) { pickedDrink = id; Refresh(); }

        void Refresh()
        {
            foreach (var (id, b) in books) Mark(b, bookPicked && pickedBook == id);
            Mark(honest, bookPicked && pickedBook == null);
            foreach (var (id, b) in drinks) Mark(b, pickedDrink == id);
            submit.interactable = bookPicked && pickedDrink != null;
        }

        static void Mark(Button b, bool on)
        {
            b.transform.Find("Ring").gameObject.SetActive(on);
            b.transform.localScale = Vector3.one * (on ? 1.04f : 1f);
        }

        void Submit()
        {
            if (!bookPicked || pickedDrink == null) return;
            var ask = customer.Ask;
            var res = game.Customers.Recommend(customer, pickedBook, pickedDrink);
            Last = res;
            var want = ask.wantBookId != null ? game.Shelf.Find(ask.wantBookId) : null;
            var source = game.Shelf.Find(ask.sourceBookId);
            var drink = CafeMenu.FindDrink(ask.drinkId);
            string bookLine = res.book switch
            {
                RecommendKind.Match => $"“맞아요, 바로 이런 이야기가 읽고 싶었어요!” 『{want.title}』",
                RecommendKind.Honest => "“솔직하게 말해 줘서 고마워요. 다음에 그런 책이 들어오면 알려 주세요.”",
                RecommendKind.Partial => "“비슷한 마음이 들긴 하는데… 제가 찾던 건 조금 달라요.”",
                _ => "“음… 제가 찾던 이야기는 아닌 것 같아요.”",
            };
            string answer = res.BookOk ? "" :
                want != null ? $"\n찾던 이야기: 『{want.title}』{SceneMemory(want, ask)}" :
                source ? $"\n찾던 이야기는 아직 서가에 없는 『{source.title}』이었어요." : "";
            string drinkLine = res.drink ? $"{drink.name}, 지금 딱 이게 필요했어요." : $"기분에는 {drink.name}가 더 맞았을 거예요.";
            resultTitle.text = bookLine;
            resultBody.text = $"{answer}\n{drinkLine}\n\n계산할 때 +{res.coins} 코인" + (res.xp > 0 ? $"   +{res.xp} 경험치" : "") + $"   친밀도 {res.affinity.Delta:+0;-0;+0}";
            if (res.favorite && !res.failed) resultBody.text = $"“{customer.Regular.dialogue.favorite}”\n" + resultBody.text.TrimStart('\n');
            ShowAffinity(res.affinity.after);
            jobText.text = game.Customers.Regulars.LevelInfo(customer.Regular).title;
            choose.gameObject.SetActive(false); result.gameObject.SetActive(true);
        }

        static string SceneMemory(BookDefinition b, RegularAsk ask)
        {
            if (ask.clueKind != "scene") return " (감정 조각으로 말했어요)";
            var s = b.Scene(ask.sceneId);
            return s != null && !string.IsNullOrEmpty(s.memory) ? $" — {s.memory}" : "";
        }

        void Close() { gameObject.SetActive(false); customer = null; }

        Button BookButtonFor(BookDefinition b)
        {
            var btn = Pill("Book " + b.id, bookRow, "", Paper, new Vector2(330, 110));
            var title = btn.transform.Find("Title").GetComponent<Text>();
            title.text = b.title; title.color = Brown; title.fontSize = 30; title.rectTransform.sizeDelta = new Vector2(230, 100); title.rectTransform.anchoredPosition = new Vector2(36, 0);
            var cover = Rect("Cover", btn.transform, new Vector2(54, 80), new Vector2(0, .5f), new Vector2(18, 0)); Img(cover, b.Tint).pixelsPerUnitMultiplier = 5;
            AddRing(btn.transform, new Vector2(330, 110));
            return btn;
        }

        void AddRing(Transform t, Vector2 size)
        {
            var ring = Rect("Ring", t, size); var ri = Img(ring, Coral); ri.fillCenter = false; ri.pixelsPerUnitMultiplier = 3f;
            ring.gameObject.SetActive(false);
        }

        void Build()
        {
            Dim("Dim");
            card = Rect("Card", root, new Vector2(1600, 940)); Img(card, Cream, true);
            // 왼쪽: 단골
            var who = Rect("Who", card, new Vector2(360, 400), new Vector2(0, 1), new Vector2(50, -40));
            var faceBox = Rect("Face", who, new Vector2(200, 200), new Vector2(.5f, 1)); Img(faceBox, Paper);
            var fi = Rect("Pic", faceBox, new Vector2(190, 190)); face = fi.gameObject.AddComponent<Image>(); face.preserveAspect = true; face.raycastTarget = false;
            nameText = Label("Name", who, "", 46, Brown, new Vector2(360, 60)); Anchor(nameText.rectTransform, new Vector2(.5f, 1), new Vector2(0, -204));
            jobText = Label("Job", who, "", 28, Soft, new Vector2(360, 40)); Anchor(jobText.rectTransform, new Vector2(.5f, 1), new Vector2(0, -266));
            Icon("Heart", who, heart, Coral, new Vector2(34, 34), new Vector2(0, 1), new Vector2(18, -314));
            affinityFill = GaugeBar("Affinity", who, new Vector2(284, 22), new Color(.90f, .83f, .75f), Coral, new Vector2(1, 1), new Vector2(-14, -320));
            affinityText = Label("AffinityText", who, "", 24, Soft, new Vector2(360, 34)); Anchor(affinityText.rectTransform, new Vector2(.5f, 1), new Vector2(0, -350));
            // 오른쪽: 이야기
            var talkBox = Rect("Talk", card, new Vector2(1110, 390), new Vector2(1, 1), new Vector2(-50, -40)); Img(talkBox, Paper);
            talkText = Label("Text", talkBox, "", 32, Soft, new Vector2(1040, 360), TextAnchor.MiddleLeft);
            talkText.horizontalOverflow = HorizontalWrapMode.Wrap; talkText.supportRichText = true;

            // 고르기
            choose = Rect("Choose", card, new Vector2(1500, 470), new Vector2(.5f, 0), new Vector2(0, 30));
            Label("BookLabel", choose, "어떤 책을 권할까요?", 32, Brown, new Vector2(600, 50), TextAnchor.MiddleLeft).rectTransform.anchoredPosition = new Vector2(-440, 200);
            bookRow = Rect("Books", choose, new Vector2(1460, 120), new Vector2(.5f, 1), new Vector2(0, -60));
            var bl = bookRow.gameObject.AddComponent<HorizontalLayoutGroup>(); bl.spacing = 20; bl.childControlWidth = bl.childControlHeight = false; bl.childForceExpandWidth = false; bl.childAlignment = TextAnchor.MiddleLeft;
            honest = Pill("Honest", bookRow, "아직 맞는 책이 없어요", Paper, new Vector2(400, 110));
            honest.transform.Find("Title").GetComponent<Text>().color = Brown;
            AddRing(honest.transform, new Vector2(400, 110));
            honest.onClick.AddListener(() => PickBook(null));

            Label("DrinkLabel", choose, "기분에 맞는 음료는?", 32, Brown, new Vector2(600, 50), TextAnchor.MiddleLeft).rectTransform.anchoredPosition = new Vector2(-440, 10);
            drinkRow = Rect("Drinks", choose, new Vector2(1460, 110), new Vector2(.5f, 1), new Vector2(0, -250));
            var dl = drinkRow.gameObject.AddComponent<HorizontalLayoutGroup>(); dl.spacing = 16; dl.childControlWidth = dl.childControlHeight = false; dl.childForceExpandWidth = false; dl.childAlignment = TextAnchor.MiddleLeft;
            foreach (var d in CafeMenu.Drinks)
            {
                var b = Pill("Drink " + d.id, drinkRow, d.name, Paper, new Vector2(230, 100));
                var t = b.transform.Find("Title").GetComponent<Text>(); t.color = Brown; t.fontSize = 26; t.rectTransform.sizeDelta = new Vector2(140, 90); t.rectTransform.anchoredPosition = new Vector2(36, 0);
                Icon("Cup", b.transform, game.Catalog.DrinkIcon(d.id), Color.white, new Vector2(76, 76), new Vector2(0, .5f), new Vector2(4, 0));
                AddRing(b.transform, new Vector2(230, 100));
                string k = d.id; b.onClick.AddListener(() => PickDrink(k));
                drinks.Add((d.id, b));
            }
            submit = Pill("Submit", choose, "추천하기", Coral, new Vector2(300, 96)); Place(submit, new Vector2(1, 0), new Vector2(-20, 0));
            var memo = Rect("Memo", choose, new Vector2(1120, 96), new Vector2(0, 0), new Vector2(20, 0));
            memoText = Label("Text", memo, "", 24, Soft, new Vector2(1120, 96), TextAnchor.MiddleLeft); memoText.horizontalOverflow = HorizontalWrapMode.Wrap;
            submit.onClick.AddListener(Submit);

            // 결과
            result = Rect("Result", card, new Vector2(1500, 470), new Vector2(.5f, 0), new Vector2(0, 30));
            resultTitle = Label("Title", result, "", 38, Brown, new Vector2(1400, 90)); resultTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            resultTitle.rectTransform.anchoredPosition = new Vector2(0, 170);
            resultBody = Label("Body", result, "", 30, Soft, new Vector2(1400, 220)); resultBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            resultBody.rectTransform.anchoredPosition = new Vector2(0, 10);
            close = Pill("Close", result, "음료 만들러 가기", Coral, new Vector2(340, 96)); Place(close, new Vector2(.5f, 0), new Vector2(0, 0));
            close.onClick.AddListener(Close);
            result.gameObject.SetActive(false);
        }
    }
}
