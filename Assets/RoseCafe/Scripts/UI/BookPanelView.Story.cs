using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>
    /// 책 속 화면: 그림 무대(배경 + 인물) 위에서 이야기가 진행된다. 북카페 타이쿤의 책 화면을 따른다.
    /// - 무대는 800:420 비율이고 대사 상자 바로 위에 붙는다. 화면이 넓으면 하늘(위쪽)이 잘린다.
    /// - 과정 선택은 무대의 인물이나 장소를 눌러 고르고, 감정은 속마음 말풍선으로 고른다. 대상이 없는 선택과 찢어진 선택은 대사 상자 오른쪽 버튼이다.
    /// - 원작 이탈을 고르면 무대가 바랜 색으로 흔들린다.
    /// </summary>
    public partial class BookPanelView
    {
        const float DialogHeight = 250;
        static readonly Color Glow = new Color(1f, .86f, .35f, .85f), Sepia = new Color(1f, .88f, .70f), ThoughtColor = Color.white;

        StoryArt art;
        RectTransform stage, stageLayer, thoughtRow, listColumn;
        Image stageBg, storyBg, box;
        RawImage fx;
        Text track, money, party, pages, sceneTitle, who, line, prompt, hiddenChip;
        Button nextButton, leaveButton;
        readonly Dictionary<int, Button> choiceControls = new Dictionary<int, Button>();
        readonly List<Graphic> stageTints = new List<Graphic>();
        RectTransform speaking;
        float speakStart = -10, tearStart = -10;
        string fxKind = "";
        static Texture2D rainTex, windTex, glowTex;

        public Button NextButton => nextButton;
        public Button LeaveButton => leaveButton;
        public string LineText => line.text;
        public string WhoText => who.text;
        /// <summary>i번째 선택지를 고르는 버튼 (인물, 장소, 말풍선, 목록 중 하나). 지금 고를 수 없으면 null</summary>
        public Button Choice(int i) => choiceControls.TryGetValue(i, out var b) ? b : null;
        public IEnumerable<Button> VisibleChoices => choiceControls.OrderBy(kv => kv.Key).Select(kv => kv.Value);
        /// <summary>무대에 그려진 인물 수 (테스트용)</summary>
        public int FiguresOnStage => stageLayer ? stageLayer.GetComponentsInChildren<Image>().Count(i => i.name.StartsWith("Figure")) : 0;
        public Sprite StageBackground => stageBg ? stageBg.sprite : null;

        void BuildStory()
        {
            art = game.Catalog.storyArt;
            storyPanel = Stretch("Story", root);
            storyBg = Plain(storyPanel, null, Color.gray, true);

            // 무대: 대사 상자 위에 붙고, 너비에 맞춰 800:420
            stage = new GameObject("Stage", typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>();
            stage.SetParent(storyPanel, false);
            stage.anchorMin = new Vector2(0, 0); stage.anchorMax = new Vector2(1, 0); stage.pivot = new Vector2(.5f, 0);
            stage.anchoredPosition = new Vector2(0, DialogHeight);
            var fit = stage.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight; fit.aspectRatio = StoryArt.StageAspect;
            stageBg = Plain(Stretch("Background", stage), null, Color.white, true);
            var bgTap = stageBg.gameObject.AddComponent<Button>(); bgTap.transition = Selectable.Transition.None; bgTap.navigation = new Navigation { mode = Navigation.Mode.None };
            bgTap.onClick.AddListener(() => { if (nextButton.gameObject.activeSelf) Step(() => shelf.Next()); });
            fx = new GameObject("Weather", typeof(RectTransform), typeof(RawImage)) { layer = 5 }.GetComponent<RawImage>();
            fx.rectTransform.SetParent(stage, false); fx.raycastTarget = false;
            stageLayer = Stretch("Cast", stage);

            // 위: 시간·장소, 번 돈·동료, 페이지
            var top = Rect("Top", storyPanel, new Vector2(1820, 70), new Vector2(.5f, 1), new Vector2(0, -20)); Img(top, new Color(1, .99f, .96f, .92f));
            track = Label("Track", top, "", 30, Brown, new Vector2(560, 60), TextAnchor.MiddleLeft); Anchor(track.rectTransform, new Vector2(0, .5f), new Vector2(30, 0));
            money = Label("Money", top, "", 30, Brown, new Vector2(420, 60), TextAnchor.MiddleLeft); Anchor(money.rectTransform, new Vector2(0, .5f), new Vector2(620, 0));
            party = Label("Party", top, "", 28, Brown, new Vector2(760, 60), TextAnchor.MiddleLeft); Anchor(party.rectTransform, new Vector2(0, .5f), new Vector2(620, 0));
            pages = Label("Pages", top, "", 30, TornRed, new Vector2(360, 60), TextAnchor.MiddleRight); Anchor(pages.rectTransform, new Vector2(1, .5f), new Vector2(-30, 0));
            leaveButton = Pill("Leave", storyPanel, "책 덮기", Grey, new Vector2(190, 70)); Place(leaveButton, new Vector2(0, 1), new Vector2(50, -106));
            leaveButton.onClick.AddListener(() => { shelf.Leave(); OpenShelf(); });

            // 속마음 말풍선 줄 (감정 선택)
            thoughtRow = Rect("Thoughts", storyPanel, new Vector2(1640, 120), new Vector2(.5f, 1), new Vector2(0, -196));
            var tr = thoughtRow.gameObject.AddComponent<HorizontalLayoutGroup>(); tr.spacing = 24; tr.childAlignment = TextAnchor.MiddleCenter;
            tr.childControlWidth = tr.childControlHeight = true; tr.childForceExpandWidth = true; tr.childForceExpandHeight = true;

            // 아래: 대사 상자
            var dialog = new GameObject("Dialog", typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>();
            dialog.SetParent(storyPanel, false);
            dialog.anchorMin = Vector2.zero; dialog.anchorMax = new Vector2(1, 0); dialog.pivot = new Vector2(.5f, 0);
            dialog.offsetMin = new Vector2(24, 14); dialog.offsetMax = new Vector2(-24, DialogHeight - 6);
            box = Img(dialog, Cream, true);
            var tap = box.gameObject.AddComponent<Button>(); tap.transition = Selectable.Transition.None; tap.navigation = new Navigation { mode = Navigation.Mode.None };
            tap.onClick.AddListener(() => { if (nextButton.gameObject.activeSelf) Step(() => shelf.Next()); });
            who = Label("Who", dialog, "", 32, Brown, new Vector2(900, 46), TextAnchor.MiddleLeft); Anchor(who.rectTransform, new Vector2(0, 1), new Vector2(36, -16));
            sceneTitle = Label("Scene", dialog, "", 26, Soft, new Vector2(700, 40), TextAnchor.MiddleRight); Anchor(sceneTitle.rectTransform, new Vector2(1, 1), new Vector2(-36, -18));
            hiddenChip = Label("Hidden", dialog, "숨은 장면", 24, Brown, new Vector2(150, 40)); Anchor(hiddenChip.rectTransform, new Vector2(1, 1), new Vector2(-36, -58));
            line = Label("Line", dialog, "", 40, Brown, new Vector2(1500, 120), TextAnchor.UpperLeft); line.horizontalOverflow = HorizontalWrapMode.Wrap;
            Anchor(line.rectTransform, new Vector2(0, 1), new Vector2(36, -72));
            prompt = Label("Prompt", dialog, "", 30, Soft, new Vector2(1000, 44), TextAnchor.MiddleLeft); Anchor(prompt.rectTransform, new Vector2(0, 0), new Vector2(36, 22));
            nextButton = Pill("Next", dialog, "다음 ▸", Mint, new Vector2(210, 80)); Place(nextButton, new Vector2(1, 0), new Vector2(-26, 22));
            nextButton.onClick.AddListener(() => Step(() => shelf.Next()));
            listColumn = Rect("Choices", dialog, new Vector2(640, 220), new Vector2(1, .5f), new Vector2(-22, -8));
            var lc = listColumn.gameObject.AddComponent<VerticalLayoutGroup>(); lc.spacing = 10; lc.childAlignment = TextAnchor.MiddleCenter;
            lc.childControlWidth = lc.childControlHeight = false; lc.childForceExpandWidth = lc.childForceExpandHeight = false;
        }

        void RefreshStory()
        {
            var b = shelf.RunBook; var run = shelf.Run;
            var now = StoryEngine.Now(b, run); var sc = now.scene;
            storyBg.color = Color.Lerp(b.Tint, Color.black, .35f);

            // 위쪽 표시
            int at = Mathf.Clamp(sc.step, 0, Mathf.Max(0, b.steps.Count - 1));
            track.text = b.steps.Count > 0 ? $"{(b.hud == "day" ? "지금" : "여기")}: {b.steps[at]} ({at + 1}/{b.steps.Count})" : "";
            money.text = b.hud == "day" && b.scenes.Exists(s => s.money > 0) ? $"번 돈 {Won(run.money)}" : "";
            party.text = b.hud == "map" && sc.party.Count > 0 ? "함께 걷는 친구: " + string.Join(", ", sc.party.Select(Name)) : "";
            pages.text = "남은 페이지 " + new string('■', Mathf.Max(0, run.pages)) + new string('□', Mathf.Max(0, b.pages - run.pages));

            // 무대
            stageTints.Clear();
            stageBg.sprite = art ? art.Background(sc.bg) : null;
            stageBg.color = stageBg.sprite ? Color.white : Color.Lerp(b.Tint, Color.white, .3f);
            stageTints.Add(stageBg);
            SetWeather(sc.fx);
            Clear(stageLayer); Clear(thoughtRow); Clear(listColumn);
            choiceControls.Clear();
            speaking = null;

            var choices = now.choosing ? sc.choices.Select((c, i) => (c, i, torn: StoryEngine.IsTorn(run, i))).ToList() : new List<(StoryChoice c, int i, bool torn)>();
            bool HasTarget(StoryChoice c) => !string.IsNullOrEmpty(c.target) && (sc.stage.Any(x => x.id == c.target) || sc.spots.Any(x => x.id == c.target));
            foreach (var s in sc.spots)
            {
                var pick = choices.FirstOrDefault(x => x.c.target == s.id && !x.torn);
                if (pick.c != null) SpotButton(s, pick.c, pick.i);
            }
            foreach (var m in sc.stage)
            {
                var pick = choices.FirstOrDefault(x => x.c.target == m.id && !x.torn);
                bool talking = !now.hasAside && now.who == m.id;
                Figure(m, talking, pick.c, pick.i);
            }
            foreach (var x in choices.Where(x => x.c.Kind == ChoiceKind.Emotion && !x.torn)) Thought(x.c, x.i);
            var listed = choices.Where(x => x.torn || (x.c.Kind != ChoiceKind.Emotion && !HasTarget(x.c))).ToList();
            foreach (var x in listed) ListButton(x.c, x.i, x.torn, listed.Count);
            thoughtRow.gameObject.SetActive(choices.Any(x => x.c.Kind == ChoiceKind.Emotion && !x.torn));

            // 대사 상자
            if (now.hasAside)
            {
                who.text = run.asideKind == "break" ? "원작에 없는 장면 · 페이지가 찢어졌어요" : !string.IsNullOrEmpty(run.asideEmotion) ? $"감정 조각 · {run.asideEmotion}" : run.asideKind == "try" ? "다시 생각해 보자" : "";
                who.color = run.asideKind == "break" ? TornRed : Brown;
                line.text = Say(run.asideText);
                if (run.asideKind == "break") tearStart = Time.unscaledTime;
            }
            else
            {
                who.text = string.IsNullOrEmpty(now.who) ? "" : Name(now.who);
                who.color = Brown;
                line.text = Say(now.text);
                if (speaking) speakStart = Time.unscaledTime;
            }
            sceneTitle.text = sc.title;
            hiddenChip.gameObject.SetActive(sc.hidden);
            box.color = now.hasAside && run.asideKind == "break" ? new Color(1f, .9f, .88f) : Cream;
            bool torn = now.hasAside && run.asideKind == "break";
            foreach (var g in stageTints) g.color = torn ? g.color * Sepia : g.color;
            prompt.text = now.choosing ? sc.prompt + (choices.Any(x => HasTarget(x.c) && !x.torn) ? "  · 그림에서 눌러 골라요" : "") : "";
            nextButton.gameObject.SetActive(!now.choosing);
            line.rectTransform.sizeDelta = new Vector2(listed.Count > 0 ? 1080 : 1500, 120);
        }

        void Figure(StageCast m, bool talking, StoryChoice pick, int index)
        {
            var face = !string.IsNullOrEmpty(m.face) ? m.face : talking ? "talk" : "";
            var sprite = m.id == "me" && game.Studio ? game.Studio.Snapshot(face) : art ? art.Figure(m.id, face) : null;
            var slot = new GameObject("Figure " + m.id, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>();
            slot.SetParent(stageLayer, false);
            slot.anchorMin = new Vector2((m.x - m.size / 2) / 100f, m.bottom / 100f); slot.anchorMax = new Vector2((m.x + m.size / 2) / 100f, m.bottom / 100f);
            slot.pivot = new Vector2(.5f, 0); slot.sizeDelta = Vector2.zero;
            var fit = slot.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fit.aspectRatio = sprite ? sprite.rect.width / sprite.rect.height : .8f;
            if (pick != null) // 고를 수 있는 인물: 노란 빛
            {
                var halo = Plain(Stretch("Glow", slot), sprite, Glow);
                halo.rectTransform.offsetMin = new Vector2(-10, -6); halo.rectTransform.offsetMax = new Vector2(10, 12);
            }
            var img = Plain(Stretch("Figure", slot), sprite, sprite ? Color.white : new Color(1, 1, 1, .5f), pick != null);
            img.name = "Figure";
            if (!sprite) Label("Name", slot, Name(m.id), 28, Brown, new Vector2(200, 40));
            stageTints.Add(img);
            if (talking) speaking = slot;
            if (pick == null) return;
            var btn = img.gameObject.AddComponent<Button>(); btn.targetGraphic = img; btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(() => Step(() => shelf.Choose(index)));
            Tag(slot, pick, new Vector2(.5f, 1), new Vector2(0, 8));
            choiceControls[index] = btn;
        }

        void SpotButton(StageSpot s, StoryChoice pick, int index)
        {
            var rt = new GameObject("Spot " + s.id, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>();
            rt.SetParent(stageLayer, false);
            rt.anchorMin = new Vector2(s.x / 100f, 1 - (s.y + s.h) / 100f); rt.anchorMax = new Vector2((s.x + s.w) / 100f, 1 - s.y / 100f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var bg = Img(rt, new Color(1f, .96f, .79f, .35f), true);
            var edge = rt.gameObject.AddComponent<Outline>(); edge.effectColor = new Color(1f, .96f, .79f, .95f); edge.effectDistance = new Vector2(4, -4);
            var btn = rt.gameObject.AddComponent<Button>(); btn.targetGraphic = bg; btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(() => Step(() => shelf.Choose(index)));
            Tag(rt, pick, new Vector2(.5f, 1), new Vector2(0, -12), true);
            choiceControls[index] = btn;
        }

        void Tag(RectTransform parent, StoryChoice c, Vector2 anchor, Vector2 pos, bool inside = false)
        {
            var text = string.IsNullOrEmpty(c.tag) ? c.label : c.tag;
            var rt = Rect("Tag", parent, new Vector2(Mathf.Clamp(text.Length * 30 + 44, 160, 520), 58), anchor, pos);
            rt.pivot = new Vector2(.5f, inside ? 1 : 0);
            Img(rt, new Color(1f, .98f, .95f, .97f)).raycastTarget = false;
            var t = Label("Text", rt, text, 28, Brown, rt.sizeDelta - new Vector2(16, 0));
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        void Thought(StoryChoice c, int index)
        {
            var b = Pill("Thought " + index, thoughtRow, $"“{c.label}”", ThoughtColor, new Vector2(520, 110));
            var t = b.GetComponentInChildren<Text>(); t.color = Brown; t.fontSize = 32;
            b.onClick.AddListener(() => Step(() => shelf.Choose(index)));
            choiceControls[index] = b;
        }

        void ListButton(StoryChoice c, int index, bool torn, int count)
        {
            var h = count >= 3 ? 64 : 80;
            var b = Pill("Choice " + index, listColumn, c.label + (torn ? "  (찢어진 페이지)" : ""), torn ? new Color(.9f, .86f, .82f) : Paper, new Vector2(640, h));
            var t = b.GetComponentInChildren<Text>(); t.color = torn ? Soft : Brown; t.fontSize = count >= 3 ? 30 : 32;
            b.interactable = !torn;
            b.onClick.AddListener(() => Step(() => shelf.Choose(index)));
            choiceControls[index] = b;
        }

        void Update()
        {
            if (!StoryOpen) return;
            float now = Time.unscaledTime;
            // 말하는 인물은 살짝 뛰어오른다
            if (speaking) { float k = (now - speakStart) / .45f; speaking.anchoredPosition = new Vector2(0, k < 1 ? Mathf.Sin(k * Mathf.PI) * 14 : 0); }
            // 원작 이탈: 무대가 흔들린다
            float tk = (now - tearStart) / .45f;
            stage.anchoredPosition = new Vector2(tk < 1 ? Mathf.Sin(tk * 30) * 14 * (1 - tk) : 0, DialogHeight);
            // 날씨
            if (fx.enabled)
            {
                var r = fx.uvRect;
                if (fxKind == "glow") fx.color = new Color(1, 1, 1, .55f + .35f * Mathf.Sin(now * 1.1f));
                else if (fxKind == "wind") fx.uvRect = new Rect(-now * 3.2f % 1, r.y, r.width, r.height);
                else fx.uvRect = new Rect(now * .15f % 1, now * 1.6f % 1, r.width, r.height);
            }
        }

        void SetWeather(string kind)
        {
            fxKind = kind ?? "";
            fx.enabled = fxKind != "";
            if (!fx.enabled) return;
            var rt = fx.rectTransform;
            if (fxKind == "rain-door") { rt.anchorMin = new Vector2(.80f, 1 - .115f - .62f); rt.anchorMax = new Vector2(.936f, 1 - .115f); }
            else { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; }
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            fx.color = Color.white;
            if (fxKind == "glow") { fx.texture = glowTex ? glowTex : glowTex = MakeGlow(); fx.uvRect = new Rect(0, 0, 1, 1); }
            else if (fxKind == "wind") { fx.texture = windTex ? windTex : windTex = MakeStreaks(false); fx.uvRect = new Rect(0, 0, 6, 18); }
            else { fx.texture = rainTex ? rainTex : rainTex = MakeStreaks(true); fx.uvRect = new Rect(0, 0, fxKind == "rain-door" ? 1 : 7, fxKind == "rain-door" ? 3 : 4); }
        }

        /// <summary>비(세로로 기운 줄기)나 바람(가로 줄기) 무늬. 반복해서 깔고 흘려 보낸다.</summary>
        static Texture2D MakeStreaks(bool rain)
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, name = rain ? "Rain" : "Wind" };
            var px = new Color32[n * n];
            var rnd = new System.Random(rain ? 7 : 11);
            var c = rain ? new Color32(226, 236, 244, 150) : new Color32(90, 84, 78, 110);
            for (int k = 0; k < (rain ? 7 : 4); k++)
            {
                int x0 = rnd.Next(n), y0 = rnd.Next(n), len = rain ? 26 + rnd.Next(20) : 50 + rnd.Next(40);
                for (int j = 0; j < len; j++)
                {
                    int x = rain ? (x0 + j / 6) % n : (x0 + j) % n, y = rain ? (y0 + j) % n : (y0 + j / 12) % n;
                    px[y * n + x] = c;
                }
            }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        static Texture2D MakeGlow()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Glow" };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x - n * .5f) / (n * .62f), dy = (y - n * .82f) / (n * .55f);
                px[y * n + x] = new Color(1f, .89f, .59f, Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy)) * .45f);
            }
            t.SetPixels(px); t.Apply();
            return t;
        }

        /// <summary>지난 장면의 그림을 치운다. 레이아웃이 바로 잊도록 먼저 끈다.</summary>
        static void Clear(Transform t)
        {
            foreach (Transform c in t) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
        }

        Image Plain(RectTransform rt, Sprite sprite, Color c, bool hit = false)
        {
            var i = rt.gameObject.AddComponent<Image>(); i.sprite = sprite; i.color = c; i.raycastTarget = hit; i.preserveAspect = false;
            return i;
        }

        string Name(string id) => id == "me" ? game.Nickname : shelf.RunBook.CastNameOf(id);
        string Say(string text) => (text ?? "").Replace("{name}", game.Nickname);
        /// <summary>290 → "2원 90전" (운수 좋은 날의 돈 단위는 전)</summary>
        static string Won(int jeon) => jeon <= 0 ? "없음" : jeon >= 100 ? $"{jeon / 100}원" + (jeon % 100 > 0 ? $" {jeon % 100}전" : "") : $"{jeon}전";
    }
}
