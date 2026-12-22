using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>
    /// 단골 도감. 위: 단골 카드 줄, 아래: 고른 단골의 소개, 친밀도, 이야기, 다음 선물.
    /// 아직 만나지 못한 단골은 그림자와 물음표로 보인다.
    /// </summary>
    public class RegularAlbumView : RuntimePanel
    {
        [SerializeField] Sprite heart;

        class Card { public RegularCustomerData who; public Button button; public Image pic; public Text name, level, mark; public Image back; }

        GameRoot game;
        readonly List<Card> cards = new List<Card>();
        RectTransform detail, fill, storyRoot;
        Image face;
        Text title, personality, level, visits, favorite, next, unknown, progress;
        readonly List<GameObject> stories = new List<GameObject>();
        Button close;
        static readonly Color Track = new Color(.90f, .83f, .75f), Picked = new Color(.99f, .80f, .75f);

        public bool Visible => gameObject.activeSelf;
        public Button CloseButton => close;
        public Button CardOf(string id) => cards.Find(c => c.who.customerId == id)?.button;
        public string NameOnCard(string id) => cards.Find(c => c.who.customerId == id)?.name.text;
        public RegularCustomerData Selected { get; private set; }
        /// <summary>지금 보이는 글 전부 (테스트용)</summary>
        public string DetailText => string.Join("\n", detail.GetComponentsInChildren<Text>(false).Select(t => t.text));

        RegularBook Book => game.Customers.Regulars;

        public void Initialize(GameRoot root) { game = root; Build(); gameObject.SetActive(false); }

        public void Open()
        {
            gameObject.SetActive(true);
            // 가장 최근에 다녀간 단골부터 보여 준다
            var recent = Book.All.Where(Book.Met).OrderByDescending(r => Book.Record(r).lastVisit).FirstOrDefault();
            Select(recent ? recent : Selected ? Selected : Book.All.FirstOrDefault());
        }
        public void Close() => gameObject.SetActive(false);

        public void Select(RegularCustomerData who)
        {
            Selected = who;
            foreach (var c in cards)
            {
                bool met = Book.Met(c.who);
                c.pic.sprite = met ? c.who.profileImage : c.who.silhouette;
                c.name.text = met ? c.who.characterName : "???";
                c.mark.gameObject.SetActive(!met);
                c.level.text = met ? "Lv." + Book.Level(c.who) : "";
                c.back.color = c.who == who ? Picked : Paper;
            }
            if (!who) return;
            var rec = Book.Record(who); bool known = rec.visits > 0; var rules = Book.Settings;
            foreach (Transform t in detail) t.gameObject.SetActive(known);
            unknown.gameObject.SetActive(!known);
            face.transform.parent.gameObject.SetActive(true);
            face.sprite = known ? who.profileImage : who.silhouette;
            if (!known)
            {
                int need = who.unlockCondition.playerLevel;
                unknown.text = "아직 만나지 못한 단골이에요.\n" + (game.Profile.Level < need ? $"레벨 {need}부터 찾아와요." : "카페를 열어 두면 어느 날 문을 열고 들어올 거예요.");
                return;
            }
            int lv = Book.Level(who); var info = rules.Info(lv);
            title.text = $"{who.characterName} <size=28><color=#9E8070>{who.species}</color></size>";
            personality.text = who.personality;
            level.text = $"Lv.{lv} {info.title}";
            progress.text = $"{rec.affinity} / {RegularBook.MaxAffinity}";
            Gauge(fill, rec.affinity / (float)RegularBook.MaxAffinity);
            visits.text = $"방문 {rec.visits}번 · 주문 {rec.orders}번";
            var drink = CafeMenu.FindDrink(who.favoriteMenu);
            favorite.text = "좋아하는 메뉴: " + (rec.events.Contains(RegularBook.FavoriteEvent) ? drink?.name ?? "없음" : $"Lv.{rules.favoriteRevealLevel}가 되면 알 수 있어요");
            if (lv < rules.levels.Count)
            {
                var n = rules.levels[lv];
                next.text = rec.rewards.Contains(lv + 1) ? $"다음 단계: Lv.{lv + 1} {n.title} (선물은 이미 받았어요)" : $"다음 선물: Lv.{lv + 1} {n.rewardName}" + Gift(n);
            }
            else next.text = "가장 친한 친구가 되었어요!";

            foreach (var s in stories) Destroy(s);
            stories.Clear();
            foreach (var st in who.dialogue.stories)
            {
                bool open = rec.events.Contains(st.id);
                var box = Rect("Story " + st.id, storyRoot, new Vector2(700, open ? 158 : 70)); Img(box, open ? Paper : new Color(.95f, .91f, .84f)).pixelsPerUnitMultiplier = 2f;
                var t = Label("Text", box, open ? $"<b><color=#66453A>{st.title}</color></b>\n{st.text}" : $"??? · Lv.{st.minLevel}가 되면 들려줘요", 25, Soft, new Vector2(650, open ? 140 : 60), TextAnchor.MiddleLeft);
                t.horizontalOverflow = HorizontalWrapMode.Wrap; t.supportRichText = true;
                stories.Add(box.gameObject);
            }
        }

        static string Gift(AffinityLevel n) => (n.gold > 0 ? $" +{n.gold} 코인" : "") + (n.gems > 0 ? $" +{n.gems} 보석" : "");

        void Build()
        {
            Dim("Dim");
            var card = Rect("Card", root, new Vector2(1640, 980)); Img(card, Cream, true);
            Anchor(Label("Title", card, "단골손님 도감", 48, Brown, new Vector2(700, 70)).rectTransform, new Vector2(.5f, 1), new Vector2(0, -26));
            close = Pill("Close", card, "닫기", Coral, new Vector2(170, 76)); Place(close, new Vector2(1, 1), new Vector2(-34, -26));
            close.onClick.AddListener(Close);

            var row = Rect("Cards", card, new Vector2(1560, 270), new Vector2(.5f, 1), new Vector2(0, -118));
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = 24; h.childControlWidth = h.childControlHeight = false; h.childForceExpandWidth = false; h.childAlignment = TextAnchor.MiddleCenter;
            foreach (var r in Book.All)
            {
                var c = new Card { who = r };
                c.button = Pill("Card " + r.customerId, row, "", Paper, new Vector2(262, 262));
                c.pic = Icon("Pic", c.button.transform, null, Color.white, new Vector2(196, 196), new Vector2(.5f, 1), new Vector2(0, -10));
                c.mark = Label("Mark", c.button.transform, "?", 84, Cream, new Vector2(100, 100)); c.mark.rectTransform.anchoredPosition = new Vector2(0, 14);
                c.name = c.button.transform.Find("Title").GetComponent<Text>(); c.name.color = Brown; c.name.fontSize = 32; c.name.rectTransform.anchoredPosition = new Vector2(0, -102); c.name.transform.SetAsLastSibling();
                c.level = Label("Level", c.button.transform, "", 26, Soft, new Vector2(80, 40)); Anchor(c.level.rectTransform, new Vector2(1, 1), new Vector2(-12, -12));
                c.back = (Image)c.button.targetGraphic;
                var who = r; c.button.onClick.AddListener(() => Select(who));
                cards.Add(c);
            }

            detail = Rect("Detail", card, new Vector2(1560, 540), new Vector2(.5f, 0), new Vector2(0, 36));
            var box = Rect("Face", detail, new Vector2(270, 270), new Vector2(0, 1), new Vector2(10, -10)); Img(box, Paper);
            face = Icon("Pic", box, null, Color.white, new Vector2(254, 254));
            Text Line(string name, int size, Color c, float y, float height, Vector2 pos0) { var t = Label(name, detail, "", size, c, new Vector2(500, height), TextAnchor.UpperLeft); Anchor(t.rectTransform, new Vector2(0, 1), new Vector2(pos0.x, y)); t.horizontalOverflow = HorizontalWrapMode.Wrap; t.supportRichText = true; return t; }
            var right = new Vector2(310, 0);
            title = Line("Name", 46, Brown, -8, 60, right);
            personality = Line("Personality", 28, Soft, -72, 110, right);
            visits = Line("Visits", 28, Brown, -196, 40, right);
            favorite = Line("Favorite", 28, Brown, -238, 40, right);
            // 친밀도
            var love = Rect("Affinity", detail, new Vector2(800, 220), new Vector2(0, 0), new Vector2(10, 10)); Img(love, Paper).pixelsPerUnitMultiplier = 1.6f;
            Icon("Heart", love, heart, Coral, new Vector2(48, 48), new Vector2(0, 1), new Vector2(28, -24));
            level = Label("Level", love, "", 34, Brown, new Vector2(500, 50), TextAnchor.MiddleLeft); Anchor(level.rectTransform, new Vector2(0, 1), new Vector2(92, -22));
            progress = Label("Progress", love, "", 28, Soft, new Vector2(180, 50), TextAnchor.MiddleRight); Anchor(progress.rectTransform, new Vector2(1, 1), new Vector2(-30, -22));
            fill = GaugeBar("Gauge", love, new Vector2(740, 30), Track, Coral, new Vector2(.5f, 1), new Vector2(0, -90));
            next = Label("Next", love, "", 28, Brown, new Vector2(740, 50), TextAnchor.MiddleLeft); Anchor(next.rectTransform, new Vector2(.5f, 0), new Vector2(0, 26));
            // 이야기
            var st = Label("StoryTitle", detail, "들려준 이야기", 32, Brown, new Vector2(700, 50), TextAnchor.MiddleLeft); Anchor(st.rectTransform, new Vector2(1, 1), new Vector2(-10, -4));
            storyRoot = Rect("Stories", detail, new Vector2(700, 470), new Vector2(1, 1), new Vector2(-10, -64));
            var v = storyRoot.gameObject.AddComponent<VerticalLayoutGroup>(); v.spacing = 14; v.childControlWidth = v.childControlHeight = false; v.childForceExpandHeight = false; v.childAlignment = TextAnchor.UpperCenter;
            unknown = Label("Unknown", detail, "아직 만나지 못한 단골이에요.\n카페를 열어 두면 어느 날 문을 열고 들어올 거예요.", 34, Soft, new Vector2(1100, 160)); unknown.rectTransform.anchoredPosition = new Vector2(140, 100);
        }
    }
}
