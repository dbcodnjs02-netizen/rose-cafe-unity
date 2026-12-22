using UnityEngine;

namespace RoseCafe
{
    public enum FurnitureCategory { Table, Seat, Counter, Machine, Decoration }

    /// <summary>가구 한 종류. 새 가구는 이 에셋을 하나 만들어 GameCatalog에 넣으면 된다.</summary>
    [CreateAssetMenu(menuName = "Rose Cafe/Furniture")]
    public class FurnitureDefinition : ScriptableObject
    {
        [Tooltip("저장 파일에 적히는 이름. 출시 뒤에는 바꾸지 않는다.")]
        public string id;
        public string displayName;
        public FurnitureCategory category;
        [Tooltip("회전하지 않았을 때 차지하는 칸 (가로 x, 세로 z)")]
        public Vector2Int size = Vector2Int.one;
        public GameObject prefab;
        public Sprite icon;
        [Tooltip("옆 칸 하나 이상이 출입구와 이어져야 놓을 수 있다.")]
        public bool needsAccess = true;
        [Tooltip("새 게임에서 보관함에 들어 있는 개수")]
        [Min(0)] public int startingStock = 1;
        [Tooltip("상점 가격 (코인)")]
        [Min(0)] public int price;
        [Header("레벨 해금")]
        [Min(1), Tooltip("이 레벨부터 상점에서 살 수 있다")] public int unlockLevel = 1;
        [Min(0), Tooltip("처음 열렸을 때 가질 수 있는 개수")] public int baseLimit = 1;
        [Min(0), Tooltip("레벨이 하나 오를 때마다 더 가질 수 있는 개수")] public int limitPerLevel;
        [Min(0), Tooltip("아무리 레벨이 높아도 이만큼까지")] public int maxOwned = 1;
    }
}
