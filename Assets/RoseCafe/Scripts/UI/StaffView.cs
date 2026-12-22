using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>
    /// 직원 고용 창. 레벨이 되면 자리가 열리고, 고용할 때 코인을 낸다 (StaffRules).
    /// 직원은 일반 손님의 주문·음료·서빙과 모든 손님의 계산을 알아서 돕는다. 단골과 단골 후보의 이야기는 점장이 듣는다.
    /// </summary>
    public class StaffView : RuntimePanel
    {
        class Row { public int slot; public Image back; public Text title, body; public Button fire; public RectTransform picks; public readonly Dictionary<string, Button> hire = new Dictionary<string, Button>(); }

        GameRoot game;
        readonly List<Row> rows = new List<Row>();
        Text gold;
        Button close;

        public bool Visible => gameObject.activeSelf;
        public Button CloseButton => close;
        public Button HireButton(int slot, string id) => rows[slot].hire.TryGetValue(id, out var b) && b.gameObject.activeSelf ? b : null;
        public Button FireButton(int slot) => rows[slot].fire;
        public string RowText(int slot) => rows[slot].title.text + "\n" + rows[slot].body.text;

        public void Initialize(GameRoot root) { game = root; Build(); gameObject.SetActive(false); game.Profile.Changed += Refresh; }
        void OnDestroy() { if (game && game.Profile != null) game.Profile.Changed -= Refresh; }
        public void Open() { gameObject.SetActive(true); Refresh(); }
        public void Close() => gameObject.SetActive(false);

        void Refresh()
        {
            if (!Visible) return;
            var shop = game.Customers; int level = game.Profile.Level;
            gold.text = $"{game.Profile.Gold:N0} 코인";
            foreach (var r in rows)
            {
                var slot = StaffRules.Slots[r.slot];
                var mine = new List<StaffSave>(shop.Hired).Find(h => h.slot == r.slot);
                bool open = StaffRules.Open(r.slot, level);
                r.back.color = mine != null ? new Color(.89f, .95f, .91f) : open ? Paper : new Color(.94f, .91f, .87f);
                r.fire.gameObject.SetActive(mine != null);
                r.picks.gameObject.SetActive(mine == null && open);
                if (mine != null)
                {
                    var p = StaffRules.Find(mine.id);
                    r.title.text = $"{r.slot + 1}번 자리 · {p.name}";
                    r.body.text = $"“{p.line}”  속도 {Mathf.RoundToInt(p.speed * 100)}%";
                    continue;
                }
                r.title.text = $"{r.slot + 1}번 자리 — " + (open ? "고용할 수 있어요" : $"Lv.{slot.level}에 열려요");
                r.body.text = $"고용 비용 {slot.coins:N0} 코인" + (open ? "  ·  고를 사람을 누르세요" : "");
                foreach (var kv in r.hire)
                {
                    bool taken = new List<StaffSave>(shop.Hired).Exists(h => h.id == kv.Key);
                    kv.Value.gameObject.SetActive(!taken);
                    kv.Value.interactable = shop.CanHire(r.slot, kv.Key);
                }
            }
        }

        void Build()
        {
            Dim("Dim");
            var card = Rect("Card", root, new Vector2(1500, 900)); Img(card, Cream, true);
            Anchor(Label("Title", card, "직원", 48, Brown, new Vector2(400, 70)).rectTransform, new Vector2(.5f, 1), new Vector2(0, -26));
            gold = Label("Gold", card, "", 34, Brown, new Vector2(400, 60), TextAnchor.MiddleLeft); Anchor(gold.rectTransform, new Vector2(0, 1), new Vector2(50, -32));
            close = Pill("Close", card, "닫기", Coral, new Vector2(170, 76)); Place(close, new Vector2(1, 1), new Vector2(-34, -26)); close.onClick.AddListener(Close);
            var intro = Label("Intro", card, "직원은 일반 손님의 주문 받기 · 음료 만들기 · 가져다주기와 계산을 알아서 해요. 단골과 단골 후보의 이야기는 점장님이 들어 주세요.", 26, Soft, new Vector2(1400, 80));
            intro.horizontalOverflow = HorizontalWrapMode.Wrap; Anchor(intro.rectTransform, new Vector2(.5f, 1), new Vector2(0, -108));

            for (int i = 0; i < StaffRules.Slots.Length; i++)
            {
                var box = Rect("Slot " + i, card, new Vector2(1400, 210), new Vector2(.5f, 1), new Vector2(0, -200 - i * 230));
                var r = new Row { slot = i, back = Img(box, Paper) };
                r.title = Label("Title", box, "", 34, Brown, new Vector2(900, 50), TextAnchor.MiddleLeft); Anchor(r.title.rectTransform, new Vector2(0, 1), new Vector2(36, -18));
                r.body = Label("Body", box, "", 26, Soft, new Vector2(1100, 40), TextAnchor.MiddleLeft); Anchor(r.body.rectTransform, new Vector2(0, 1), new Vector2(36, -70));
                r.fire = Pill("Fire", box, "내보내기", Coral, new Vector2(220, 76)); Place(r.fire, new Vector2(1, .5f), new Vector2(-30, 0));
                int slot = i; r.fire.onClick.AddListener(() => { game.Customers.Fire(slot); Refresh(); });
                r.picks = Rect("Picks", box, new Vector2(1340, 80), new Vector2(.5f, 0), new Vector2(0, 16));
                var h = r.picks.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = 14; h.childControlWidth = h.childControlHeight = false; h.childForceExpandWidth = false; h.childAlignment = TextAnchor.MiddleLeft;
                foreach (var p in StaffRules.Pool)
                {
                    var b = Pill("Hire " + p.id, r.picks, $"{p.name} {Mathf.RoundToInt(p.speed * 100)}%", Mint, new Vector2(210, 72));
                    b.transform.Find("Title").GetComponent<Text>().fontSize = 28;
                    string id = p.id; b.onClick.AddListener(() => { game.Customers.Hire(slot, id); Refresh(); });
                    r.hire[p.id] = b;
                }
                rows.Add(r);
            }
        }
    }
}
