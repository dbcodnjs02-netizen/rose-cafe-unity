using UnityEngine;

namespace RoseCafe
{
    public enum CharacterRole { Player, Customer, Staff }

    /// <summary>손님·직원 종류를 적을 자리. 지금은 구조만 있고 만들어 둔 데이터는 없다.</summary>
    [CreateAssetMenu(menuName = "Rose Cafe/Character")]
    public class CharacterDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public CharacterRole role;
        public GameObject prefab;
        [Min(.1f)] public float walkSpeed = 1.4f;
    }
}
