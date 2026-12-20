using UnityEngine;

namespace RoseCafe
{
    /// <summary>주변 상점 한 종류. 프리팹의 정면은 -Z, 원점은 바닥 가운데다.</summary>
    [CreateAssetMenu(menuName = "Rose Cafe/Shop Building")]
    public class ShopDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public GameObject prefab;
    }
}
