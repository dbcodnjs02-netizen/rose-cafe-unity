using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>게임이 쓰는 모든 데이터 에셋의 목록.</summary>
    [CreateAssetMenu(menuName = "Rose Cafe/Game Catalog")]
    public class GameCatalog : ScriptableObject
    {
        public PlayerStartData playerStart;
        public List<CafeLayoutDefinition> layouts = new List<CafeLayoutDefinition>();
        public List<FurnitureDefinition> furniture = new List<FurnitureDefinition>();
        public List<ShopDefinition> shops = new List<ShopDefinition>();
        public List<MapBlockDefinition> blocks = new List<MapBlockDefinition>();
        public List<BookDefinition> books = new List<BookDefinition>();
        public StoryArt storyArt;
        public RegularSettings regularSettings;
        public List<RegularCustomerData> regulars = new List<RegularCustomerData>();
        public List<CharacterDefinition> characters = new List<CharacterDefinition>();

        public FurnitureDefinition FindFurniture(string id) => furniture.Find(f => f && f.id == id);
        public ShopDefinition FindShop(string id) => shops.Find(s => s && s.id == id);
        public CafeLayoutDefinition FindLayout(string id) => layouts.Find(l => l && l.id == id);
    }
}
