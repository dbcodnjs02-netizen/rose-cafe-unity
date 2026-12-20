using UnityEngine;

namespace RoseCafe
{
    /// <summary>상점이 들어설 자리. definition을 바꾸면 건물이 바뀐다.</summary>
    public class BuildingLot : MonoBehaviour
    {
        [SerializeField] ShopDefinition definition;
        [SerializeField] GameObject building;

        public ShopDefinition Definition => definition;
        public GameObject Building => building;

        public void SetShop(ShopDefinition value)
        {
            if (building) Remove(building);
            definition = value;
            building = value && value.prefab ? Create(value.prefab) : null;
        }

        GameObject Create(GameObject prefab)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) return (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, transform);
#endif
            return Instantiate(prefab, transform, false);
        }

        static void Remove(GameObject go) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }
    }
}
