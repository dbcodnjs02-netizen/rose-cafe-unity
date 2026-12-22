using System;
using System.Collections.Generic;
using RoseCafe.Quiz;

namespace RoseCafe
{
    [Serializable] public class PlayerSave { public int level, experience, gold, gems; }
    [Serializable] public class FurnitureSave { public string id; public int x, y, rotation; }
    [Serializable] public class OwnedSave { public string id; public int count; }
    /// <summary>단골 한 명의 기록. 이름이나 성격 같은 설정은 RegularCustomerData에 있다.</summary>
    [Serializable]
    public class RegularSave
    {
        public string id;
        /// <summary>찾아온 횟수(0이면 아직 만나지 못함), 책을 알맞게 추천받은 횟수, 음료가 기분에 맞은 횟수</summary>
        public int visits, books, drinks;
        /// <summary>친밀도 0~100, 잘 끝난 주문 수</summary>
        public int affinity, orders;
        /// <summary>마지막으로 다녀간 시각 (유닉스 초)</summary>
        public long lastVisit;
        /// <summary>해금된 대사, 해금된 이야기와 이벤트, 마셔 본 음료</summary>
        public List<string> lines = new List<string>(), events = new List<string>(), tasted = new List<string>();
        /// <summary>선물을 받은 친밀도 단계</summary>
        public List<int> rewards = new List<int>();
    }

    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 5; // 2: 책 기록과 읽던 책, 닉네임 / 3: 가입, 캐릭터 생김새, 튜토리얼 / 4: 단골 친밀도 / 5: Bestseller 에이전트, 단골 후보, 직원
        public int version = CurrentVersion;
        public PlayerSave player = new PlayerSave();
        public string layoutId;
        public List<FurnitureSave> furniture = new List<FurnitureSave>();
        public List<OwnedSave> owned = new List<OwnedSave>();
        public string nickname = "";
        public bool created;
        public CharacterLook look = new CharacterLook();
        public int tutorialStep;
        public bool tutorialDone;
        public List<BookRecord> books = new List<BookRecord>();
        public bool hasRun;
        public StoryRun run = new StoryRun();
        public List<RegularSave> regulars = new List<RegularSave>();
        public int served; // 음료를 낸 손님 수 (일반 손님과 단골 모두)
        /// <summary>Bestseller 에이전트의 기록 (책별 기억, 결정 로그). 4 이하의 세이브에는 없어서 새로 시작한다.</summary>
        public AgentState agent = new AgentState();
        /// <summary>단골 후보별 책 추천 기록, 단골이 된 후보</summary>
        public List<Court> courtship = new List<Court>();
        public List<int> quizRegulars = new List<int>();
        public List<StaffSave> staff = new List<StaffSave>();
    }
}
