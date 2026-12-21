using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RoseCafe.Tests
{
    public class RegularPlayTests : RabbitScene
    {
        static string WrongDrink(Customer c) => CafeMenu.Drinks.First(d => d.id != c.Ask.drinkId && d.id != c.Regular.favoriteMenu).id;
        static string WrongBook(Customer c) => c.Ask.wantBookId == null ? "oz" : null;

        [UnityTest, Timeout(170000)] public IEnumerator 단골_다섯이_토끼와_함께_들어와_주문하고_앉았다가_나간다()
        {
            yield return Open();
            var shop = game.Customers; var todo = new Queue<RegularCustomerData>(shop.Regulars.All);
            Time.timeScale = 3;
            var all = new List<Customer>(); var who = new Dictionary<Customer, RegularCustomerData>(); var seen = new Dictionary<Customer, HashSet<string>>(); var talked = new Dictionary<Customer, HashSet<string>>();
            var deltas = new Dictionary<string, int>(); int changes = 0;
            shop.AffinityChanged += (c, x) => { changes++; deltas[c.Regular.customerId] = x.Delta; };
            var names = new[] { "Idle", "Walk", "Wait", "Sit", "Order", "Happy", "Leave", "Disappointed", "Trait" };
            float low = 9, sitLow = 9, sitHigh = -9, near = 9; int frame = 0, rabbits = 0; Customer rabbit = null;
            for (float until = Time.time + 420; Time.time < until;)
            {
                if (todo.Count > 0 && (all.Count == 0 || !all[all.Count - 1] || all[all.Count - 1].State >= CustomerState.Waiting))
                {
                    var next = todo.Peek(); var c = shop.Spawn(next);
                    if (c) { todo.Dequeue(); all.Add(c); who[c] = next; seen[c] = new HashSet<string>(); talked[c] = new HashSet<string>(); Assert.IsNull(shop.Spawn(next), "같은 단골이 둘 오지 않는다"); }
                }
                else if (!rabbit && rabbits < 2) { rabbit = shop.Spawn(null, false); if (rabbit) { rabbits++; Assert.IsFalse(rabbit.IsRegular); } }
                PayAll();
                if (rabbit) { shop.Tap(rabbit); Assert.IsFalse(game.Hud.Bubbles.StarVisible(rabbit), "토끼에게는 별이 없다"); }
                foreach (var c in all.Where(c => c))
                {
                    var body = (AnimalBody)c.Appearance; var info = body.Animator.GetCurrentAnimatorStateInfo(0);
                    foreach (var n in names) if (info.IsName(n)) seen[c].Add(n);
                    var line = game.Hud.Bubbles.SpeechOf(c); if (line != "") talked[c].Add(line);
                    if (c.State == CustomerState.Waiting && seen[c].Contains("Trait") && !info.IsName("Trait"))
                    {
                        Assert.IsTrue(game.Hud.Bubbles.StarVisible(c), "단골 머리 위의 별");
                        // 치즈에게는 책과 음료를 모두 틀리게 준다
                        bool bad = c.Regular.customerId == "cat";
                        var res = shop.Recommend(c, bad ? WrongBook(c) : c.Ask.wantBookId, bad ? WrongDrink(c) : c.Ask.drinkId);
                        Assert.AreEqual(bad, res.failed);
                        int after = shop.RecordOf(c.Regular).affinity, gold = game.Profile.Gold;
                        Assert.AreEqual(0, shop.Recommend(c, c.Ask.wantBookId, c.Ask.drinkId).coins); Assert.AreEqual((after, gold), (shop.RecordOf(c.Regular).affinity, game.Profile.Gold), "두 번 세지 않는다");
                    }
                    if (frame % 3 == 0) { float y = Lowest(body); if (c.Appearance.Sitting) { sitLow = Mathf.Min(sitLow, y); sitHigh = Mathf.Max(sitHigh, y); } else low = Mathf.Min(low, y); }
                }
                var live = shop.Customers;
                Assert.LessOrEqual(live.Count(c => c.Seat), 2, "의자 수보다 많이 오지 않는다");
                for (int i = 0; i < live.Count; i++) for (int j = i + 1; j < live.Count; j++) { var d = live[i].transform.position - live[j].transform.position; d.y = 0; near = Mathf.Min(near, d.magnitude); }
                frame++;
                if (todo.Count == 0 && all.All(c => !c) && !rabbit) break;
                yield return null;
            }
            Debug.Log($"[Regular] 바닥 {low:F3}m, 앉은 발 {sitLow:F3}~{sitHigh:F3}m, 손님 사이 {near:F2}m, 친밀도 {string.Join(", ", deltas.Select(k => k.Key + " " + k.Value))}, 화면 {frame}장");
            Assert.IsTrue(all.Count == 5 && all.All(c => !c), "모두 나갔다");
            foreach (var kv in seen)
            {
                var id = who[kv.Key].customerId; var d = who[kv.Key].dialogue;
                CollectionAssert.IsSupersetOf(kv.Value, new[] { "Walk", "Order", "Wait", "Trait", "Leave", id == "cat" ? "Disappointed" : "Happy" }, id);
                CollectionAssert.Contains(talked[kv.Key], d.greetings[0].text, id);
                Assert.IsTrue(talked[kv.Key].Contains(id == "cat" ? d.sad : d.happy) || talked[kv.Key].Contains(d.favorite), id + " 반응");
                Assert.IsFalse(shop.Regulars.CanVisit(who[kv.Key], 99, 99), id + " 쿨타임");
            }
            Assert.AreEqual(5, changes); Assert.AreEqual(0, deltas["cat"], "0 아래로 내려가지 않는다"); Assert.IsTrue(deltas.Where(k => k.Key != "cat").All(k => k.Value >= 4));
            Assert.GreaterOrEqual(seen.Values.Count(s => s.Contains("Sit")), 3, "의자에 앉는다");
            Assert.Greater(low, -.012f, "바닥에 파묻히지 않는다"); Assert.Greater(sitLow, .48f); Assert.Less(sitHigh, .56f);
            Assert.Greater(near, .45f, "서로 통과하지 않는다");
        }

        [UnityTest] public IEnumerator 오래_기다린_단골은_실망하고_나가며_다시_오면_몸을_재사용한다()
        {
            yield return Open();
            var shop = game.Customers; var who = shop.Regulars.Find("puppy"); var set = shop.Regulars.Settings;
            float patience = set.regularPatience, cool = who.visitCooldown; shop.RecordOf(who).affinity = 21;
            try
            {
                set.regularPatience = 5; Time.timeScale = 3; bool sad = false; int changes = 0; shop.AffinityChanged += (_, x) => { changes++; Assert.AreEqual(-3, x.Delta); };
                var c = shop.Spawn(who); var body = (AnimalBody)c.Appearance; int gold = game.Profile.Gold;
                Assert.AreEqual(5 * who.patienceMultiplier, c.Patience, .001f);
                for (float t = Time.time + 60; c && Time.time < t;) { sad |= body.Animator.GetCurrentAnimatorStateInfo(0).IsName("Disappointed"); yield return null; }
                Assert.IsTrue(!c, "나갔다"); Assert.IsTrue(sad); Assert.AreEqual(1, changes); Assert.AreEqual(18, shop.RecordOf(who).affinity); Assert.AreEqual(gold, game.Profile.Gold); Assert.AreEqual(0, shop.Served);
                Assert.IsFalse(body.gameObject.activeSelf);
                var again = shop.Spawn(who);
                Assert.AreSame(body, again.Appearance, "몸을 다시 쓴다"); Assert.IsTrue(body.gameObject.activeSelf); Assert.IsFalse(body.Sitting);
                yield return Until(() => again.State == CustomerState.Waiting, 40);
                Assert.AreEqual(2, shop.RecordOf(who).visits);
            }
            finally { set.regularPatience = patience; who.visitCooldown = cool; }
        }

        [UnityTest] public IEnumerator 도감은_만나기_전에는_그림자이고_만나면_열리고_다시_켜도_남는다()
        {
            yield return Open();
            var album = game.Hud.Album; var shop = game.Customers;
            game.Hud.AlbumButton.onClick.Invoke(); yield return null;
            Assert.IsTrue(album.Visible); Assert.IsTrue(shop.Paused, "도감을 보는 동안 매장은 멈춘다");
            foreach (var r in shop.Regulars.All) Assert.AreEqual("???", album.NameOnCard(r.customerId));
            StringAssert.Contains("아직 만나지 못한", album.DetailText); StringAssert.DoesNotContain("모카", album.DetailText);
            album.CloseButton.onClick.Invoke(); yield return null; Assert.IsFalse(album.Visible); Assert.IsFalse(shop.Paused);

            Time.timeScale = 3;
            var bear = shop.Regulars.Find("bear"); var c = shop.Spawn(bear); shop.RecordOf(bear).affinity = 58;
            yield return Until(() => c.State == CustomerState.Waiting, 40);
            shop.Tap(c); var rec = game.Hud.Recommend; yield return Until(() => rec.Visible, 30); StringAssert.Contains("58 / 100", rec.AffinityText);
            rec.PickBook(c.Ask.wantBookId); rec.PickDrink(c.Ask.drinkId); yield return null; int gold = game.Profile.Gold;
            rec.SubmitButton.onClick.Invoke(); yield return null;
            int love = shop.RecordOf(bear).affinity; Assert.GreaterOrEqual(love, 62); StringAssert.Contains(love + " / 100", rec.AffinityText);
            Assert.AreEqual(rec.Last.Value.coins, c.Owed, "음료와 책 값은 계산할 때 받는다"); Assert.Greater(game.Profile.Gold, gold, "새 단계의 선물은 바로");
            Assert.IsFalse(game.Hud.Bubbles.ToastVisible, "추천 창 위로 알림이 겹치지 않는다");
            rec.CloseButton.onClick.Invoke(); yield return null; yield return null;
            Assert.IsTrue(game.Hud.Bubbles.ToastVisible); StringAssert.Contains("친한 단골손님", game.Hud.Bubbles.ToastText); Assert.Greater(game.Hud.Bubbles.HeartCount, 0);
            yield return Until(() => c.State == CustomerState.Sitting, 40);

            Time.timeScale = 1; yield return Open(); // 게임을 다시 켠다
            Assert.AreEqual(love, game.Customers.RecordOf(bear).affinity);
            album = game.Hud.Album; game.Hud.AlbumButton.onClick.Invoke(); yield return null;
            Assert.AreEqual(bear, album.Selected, "최근에 온 단골부터"); Assert.AreEqual("모카", album.NameOnCard("bear")); Assert.AreEqual("???", album.NameOnCard("cat"));
            foreach (var t in new[] { bear.personality, $"{love} / 100", "친한 단골손님", "방문 1번", CafeMenu.FindDrink("cocoa").name, bear.dialogue.stories[0].title, "Lv.6가 되면", "다음 선물" }) StringAssert.Contains(t, album.DetailText);
            StringAssert.DoesNotContain(bear.dialogue.stories[1].title, album.DetailText);
            album.CardOf("cat").onClick.Invoke(); yield return null;
            StringAssert.Contains("아직 만나지 못한", album.DetailText);
        }
    }

    /// <summary>단골 화면. 실행: -testFilter RoseCafe.Tests.RegularTour (결과는 Logs/Screenshots/regular_*)</summary>
    [Category("Screenshots"), Explicit("스크린샷용")]
    public class RegularTour : RabbitScene
    {
        protected override string Prefix => "regular_";
        IEnumerator Wait(float s) { for (float t = Time.time + s; Time.time < t;) yield return null; }

        [UnityTest, Timeout(170000)] public IEnumerator 촬영()
        {
            yield return Open(true);
            var shop = game.Customers; Customer c = null, d = null, r = null;
            Customer Get(string id) => shop.Spawn(shop.Regulars.Find(id));
            // 곰, 고양이, 토끼
            yield return Until(() => c ? c : c = Get("bear"), 30);
            yield return Wait(1.2f); yield return Shot("01_bear_enter");
            yield return Until(() => c.State == CustomerState.Waiting, 40); yield return Wait(.5f);
            yield return Shot("02_bear", c.transform.position, 100);
            yield return Until(() => d ? d : d = Get("cat"), 30); yield return Until(() => d.State == CustomerState.Waiting, 40); yield return Wait(.5f);
            yield return Shot("03_cat", d.transform.position, 100);
            yield return Until(() => r ? r : r = shop.Spawn(null, false), 30); yield return Until(() => r.State == CustomerState.Waiting, 40); yield return Wait(4);
            game.CameraRig.ResetView(); yield return Shot("04_with_rabbit");
            // 모카: 단계가 오르는 추천
            shop.RecordOf(c.Regular).affinity = 58; shop.Tap(c); var rec = game.Hud.Recommend; yield return Until(() => rec.Visible, 30); yield return null;
            yield return Shot("05_talk");
            rec.PickBook(c.Ask.wantBookId); rec.PickDrink(c.Ask.drinkId); rec.SubmitButton.onClick.Invoke(); yield return null;
            yield return Shot("06_result");
            rec.CloseButton.onClick.Invoke(); yield return Wait(.75f);
            yield return Shot("07_hearts_toast");
            shop.Recommend(d, d.Ask.wantBookId == null ? "oz" : null, CafeMenu.Drinks.First(x => x.id != d.Ask.drinkId).id);
            shop.Tap(r);
            yield return Until(() => d.State > CustomerState.Preparing, 60); yield return Wait(.9f);
            yield return Shot("08_cat_disappointed", d.transform.position, 100);
            yield return Until(() => c.State >= CustomerState.Sitting, 30); yield return Wait(.5f);
            yield return Shot("09_bear_sitting", c.transform.position, 100);
            Time.timeScale = 4; yield return Until(() => { PayAll(); return shop.Customers.Count == 0; }, 150); Time.timeScale = 1;
            // 여우, 늑대, 강아지
            var three = new Customer[3]; var ids = new[] { "fox", "wolf", "puppy" };
            for (int i = 0; i < 3; i++)
            {
                yield return Until(() => three[i] ? three[i] : three[i] = Get(ids[i]), 30); yield return Until(() => three[i].State == CustomerState.Waiting, 40); yield return Wait(.5f);
                yield return Shot($"1{i}_{ids[i]}", three[i].transform.position, 100);
            }
            game.CameraRig.ResetView(); yield return Shot("13_three");
            foreach (var x in three) shop.Recommend(x, x.Ask.wantBookId, x.Ask.drinkId);
            yield return Until(() => three.Count(x => x && x.Appearance.Sitting) >= 2, 90);
            yield return Shot("14_sitting", three[0].transform.position, 100);
            // 도감: 아직 못 만난 단골이 섞인 모습
            foreach (var (id, a) in new[] { ("bear", 64), ("fox", 100), ("puppy", 35) }) { var x = shop.Regulars.Find(id); shop.RecordOf(x).affinity = a - 2; shop.Regulars.Settle(x, VisitOutcome.Done); }
            shop.RecordOf(shop.Regulars.Find("wolf")).visits = 0;
            game.Hud.Album.Open(); game.Hud.Album.Select(shop.Regulars.Find("bear")); yield return null; yield return Shot("15_album");
            game.Hud.Album.Select(shop.Regulars.Find("fox")); yield return null; yield return Shot("16_album_friend");
            game.Hud.Album.Select(shop.Regulars.Find("wolf")); yield return null; yield return Shot("17_album_unknown");
        }
    }
}
