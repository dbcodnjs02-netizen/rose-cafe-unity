using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace RoseCafe.Tests
{
    public class SaveAndDataTests
    {
        string path;
        [SetUp] public void SetUp() { path = Path.Combine(Path.GetTempPath(), "rosecafe_edit_test.json"); Clean(); }
        [TearDown] public void Clean() { foreach (var p in new[] { path, path + ".broken", path + ".tmp" }) if (File.Exists(p)) File.Delete(p); }

        [Test] public void 저장한_내용을_그대로_읽는다()
        {
            var s = new SaveService(path);
            Assert.IsNull(s.Load());
            var d = new SaveData { layoutId = "cafe_13py", player = new PlayerSave { level = 3, experience = 7, gold = 55, gems = 2 } };
            d.furniture.Add(new FurnitureSave { id = "chair", x = 4, y = 2, rotation = 3 });
            Assert.IsTrue(s.Save(d)); Assert.IsTrue(s.Save(d), "덮어쓰기");
            var r = s.Load();
            Assert.AreEqual(JsonUtility.ToJson(d), JsonUtility.ToJson(r));
        }

        [Test] public void 버전1_세이브는_책_기록_없이_그대로_읽힌다()
        {
            File.WriteAllText(path, "{\"version\":1,\"player\":{\"level\":2,\"experience\":5,\"gold\":900,\"gems\":20},\"layoutId\":\"cafe_13py\",\"furniture\":[{\"id\":\"table\",\"x\":3,\"y\":4,\"rotation\":1}],\"owned\":[{\"id\":\"table\",\"count\":2}]}");
            var d = new SaveService(path).Load();
            Assert.AreEqual(1, d.version);
            Assert.AreEqual((2, 900, "table", 3), (d.player.level, d.player.gold, d.furniture[0].id, d.furniture[0].x));
            CollectionAssert.IsEmpty(d.books);
            Assert.IsFalse(d.hasRun);
            Assert.AreEqual(SaveData.CurrentVersion, new SaveData().version, "다시 저장하면 새 버전으로 쓴다");
        }

        [Test] public void 깨진_세이브는_보관하고_새로_시작한다()
        {
            File.WriteAllText(path, "{ 깨짐");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("세이브를 읽지 못해"));
            Assert.IsNull(new SaveService(path).Load());
            Assert.AreEqual("{ 깨짐", File.ReadAllText(path + ".broken"));
        }

        [Test] public void 목록의_데이터가_모두_채워져_있다()
        {
            var c = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/RoseCafe/Data/GameCatalog.asset");
            CollectionAssert.AreEquivalent(new[] { "table", "chair", "counter", "coffee_machine" }, c.furniture.Select(f => f.id));
            foreach (var f in c.furniture) { Assert.NotNull(f.prefab, f.id); Assert.NotNull(f.icon, f.id); }
            CollectionAssert.AreEquivalent(new[] { "bistro", "florist", "gelateria", "coffeeshop" }, c.shops.Select(s => s.id));
            foreach (var s in c.shops) Assert.NotNull(s.prefab, s.id);
            Assert.AreEqual(4, c.blocks[0].prefab.GetComponent<MapBlock>().Lots.Count);
        }

        [Test] public void 가구_모델은_차지하는_칸_안에_들어간다()
        {
            var c = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/RoseCafe/Data/GameCatalog.asset");
            foreach (var f in c.furniture)
            {
                var b = f.prefab.GetComponentInChildren<MeshRenderer>().bounds;
                Assert.LessOrEqual(b.size.x, f.size.x * .68f + .001f, f.id);
                Assert.LessOrEqual(b.size.z, f.size.y * .68f + .001f, f.id);
                Assert.AreEqual(0, b.min.y, .005f, f.id);
            }
        }
    }
}
