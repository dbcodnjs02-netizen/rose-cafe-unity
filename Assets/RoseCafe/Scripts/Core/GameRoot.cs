using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>시작할 때 세이브를 읽어 각 시스템에 나눠 주고, 바뀌면 저장한다.</summary>
    [DefaultExecutionOrder(-100)]
    public class GameRoot : MonoBehaviour
    {
        [SerializeField] GameCatalog catalog;
        [SerializeField] CafeRoom room;
        [SerializeField] WorldMap world;
        [SerializeField] IsoCameraController cameraRig;
        [SerializeField] DecorateController decorate;
        [SerializeField] HudView hud;
        [SerializeField] PlayerAvatar avatar;
        [SerializeField] AvatarStudio studio;
        [SerializeField] CustomerManager customers;

        SaveService saves;

        public GameCatalog Catalog => catalog;
        public CafeRoom Room => room;
        public WorldMap World => world;
        public IsoCameraController CameraRig => cameraRig;
        public DecorateController Decorate => decorate;
        public HudView Hud => hud;
        public PlayerAvatar Avatar => avatar;
        public AvatarStudio Studio => studio;
        public CustomerManager Customers => customers;
        /// <summary>가입과 캐릭터 만들기를 마쳤는가</summary>
        public bool Created { get; private set; }
        public CharacterLook Look { get; private set; } = new CharacterLook();
        public int TutorialStep { get; private set; }
        public bool TutorialDone { get; private set; }
        public PlayerProfile Profile { get; private set; }
        public BookShelf Shelf { get; private set; }
        /// <summary>점장 이름. 책 속 인물과 튜토리얼이 이 이름으로 부른다.</summary>
        public string Nickname { get; private set; } = "점장";

        void Start()
        {
            Application.targetFrameRate = 60;
            saves = new SaveService();
            var data = saves.Load();

            Profile = new PlayerProfile(catalog.playerStart, data?.player);
            Shelf = new BookShelf(catalog.books, Profile, data);
            if (!string.IsNullOrEmpty(data?.nickname)) Nickname = data.nickname;
            Created = data != null && data.created && !string.IsNullOrEmpty(data.nickname);
            if (data?.look != null) Look = data.look.Clamped();
            TutorialStep = data?.tutorialStep ?? 0;
            TutorialDone = data != null && data.tutorialDone;
            studio.SetLook(Look);
            foreach (var f in catalog.furniture) room.SetOwned(f.id, f.startingStock);
            if (data != null) foreach (var o in data.owned) room.SetOwned(o.id, o.count);

            var layout = data != null ? catalog.FindLayout(data.layoutId) : null;
            room.ApplyLayout(layout ? layout : catalog.layouts[0]);
            if (data != null) Restore(data);

            world.Initialize(cameraRig);
            avatar.Initialize(Look);
            customers.Initialize(this, data);
            hud.Initialize(this);
            decorate.SetEditing(false);
            hud.Tutorial.Initialize(this, (step, done) => { TutorialStep = step; TutorialDone = done; Save(); });
            hud.Onboarding.Initialize(this);
            hud.Recommend.Initialize(this);
            hud.Quiz.Initialize(this);
            hud.Bubbles.Initialize(this);
            customers.Talk += hud.Recommend.Show;
            customers.BookTalk += hud.Quiz.Show;
            if (!Created) hud.Onboarding.Show("", Look, CreateCharacter);
            else if (!TutorialDone) hud.Tutorial.Begin(TutorialStep);

            room.Changed += Save;
            room.LayoutChanged += Save;
            Profile.Changed += Save;
            Shelf.Changed += Save;
            customers.Changed += Save;
        }

        void Update()
        {
            // 책을 읽거나 다른 창이 열려 있는 동안 손님은 기다린다
            customers.Hold = hud.AnyPanel;
        }

        /// <summary>지금 살 수 있는가: 레벨이 되고, 개수 한도가 남았고, 돈이 있다</summary>
        public bool CanBuy(FurnitureDefinition f) => room.OwnedCount(f) < Unlocks.Limit(f, Profile.Level) && Profile.Gold >= f.price;

        /// <summary>가구를 사서 보관함에 넣는다. 놓는 것은 꾸미기에서 한다.</summary>
        public bool Buy(FurnitureDefinition f)
        {
            if (!CanBuy(f)) return false;
            room.SetOwned(f.id, room.OwnedCount(f) + 1);
            return Profile.TrySpendGold(f.price); // 여기서 저장된다
        }

        /// <summary>가입을 마치면: 이름과 생김새를 저장하고 튜토리얼을 시작한다</summary>
        public void CreateCharacter(string nickname, CharacterLook look)
        {
            Nickname = nickname;
            SetLook(look);
            Created = true;
            Save();
            if (!TutorialDone) hud.Tutorial.Begin(0);
        }

        public void SetLook(CharacterLook look)
        {
            Look = look.Clamped();
            studio.SetLook(Look);
            avatar.SetLook(Look);
        }

        void Restore(SaveData data)
        {
            var items = new List<(FurnitureDefinition, GridPose)>();
            foreach (var f in data.furniture)
            {
                var def = catalog.FindFurniture(f.id);
                if (def) items.Add((def, new GridPose(new Vector2Int(f.x, f.y), f.rotation)));
                else Debug.LogWarning($"목록에 없는 가구를 건너뜁니다: {f.id}");
            }
            int skipped = room.Import(items);
            if (skipped > 0) Debug.LogWarning($"지금 매장에 놓을 수 없는 가구 {skipped}개를 보관함에 두었습니다.");
        }

        public void Save()
        {
            if (saves == null || Profile == null) return;
            var data = new SaveData { player = Profile.Export(), layoutId = room.Layout.id, nickname = Nickname,
                created = Created, look = Look.Copy(), tutorialStep = TutorialStep, tutorialDone = TutorialDone };
            Shelf.Export(data);
            customers.Export(data);
            foreach (var (def, pose) in room.Export())
                data.furniture.Add(new FurnitureSave { id = def.id, x = pose.cell.x, y = pose.cell.y, rotation = pose.rotation });
            foreach (var f in catalog.furniture) data.owned.Add(new OwnedSave { id = f.id, count = room.OwnedCount(f) });
            saves.Save(data);
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() => Save();
    }
}
