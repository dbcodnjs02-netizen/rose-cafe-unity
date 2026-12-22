using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>상점. 위: 살 수 있는 가구(레벨이 모자라면 잠김), 아래: 레벨마다 열리는 것.</summary>
    public class StoreView : RuntimePanel
    {
        class Card { public FurnitureDefinition f; public Image pic; public Text count; public Button buy; public Text buyText; }
        class Step { public int level; public Image back; public Text title; public readonly List<Image> pics = new List<Image>(); }

        GameRoot game;
        readonly List<Card> cards = new List<Card>();
        readonly List<Step> steps = new List<Step>();
        Text gold;
        Button close;
        static readonly Color Locked = new Color(.80f, .74f, .68f), Now = new Color(.99f, .80f, .75f);

        public bool Visible => gameObject.activeSelf;
        public Button CloseButton => close;
        public Button BuyButton(string id) => cards.Find(c => c.f.id == id)?.buy;
        public string BuyText(string id) => cards.Find(c => c.f.id == id)?.buyText.text;

        public void Initialize(GameRoot root) { game = root; Build(); gameObject.SetActive(false); game.Profile.Changed += Refresh; }
        void OnDestroy() { if (game && game.Profile != null) game.Profile.Changed -= Refresh; }
        public void Open() { gameObject.SetActive(true); Refresh(); }
        public void Close() => gameObject.SetActive(false);

        void Refresh()
        {
            if (!Visible) return;
            int level = game.Profile.Level;
            gold.text = $"{game.Profile.Gold:N0} 코인";
            foreach (var c in cards)
            {
                int limit = Unlocks.Limit(c.f, level), own = game.Room.OwnedCount(c.f); bool open = level >= c.f.unlockLevel;
                c.pic.color = open ? Color.white : new Color(.45f, .38f, .34f, .45f);
                c.count.text = open ? $"{own} / {Mathf.Max(own, limit)}개" : own > 0 ? own + "개" : "";
                c.buy.interactable = game.CanBuy(c.f); c.buy.image.color = c.buy.interactable ? Mint : Locked;
                bool grows = Unlocks.Limit(c.f, 99) > limit;
                c.buyText.text = !open ? $"Lv.{c.f.unlockLevel}에 열려요" : own >= limit ? (grows ? "레벨업하면 더!" : "모두 갖췄어요") : c.f.price + " 코인";
            }
            foreach (var s in steps)
            {
                bool open = level >= s.level;
                s.back.color = s.level == level ? Now : Paper;
                s.title.text = open ? $"Lv.{s.level}  열림" : "Lv." + s.level;
                foreach (var p in s.pics) p.color = open ? Color.white : new Color(.5f, .42f, .38f, .55f);
            }
        }

        void Build()
        {
            Dim("Dim");
            var card = Rect("Card", root, new Vector2(1640, 960)); Img(card, Cream, true);
            Anchor(Label("Title", card, "상점", 48, Brown, new Vector2(400, 70)).rectTransform, new Vector2(.5f, 1), new Vector2(0, -26));
            gold = Label("Gold", card, "", 34, Brown, new Vector2(400, 60), TextAnchor.MiddleLeft); Anchor(gold.rectTransform, new Vector2(0, 1), new Vector2(50, -32));
            close = Pill("Close", card, "닫기", Coral, new Vector2(170, 76)); Place(close, new Vector2(1, 1), new Vector2(-34, -26)); close.onClick.AddListener(Close);

            var row = Rect("Cards", card, new Vector2(1560, 400), new Vector2(.5f, 1), new Vector2(0, -122)); Line(row, 26);
            foreach (var f in game.Catalog.furniture)
            {
                var box = Rect("Item " + f.id, row, new Vector2(350, 390)); Img(box, Paper);
                var c = new Card { f = f };
                c.pic = Icon("Pic", box, f.icon, Color.white, new Vector2(190, 190), new Vector2(.5f, 1), new Vector2(0, -16));
                Anchor(Label("Name", box, f.displayName, 36, Brown, new Vector2(330, 50)).rectTransform, new Vector2(.5f, 1), new Vector2(0, -208));
                c.count = Label("Count", box, "", 28, Soft, new Vector2(330, 40)); Anchor(c.count.rectTransform, new Vector2(.5f, 1), new Vector2(0, -254));
                c.buy = Pill("Buy", box, "", Mint, new Vector2(300, 76)); Place(c.buy, new Vector2(.5f, 0), new Vector2(0, 16));
                var tint = c.buy.colors; tint.disabledColor = Color.white; c.buy.colors = tint;
                c.buyText = c.buy.transform.Find("Title").GetComponent<Text>(); c.buyText.fontSize = 30;
                var item = f; c.buy.onClick.AddListener(() => { game.Buy(item); Refresh(); });
                cards.Add(c);
            }

            Anchor(Label("LevelTitle", card, "레벨이 오르면 열려요", 34, Brown, new Vector2(700, 50), TextAnchor.MiddleLeft).rectTransform, new Vector2(0, 0), new Vector2(50, 342));
            var line = Rect("Levels", card, new Vector2(1560, 310), new Vector2(.5f, 0), new Vector2(0, 28)); Line(line, 16);
            int last = Mathf.Min(6, Unlocks.LastLevel(game.Catalog)); float w = (1560 - 16 * (last - 1)) / last;
            for (int l = 1; l <= last; l++)
            {
                var box = Rect("Level " + l, line, new Vector2(w, 310)); var s = new Step { level = l, back = Img(box, Paper) }; s.back.pixelsPerUnitMultiplier = 1.6f;
                s.title = Label("Title", box, "", 28, Brown, new Vector2(w, 44)); Anchor(s.title.rectTransform, new Vector2(.5f, 1), new Vector2(0, -10));
                var items = Unlocks.At(game.Catalog, l);
                // 두 줄, 한 줄에 둘씩
                float cell = w / 2 - 8, y = items.Count > 2 ? -56 : -112;
                for (int i = 0; i < items.Count && i < 4; i++)
                {
                    bool alone = i == items.Count - 1 && i % 2 == 0; float x = alone ? 0 : (i % 2 == 0 ? -1 : 1) * cell / 2;
                    s.pics.Add(Icon("Pic " + i, box, items[i].icon, Color.white, new Vector2(80, 80), new Vector2(.5f, 1), new Vector2(x, y - i / 2 * 122)));
                    Anchor(Label("Name " + i, box, items[i].name, 21, Soft, new Vector2(cell, 30)).rectTransform, new Vector2(.5f, 1), new Vector2(x, y - 82 - i / 2 * 122));
                }
                steps.Add(s);
            }
        }

        static void Line(RectTransform rt, float gap)
        {
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = gap; h.childControlWidth = h.childControlHeight = false; h.childForceExpandWidth = false; h.childAlignment = TextAnchor.MiddleCenter;
        }
    }
}
