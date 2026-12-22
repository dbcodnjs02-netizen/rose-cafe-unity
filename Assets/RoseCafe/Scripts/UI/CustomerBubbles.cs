using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>
    /// 손님 머리 위 말풍선. 일반 손님: [음료 이름 · 주문 받기], 단골: 별과 [이야기 듣기], 다 마신 손님: [계산하기 · 금액]. 누르면 점장이 가고, 그동안 무엇을 하는지 보여 준다.
    /// 단골이 말하면 대사 풍선이 가장 위에 뜬다. 돈을 받으면 +금액이, 친밀도가 오르면 하트가 떠오르고, 단계가 오르면 아래 가운데에 알린다. 손님이 올 수 없으면 위쪽에 이유를 알려 준다.
    /// </summary>
    public class CustomerBubbles : RuntimePanel
    {
        class Bubble
        {
            public RectTransform rt;
            public Button button;
            public Image bg, fill, dot, picture;
            public Text text, speech;
            public RectTransform star, speechBox;
            public string line, shown;
            public Sprite sprite;
            public float speakUntil;
        }

        [SerializeField] Sprite star, heart;
        [SerializeField, Tooltip("대사를 보여 주는 시간 (초)")] float speechSeconds = 4;
        const float SpeechWidth = 430, PictureSize = 84;

        GameRoot game;
        CustomerManager manager;
        Camera cam;
        readonly Dictionary<Customer, Bubble> bubbles = new Dictionary<Customer, Bubble>();
        readonly Stack<Bubble> pool = new Stack<Bubble>();
        readonly List<(Text t, float until, Vector3 world)> pops = new List<(Text, float, Vector3)>();
        readonly List<(Image i, float start, Vector3 world, float x)> hearts = new List<(Image, float, Vector3, float)>();
        readonly Dictionary<Customer, (string line, Sprite sprite)> waitingLines = new Dictionary<Customer, (string, Sprite)>();
        readonly Queue<(RegularCustomerData who, AffinityChange change)> news = new Queue<(RegularCustomerData, AffinityChange)>();
        RectTransform hint, toast;
        Text hintText, toastTitle, toastBody;
        Image toastFace;
        float toastUntil;

        public bool ToastVisible => toast && toast.gameObject.activeSelf;
        public string ToastText => toastTitle.text + "\n" + toastBody.text;
        public int HeartCount => hearts.Count;
        public bool StarVisible(Customer c) => bubbles.TryGetValue(c, out var b) && b.star.gameObject.activeInHierarchy;
        /// <summary>대사와 함께 보이는 그림 (없으면 null)</summary>
        public Sprite PictureOf(Customer c) => SpeechOf(c) != "" && bubbles[c].picture.gameObject.activeSelf ? bubbles[c].picture.sprite : null;
        public string SpeechOf(Customer c) => bubbles.TryGetValue(c, out var b) && b.speechBox.gameObject.activeInHierarchy ? b.speech.text : "";

        public bool HintVisible => hint && hint.gameObject.activeSelf;
        public string HintText => hintText ? hintText.text : "";
        /// <summary>이 손님의 말풍선 버튼 (없거나 숨었으면 null)</summary>
        public Button ButtonOf(Customer c) => bubbles.TryGetValue(c, out var b) && b.rt.gameObject.activeSelf ? b.button : null;
        public string TextOf(Customer c) => bubbles.TryGetValue(c, out var b) ? b.text.text : "";

        public void Initialize(GameRoot root)
        {
            game = root;
            manager = root.Customers;
            cam = root.CameraRig.Camera;
            hint = Rect("Hint", this.root, new Vector2(820, 70), new Vector2(.5f, 1), new Vector2(0, -132));
            Img(hint, new Color(1f, .97f, .91f, .95f));
            hintText = Label("Text", hint, "", 30, Brown, new Vector2(800, 60));
            hint.gameObject.SetActive(false);
            manager.Paid += (c, coins) => Pop(c, coins);
            manager.Said += (c, line, sprite) => waitingLines[c] = (line, sprite);
            manager.AffinityChanged += (c, change) =>
            {
                if (change.Delta > 0) for (int i = 0; i < Mathf.Clamp(change.Delta, 2, 6); i++) pendingHearts.Add((c, i));
                if (change.LevelUp || change.rewards.Count > 0) news.Enqueue((c.Regular, change));
            };
            BuildToast();
        }

        readonly List<(Customer c, int i)> pendingHearts = new List<(Customer, int)>();

        void BuildToast()
        {
            toast = Rect("Toast", root, new Vector2(760, 128), new Vector2(.5f, 0), new Vector2(0, 44)); // 아래 가운데: 주문 풍선이 오지 않는 자리
            Img(toast, Cream); var sh = toast.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(.3f, .18f, .1f, .3f); sh.effectDistance = new Vector2(0, -6);
            toastFace = Icon("Face", toast, null, Color.white, new Vector2(108, 108), new Vector2(0, .5f), new Vector2(18, 0));
            Icon("Heart", toast, heart, Coral, new Vector2(40, 40), new Vector2(0, 0), new Vector2(98, 10));
            toastTitle = Label("Title", toast, "", 34, Brown, new Vector2(590, 50), TextAnchor.MiddleLeft); toastTitle.rectTransform.anchoredPosition = new Vector2(64, 26);
            toastBody = Label("Body", toast, "", 26, Soft, new Vector2(590, 50), TextAnchor.MiddleLeft); toastBody.rectTransform.anchoredPosition = new Vector2(64, -24);
            toast.gameObject.SetActive(false);
        }

        void UpdateToast(bool blocked)
        {
            if (toast.gameObject.activeSelf && Time.unscaledTime >= toastUntil) toast.gameObject.SetActive(false);
            if (blocked || game.Hud.LevelUp.Visible || toast.gameObject.activeSelf || news.Count == 0) return;
            var (who, change) = news.Dequeue();
            var info = manager.Regulars.Settings.Info(change.levelAfter);
            toastFace.sprite = who.profileImage;
            toastTitle.text = $"{who.characterName} · Lv.{change.levelAfter} {info.title}";
            string gift = change.rewards.Count > 0 ? $"선물: {change.rewards[change.rewards.Count - 1].rewardName}" + (change.Gold > 0 ? $" +{change.Gold} 코인" : "") + (change.Gems > 0 ? $" +{change.Gems} 보석" : "") : "조금 더 친해졌어요";
            toastBody.text = gift;
            toast.gameObject.SetActive(true); toastUntil = Time.unscaledTime + 4.5f;
        }

        void UpdateHearts(bool blocked)
        {
            if (!blocked)
            {
                foreach (var (c, i) in pendingHearts)
                    if (c) hearts.Add((Icon("Heart", root, heart, Coral, Vector2.one * 40), Time.unscaledTime + i * .13f, c.Head, ((i * 37) % 5 - 2) * 34));
                pendingHearts.Clear();
            }
            for (int k = hearts.Count - 1; k >= 0; k--)
            {
                var (img, start, world, x) = hearts[k];
                float t = (Time.unscaledTime - start) / 1.5f;
                if (t >= 1) { Destroy(img.gameObject); hearts.RemoveAt(k); continue; }
                img.enabled = t >= 0 && !blocked;
                t = Mathf.Max(0, t);
                Position(img.rectTransform, world, new Vector2(x + Mathf.Sin(t * 7 + x) * 12, -20 + t * 150));
                img.transform.localScale = Vector3.one * Mathf.Min(1, t * 6);
                var col = Coral; col.a = Mathf.Clamp01((1 - t) * 2.5f); img.color = col;
            }
        }

        bool Blocked => game.Hud.Busy;

        void LateUpdate()
        {
            if (manager == null) return;
            bool blocked = Blocked;
            // 손님이 오지 않는 이유 (튜토리얼 중에는 튜토리얼 카드가 같은 자리를 쓴다)
            var why = manager.ReadyHint;
            hint.gameObject.SetActive(!blocked && !toast.gameObject.activeSelf && !game.Hud.Tutorial.Running && why.Length > 0);
            hintText.text = why;

            foreach (var c in manager.Customers) if (c && !bubbles.ContainsKey(c)) bubbles[c] = Take();
            var gone = new List<Customer>();
            foreach (var kv in bubbles) if (!kv.Key || !Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var c in gone) { var b = bubbles[c]; b.rt.gameObject.SetActive(false); pool.Push(b); bubbles.Remove(c); }

            // 다른 창이 열려 있을 때 한 말은 창이 닫힌 뒤에 보여 준다
            if (!blocked && waitingLines.Count > 0)
            {
                foreach (var kv in waitingLines) if (kv.Key && bubbles.TryGetValue(kv.Key, out var b)) { (b.line, b.sprite) = kv.Value; b.shown = null; b.speakUntil = Time.time + speechSeconds; }
                waitingLines.Clear();
            }
            foreach (var kv in bubbles) Show(kv.Key, kv.Value, blocked);
            UpdateToast(blocked);
            UpdateHearts(blocked);
            Spread();
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var (t, until, world) = pops[i];
                float left = until - Time.unscaledTime;
                if (left <= 0 || !t) { if (t) Destroy(t.gameObject); pops.RemoveAt(i); continue; }
                Position((RectTransform)t.transform, world, new Vector2(0, 60 + (1.2f - left) * 70));
                var col = t.color; col.a = Mathf.Clamp01(left / .4f); t.color = col;
            }
        }

        bool Contains(Customer c) { foreach (var x in manager.Customers) if (x == c) return true; return false; }

        void Show(Customer c, Bubble b, bool blocked)
        {
            bool waiting = c.State == CustomerState.Waiting, preparing = c.State == CustomerState.Preparing;
            bool paying = c.State == CustomerState.Paying;
            bool on = !blocked && (waiting || preparing || paying);
            bool talking = !blocked && b.line != null && Time.time < b.speakUntil;
            b.star.gameObject.SetActive(!blocked && c.IsRegular);
            b.speechBox.gameObject.SetActive(talking);
            b.button.gameObject.SetActive(on);
            b.rt.gameObject.SetActive(on || talking || b.star.gameObject.activeSelf);
            if (!b.rt.gameObject.activeSelf) return;
            // 아래부터: 버튼(별은 왼쪽 위 모서리) 또는 별, 그 위에 대사
            b.star.anchoredPosition = on ? new Vector2(-152, 44) : Vector2.zero;
            if (talking)
            {
                if (b.shown != b.line)
                {
                    b.speech.text = b.shown = b.line;
                    float pic = b.sprite ? PictureSize + 8 : 0; // 음료 그림은 글 왼쪽에
                    b.picture.gameObject.SetActive(b.sprite); b.picture.sprite = b.sprite;
                    float width = Mathf.Min(SpeechWidth, Mathf.Ceil(b.speech.preferredWidth) + 72 + pic);
                    b.speechBox.sizeDelta = new Vector2(width, 0);
                    b.speech.rectTransform.sizeDelta = new Vector2(width - 44 - pic, 0);
                    b.speech.rectTransform.anchoredPosition = new Vector2(pic / 2, 0);
                    b.speechBox.sizeDelta = new Vector2(width, Mathf.Max(b.speech.preferredHeight + 30, b.sprite ? PictureSize + 16 : 0));
                }
                b.speechBox.anchoredPosition = new Vector2(0, on ? 98 : 58);
            }
            Position(b.rt, c.Head, new Vector2(0, 14));
            if (!on) return;
            var drink = CafeMenu.FindDrink(c.DrinkId);
            b.button.interactable = (waiting || paying) && !c.Called;
            // 같은 막대를 준비 중에는 진행, 기다리다 지칠 때는 남은 인내심으로 쓴다 (둘은 함께 나오지 않는다)
            bool making = preparing && c.Progress > 0 && c.Progress < 1, tired = waiting && !c.Called && c.PatienceLeft < .5f;
            b.fill.gameObject.SetActive(making || tired);
            b.fill.fillAmount = preparing ? c.Progress : c.PatienceLeft * 2;
            b.fill.color = preparing ? Mint : Color.white;
            b.dot.sprite = drink != null ? game.Catalog.DrinkIcon(drink.id) : null;
            b.dot.gameObject.SetActive(preparing || (waiting && !c.IsRegular && !(c.IsCandidate && !c.QuizDone)));
            if (preparing) { b.bg.color = Paper; b.text.text = (drink?.name ?? "음료") + (c.Progress <= 0 ? " 만들러 가요" : c.Progress < 1 ? " 만드는 중" : " 가져가요"); b.text.color = Brown; }
            else if (c.Called) { var helper = manager.StaffFor(c); b.bg.color = Paper; b.text.text = !manager.Attending(c) ? "차례를 기다려요" : helper != null ? helper + " 씨가 가는 중" : paying ? "계산하러 가는 중" : "점장이 가는 중"; b.text.color = Brown; }
            else if (paying) { b.bg.color = Mint; b.text.text = "계산하기 · " + c.Owed; b.text.color = Color.white; }
            else if (c.IsRegular) { b.bg.color = Coral; b.text.text = "이야기 듣기"; b.text.color = Color.white; }
            else if (c.IsCandidate && !c.QuizDone) { b.bg.color = Lavender; b.text.text = $"책 이야기 듣기 · {manager.Quiz.Find(c.Candidate.id)?.hits ?? 0}/{Quiz.QuizData.CourtNeed}"; b.text.color = Color.white; }
            else { b.bg.color = Butter; b.text.text = (drink?.name ?? "음료") + " · 주문 받기"; b.text.color = Color.white; }
        }

        /// <summary>말풍선이 다른 말풍선이나 다른 손님의 몸을 가리면 더 위로 올린다</summary>
        void Spread()
        {
            var placed = new List<UnityEngine.Rect>();
            // 서 있는 손님의 몸: 말풍선이 없어도 가리지 않게
            foreach (var c in bubbles.Keys)
            {
                Vector2 top = Local(c.Head), feet = Local(c.transform.position);
                float h = top.y - feet.y, w = h * .5f;
                if (h > 0) placed.Add(new UnityEngine.Rect(top.x - w / 2, feet.y, w, h));
            }
            var shown = new List<Bubble>();
            foreach (var b in bubbles.Values) if (b.rt.gameObject.activeSelf) shown.Add(b);
            shown.Sort((a, b) => a.rt.anchoredPosition.y.CompareTo(b.rt.anchoredPosition.y));
            foreach (var b in shown)
            {
                bool button = b.button.gameObject.activeSelf, talk = b.speechBox.gameObject.activeSelf, st = b.star.gameObject.activeSelf;
                var size = new Vector2(Mathf.Max(button ? 330 : 50, talk ? b.speechBox.sizeDelta.x : 0), talk ? b.speechBox.anchoredPosition.y + b.speechBox.sizeDelta.y : button ? (st ? 96 : 74) : 50);
                var p = b.rt.anchoredPosition;
                var start = p;
                UnityEngine.Rect Box() => new UnityEngine.Rect(p.x - size.x / 2, p.y, size.x, size.y);
                // 위로 비켜 쌓고, 화면 위로 넘치면 옆으로 비켜 본다. 어디에도 안 들어가면 화면 안으로만 당긴다.
                float top = root.rect.yMax - 12;
                bool fits = false;
                foreach (var dx in new[] { 0f, -190f, 190f, -370f, 370f, -550f, 550f })
                {
                    p = start + new Vector2(dx, 0);
                    for (int i = 0; i < placed.Count; i++) if (placed[i].Overlaps(Box())) { p.y = placed[i].yMax + 8; i = -1; }
                    if (fits = p.y + size.y <= top && Mathf.Abs(p.x) + size.x / 2 <= root.rect.width / 2) break;
                }
                if (!fits) p = new Vector2(start.x, Mathf.Min(start.y, top - size.y));
                placed.Add(Box());
                b.rt.anchoredPosition = p;
            }
        }

        void Position(RectTransform rt, Vector3 world, Vector2 offset)
        {
            rt.anchoredPosition = Local(world) + offset;
            rt.gameObject.SetActive(rt.gameObject.activeSelf && cam.WorldToScreenPoint(world).z > 0);
        }

        Vector2 Local(Vector3 world)
        {
            var canvas = GetComponentInParent<Canvas>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, cam.WorldToScreenPoint(world), canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null, out var local);
            return local;
        }

        Bubble Take()
        {
            if (pool.Count > 0) { var p = pool.Pop(); p.line = null; p.speakUntil = 0; p.rt.gameObject.SetActive(true); return p; }
            var b = new Bubble();
            b.rt = Rect("Bubble", root, new Vector2(10, 10));
            b.rt.anchorMin = b.rt.anchorMax = new Vector2(.5f, .5f);
            var brt = Rect("Button", b.rt, new Vector2(330, 74), new Vector2(.5f, 0));
            b.bg = Img(brt, Butter, true);
            var sh = brt.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(.3f, .18f, .1f, .3f); sh.effectDistance = new Vector2(0, -4);
            var fillRt = Rect("Fill", brt, new Vector2(300, 8), new Vector2(.5f, 0), new Vector2(0, 10));
            b.fill = Img(fillRt, Mint); b.fill.sprite = null; b.fill.type = Image.Type.Filled; b.fill.fillMethod = Image.FillMethod.Horizontal;
            b.dot = Icon("Drink", brt, null, Color.white, new Vector2(62, 62), new Vector2(0, .5f), new Vector2(8, 2));
            b.text = Label("Text", brt, "", 28, Color.white, new Vector2(250, 60)); b.text.rectTransform.anchoredPosition = new Vector2(28, 0);
            b.button = brt.gameObject.AddComponent<Button>(); b.button.targetGraphic = b.bg; var tint = b.button.colors; tint.disabledColor = Color.white; tint.fadeDuration = .06f; b.button.colors = tint; b.button.navigation = new Navigation { mode = Navigation.Mode.None };
            b.star = Rect("Star", b.rt, new Vector2(50, 50), new Vector2(.5f, 0));
            var ring = Img(b.star, Cream); ring.pixelsPerUnitMultiplier = 1.7f;
            Icon("Icon", b.star, star, Butter, new Vector2(38, 38));
            b.speechBox = Rect("Speech", b.rt, new Vector2(SpeechWidth, 80), new Vector2(.5f, 0));
            Img(b.speechBox, Cream).pixelsPerUnitMultiplier = 2f;
            var ssh = b.speechBox.gameObject.AddComponent<Shadow>(); ssh.effectColor = new Color(.3f, .18f, .1f, .3f); ssh.effectDistance = new Vector2(0, -4);
            b.speech = Label("Text", b.speechBox, "", 26, Brown, new Vector2(SpeechWidth - 44, 60)); b.speech.horizontalOverflow = HorizontalWrapMode.Wrap;
            b.picture = Icon("Picture", b.speechBox, null, Color.white, new Vector2(PictureSize, PictureSize), new Vector2(0, .5f), new Vector2(14, 0));
            var bubble = b;
            b.button.onClick.AddListener(() => { foreach (var kv in bubbles) if (kv.Value == bubble) { manager.Tap(kv.Key); break; } });
            return b;
        }

        void Pop(Customer c, int coins)
        {
            if (coins <= 0 || !c) return;
            var t = Label("Coins", root, "+" + coins, 40, Butter, new Vector2(200, 60));
            Shadowed(t);
            pops.Add((t, Time.unscaledTime + 1.2f, c.Head));
        }
    }
}
