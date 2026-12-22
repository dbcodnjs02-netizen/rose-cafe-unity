using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>화면 표시와 버튼 연결만 한다. 게임 규칙은 들어 있지 않다.</summary>
    public class HudView : MonoBehaviour
    {
        [Header("위쪽")]
        [SerializeField] Text levelText;
        [SerializeField] Text experienceText;
        [SerializeField] Image experienceFill;
        [SerializeField] Text goldText;
        [SerializeField] Text gemText;
        [Header("기본 화면")]
        [SerializeField] GameObject mainButtons;
        [SerializeField] Button decorateButton;
        [SerializeField] Button storeButton;
        [SerializeField] Button questButton;
        [SerializeField] Button booksButton;
        [SerializeField] Button albumButton;
        [SerializeField] Button noteButton;
        [SerializeField] Button staffButton;
        [SerializeField] AgentNoteView note;
        [SerializeField] StaffView staff;
        [SerializeField] QuizView quiz;
        [SerializeField] RegularAlbumView album;
        [SerializeField] StoreView store;
        [SerializeField] LevelUpView levelUp;
        [SerializeField] BookPanelView bookPanel;
        [SerializeField] OnboardingView onboarding;
        [SerializeField] TutorialView tutorial;
        [SerializeField] CustomerBubbles bubbles;
        [SerializeField] RecommendView recommend;
        [Header("꾸미기")]
        [SerializeField] GameObject decoratePanel;
        [SerializeField] GameObject tray;
        [SerializeField] RectTransform cardRoot;
        [SerializeField] FurnitureCard cardPrefab;
        [SerializeField] Button doneButton;
        [SerializeField] GameObject actionBar;
        [SerializeField] Button rotateButton;
        [SerializeField] Button confirmButton;
        [SerializeField] Button stashButton;
        [SerializeField] Button cancelButton;
        [SerializeField] Image hintBox;
        [SerializeField] Text hintText;
        [SerializeField] Color hintNormal = new Color(1f, .97f, .91f, .95f);
        [SerializeField] Color hintWarning = new Color(1f, .80f, .78f, .97f);
        [Header("준비 중 창")]
        [SerializeField] GameObject notice;
        [SerializeField] Text noticeTitle;
        [SerializeField] Text noticeBody;
        [SerializeField] Button noticeClose;

        GameRoot game;
        readonly List<FurnitureCard> cards = new List<FurnitureCard>();

        public Button DecorateButton => decorateButton;
        public Button StoreButton => storeButton;
        public Button QuestButton => questButton;
        public Button BooksButton => booksButton;
        public Button AlbumButton => albumButton;
        public RegularAlbumView Album => album;
        public Button NoteButton => noteButton;
        public Button StaffButton => staffButton;
        public AgentNoteView Note => note;
        public StaffView Staff => staff;
        public QuizView Quiz => quiz;
        public StoreView Store => store;
        public LevelUpView LevelUp => levelUp;
        /// <summary>화면을 덮는 창이 열려 있거나 꾸미는 중</summary>
        public bool Busy => game.Decorate.IsEditing || AnyPanel;
        /// <summary>화면을 덮는 창이 열려 있다 (손님은 기다린다)</summary>
        public bool AnyPanel => bookPanel.AnyOpen || recommend.Visible || album.Visible || store.Visible || onboarding.Visible || quiz.Visible || note.Visible || staff.Visible;
        public BookPanelView Books => bookPanel;
        public OnboardingView Onboarding => onboarding;
        public TutorialView Tutorial => tutorial;
        public CustomerBubbles Bubbles => bubbles;
        public RecommendView Recommend => recommend;
        public Button DoneButton => doneButton;
        public Button RotateButton => rotateButton;
        public Button ConfirmButton => confirmButton;
        public Button StashButton => stashButton;
        public Button CancelButton => cancelButton;
        public Button NoticeClose => noticeClose;
        public bool NoticeVisible => notice.activeSelf;
        public IReadOnlyList<FurnitureCard> Cards => cards;

        public void Initialize(GameRoot root)
        {
            game = root;
            foreach (var f in game.Catalog.furniture)
            {
                var card = Instantiate(cardPrefab, cardRoot, false);
                card.Setup(f, game.Decorate.BeginNew);
                cards.Add(card);
            }
            decorateButton.onClick.AddListener(() => game.Decorate.SetEditing(true));
            doneButton.onClick.AddListener(() => game.Decorate.SetEditing(false));
            rotateButton.onClick.AddListener(game.Decorate.RotateHeld);
            confirmButton.onClick.AddListener(() => game.Decorate.Confirm());
            stashButton.onClick.AddListener(game.Decorate.StoreHeld);
            cancelButton.onClick.AddListener(game.Decorate.Cancel);
            store.Initialize(game);
            storeButton.onClick.AddListener(store.Open);
            levelUp.Initialize(game);
            questButton.onClick.AddListener(() => ShowNotice("퀘스트", "첫 손님이 오면 부탁이 생길 거예요."));
            bookPanel.Initialize(game);
            booksButton.onClick.AddListener(bookPanel.OpenShelf);
            album.Initialize(game);
            albumButton.onClick.AddListener(album.Open);
            note.Initialize(game);
            noteButton.onClick.AddListener(note.Open);
            staff.Initialize(game);
            staffButton.onClick.AddListener(staff.Open);
            noticeClose.onClick.AddListener(() => notice.SetActive(false));
            notice.SetActive(false);

            game.Profile.Changed += RefreshProfile;
            game.Room.Changed += RefreshDecorate;
            game.Decorate.StateChanged += RefreshDecorate;
            RefreshProfile();
            RefreshDecorate();
        }

        void OnDestroy()
        {
            if (!game) return;
            if (game.Profile != null) game.Profile.Changed -= RefreshProfile;
            if (game.Room) game.Room.Changed -= RefreshDecorate;
            if (game.Decorate) game.Decorate.StateChanged -= RefreshDecorate;
        }

        void ShowNotice(string title, string body)
        {
            noticeTitle.text = title;
            noticeBody.text = body;
            notice.SetActive(true);
        }

        void RefreshProfile()
        {
            var p = game.Profile;
            levelText.text = p.Level.ToString();
            experienceText.text = $"{p.Experience} / {p.ExperienceToNext}";
            experienceFill.fillAmount = (float)p.Experience / p.ExperienceToNext;
            goldText.text = p.Gold.ToString("N0");
            gemText.text = p.Gems.ToString("N0");
        }

        void RefreshDecorate()
        {
            var d = game.Decorate;
            mainButtons.SetActive(!d.IsEditing);
            decoratePanel.SetActive(d.IsEditing);
            if (!d.IsEditing) return;
            foreach (var c in cards) c.SetCount(game.Room.StoredCount(c.Definition));
            tray.SetActive(!d.IsHolding);
            actionBar.SetActive(d.IsHolding);
            stashButton.gameObject.SetActive(d.IsMovingExisting);
            bool ok = !d.IsHolding || d.HeldResult == PlacementResult.Ok;
            confirmButton.interactable = ok;
            hintBox.color = ok ? hintNormal : hintWarning;
            hintText.text = Hint(d);
        }

        static string Hint(DecorateController d)
        {
            if (!d.IsHolding) return "가구를 골라 놓거나, 놓인 가구를 눌러 옮겨 보세요";
            switch (d.HeldResult)
            {
                case PlacementResult.Ok: return "끌어서 옮기고 [놓기]를 누르세요";
                case PlacementResult.OutsideFloor: return "매장 바닥 안에만 놓을 수 있어요";
                case PlacementResult.HitsWall: return "벽에 닿아요";
                case PlacementResult.BlocksEntrance: return "출입구는 비워 두어야 해요";
                case PlacementResult.Occupied: return "다른 가구와 겹쳐요";
                default: return "지나갈 길이 막혀요";
            }
        }
    }
}
