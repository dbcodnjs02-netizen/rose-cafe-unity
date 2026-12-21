using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    [Serializable]
    public class AffinityLevel
    {
        [Range(0, 100)] public int from;
        public string title;
        [Min(0), Tooltip("이 단계에서 단골이 내는 돈이 늘어나는 비율 (0.05 = 5%)")] public float coinBonus;
        [Header("처음 이 단계가 되었을 때 한 번 주는 선물")]
        public string rewardName;
        [Min(0)] public int gold, gems;
    }

    /// <summary>단골 모두에게 적용되는 규칙: 등장 비율, 친밀도 변화, 단계와 선물</summary>
    [CreateAssetMenu(menuName = "Rose Cafe/Regular Settings")]
    public class RegularSettings : ScriptableObject
    {
        [Header("등장")]
        [Min(0), Tooltip("일반 손님 전체의 비율. 단골의 비율은 각 단골 에셋의 Spawn Weight.")] public float normalWeight = 80;
        [Header("기다리는 시간 (초, 0이면 끝없이 기다린다)")]
        [Min(0)] public float regularPatience = 90;
        [Min(0)] public float normalPatience;
        [Header("친밀도 변화")]
        public int orderDone = 2;
        public int favoriteBonus = 3, satisfiedBonus = 2, orderFailed = -2, timedOut = -3;
        [Header("단계")]
        public List<AffinityLevel> levels = new List<AffinityLevel>();
        [Range(1, 6), Tooltip("이 단계부터 도감에 선호 메뉴를 보여 준다")] public int favoriteRevealLevel = 2;
        [Range(0, 1), Tooltip("해금된 특별 대사를 인사 대신 말할 확률")] public float specialLineChance = .4f;

        /// <summary>친밀도의 단계 (1부터)</summary>
        public int LevelOf(int affinity)
        {
            int l = 1;
            for (int i = 0; i < levels.Count; i++) if (affinity >= levels[i].from) l = i + 1;
            return l;
        }
        public AffinityLevel Info(int level) => levels[Mathf.Clamp(level, 1, levels.Count) - 1];
    }
}
