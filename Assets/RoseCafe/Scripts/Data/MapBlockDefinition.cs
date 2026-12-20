using UnityEngine;

namespace RoseCafe
{
    /// <summary>맵 한 블록. WorldMap이 coordinate * blockSize 위치에 프리팹을 놓는다.</summary>
    [CreateAssetMenu(menuName = "Rose Cafe/Map Block")]
    public class MapBlockDefinition : ScriptableObject
    {
        public string id;
        public Vector2Int coordinate;
        public GameObject prefab;
        [Tooltip("이 블록이 열렸을 때 카메라가 갈 수 있는 범위 (블록 원점 기준 x, z)")]
        public Rect cameraBounds;
        public bool unlockedAtStart;
    }
}
