using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RoseCafe.Editor
{
    /// <summary>
    /// 단골 데이터 에셋(Data/Regulars)을 처음 한 번 기본값으로 만든다.
    /// 이미 있는 에셋은 이름, 대사, 수치를 덮어쓰지 않고 프리팹과 프로필 그림만 다시 잇는다.
    /// </summary>
    static class RegularDataBuilder
    {
        static LevelLine L(string id, int level, string text) => new LevelLine { id = id, minLevel = level, text = text };
        static RegularStory S(string id, int level, string title, string text) => new RegularStory { id = id, minLevel = level, title = title, text = text };

        public static void Build(GameCatalog catalog, Dictionary<string, GameObject> prefabs)
        {
            Directory.CreateDirectory(ProjectBuilder.Root + "Data/Regulars");
            AssetDatabase.Refresh();
            var settings = ProjectBuilder.Asset<RegularSettings>("Data/Regulars/RegularSettings.asset");
            if (settings.levels.Count == 0)
            {
                AffinityLevel A(int from, string title, float bonus, string reward, int gold, int gems = 0) => new AffinityLevel { from = from, title = title, coinBonus = bonus, rewardName = reward, gold = gold, gems = gems };
                settings.levels = new List<AffinityLevel> {
                    A(0, "첫 방문 손님", 0, "", 0), A(20, "안면 있는 손님", 0, "작은 답례", 50), A(40, "단골손님", .05f, "정성 담은 봉투", 80),
                    A(60, "친한 단골손님", .05f, "직접 만든 쿠키 값", 120), A(80, "특별한 단골손님", .1f, "반짝이는 선물", 150, 3), A(100, "소중한 친구", .1f, "우정의 보석", 200, 10) };
                EditorUtility.SetDirty(settings);
            }
            catalog.regularSettings = settings;
            catalog.regulars = new List<RegularCustomerData>();
            foreach (var id in AnimalBuilder.Regulars)
            {
                var d = ProjectBuilder.Asset<RegularCustomerData>($"Data/Regulars/{id}.asset");
                if (string.IsNullOrEmpty(d.customerId)) { d.customerId = id.ToLowerInvariant(); Fill(d, id); }
                d.characterPrefab = prefabs[id];
                (d.profileImage, d.silhouette) = AnimalBuilder.Profile(prefabs[id], id);
                EditorUtility.SetDirty(d);
                catalog.regulars.Add(d);
            }
            EditorUtility.SetDirty(catalog);
        }

        static void Fill(RegularCustomerData d, string id)
        {
            var t = d.dialogue;
            switch (id)
            {
                case "Bear":
                    d.unlockCondition.playerLevel = 4; // 좋아하는 음료가 열리는 레벨
                    d.characterName = "모카"; d.species = "곰"; d.personality = "느긋하고 온화해요. 오래 기다려도 웃으면서 괜찮다고 해요.";
                    d.favoriteMenu = "cocoa"; d.patienceMultiplier = 1.6f; d.moveSpeedMultiplier = .8f;
                    t.greetings = new List<LevelLine> { L("bear_hi1", 1, "안녕하세요… 여기, 참 포근하네요."), L("bear_hi2", 2, "또 왔어요. 천천히 하셔도 돼요."), L("bear_hi4", 4, "점장님 얼굴 보니까 하루가 다 풀려요."), L("bear_hi6", 6, "제일 좋아하는 친구네 가게에 왔어요.") };
                    t.specials = new List<LevelLine> { L("bear_sp3", 3, "저는 이 자리에 앉으면 졸음이 솔솔 와요. 하암…"), L("bear_sp5", 5, "겨울잠 자러 가기 전에 꼭 인사하러 올게요.") };
                    t.favorite = "핫초코다…! 꿀보다 달콤해요."; t.happy = "음~ 마음이 따끈해졌어요."; t.sad = "괜찮아요… 다음엔 맞겠죠, 뭐."; t.timeout = "오늘은 바쁘신가 봐요. 다음에 올게요."; t.leave = "잘 쉬다 가요. 점장님도 쉬엄쉬엄하세요.";
                    t.stories = new List<RegularStory> { S("bear_story1", 4, "꿀단지를 든 우편배달부", "모카는 산 너머 마을까지 편지를 나르는 우편배달부예요. 걸음이 느려서 늘 하루씩 늦지만, 아무도 화내지 않아요. 편지마다 꿀 한 숟갈을 같이 전해 주거든요."), S("bear_story2", 6, "보내지 못한 편지", "가방 맨 아래에는 부치지 못한 편지가 한 통 있었어요. 이제 받는 사람 칸에 ‘로즈 카페 점장님께’라고 적혀 있네요.") };
                    t.specialOrder.line = "오늘은 좀 특별한 날이라서요. 제가 제일 좋아하는 그거, 부탁해도 될까요?";
                    break;
                case "Cat":
                    d.unlockCondition.playerLevel = 1; // 좋아하는 음료가 열리는 레벨
                    d.characterName = "치즈"; d.species = "고양이"; d.personality = "도도하고 깔끔해요. 좋아하는 메뉴가 아주 뚜렷해요.";
                    d.favoriteMenu = "latte"; d.favoriteChance = .75f; d.patienceMultiplier = .75f;
                    t.greetings = new List<LevelLine> { L("cat_hi1", 1, "흠, 컵은 깨끗하네. 합격."), L("cat_hi2", 2, "딱히 보고 싶어서 온 건 아니야."), L("cat_hi4", 4, "내 자리, 비워 뒀지? …고마워."), L("cat_hi6", 6, "여기서는 꼬리를 숨기지 않아도 돼서 좋아.") };
                    t.specials = new List<LevelLine> { L("cat_sp3", 3, "창가에 먼지 하나 없네. 점장, 제법인데?"), L("cat_sp5", 5, "꼬리가 멋대로 흔들리는 거야. 기뻐서가 아니라.") };
                    t.favorite = "라떼. 역시 뭘 좀 아네."; t.happy = "나쁘지 않아. 칭찬이야."; t.sad = "이건 내 취향이 아니야."; t.timeout = "기다리게 하다니. 털이나 고르러 갈래."; t.leave = "잘 마셨어. …또 올지도 몰라.";
                    t.stories = new List<RegularStory> { S("cat_story1", 4, "지붕 위의 피아니스트", "치즈는 밤마다 빈 음악실에서 피아노를 쳐요. 발소리를 내지 않는 연습을 하다가 여린 소리를 누구보다 잘 내게 되었대요."), S("cat_story2", 6, "첫 번째 관객", "연주회 초대장을 내밀며 치즈가 말했어요. “맨 앞자리야. 졸면 할퀼 거야.” 초대장은 딱 한 장뿐이었어요.") };
                    t.specialOrder.line = "거품은 얇게, 우유는 듬뿍. 늘 마시던 그거. 말 안 해도 알지?";
                    break;
                case "Fox":
                    d.unlockCondition.playerLevel = 3; // 좋아하는 음료가 열리는 레벨
                    d.characterName = "루비"; d.species = "여우"; d.personality = "영리하고 호기심이 많아요. 안 마셔 본 메뉴부터 찾아요.";
                    d.favoriteMenu = "yuja"; d.lovesNewMenu = true;
                    t.greetings = new List<LevelLine> { L("fox_hi1", 1, "여기가 소문난 그 카페군요? 킁킁."), L("fox_hi2", 2, "오늘은 새로운 거 없어요? 궁금해서 왔어요."), L("fox_hi4", 4, "점장님, 재밌는 소식 하나 물어 왔어요!"), L("fox_hi6", 6, "세상 구경 다 해 봐도 여기가 제일 재밌어요.") };
                    t.specials = new List<LevelLine> { L("fox_sp3", 3, "메뉴판 순서, 어제랑 달라졌죠? 저는 다 알아요."), L("fox_sp5", 5, "제 비밀 수첩에 이 카페만 세 쪽이에요.") };
                    t.favorite = "유자차! 상큼한 게 귀 끝까지 찌릿해요."; t.happy = "오, 이 맛은 수첩에 적어 둬야겠어요."; t.sad = "음, 예상이 빗나갔네요. 이것도 발견이죠."; t.timeout = "궁금한 게 너무 많아서 더는 못 기다리겠어요!"; t.leave = "오늘도 새로운 걸 알아 가요!";
                    t.stories = new List<RegularStory> { S("fox_story1", 4, "골목 지도 만드는 여우", "루비는 이 도시의 골목을 모두 지도에 그리고 있어요. 이름 없는 골목에는 거기서 처음 마신 음료 이름을 붙인대요. 카페 뒷골목은 ‘유자길’이에요."), S("fox_story2", 6, "지도의 한가운데", "완성된 지도를 펼치니 한가운데에 작은 장미가 그려져 있었어요. “모든 길은 여기서 시작하는 걸로 했어요.”") };
                    t.specialOrder.line = "새 메뉴도 좋지만 오늘은 수첩 1등, 상큼한 그걸로 할래요!";
                    break;
                case "Wolf":
                    d.unlockCondition.playerLevel = 5; // 좋아하는 음료가 열리는 레벨
                    d.characterName = "루카"; d.species = "늑대"; d.personality = "조용하고 신중해요. 마음을 열면 누구보다 자주 찾아와요.";
                    d.favoriteMenu = "chamomile"; d.friendVisitBonus = 1; d.patienceMultiplier = 1.2f; d.moveSpeedMultiplier = .9f;
                    t.greetings = new List<LevelLine> { L("wolf_hi1", 1, "…자리, 있습니까."), L("wolf_hi2", 2, "조용해서 왔습니다."), L("wolf_hi4", 4, "발길이 저절로 이쪽으로 오더군요."), L("wolf_hi6", 6, "다녀왔습니다. …이 말, 해 보고 싶었습니다.") };
                    t.specials = new List<LevelLine> { L("wolf_sp3", 3, "창밖은 제가 보고 있겠습니다. 편히 일하세요."), L("wolf_sp5", 5, "무리를 떠난 뒤로, 이렇게 마음 편한 곳은 처음입니다.") };
                    t.favorite = "캐모마일… 기억해 주셨군요."; t.happy = "좋은 맛입니다."; t.sad = "…괜찮습니다."; t.timeout = "오늘은 이만 가 보겠습니다."; t.leave = "잘 마셨습니다. 문단속 잘하세요.";
                    t.stories = new List<RegularStory> { S("wolf_story1", 4, "밤의 등대지기", "루카는 강 끝 작은 등대를 지켜요. 배가 한 척도 없는 밤에도 불을 끄지 않아요. 누군가 돌아올 길을 잃을까 봐요."), S("wolf_story2", 6, "두 번 깜빡이는 불빛", "요즘 등대 불빛이 밤마다 두 번 깜빡여요. 루카에게 물으니 한참 만에 대답했어요. “잘 자라는 인사입니다. 카페 쪽으로요.”") };
                    t.specialOrder.line = "…긴 밤이 될 것 같습니다. 제가 늘 마시는 것으로 부탁드립니다.";
                    break;
                case "Puppy":
                    d.unlockCondition.playerLevel = 2; // 좋아하는 음료가 열리는 레벨
                    d.characterName = "보리"; d.species = "강아지"; d.personality = "활발하고 다정해요. 금방 친해지고 꼬리를 숨기지 못해요.";
                    d.favoriteMenu = "barley"; d.affinityMultiplier = 1.5f; d.moveSpeedMultiplier = 1.2f; d.patienceMultiplier = .9f;
                    t.greetings = new List<LevelLine> { L("puppy_hi1", 1, "안녕하세요! 저 보리예요! 여기 좋은 냄새 나요!"), L("puppy_hi2", 2, "점장님! 저 기억하죠? 보리예요, 보리!"), L("puppy_hi4", 4, "뛰어왔어요! 빨리 보고 싶어서요!"), L("puppy_hi6", 6, "점장님은 내 제일 친한 친구예요! 멍!") };
                    t.specials = new List<LevelLine> { L("puppy_sp3", 3, "오늘 산책하다가 나뭇가지를 세 개나 찾았어요!"), L("puppy_sp5", 5, "점장님 발소리는 멀리서도 알아요!") };
                    t.favorite = "보리차다! 보리가 보리차를 마셔요!"; t.happy = "맛있어요! 한 잔 더 마실 수 있어요!"; t.sad = "히잉… 그래도 점장님은 좋아요."; t.timeout = "너무 오래 기다렸어요… 히잉."; t.leave = "내일도 올게요! 모레도요!";
                    t.stories = new List<RegularStory> { S("puppy_story1", 4, "잃어버린 빨간 공", "보리는 어릴 때 잃어버린 빨간 공을 아직도 찾고 있어요. 그래서 날마다 온 동네를 뛰어다녀요. 덕분에 친구가 백 명쯤 생겼대요."), S("puppy_story2", 6, "공보다 좋은 것", "드디어 강가에서 빨간 공을 찾았어요. 그런데 보리는 공을 카페에 두고 갔어요. “여기 두면 매일 가지러 올 수 있잖아요!”") };
                    t.specialOrder.line = "오늘 심부름 잘했다고 용돈 받았어요! 제 이름이랑 똑같은 그거 주세요!";
                    break;
            }
        }
    }
}
