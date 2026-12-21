using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>친밀도 단계가 minLevel이 되면 쓰는 대사 한 줄</summary>
    [Serializable] public class LevelLine { public string id; [Range(1, 6)] public int minLevel = 1; [TextArea(1, 3)] public string text; }
    /// <summary>개인 이야기. 도감에서 읽는다.</summary>
    [Serializable] public class RegularStory { public string id; [Range(1, 6)] public int minLevel = 4; public string title; [TextArea(2, 6)] public string text; }
    /// <summary>특별 주문: 단계가 되면 가끔 선호 메뉴를 따로 부탁하고, 맞히면 돈을 더 준다</summary>
    [Serializable] public class SpecialOrder { [Range(1, 6)] public int minLevel = 5; [Range(0, 1)] public float chance = .35f; [TextArea(1, 3)] public string line; [Min(0)] public int bonusCoins = 30; }
    [Serializable] public class UnlockCondition { [Min(1)] public int playerLevel = 1; [Min(0), Tooltip("지금까지 음료를 낸 손님 수")] public int served; }

    [Serializable]
    public class RegularDialogue
    {
        [Tooltip("인사말. 지금 단계에서 쓸 수 있는 것 중 가장 높은 단계의 것을 쓴다.")] public List<LevelLine> greetings = new List<LevelLine>();
        [Tooltip("특별 대사. 해금되면 인사 대신 가끔 말한다.")] public List<LevelLine> specials = new List<LevelLine>();
        [TextArea(1, 3)] public string favorite, happy, sad, timeout, leave;
        public List<RegularStory> stories = new List<RegularStory>();
        public SpecialOrder specialOrder = new SpecialOrder();
    }

    /// <summary>단골 한 명의 기본 설정. 플레이하며 쌓이는 기록은 RegularSave에 따로 저장한다.</summary>
    [CreateAssetMenu(menuName = "Rose Cafe/Regular Customer")]
    public class RegularCustomerData : ScriptableObject
    {
        [Header("소개")]
        public string customerId;
        public string characterName;
        public string species;
        [TextArea(1, 3)] public string personality;
        public GameObject characterPrefab;
        public Sprite profileImage;
        [Tooltip("아직 만나지 못했을 때 도감에 보이는 그림자")] public Sprite silhouette;
        [Header("취향")]
        [Tooltip("음료 id: americano, latte, yuja, cocoa, chamomile, barley")] public string favoriteMenu;
        [Range(0, 1), Tooltip("오늘 기분이 선호 메뉴에 맞을 확률. 나머지는 아무 음료나.")] public float favoriteChance = .35f;
        [Tooltip("아직 마셔 보지 않은 메뉴부터 찾는다")] public bool lovesNewMenu;
        [Header("등장")]
        [Min(0), Tooltip("등장 비율. 일반 손님 비율(RegularSettings) 80과 견준 값: 4면 4%")] public float spawnWeight = 4;
        [Min(0), Tooltip("친밀도 100일 때 등장 비율이 늘어나는 정도 (1이면 두 배)")] public float friendVisitBonus;
        [Min(0), Tooltip("다녀간 뒤 다시 올 수 있을 때까지 (실제 시간, 초)")] public float visitCooldown = 90;
        public UnlockCondition unlockCondition = new UnlockCondition();
        [Header("성격")]
        [Min(.1f), Tooltip("기다려 주는 시간 배수")] public float patienceMultiplier = 1;
        [Min(0), Tooltip("친밀도가 오를 때의 배수")] public float affinityMultiplier = 1;
        [Range(.4f, 2), Tooltip("걷는 속도 배수")] public float moveSpeedMultiplier = 1;
        [Header("대사")]
        public RegularDialogue dialogue = new RegularDialogue();
    }
}
