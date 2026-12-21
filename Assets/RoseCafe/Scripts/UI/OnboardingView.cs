using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>
    /// 처음 실행할 때: 1) 가입(점장 이름) 2) 캐릭터 만들기(옷·머리·눈·입). 끝나면 onDone(이름, 생김새).
    /// 가입은 이 기기 안에만 저장한다 (서버 계정 없음).
    /// </summary>
    public class OnboardingView : RuntimePanel
    {
        public const int MinName = 1, MaxName = 10;

        GameRoot game;
        AvatarStudio studio;
        Action<string, CharacterLook> onDone;
        RectTransform signup, creator, optionRow;
        InputField nameField;
        Text nameHint, greet;
        Button nextButton, doneButton, randomButton;
        readonly List<Button> tabs = new List<Button>();
        readonly List<Button> options = new List<Button>();
        CharacterLook look = new CharacterLook();
        int category;
        readonly System.Random rnd = new System.Random();

        public bool Visible => gameObject.activeSelf && (signup.gameObject.activeSelf || creator.gameObject.activeSelf);
        public bool SignupOpen => signup.gameObject.activeSelf;
        public bool CreatorOpen => creator.gameObject.activeSelf;
        public InputField NameField => nameField;
        public Button NextButton => nextButton;
        public Button DoneButton => doneButton;
        public Button RandomButton => randomButton;
        public Button Tab(int i) => tabs[i];
        public Button Option(int i) => options[i];
        public CharacterLook Look => look.Copy();

        public void Initialize(GameRoot root)
        {
            game = root;
            studio = root.Studio;
            Build();
            gameObject.SetActive(false);
        }

        public void Show(string nickname, CharacterLook start, Action<string, CharacterLook> done)
        {
            onDone = done;
            look = (start ?? new CharacterLook()).Clamped();
            nameField.text = nickname ?? "";
            gameObject.SetActive(true);
            signup.gameObject.SetActive(true);
            creator.gameObject.SetActive(false);
            Validate(nameField.text);
        }

        static string Clean(string s) => (s ?? "").Trim();
        public static bool ValidName(string s) { var n = Clean(s); return n.Length >= MinName && n.Length <= MaxName; }

        void Validate(string s)
        {
            bool ok = ValidName(s);
            nextButton.interactable = ok;
            nameHint.text = Clean(s).Length > MaxName ? $"{MaxName}자까지 쓸 수 있어요" : "손님과 책 속 인물들이 이 이름으로 불러요";
            nameHint.color = Clean(s).Length > MaxName ? TornRed : Soft;
        }

        void ToCreator()
        {
            if (!ValidName(nameField.text)) return;
            signup.gameObject.SetActive(false);
            creator.gameObject.SetActive(true);
            greet.text = $"{Clean(nameField.text)} 점장님의 모습을 골라 주세요";
            studio.SetLook(look);
            studio.SetLive(true);
            SelectCategory(0);
        }

        void SelectCategory(int c)
        {
            category = c;
            for (int i = 0; i < tabs.Count; i++) tabs[i].targetGraphic.color = i == c ? Coral : Paper;
            for (int i = 0; i < tabs.Count; i++) tabs[i].GetComponentInChildren<Text>().color = i == c ? Color.white : Brown;
            var names = CharacterLook.Options[c];
            // 옷은 전신, 머리는 머리 전체, 눈과 입은 얼굴을 크게 찍는다. 지금 고른 나머지 조합 그대로 이 칸만 바꾼 모습이다
            var framing = c == 0 ? AvatarStudio.Framing.Body : c == 1 ? AvatarStudio.Framing.Head : AvatarStudio.Framing.Face;
            for (int i = 0; i < options.Count; i++)
            {
                options[i].gameObject.SetActive(i < names.Length);
                if (i >= names.Length) continue;
                var shot = look.Copy(); shot[c] = i;
                var pic = options[i].transform.Find("Pic").GetComponent<Image>();
                pic.sprite = studio.Thumbnail(shot, framing, c == 0 ? 400 : 256); pic.color = Color.white;
                var label = options[i].transform.Find("Name").GetComponent<Text>();
                label.text = names[i];
                bool on = look[c] == i;
                options[i].targetGraphic.color = on ? Butter : Paper;
                label.color = on ? Color.white : Brown;
                options[i].transform.Find("Ring").gameObject.SetActive(on);
            }
        }

        /// <summary>선택지 i의 그림 (테스트와 스크린샷용)</summary>
        public Sprite OptionPicture(int i) => options[i].transform.Find("Pic").GetComponent<Image>().sprite;

        public void Pick(int i)
        {
            look[category] = i;
            studio.SetLook(look);
            SelectCategory(category);
        }

        void Randomize()
        {
            look = CharacterLook.Random(rnd);
            studio.SetLook(look);
            SelectCategory(category);
        }

        void Finish()
        {
            studio.SetLive(false);
            gameObject.SetActive(false);
            onDone?.Invoke(Clean(nameField.text), look.Copy());
        }

        void Build()
        {
            var bg = Stretch("Backdrop", root); Img(bg, new Color(.99f, .93f, .86f), true).sprite = null;

            // 1) 가입
            signup = Stretch("Signup", root);
            var box = Rect("Box", signup, new Vector2(980, 620)); Img(box, Cream);
            Label("Title", box, "로즈 카페에 오신 걸 환영해요", 58, Brown, new Vector2(900, 80)).rectTransform.anchoredPosition = new Vector2(0, 220);
            Label("Sub", box, "강가의 작은 북카페를 맡아 줄 점장님을 찾고 있었어요.\n먼저 이름을 알려 주세요.", 32, Soft, new Vector2(900, 100)).rectTransform.anchoredPosition = new Vector2(0, 116);
            var field = Rect("Name", box, new Vector2(640, 104)); field.anchoredPosition = new Vector2(0, -10);
            var fbg = Img(field, Color.white, true);
            var text = Label("Text", field, "", 44, Brown, new Vector2(600, 90)); text.supportRichText = false; text.horizontalOverflow = HorizontalWrapMode.Wrap;
            var hint = Label("Placeholder", field, "점장 이름 (1~10자)", 40, new Color(.75f, .66f, .6f), new Vector2(600, 90)); hint.fontStyle = FontStyle.Normal;
            nameField = field.gameObject.AddComponent<InputField>();
            nameField.textComponent = text; nameField.placeholder = hint; nameField.targetGraphic = fbg;
            nameField.characterLimit = MaxName + 2; nameField.lineType = InputField.LineType.SingleLine;
            nameField.onValueChanged.AddListener(Validate);
            nameField.onEndEdit.AddListener(_ => Validate(nameField.text));
            nameHint = Label("Hint", box, "", 28, Soft, new Vector2(800, 40)); nameHint.rectTransform.anchoredPosition = new Vector2(0, -96);
            nextButton = Pill("Next", box, "다음", Coral, new Vector2(280, 96)); Place(nextButton, new Vector2(.5f, 0), new Vector2(0, 50));
            nextButton.onClick.AddListener(ToCreator);

            // 2) 캐릭터 만들기
            creator = Stretch("Creator", root);
            greet = Label("Greet", creator, "", 46, Brown, new Vector2(1600, 70)); Anchor(greet.rectTransform, new Vector2(.5f, 1), new Vector2(0, -50));
            var stageBox = Rect("Preview", creator, new Vector2(620, 800), new Vector2(0, .5f), new Vector2(150, -20)); Img(stageBox, new Color(1f, .97f, .9f), true);
            var preview = new GameObject("Live", typeof(RectTransform), typeof(RawImage)) { layer = 5 }.GetComponent<RawImage>();
            preview.rectTransform.SetParent(stageBox, false); preview.rectTransform.anchorMin = Vector2.zero; preview.rectTransform.anchorMax = Vector2.one;
            preview.rectTransform.offsetMin = new Vector2(10, 10); preview.rectTransform.offsetMax = new Vector2(-10, -10);
            preview.texture = studio.Live; preview.raycastTarget = true;
            var spin = preview.gameObject.AddComponent<SpinArea>(); spin.onSpin = d => studio.Spin(-d * .5f);
            Label("SpinHint", stageBox, "끌어서 돌려 보세요", 26, Soft, new Vector2(400, 40)).rectTransform.anchoredPosition = new Vector2(0, -360);

            var panel = Rect("Options", creator, new Vector2(980, 760), new Vector2(1, .5f), new Vector2(-150, -20)); Img(panel, Cream);
            var tabRow = Rect("Tabs", panel, new Vector2(900, 100), new Vector2(.5f, 1), new Vector2(0, -40));
            var tr = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>(); tr.spacing = 18; tr.childControlWidth = tr.childControlHeight = false; tr.childAlignment = TextAnchor.MiddleCenter;
            for (int i = 0; i < CharacterLook.Categories.Length; i++)
            {
                int k = i;
                var t = Pill("Tab " + i, tabRow, CharacterLook.Categories[i], Paper, new Vector2(200, 90));
                t.onClick.AddListener(() => SelectCategory(k));
                tabs.Add(t);
            }
            optionRow = Rect("Choices", panel, new Vector2(900, 400), new Vector2(.5f, .5f), new Vector2(0, 10));
            var grid = optionRow.gameObject.AddComponent<GridLayoutGroup>(); grid.cellSize = new Vector2(205, 390); grid.spacing = new Vector2(26, 0); grid.childAlignment = TextAnchor.MiddleCenter;
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var o = Pill("Option " + i, optionRow, "", Paper, new Vector2(205, 390));
                Destroy(o.transform.Find("Title").gameObject);
                var ring = Rect("Ring", o.transform, new Vector2(205, 390)); var ri = Img(ring, Coral); ri.fillCenter = false; ri.pixelsPerUnitMultiplier = 2.5f; ring.gameObject.SetActive(false);
                var picBox = Rect("Pic", o.transform, new Vector2(181, 280), new Vector2(.5f, .5f), new Vector2(0, 41)); // 가운데 맞춤: 얼굴 그림은 정사각형이다
                var pic = picBox.gameObject.AddComponent<Image>(); pic.preserveAspect = true; pic.raycastTarget = false; pic.color = new Color(1, 1, 1, 0);
                var name = Label("Name", o.transform, "", 30, Brown, new Vector2(195, 70)); Anchor(name.rectTransform, new Vector2(.5f, 0), new Vector2(0, 22));
                name.horizontalOverflow = HorizontalWrapMode.Wrap;
                o.onClick.AddListener(() => Pick(k));
                options.Add(o);
            }
            randomButton = Pill("Random", panel, "아무거나", Mint, new Vector2(260, 92)); Place(randomButton, new Vector2(0, 0), new Vector2(60, 44));
            randomButton.onClick.AddListener(Randomize);
            doneButton = Pill("Done", panel, "이 모습으로 시작", Coral, new Vector2(400, 92)); Place(doneButton, new Vector2(1, 0), new Vector2(-60, 44));
            doneButton.onClick.AddListener(Finish);
        }

        /// <summary>미리보기를 끌면 캐릭터가 돈다</summary>
        class SpinArea : MonoBehaviour, IDragHandler
        {
            public Action<float> onSpin;
            public void OnDrag(PointerEventData e) => onSpin?.Invoke(e.delta.x);
        }
    }
}
