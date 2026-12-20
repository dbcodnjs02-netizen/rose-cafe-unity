using UnityEngine;

namespace RoseCafe
{
    [CreateAssetMenu(menuName = "Rose Cafe/Player Start Data")]
    public class PlayerStartData : ScriptableObject
    {
        [Min(1)] public int level = 1;
        [Min(0)] public int experience;
        [Min(0)] public int gold = 1000;
        [Min(0)] public int gems = 20;
        [Tooltip("레벨 n에서 다음 레벨까지 필요한 경험치 = 기본값 + (n-1) * 증가량")]
        [Min(1)] public int baseExperience = 100;
        [Min(0)] public int experienceStep = 50;

        public int ExperienceToNext(int level) => baseExperience + Mathf.Max(0, level - 1) * experienceStep;
    }
}
