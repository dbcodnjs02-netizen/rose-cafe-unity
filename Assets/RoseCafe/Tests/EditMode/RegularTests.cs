using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RoseCafe.Tests
{
    /// <summary>시작 가구, 음료 메뉴, 단골의 고민과 추천 판정</summary>
    public class RegularTests
    {
        List<BookDefinition> books;
        Dictionary<string, BookRecord> shelf;

        static BookDefinition Load(string id)
        {
            var b = ScriptableObject.CreateInstance<BookDefinition>();
            JsonUtility.FromJsonOverwrite(File.ReadAllText(Path.Combine(Application.dataPath, "RoseCafe/Data/Books", id + ".json")), b);
            return b;
        }
        [SetUp] public void SetUp() { books = new List<BookDefinition> { Load("unsu"), Load("oz") }; shelf = new Dictionary<string, BookRecord>(); }

        BookRecord Rec(BookDefinition b) => shelf.TryGetValue(b.id, out var r) ? r : null;
        BookDefinition Find(string id) => books.Find(b => b.id == id);
        void Own(string id, int level = 1) => shelf[id] = new BookRecord { bookId = id, level = level, scenes = Find(id).scenes.Where(s => !s.hidden).Select(s => s.id).Take(3).ToList(), emotions = Find(id).emotions.Take(2).ToList() };
        static GameCatalog Catalog => AssetDatabase.LoadAssetAtPath<GameCatalog>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:GameCatalog")[0]));
        RegularAsk Ask(int seed) { var all = Catalog.regulars; var who = all[seed % all.Count]; return RegularTalk.Make(who, new RegularSave { id = who.customerId }, books, Rec, new System.Random(seed)); }
        RecommendResult Judge(RegularAsk a, string book, string drink) => RegularTalk.Judge(a, book, drink, Find, id => Rec(Find(id))?.level ?? 0, 100);

        [Test] public void 처음에는_의자2_테이블1_커피머신1_카운터1()
        {
            var c = Catalog;
            CollectionAssert.AreEquivalent(new[] { "chair2", "table1", "coffee_machine1", "counter1" }, c.furniture.Where(f => f.startingStock > 0).Select(f => f.id + f.startingStock));
        }

        [Test] public void 음료와_기분은_하나씩만_짝이다()
        {
            var moods = CafeMenu.Drinks.SelectMany(d => d.moods).ToList();
            Assert.AreEqual(moods.Count, moods.Distinct().Count());
            Assert.AreEqual(CafeMenu.Drinks.Count, CafeMenu.Drinks.Select(d => d.id).Distinct().Count());
        }

        [Test] public void 서가가_비었으면_정직하게_말하는_것이_정답이다()
        {
            for (int i = 0; i < 40; i++)
            {
                var a = Ask(i);
                Assert.IsNull(a.wantBookId); Assert.IsEmpty(a.options); Assert.IsNotEmpty(a.clue);
                Assert.AreEqual(RecommendKind.Honest, Judge(a, null, a.drinkId).book);
            }
        }

        [Test] public void 단서는_직접_본_장면과_얻은_감정에서만_나온다()
        {
            Own("unsu"); Own("oz");
            var kinds = new HashSet<string>();
            for (int i = 0; i < 200; i++)
            {
                var a = Ask(i); kinds.Add(a.clueKind);
                var rec = shelf[a.wantBookId]; // 둘 다 가졌으니 없는 책을 찾지 않는다
                if (a.clueKind == "scene") CollectionAssert.Contains(rec.scenes, a.sceneId);
                else Assert.IsTrue(Find(a.wantBookId).emotionAsks.Single(p => p.line == a.clue).pair.Split('+').All(rec.emotions.Contains));
                CollectionAssert.Contains(CafeMenu.FindDrink(a.drinkId).moods, a.moodLine);
            }
            Assert.AreEqual(2, kinds.Count);
        }

        [Test] public void 책이_하나면_가끔_없는_책을_찾는다()
        {
            Own("unsu");
            var asks = Enumerable.Range(0, 200).Select(Ask).ToList();
            int strangers = asks.Count(a => a.wantBookId == null);
            Assert.That(strangers, Is.InRange(15, 75));
            Assert.IsTrue(asks.Where(a => a.wantBookId == null).All(a => a.sourceBookId == "oz"));
            var s = asks.First(a => a.wantBookId == null);
            Assert.AreEqual(RecommendKind.Miss, Judge(s, "unsu", s.drinkId).book);
        }

        [Test] public void 책과_음료를_따로_판정한다()
        {
            Own("unsu", 2); Own("oz");
            var a = Enumerable.Range(0, 200).Select(Ask).First(x => x.wantBookId == "unsu");
            var wrong = CafeMenu.Drinks.First(d => d.id != a.drinkId); var right = CafeMenu.FindDrink(a.drinkId);
            var both = Judge(a, "unsu", right.id);
            Assert.AreEqual(150 + 30 + right.price, both.coins); Assert.AreEqual(70, both.xp);
            var bookOnly = Judge(a, "unsu", wrong.id);
            Assert.AreEqual(150 + wrong.price, bookOnly.coins); Assert.IsFalse(bookOnly.drink); Assert.AreEqual(60, bookOnly.xp);
            var drinkOnly = Judge(a, "oz", right.id);
            Assert.AreEqual(RecommendKind.Miss, drinkOnly.book); Assert.AreEqual(30 + right.price, drinkOnly.coins); Assert.AreEqual(10, drinkOnly.xp);
            var none = Judge(a, null, wrong.id);
            Assert.AreEqual(RecommendKind.Miss, none.book); Assert.AreEqual(wrong.price, none.coins); Assert.AreEqual(0, none.xp);
        }

        [Test] public void 예전_세이브에는_단골_기록이_없어도_읽힌다()
        {
            var d = JsonUtility.FromJson<SaveData>("{\"version\":3,\"nickname\":\"채원\"}");
            Assert.NotNull(d.regulars); Assert.IsEmpty(d.regulars); Assert.AreEqual(0, d.served);
        }
    }
}
