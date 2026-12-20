using System;
using System.Collections.Generic;

namespace RoseCafe
{
    [Serializable] public class PlayerSave { public int level, experience, gold, gems; }
    [Serializable] public class FurnitureSave { public string id; public int x, y, rotation; }
    [Serializable] public class OwnedSave { public string id; public int count; }

    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 2; // 2: 책 기록과 읽던 책, 닉네임
        public int version = CurrentVersion;
        public PlayerSave player = new PlayerSave();
        public string layoutId;
        public List<FurnitureSave> furniture = new List<FurnitureSave>();
        public List<OwnedSave> owned = new List<OwnedSave>();
        public string nickname = "";
        public List<BookRecord> books = new List<BookRecord>();
        public bool hasRun;
        public StoryRun run = new StoryRun();
    }
}
