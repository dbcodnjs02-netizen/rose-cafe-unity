using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>음료의 그림과 모형, 메뉴에 열리는 레벨</summary>
    [System.Serializable]
    public class DrinkArt { public string id; [Min(1)] public int unlockLevel = 1; public Sprite icon; public GameObject model; }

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
        public List<DrinkArt> drinks = new List<DrinkArt>();
        public List<CharacterDefinition> characters = new List<CharacterDefinition>();

        public FurnitureDefinition FindFurniture(string id) => furniture.Find(f => f && f.id == id);
        public DrinkArt FindDrink(string id) => drinks.Find(d => d.id == id);
        public Sprite DrinkIcon(string id) => FindDrink(id)?.icon;
        public int DrinkLevel(string id) => FindDrink(id)?.unlockLevel ?? 1;
        public ShopDefinition FindShop(string id) => shops.Find(s => s && s.id == id);
        public CafeLayoutDefinition FindLayout(string id) => layouts.Find(l => l && l.id == id);
    }
}
