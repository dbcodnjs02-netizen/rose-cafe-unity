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

        SaveService saves;

        public GameCatalog Catalog => catalog;
        public CafeRoom Room => room;
        public WorldMap World => world;
        public IsoCameraController CameraRig => cameraRig;
        public DecorateController Decorate => decorate;
        public HudView Hud => hud;
        public PlayerProfile Profile { get; private set; }
        public BookShelf Shelf { get; private set; }
        /// <summary>책 속 인물이 부르는 이름. 닉네임 입력은 다음 단계에서 붙인다.</summary>
        public string Nickname { get; private set; } = "점장";

        void Start()
        {
            Application.targetFrameRate = 60;
            saves = new SaveService();
            var data = saves.Load();

            Profile = new PlayerProfile(catalog.playerStart, data?.player);
            Shelf = new BookShelf(catalog.books, Profile, data);
            if (!string.IsNullOrEmpty(data?.nickname)) Nickname = data.nickname;
            foreach (var f in catalog.furniture) room.SetOwned(f.id, f.startingStock);
            if (data != null) foreach (var o in data.owned) room.SetOwned(o.id, o.count);

            var layout = data != null ? catalog.FindLayout(data.layoutId) : null;
            room.ApplyLayout(layout ? layout : catalog.layouts[0]);
            if (data != null) Restore(data);

            world.Initialize(cameraRig);
            hud.Initialize(this);
            decorate.SetEditing(false);

            room.Changed += Save;
            room.LayoutChanged += Save;
            Profile.Changed += Save;
            Shelf.Changed += Save;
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
            var data = new SaveData { player = Profile.Export(), layoutId = room.Layout.id, nickname = Nickname };
            Shelf.Export(data);
            foreach (var (def, pose) in room.Export())
                data.furniture.Add(new FurnitureSave { id = def.id, x = pose.cell.x, y = pose.cell.y, rotation = pose.rotation });
            foreach (var f in catalog.furniture) data.owned.Add(new OwnedSave { id = f.id, count = room.OwnedCount(f) });
            saves.Save(data);
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() => Save();
    }
}
