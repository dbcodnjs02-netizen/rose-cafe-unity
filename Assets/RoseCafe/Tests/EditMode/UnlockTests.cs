using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RoseCafe.Tests
{
    /// <summary>레벨이 오르면 열리는 음료, 가구, 단골</summary>
    public class UnlockTests
    {
        static GameCatalog Catalog => AssetDatabase.LoadAssetAtPath<GameCatalog>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:GameCatalog")[0]));

        [Test] public void 음료마다_그림과_모형과_열리는_레벨이_있다()
        {
            var c = Catalog;
            CollectionAssert.AreEquivalent(CafeMenu.Drinks.Select(d => d.id), c.drinks.Select(d => d.id));
            Assert.IsTrue(c.drinks.All(d => d.icon && d.model && d.unlockLevel >= 1));
            Assert.AreEqual(c.drinks.Count, c.drinks.Select(d => d.icon).Distinct().Count(), "그림이 서로 다르다");
        }

        [Test] public void 레벨이_오르면_메뉴가_늘고_끝에는_모두_열린다()
        {
            var c = Catalog; int before = 0;
            for (int l = 1; l <= Unlocks.LastLevel(c); l++) { int n = Unlocks.Menu(c, l).Count; Assert.GreaterOrEqual(n, before); before = n; }
            Assert.Greater(Unlocks.Menu(c, 1).Count, 0); Assert.Less(Unlocks.Menu(c, 1).Count, CafeMenu.Drinks.Count);
            Assert.AreEqual(CafeMenu.Drinks.Count, before);
        }

        [Test] public void 가구는_레벨만큼만_가질_수_있다()
        {
            var c = Catalog; var table = c.FindFurniture("table"); var chair = c.FindFurniture("chair");
            Assert.AreEqual(0, Unlocks.Limit(table, table.unlockLevel - 1)); Assert.Greater(Unlocks.Limit(table, table.unlockLevel), 0);
            Assert.AreEqual(chair.startingStock, Unlocks.Limit(chair, 1)); Assert.Greater(Unlocks.Limit(chair, 2), 2);
            foreach (var f in c.furniture) { Assert.AreEqual(f.maxOwned, Unlocks.Limit(f, 99)); Assert.LessOrEqual(f.startingStock, Unlocks.Limit(f, 1), f.id); }
        }

        [Test] public void 단골은_좋아하는_음료가_열린_뒤에_온다()
        {
            var c = Catalog;
            foreach (var r in c.regulars) Assert.GreaterOrEqual(r.unlockCondition.playerLevel, c.DrinkLevel(r.favoriteMenu), r.characterName);
            Assert.IsTrue(c.regulars.Any(r => r.unlockCondition.playerLevel == 1));
        }

        [Test] public void 이미_만난_단골은_레벨이_모자라도_계속_온다()
        {
            var c = Catalog; var wolf = c.regulars.Find(r => r.customerId == "wolf");
            Assert.IsFalse(new RegularBook(c.regularSettings, new[] { wolf }, null).CanVisit(wolf, 1, 0));
            var met = new RegularBook(c.regularSettings, new[] { wolf }, null); met.Record(wolf).visits = 1;
            Assert.IsTrue(met.CanVisit(wolf, 1, 0));
        }

        [Test] public void 단골은_열리지_않은_음료를_바라지_않는다()
        {
            var c = Catalog; var rnd = new System.Random(5); var menu = Unlocks.Menu(c, 1);
            foreach (var who in c.regulars) for (int i = 0; i < 200; i++)
                CollectionAssert.Contains(menu.Select(d => d.id), RegularTalk.Make(who, new RegularSave { id = who.customerId }, c.books, _ => null, rnd, menu).drinkId);
        }

        [Test] public void 경험치가_한꺼번에_들어와도_레벨마다_알린다()
        {
            var p = new PlayerProfile(ScriptableObject.CreateInstance<PlayerStartData>(), null); var seen = new System.Collections.Generic.List<int>();
            p.LeveledUp += seen.Add; p.AddExperience(99); CollectionAssert.IsEmpty(seen);
            p.AddExperience(151); CollectionAssert.AreEqual(new[] { 2, 3 }, seen); Assert.AreEqual((3, 0), (p.Level, p.Experience));
        }
    }
}
