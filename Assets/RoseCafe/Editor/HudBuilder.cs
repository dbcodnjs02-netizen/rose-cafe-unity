using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace RoseCafe.Editor
{
    /// <summary>HUD 프리팹을 만든다. 기준 해상도 1920x1080, 세로에 맞춰 늘어난다.</summary>
    static class HudBuilder
    {
        static readonly Color Cream = new Color(1f, .97f, .91f, .96f), Brown = new Color(.40f, .27f, .21f), Soft = new Color(.62f, .50f, .43f),
            Coral = new Color(.96f, .58f, .50f), Mint = new Color(.45f, .77f, .67f), Butter = new Color(.97f, .76f, .38f), Grey = new Color(.72f, .64f, .58f);
        static Font font;
        static Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(ProjectBuilder.Root + "UI/Sprites/" + n + ".png");

        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }
        static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; return rt;
        }
        static Image Img(RectTransform rt, string sprite, Color color, bool hit = false)
        {
            var i = rt.gameObject.AddComponent<Image>(); i.sprite = S(sprite); i.color = color; i.raycastTarget = hit;
            if (sprite == "Round") { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.3f; }
            return i;
        }
        static Text Label(string name, Transform parent, Vector2 pos, Vector2 size, string text, int fontSize, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(name, parent, Vector2.one * .5f, Vector2.one * .5f, pos, size);
            var t = rt.gameObject.AddComponent<Text>(); t.font = font; t.text = text; t.fontSize = fontSize; t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
        static void Drop(Component c, float y = -5) { var s = c.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(.35f, .2f, .12f, .28f); s.effectDistance = new Vector2(0, y); }
        static Button Press(RectTransform rt, Image target)
        {
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = target;
            var c = b.colors; c.pressedColor = new Color(.86f, .86f, .86f); c.disabledColor = new Color(.8f, .8f, .8f, .45f); c.fadeDuration = .08f; b.colors = c;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            return b;
        }
        /// <summary>둥근 큰 버튼: 아이콘과 아래 이름표</summary>
        static Button Big(string name, Transform parent, Vector2 anchor, Vector2 pos, string icon, string title, Color color)
        {
            var rt = Rect(name, parent, anchor, anchor, pos, new Vector2(148, 148));
            var ring = Img(rt, "Circle", Cream, true); Drop(ring, -7);
            Img(Rect("Fill", rt, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(128, 128)), "Circle", color);
            Img(Rect("Icon", rt, Vector2.one * .5f, Vector2.one * .5f, new Vector2(0, 10), new Vector2(70, 70)), icon, Color.white);
            var tag = Rect("Tag", rt, new Vector2(.5f, 0), Vector2.one * .5f, new Vector2(0, 12), new Vector2(124, 44));
            Img(tag, "Round", Cream).pixelsPerUnitMultiplier = 2f; Label("Title", tag, new Vector2(0, 1), new Vector2(124, 44), title, 30, Brown);
            return Press(rt, ring);
        }
        static Button Pill(string name, Transform parent, Vector2 size, string icon, string title, Color color)
        {
            var rt = Rect(name, parent, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, size);
            var bg = Img(rt, "Round", color, true); Drop(bg);
            if (icon != null) Img(Rect("Icon", rt, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(26, 0), new Vector2(40, 40)), icon, Color.white);
            Label("Title", rt, new Vector2(icon != null ? 24 : 0, 1), size, title, 34, Color.white);
            rt.gameObject.AddComponent<LayoutElement>().preferredWidth = size.x;
            return Press(rt, bg);
        }
        static HorizontalLayoutGroup Row(RectTransform rt, float spacing, int pad = 0)
        {
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = spacing; h.padding = new RectOffset(pad, pad, pad, pad);
            h.childAlignment = TextAnchor.MiddleCenter; h.childControlWidth = h.childControlHeight = false; h.childForceExpandWidth = h.childForceExpandHeight = false;
            return h;
        }
        static Text Currency(Transform parent, float x, string icon, string name)
        {
            var rt = Rect(name, parent, Vector2.one, Vector2.one, new Vector2(x, -30), new Vector2(216, 68));
            Drop(Img(rt, "Round", Cream));
            Img(Rect("Icon", rt, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(8, 0), new Vector2(52, 52)), icon, Color.white);
            return Label("Value", rt, new Vector2(22, 1), new Vector2(150, 60), "0", 34, Brown);
        }

        public static GameObject Build()
        {
            font = AssetDatabase.LoadAssetAtPath<Font>(ProjectBuilder.Root + "UI/Fonts/Jua-Regular.ttf");
            var card = BuildCard();
            var go = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var hud = go.AddComponent<HudView>();
            var safe = Stretch("Safe Area", go.transform); safe.gameObject.AddComponent<SafeArea>();

            // 왼쪽 위: 레벨과 경험치
            var profile = Rect("Profile", safe, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -26), new Vector2(330, 84));
            var bar = Rect("Panel", profile, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(38, 0), new Vector2(292, 74)); Drop(Img(bar, "Round", Cream));
            var track = Rect("Track", bar, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(60, -13), new Vector2(204, 20)); Img(track, "Round", new Color(.90f, .83f, .75f)).pixelsPerUnitMultiplier = 4f;
            var fillRt = Stretch("Fill", track); var fill = Img(fillRt, "Round", Coral); fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0;
            Label("Caption", bar, new Vector2(-34, 14), new Vector2(100, 30), "경험치", 24, Soft);
            var xp = Label("XP", bar, new Vector2(64, 14), new Vector2(150, 30), "0 / 100", 24, Brown);
            var badge = Rect("Level", profile, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(96, 96)); Drop(Img(badge, "Circle", Cream));
            Img(Rect("Fill", badge, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(82, 82)), "Circle", Butter);
            Label("Caption", badge, new Vector2(0, 21), new Vector2(80, 24), "Lv.", 20, Brown);
            var level = Label("Value", badge, new Vector2(0, -8), new Vector2(80, 50), "1", 42, Brown);

            // 오른쪽 위: 골드와 보석
            var gold = Currency(safe, -270, "Coin", "Gold");
            var gems = Currency(safe, -34, "Gem", "Gems");

            // 아래: 퀘스트 / 상점, 꾸미기
            var main = Stretch("Main Buttons", safe);
            var quest = Big("Quest", main, new Vector2(0, 0), new Vector2(34, 34), "Quest", "퀘스트", Butter);
            var books = Big("Books", main, new Vector2(0, 0), new Vector2(204, 34), "Book", "서가", new Color(.55f, .62f, .86f));
            var albumButton = Big("Album", main, new Vector2(0, 0), new Vector2(374, 34), "Paw", "단골", new Color(.93f, .60f, .66f));
            var noteButton = Big("Note", main, new Vector2(0, 0), new Vector2(544, 34), "Note", "노트", new Color(.60f, .53f, .82f));
            var staffButton = Big("Staff", main, new Vector2(1, 0), new Vector2(-374, 34), "Staff", "직원", new Color(.55f, .70f, .86f));
            var store = Big("Store", main, new Vector2(1, 0), new Vector2(-204, 34), "Store", "상점", Mint);
            var deco = Big("Decorate", main, new Vector2(1, 0), new Vector2(-34, 34), "Brush", "꾸미기", Coral);

            // 꾸미기 모드
            var panel = Stretch("Decorate Panel", safe);
            var hint = Rect("Hint", panel, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -30), new Vector2(660, 66));
            var hintBox = Img(hint, "Round", Cream); Drop(hintBox); var hintText = Label("Text", hint, new Vector2(0, 1), new Vector2(640, 60), "", 30, Brown);
            var tray = Rect("Tray", panel, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 26), new Vector2(690, 186)); Drop(Img(tray, "Round", Cream, true));
            var cards = Rect("Cards", tray, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(670, 166)); Row(cards, 14);
            var done = Pill("Done", panel, new Vector2(190, 84), "Check", "완료", Mint);
            var drt = (RectTransform)done.transform; drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(1, 0); drt.anchoredPosition = new Vector2(-34, 34);
            var actions = Rect("Actions", panel, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 34), new Vector2(860, 100)); Row(actions, 18);
            var cancel = Pill("Cancel", actions, new Vector2(184, 84), "Close", "취소", Grey);
            var stash = Pill("Stash", actions, new Vector2(184, 84), "Box", "보관", Butter);
            var rotate = Pill("Rotate", actions, new Vector2(184, 84), "Rotate", "회전", Mint);
            var confirm = Pill("Confirm", actions, new Vector2(184, 84), "Check", "놓기", Coral);

            // 준비 중 창
            var notice = Stretch("Notice", go.transform); var dim = notice.gameObject.AddComponent<Image>(); dim.color = new Color(.25f, .16f, .12f, .35f);
            var box = Rect("Box", notice, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(720, 380)); Drop(Img(box, "Round", new Color(1f, .975f, .93f), true), -8);
            var nt = Label("Title", box, new Vector2(0, 118), new Vector2(640, 70), "", 50, Brown);
            var nb = Label("Body", box, new Vector2(0, 24), new Vector2(640, 90), "", 34, Soft);
            var close = Pill("Close", box, new Vector2(220, 88), null, "알겠어요", Coral); ((RectTransform)close.transform).anchoredPosition = new Vector2(0, -108);

            // 손님 말풍선 (가장 아래: 다른 창이 그 위를 덮는다)
            var bubbleRoot = Stretch("Bubbles", go.transform);
            var bubbles = bubbleRoot.gameObject.AddComponent<CustomerBubbles>();
            ProjectBuilder.Set(bubbles, ("font", font), ("round", S("Round")), ("star", S("Star")), ("heart", S("Heart")));

            // 서가와 책 속 화면 (화면 요소는 BookPanelView가 시작할 때 만든다)
            var bookRoot = Stretch("Books", go.transform);
            var bookPanel = bookRoot.gameObject.AddComponent<BookPanelView>();
            ProjectBuilder.Set(bookPanel, ("font", font), ("round", S("Round")));

            // 단골 추천 창
            var recommendRoot = Stretch("Recommend", go.transform);
            var recommend = recommendRoot.gameObject.AddComponent<RecommendView>();
            ProjectBuilder.Set(recommend, ("font", font), ("round", S("Round")), ("heart", S("Heart")));

            // 단골 후보의 책 이야기, Bestseller 노트, 직원
            var quizRoot = Stretch("Quiz", go.transform);
            var quiz = quizRoot.gameObject.AddComponent<QuizView>();
            ProjectBuilder.Set(quiz, ("font", font), ("round", S("Round")), ("heart", S("Heart")));
            var noteRoot = Stretch("Note", go.transform);
            var note = noteRoot.gameObject.AddComponent<AgentNoteView>();
            ProjectBuilder.Set(note, ("font", font), ("round", S("Round")));
            var staffRoot = Stretch("Staff Panel", go.transform);
            var staffView = staffRoot.gameObject.AddComponent<StaffView>();
            ProjectBuilder.Set(staffView, ("font", font), ("round", S("Round")));

            // 단골 도감
            var albumRoot = Stretch("Album", go.transform);
            var album = albumRoot.gameObject.AddComponent<RegularAlbumView>();
            ProjectBuilder.Set(album, ("font", font), ("round", S("Round")), ("heart", S("Heart")));

            // 상점, 레벨업 알림
            var storeRoot = Stretch("Store Panel", go.transform);
            var storeView = storeRoot.gameObject.AddComponent<StoreView>();
            ProjectBuilder.Set(storeView, ("font", font), ("round", S("Round")));
            var levelRoot = Stretch("Level Up", go.transform);
            var levelUp = levelRoot.gameObject.AddComponent<LevelUpView>();
            ProjectBuilder.Set(levelUp, ("font", font), ("round", S("Round")));

            // 튜토리얼(맨 위)과 가입·캐릭터 만들기(그보다 위)
            var tutorialRoot = Stretch("Tutorial", go.transform);
            var tutorial = tutorialRoot.gameObject.AddComponent<TutorialView>();
            ProjectBuilder.Set(tutorial, ("font", font), ("round", S("Round")));
            var onboardingRoot = Stretch("Onboarding", go.transform);
            var onboarding = onboardingRoot.gameObject.AddComponent<OnboardingView>();
            ProjectBuilder.Set(onboarding, ("font", font), ("round", S("Round")));

            ProjectBuilder.Set(hud, ("noteButton", noteButton), ("staffButton", staffButton), ("note", note), ("staff", staffView), ("quiz", quiz), ("booksButton", books), ("albumButton", albumButton), ("album", album), ("store", storeView), ("levelUp", levelUp), ("bookPanel", bookPanel), ("onboarding", onboarding), ("tutorial", tutorial), ("bubbles", bubbles), ("recommend", recommend), ("levelText", level), ("experienceText", xp), ("experienceFill", fill), ("goldText", gold), ("gemText", gems),
                ("mainButtons", main.gameObject), ("decorateButton", deco), ("storeButton", store), ("questButton", quest),
                ("decoratePanel", panel.gameObject), ("tray", tray.gameObject), ("cardRoot", cards), ("cardPrefab", card), ("doneButton", done),
                ("actionBar", actions.gameObject), ("rotateButton", rotate), ("confirmButton", confirm), ("stashButton", stash), ("cancelButton", cancel),
                ("hintBox", hintBox), ("hintText", hintText), ("notice", notice.gameObject), ("noticeTitle", nt), ("noticeBody", nb), ("noticeClose", close));
            panel.gameObject.SetActive(false); notice.gameObject.SetActive(false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, ProjectBuilder.Root + "Prefabs/UI/HUD.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static FurnitureCard BuildCard()
        {
            var rt = Rect("FurnitureCard", null, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(152, 160));
            var bg = Img(rt, "Round", new Color(.98f, .91f, .82f), true); bg.pixelsPerUnitMultiplier = 1.7f;
            var icon = Img(Rect("Icon", rt, Vector2.one * .5f, Vector2.one * .5f, new Vector2(0, 16), new Vector2(112, 112)), "Circle", Color.white); icon.preserveAspect = true;
            var title = Label("Title", rt, new Vector2(0, -58), new Vector2(150, 34), "", 27, Brown);
            var chip = Rect("Count", rt, Vector2.one, Vector2.one * .5f, new Vector2(-26, -20), new Vector2(58, 36)); Img(chip, "Round", Coral).pixelsPerUnitMultiplier = 2.4f;
            var count = Label("Value", chip, new Vector2(0, 1), new Vector2(58, 36), "x0", 24, Color.white);
            var c = rt.gameObject.AddComponent<FurnitureCard>();
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            ProjectBuilder.Set(c, ("button", Press(rt, bg)), ("icon", icon), ("title", title), ("count", count), ("group", group));
            var p = PrefabUtility.SaveAsPrefabAsset(rt.gameObject, ProjectBuilder.Root + "Prefabs/UI/FurnitureCard.prefab");
            Object.DestroyImmediate(rt.gameObject);
            return p.GetComponent<FurnitureCard>();
        }
    }
}
