using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>맵 블록 프리팹의 맨 위 컴포넌트. 안에 있는 건물 자리를 알고 있다.</summary>
    public class MapBlock : MonoBehaviour
    {
        [SerializeField] List<BuildingLot> lots = new List<BuildingLot>();
        public IReadOnlyList<BuildingLot> Lots => lots;
        public void CollectLots() { lots.Clear(); GetComponentsInChildren(true, lots); }
    }
}
