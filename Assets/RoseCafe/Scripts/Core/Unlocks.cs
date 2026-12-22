using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>
    /// 레벨이 오르면 열리는 것: 음료(GameCatalog.drinks), 가구(FurnitureDefinition.unlockLevel과 살 수 있는 개수), 단골(unlockCondition.playerLevel).
    /// 수치는 모두 에셋에 있고 여기서는 읽기만 한다.
    /// </summary>
    public static class Unlocks
    {
        public struct Item { public string name; public Sprite icon; }

        /// <summary>이 레벨에서 가질 수 있는 가구 수. 아직 열리지 않았으면 0.</summary>
        public static int Limit(FurnitureDefinition f, int level) =>
            level < f.unlockLevel ? 0 : Mathf.Min(f.maxOwned, f.baseLimit + (level - f.unlockLevel) * f.limitPerLevel);

        /// <summary>지금 만들 수 있는 음료</summary>
        public static List<Drink> Menu(GameCatalog catalog, int level) => CafeMenu.Drinks.Where(d => level >= catalog.DrinkLevel(d.id)).ToList();

        /// <summary>이 레벨이 되면 새로 열리는 것 (처음부터 가진 가구는 뺀다)</summary>
        public static List<Item> At(GameCatalog catalog, int level)
        {
            var list = new List<Item>();
            foreach (var d in CafeMenu.Drinks) if (catalog.DrinkLevel(d.id) == level) list.Add(new Item { name = d.name, icon = catalog.DrinkIcon(d.id) });
            foreach (var f in catalog.furniture)
            {
                int more = Limit(f, level) - Limit(f, level - 1);
                if (more > 0 && !(level == 1 && f.startingStock > 0)) list.Add(new Item { name = f.unlockLevel == level ? f.displayName : $"{f.displayName} +{more}", icon = f.icon });
            }
            foreach (var r in catalog.regulars) if (r.unlockCondition.playerLevel == level) list.Add(new Item { name = "단골 " + r.characterName, icon = r.profileImage });
            return list;
        }

        /// <summary>무언가 열리는 마지막 레벨</summary>
        public static int LastLevel(GameCatalog catalog) => Enumerable.Range(1, 30).Last(l => At(catalog, l).Count > 0);
    }
}
