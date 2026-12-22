using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RoseCafe.Tests
{
    /// <summary>동물 단골: 데이터와 프리팹, 등장 비율, 친밀도와 해금, 저장</summary>
    public class RegularSystemTests
    {
        static readonly string[] Ids = { "bear", "cat", "fox", "wolf", "puppy" };
        static readonly string[] Drinks = { "cocoa", "latte", "yuja", "chamomile", "barley" };
        static GameCatalog Catalog => AssetDatabase.LoadAssetAtPath<GameCatalog>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:GameCatalog")[0]));
        long now;
        RegularBook Book(SaveData d = null) => new RegularBook(Catalog.regularSettings, Catalog.regulars, d) { Now = () => now };
        [SetUp] public void SetUp() => now = 1_800_000_000;

        [Test] public void 단골_다섯의_데이터가_빠짐없이_채워져_있다()
        {
            CollectionAssert.AreEqual(Ids, Catalog.regulars.Select(r => r.customerId));
            CollectionAssert.AreEqual(new[] { "모카", "치즈", "루비", "루카", "보리" }, Catalog.regulars.Select(r => r.characterName));
            CollectionAssert.AreEqual(Drinks, Catalog.regulars.Select(r => r.favoriteMenu));
            foreach (var r in Catalog.regulars)
            {
                Assert.NotNull(CafeMenu.FindDrink(r.favoriteMenu)); Assert.NotNull(r.characterPrefab); Assert.NotNull(r.profileImage); Assert.NotNull(r.silhouette);
                Assert.IsNotEmpty(r.personality); Assert.AreEqual(4, r.spawnWeight); Assert.Greater(r.visitCooldown, 0);
                var d = r.dialogue;
                foreach (var t in new[] { d.favorite, d.happy, d.sad, d.timeout, d.leave, d.specialOrder.line }) Assert.IsNotEmpty(t, r.characterName);
                Assert.AreEqual(1, d.greetings.Min(g => g.minLevel), "처음부터 할 말이 있다"); Assert.GreaterOrEqual(d.stories.Count, 2);
            }
            var ids = Catalog.regulars.SelectMany(r => r.dialogue.greetings.Concat(r.dialogue.specials).Select(l => l.id).Concat(r.dialogue.stories.Select(s => s.id))).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count(), "해금 id가 겹치지 않는다");
        }

        [Test] public void 프리팹은_토끼와_같은_뼈대_위에_있고_바닥에_선다()
        {
            var rabbit = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RoseCafe/Prefabs/Characters/Rabbit_Vanilla.prefab").GetComponent<AnimalBody>();
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RoseCafe/Prefabs/Characters/Customer_Base.prefab");
            foreach (var r in Catalog.regulars)
            {
                Assert.AreEqual(basePrefab, PrefabUtility.GetCorrespondingObjectFromSource(r.characterPrefab), r.characterName);
                var go = Object.Instantiate(r.characterPrefab);
                try
                {
                    var b = go.GetComponent<AnimalBody>(); var mesh = new Mesh(); b.Body.BakeMesh(mesh, true);
                    var ys = mesh.vertices.Select(v => b.Body.transform.TransformPoint(v)).ToList();
                    Assert.AreEqual(Vector3.one, go.transform.localScale);
                    Assert.AreEqual(0, ys.Min(v => v.y), .004f, r.characterName + " 발바닥"); Assert.AreEqual(0, (ys.Min(v => v.x) + ys.Max(v => v.x)) / 2, .06f, r.characterName + " 가운데");
                    Assert.Greater(b.HeadHeight, ys.Max(v => v.y)); Assert.Less(b.HeadHeight, ys.Max(v => v.y) + .1f, r.characterName + " 말풍선 자리");
                    // 폭은 털 부분만 잰다 (가는 수염은 옆 칸으로 조금 나가도 된다)
                    var fur = mesh.GetIndices(0).Select(i => ys[i].x).ToList(); float width = fur.Max() - fur.Min();
                    TestContext.WriteLine($"{r.characterName} 폭 {width * 1.25f:F2}m, 키 {ys.Max(v => v.y) * 1.25f:F2}m (매장 안 크기)");
                    Assert.Less(width * 1.25f, .68f, r.characterName + ": 칸 하나에 들어간다");
                    var bones = go.GetComponentsInChildren<Transform>().ToLookup(t => t.name);
                    foreach (var n in new[] { "Head", "Ear.L", "Ear.R", "Arm.L", "Arm.R", "Foot.L", "Foot.R", "Tail.01" }) Assert.AreEqual(1, bones[n].Count(), r.characterName + " " + n);
                    Assert.Greater(bones["Head"].First().position.z, bones["Tail.01"].First().position.z, "+Z를 본다");
                    Assert.IsFalse(b.Animator.applyRootMotion); Assert.AreEqual(0, go.GetComponentsInChildren<Collider>(true).Length);
                    var over = (AnimatorOverrideController)b.Animator.runtimeAnimatorController;
                    Assert.AreEqual(rabbit.Animator.runtimeAnimatorController, over.runtimeAnimatorController, "Animator는 하나를 함께 쓴다");
                    var list = new List<KeyValuePair<AnimationClip, AnimationClip>>(); over.GetOverrides(list);
                    Assert.AreEqual(9, list.Count); Assert.IsTrue(list.All(kv => kv.Value), "아홉 동작이 모두 자기 것");
                    foreach (var kv in list) Assert.AreEqual(new[] { "Idle", "Walk", "Wait", "Sit" }.Contains(kv.Value.name), kv.Value.isLooping, kv.Value.name);
                    var coat = b.Body.sharedMaterials[0];
                    Assert.AreEqual("Universal Render Pipeline/Lit", coat.shader.name); 
                    var import = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(coat.GetTexture("_BaseMap"))); import.GetSourceTextureWidthAndHeight(out int w, out _);
                    Assert.AreEqual((2048, 2048, 1024), (w, import.maxTextureSize, import.GetPlatformTextureSettings("WebGL").maxTextureSize), "원본 2048, 웹만 1024");
                    Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On, b.Body.shadowCastingMode);
                }
                finally { Object.DestroyImmediate(go); }
            }
            Assert.AreEqual(5, Catalog.regulars.Select(r => r.characterPrefab.GetComponent<AnimalBody>().Body.sharedMesh).Distinct().Count());
        }

        [Test] public void 일반_손님_80_단골_4씩_나온다()
        {
            var b = Book(); var r = new System.Random(3); var n = new Dictionary<string, int> { [""] = 0 };
            for (int i = 0; i < 100000; i++) { var who = b.Pick(r.NextDouble(), _ => true); var k = who ? who.customerId : ""; n[k] = n.TryGetValue(k, out var c) ? c + 1 : 1; }
            Assert.AreEqual(80000, n[""], 500);
            foreach (var id in Ids) Assert.AreEqual(4000, n[id], 250, id);
        }

        [Test] public void 와_있는_단골_차례면_일반_손님이_오고_다른_단골_확률은_그대로다()
        {
            var b = Book(); var bear = b.Find("bear"); var r = new System.Random(5); int normal = 0, cat = 0;
            for (int i = 0; i < 100000; i++) { var who = b.Pick(r.NextDouble(), x => x != bear); Assert.AreNotEqual(bear, who); if (!who) normal++; else if (who.customerId == "cat") cat++; }
            Assert.AreEqual(84000, normal, 500); Assert.AreEqual(4000, cat, 250);
        }

        [Test] public void 다녀간_뒤에는_쿨타임이_지나야_다시_온다()
        {
            var b = Book(); var fox = b.Find("fox");
            Assert.IsTrue(b.CanVisit(fox, fox.unlockCondition.playerLevel, 0));
            b.Arrive(fox); now += 40; b.Depart(fox);
            Assert.IsFalse(b.CanVisit(fox, fox.unlockCondition.playerLevel, 0));
            now += Mathf.CeilToInt(fox.visitCooldown) - 1; Assert.IsFalse(b.CanVisit(fox, fox.unlockCondition.playerLevel, 0));
            now += 1; Assert.IsTrue(b.CanVisit(fox, fox.unlockCondition.playerLevel, 0));
            now -= 100000; Assert.IsTrue(b.CanVisit(fox, fox.unlockCondition.playerLevel, 0), "시계를 되돌려도 갇히지 않는다");
        }

        [Test] public void 해금_조건을_채워야_찾아온다()
        {
            var who = Object.Instantiate(Catalog.regulars[0]); who.unlockCondition = new UnlockCondition { playerLevel = 3, served = 10 };
            var b = new RegularBook(Catalog.regularSettings, new[] { who }, null);
            Assert.IsFalse(b.CanVisit(who, 2, 10)); Assert.IsFalse(b.CanVisit(who, 3, 9)); Assert.IsTrue(b.CanVisit(who, 3, 10));
        }

        [Test] public void 친밀도는_정한_만큼_변하고_0과_100을_넘지_않는다()
        {
            var b = Book(); var bear = b.Find("bear"); var puppy = b.Find("puppy"); b.Arrive(bear); b.Arrive(puppy);
            Assert.AreEqual(2, b.Settle(bear, VisitOutcome.Done).Delta);
            Assert.AreEqual(5, b.Settle(bear, VisitOutcome.Done, true).Delta);
            Assert.AreEqual(7, b.Settle(bear, VisitOutcome.Done, true, true).Delta);
            Assert.AreEqual(-2, b.Settle(bear, VisitOutcome.Failed, true).Delta);
            Assert.AreEqual(-3, b.Settle(bear, VisitOutcome.TimedOut).Delta);
            Assert.AreEqual(3, b.Record(bear).orders, "실패와 시간 초과는 주문으로 세지 않는다");
            Assert.AreEqual(3, b.Settle(puppy, VisitOutcome.Done).Delta, "보리는 1.5배"); Assert.AreEqual(-3, b.Settle(puppy, VisitOutcome.TimedOut).Delta);
            Assert.AreEqual(0, b.Settle(puppy, VisitOutcome.TimedOut).after);
            for (int i = 0; i < 40; i++) b.Settle(bear, VisitOutcome.Done, true, true);
            Assert.AreEqual(100, b.Record(bear).affinity);
        }

        [Test] public void 단계는_20마다_오르고_선물과_해금은_한_번씩이다()
        {
            var s = Catalog.regularSettings;
            var expect = new[] { (0, 1, "첫 방문 손님"), (19, 1, "첫 방문 손님"), (20, 2, "안면 있는 손님"), (39, 2, "안면 있는 손님"), (40, 3, "단골손님"), (60, 4, "친한 단골손님"), (80, 5, "특별한 단골손님"), (99, 5, "특별한 단골손님"), (100, 6, "소중한 친구") };
            foreach (var (a, l, t) in expect) { Assert.AreEqual(l, s.LevelOf(a), a.ToString()); Assert.AreEqual(t, s.Info(l).title); }

            var b = Book(); var wolf = b.Find("wolf"); b.Arrive(wolf); var rec = b.Record(wolf);
            CollectionAssert.AreEqual(new[] { "wolf_hi1" }, rec.lines); Assert.IsEmpty(rec.events);
            rec.affinity = 19;
            var up = b.Settle(wolf, VisitOutcome.Done);
            Assert.IsTrue(up.LevelUp); Assert.AreEqual(s.levels[1].gold, up.Gold);
            CollectionAssert.Contains(rec.lines, "wolf_hi2"); CollectionAssert.Contains(rec.events, RegularBook.FavoriteEvent);
            b.Settle(wolf, VisitOutcome.TimedOut); Assert.AreEqual(1, b.Level(wolf));
            var again = b.Settle(wolf, VisitOutcome.Done);
            Assert.IsTrue(again.LevelUp); Assert.AreEqual(0, again.Gold, "내려갔다 올라와도 선물은 한 번");
            rec.affinity = 98;
            var top = b.Settle(wolf, VisitOutcome.Done);
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6 }, rec.rewards); Assert.AreEqual(s.levels.Skip(2).Sum(l => l.gems), top.Gems);
            foreach (var id in wolf.dialogue.stories.Select(x => x.id).Append(RegularBook.SpecialOrderEvent)) CollectionAssert.Contains(rec.events, id);
            Assert.AreEqual(8, b.Weight(wolf), "친해진 루카는 두 배로 자주 온다"); Assert.AreEqual(4, b.Weight(b.Find("cat")));
        }

        [Test] public void 성격에_따라_주문이_다르다()
        {
            var books = Catalog.regulars; var rnd = new System.Random(11);
            RegularAsk Ask(string id, RegularSave rec) => RegularTalk.Make(books.Find(x => x.customerId == id), rec, Catalog.books, _ => null, rnd);
            int cat = Enumerable.Range(0, 1000).Count(_ => Ask("cat", new RegularSave { id = "cat" }).drinkId == "latte");
            Assert.That(cat, Is.InRange(740, 840), "치즈는 라떼를 뚜렷하게 좋아한다"); // .75 + .25/6
            var fox = new RegularSave { id = "fox", tasted = CafeMenu.Drinks.Select(d => d.id).Where(d => d != "barley").ToList() };
            Assert.IsTrue(Enumerable.Range(0, 100).All(_ => Ask("fox", fox).drinkId == "barley"), "루비는 안 마셔 본 메뉴부터");
            var friend = new RegularSave { id = "bear", events = { RegularBook.SpecialOrderEvent } };
            var asks = Enumerable.Range(0, 1000).Select(_ => Ask("bear", friend)).ToList();
            Assert.That(asks.Count(a => a.special), Is.InRange(290, 410)); Assert.IsTrue(asks.Where(a => a.special).All(a => a.drinkId == "cocoa"));
        }

        [Test] public void 기록은_저장했다가_그대로_되살아난다()
        {
            var b = Book(); var cat = b.Find("cat"); b.Arrive(cat); b.Record(cat).affinity = 38; b.Settle(cat, VisitOutcome.Done, true, true); b.Record(cat).tasted.Add("latte"); now += 30; b.Depart(cat);
            var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { regulars = b.Export() }));
            Assert.AreEqual(1, data.regulars.Count, "만난 단골만 저장한다");
            var again = Book(data); var x = again.Record(again.Find("cat"));
            Assert.AreEqual((1, 45, 1, now), (x.visits, x.affinity, x.orders, x.lastVisit));
            CollectionAssert.AreEqual(b.Record(cat).lines, x.lines); CollectionAssert.AreEqual(b.Record(cat).events, x.events); CollectionAssert.AreEqual(new[] { 2, 3 }, x.rewards); CollectionAssert.AreEqual(new[] { "latte" }, x.tasted);
            Assert.IsFalse(again.CanVisit(again.Find("cat"), 1, 0), "다시 켜도 쿨타임이 이어진다"); Assert.IsFalse(again.Met(again.Find("fox")));
        }

        [Test] public void 예전_사람_단골의_기록은_지워지지_않는다()
        {
            var data = JsonUtility.FromJson<SaveData>("{\"version\":3,\"regulars\":[{\"id\":\"old_friend\",\"visits\":4,\"books\":2,\"drinks\":3}]}");
            Assert.AreEqual(4, Book(data).Export().Single(r => r.id == "old_friend").visits);
        }
    }
}
