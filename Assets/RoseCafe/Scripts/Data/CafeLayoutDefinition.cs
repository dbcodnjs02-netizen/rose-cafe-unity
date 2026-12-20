using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    public enum GridZone { Outside, Floor, Wall, Entrance, Stairs, Terrace }

    [Serializable]
    public struct ZoneRect
    {
        public GridZone zone;
        public RectInt cells;
        public ZoneRect(GridZone zone, int x, int y, int w, int h) { this.zone = zone; cells = new RectInt(x, y, w, h); }
    }

    /// <summary>
    /// 매장 한 단계의 바닥 모양. 매장을 넓힐 때는 새 에셋을 만들고 CafeRoom.ApplyLayout에 넘긴다.
    /// 칸 (0,0)은 기준점에 고정되어 있고 음수 칸도 쓸 수 있어, 넓혀도 기존 가구 좌표가 그대로 유지된다.
    /// </summary>
    [CreateAssetMenu(menuName = "Rose Cafe/Cafe Layout")]
    public class CafeLayoutDefinition : ScriptableObject
    {
        public string id = "cafe_13py";
        public int level = 1;
        public float areaPyeong = 13f;
        public float cellSize = 0.68f;
        [Tooltip("칸 (0,0)의 왼쪽 아래 모서리 (CafeRoom 기준)")]
        public Vector3 origin;
        [Tooltip("뒤에 적은 영역이 앞의 영역을 덮는다.")]
        public List<ZoneRect> zones = new List<ZoneRect>();
        [Tooltip("이 단계에서 쓸 건물 프리팹 (비우면 지금 건물을 그대로 쓴다)")]
        public GameObject shellPrefab;
    }
}
