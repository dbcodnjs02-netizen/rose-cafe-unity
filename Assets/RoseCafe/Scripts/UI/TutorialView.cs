using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>
    /// 첫 튜토리얼. 위쪽 안내 카드와 눌러야 할 곳의 빛나는 테두리로 이끈다.
    /// 단계는 실제로 해 보면 넘어간다 (화면 끌기, 확대, 가구 놓기, 서가, 책 속 선택). 언제든 건너뛸 수 있다.
    /// 진행 단계는 세이브에 남아 앱을 다시 켜도 이어진다.
    /// </summary>
    public class TutorialView : RuntimePanel
    {
        class Step
        {
            public string text;
            public Func<RectTransform> target;
            public Func<bool> done;
            public bool next;     // [다음]을 눌러 넘어가는 단계
            public float cardY = -124;
        }

        GameRoot game;
        readonly List<Step> steps = new List<Step>();
        RectTransform card, ring;
        Text body, count;
        Button nextButton, skipButton;
        int index = -1;
        Vector3 startFocus; float startSize; int startPlaced;
        Action<int, bool> onProgress;

        public bool Running => index >= 0 && index < steps.Count;
        public int Index => index;
        public int Count => steps.Count;
        public string Text => body.text;
        public Button NextButton => nextButton;
        public Button SkipButton => skipButton;
        public bool RingVisible => ring.gameObject.activeSelf;

        public void Initialize(GameRoot root, Action<int, bool> progress)
        {
            game = root;
            onProgress = progress;
            Build();
            Define();
            gameObject.SetActive(false);
        }

        void Define()
        {
            var hud = game.Hud; var books = hud.Books; var cam = game.CameraRig; var deco = game.Decorate;
            RectTransform R(Component c) => c ? (RectTransform)c.transform : null;
            steps.Add(new Step { text = "{name} 점장님, 로즈 카페에 오신 걸 환영해요! 강가의 이 작은 카페가 이제 점장님 가게예요.", next = true });
            steps.Add(new Step { text = "화면을 끌어서 거리를 둘러보세요.", done = () => (cam.Focus - startFocus).magnitude > 1.2f });
            steps.Add(new Step { text = "두 손가락을 벌리거나 오므려서 (마우스는 휠) 확대해 보세요.", done = () => Mathf.Abs(cam.Size - startSize) > .8f });
            steps.Add(new Step { text = "가게를 꾸며 볼까요? [꾸미기]를 눌러 주세요.", target = () => R(hud.DecorateButton), done = () => deco.IsEditing });
            steps.Add(new Step { text = "아래에서 의자를 골라 주세요.", target = () => R(hud.Cards.FirstOrDefault(c => c.Definition.id == "chair")), done = () => deco.IsHolding || game.Room.Placed.Count > startPlaced });
            steps.Add(new Step { text = "끌어서 자리를 정하고 [놓기]를 눌러요. 초록 칸이면 놓을 수 있어요.", target = () => R(hud.ConfirmButton), done = () => game.Room.Placed.Count > startPlaced });
            steps.Add(new Step { text = "잘했어요! [완료]를 누르면 꾸미기가 끝나요.", target = () => R(hud.DoneButton), done = () => !deco.IsEditing });
            steps.Add(new Step { text = "이 카페의 진짜 보물은 책이에요. [서가]를 열어 보세요.", target = () => R(hud.BooksButton), done = () => books.ShelfOpen || books.StoryOpen });
            steps.Add(new Step { text = "책을 골라 [들어가기]를 누르면 이야기 속으로 들어가요.", target = () => R(books.FirstEnterButton), done = () => books.StoryOpen, cardY = -180 });
            steps.Add(new Step { text = "책 속에서는 점장님이 주인공이에요. 화면을 눌러 넘기고, 고를 때는 그림 속 인물이나 장소를 눌러요. 원작에 없는 행동을 하면 페이지가 찢어져요!", next = true, cardY = -300 });
            steps.Add(new Step { text = "끝까지 겪은 책은 서가에 꽂혀요. 카운터, 커피머신, 의자를 놓으면 손님이 와요. 말풍선을 누르면 점장님이 직접 가서 주문을 받고 계산해요. 레벨이 오르면 새 음료, 가구, 단골이 열려요!", next = true, cardY = -300 });
        }

        /// <summary>from 단계부터 시작한다 (이어 하기)</summary>
        public void Begin(int from = 0)
        {
            gameObject.SetActive(true);
            Go(Mathf.Clamp(from, 0, steps.Count - 1));
        }

        void Go(int i)
        {
            index = i;
            if (index >= steps.Count) { End(true); return; }
            var s = steps[index];
            startFocus = game.CameraRig.Focus; startSize = game.CameraRig.Size; startPlaced = game.Room.Placed.Count;
            body.text = s.text.Replace("{name}", game.Nickname);
            count.text = $"{index + 1}/{steps.Count}";
            nextButton.gameObject.SetActive(s.next);
            card.anchoredPosition = new Vector2(0, s.cardY);
            onProgress?.Invoke(index, false);
        }

        public void Advance() { if (Running) Go(index + 1); }

        void End(bool finished)
        {
            index = steps.Count;
            gameObject.SetActive(false);
            onProgress?.Invoke(steps.Count, true);
        }

        public void Skip() => End(false);

        void Update()
        {
            if (!Running) return;
            var s = steps[index];
            if (s.done != null && s.done()) { Advance(); return; }
            var t = s.target?.Invoke();
            bool show = t && t.gameObject.activeInHierarchy;
            ring.gameObject.SetActive(show);
            if (!show) return;
            var corners = new Vector3[4]; t.GetWorldCorners(corners);
            var center = (corners[0] + corners[2]) * .5f;
            ring.position = center;
            var scale = ((RectTransform)transform).lossyScale.x;
            var size = new Vector2(corners[2].x - corners[0].x, corners[2].y - corners[0].y) / Mathf.Max(.0001f, scale);
            if (size.x < size.y) size.x = size.y; // 둥근 아이콘 버튼은 영역이 원보다 좁다: 정사각형으로 감싼다
            float pulse = 1 + .06f * Mathf.Sin(Time.unscaledTime * 6);
            ring.sizeDelta = (size + new Vector2(36, 36)) * pulse;
        }

        static Sprite ringSprite;
        /// <summary>둥근 모서리 사각 고리 (두께 8px, 반지름 30px)를 만든다. 가운데는 투명하다.</summary>
        static Sprite RingSprite()
        {
            if (ringSprite) return ringSprite;
            const int n = 96, r = 30; const float half = 4f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "TutorialRing" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // 둥근 사각형까지의 거리 (안쪽 음수) → 테두리 선 중심(-half)에서 얼마나 떨어졌나
                    float qx = Mathf.Abs(x + .5f - n / 2f) - (n / 2f - r), qy = Mathf.Abs(y + .5f - n / 2f) - (n / 2f - r);
                    float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
                    float a = Mathf.Clamp01(half + .5f - Mathf.Abs(d + half + .5f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r + 4, r + 4, r + 4, r + 4));
            return ringSprite;
        }

        void Build()
        {
            ring = Rect("Ring", root, new Vector2(200, 200));
            // 속이 빈 고리(9칸 나눔): 버튼은 그대로 보이고 둘레만 빛난다
            var ri = ring.gameObject.AddComponent<Image>(); ri.sprite = RingSprite(); ri.type = Image.Type.Sliced; ri.fillCenter = false;
            ri.color = new Color(1f, .74f, .16f, 1f); ri.raycastTarget = false;
            var glow = ring.gameObject.AddComponent<Outline>(); glow.effectColor = new Color(1f, .95f, .7f, .8f); glow.effectDistance = new Vector2(2, -2);

            card = Rect("Card", root, new Vector2(1180, 170), new Vector2(.5f, 1), new Vector2(0, -124));
            var bg = Img(card, new Color(1f, .99f, .95f, .97f), true);
            var sh = card.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(.35f, .2f, .12f, .3f); sh.effectDistance = new Vector2(0, -6);
            var badge = Rect("Badge", card, new Vector2(120, 120), new Vector2(0, .5f), new Vector2(24, 0)); Img(badge, Butter);
            Label("Icon", badge, "안내", 34, Color.white, new Vector2(110, 60));
            body = Label("Body", card, "", 32, Brown, new Vector2(820, 140), TextAnchor.MiddleLeft); body.horizontalOverflow = HorizontalWrapMode.Wrap;
            Anchor(body.rectTransform, new Vector2(0, .5f), new Vector2(166, 0));
            count = Label("Count", card, "", 24, Soft, new Vector2(120, 34), TextAnchor.MiddleRight); Anchor(count.rectTransform, new Vector2(1, 1), new Vector2(-24, -16));
            nextButton = Pill("Next", card, "다음", Coral, new Vector2(150, 70)); Place(nextButton, new Vector2(1, 0), new Vector2(-20, 18));
            nextButton.onClick.AddListener(Advance);
            skipButton = Pill("Skip", root, "튜토리얼 건너뛰기", Grey, new Vector2(300, 64)); Place(skipButton, new Vector2(1, 1), new Vector2(-30, -110));
            skipButton.onClick.AddListener(Skip);
        }
    }
}
