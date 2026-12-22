using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RoseCafe.Quiz;
using UnityEngine;
using UnityEngine.TestTools;

namespace RoseCafe.Tests
{
    /// <summary>단골 후보의 책 이야기(Bestseller 에이전트), Bestseller 노트, 직원 고용을 실제 Main 씬에서</summary>
    public class QuizStaffPlayTests : RabbitScene
    {
        protected override string Prefix => "quiz_";

        void Level(int level, int gold) =>
            File.WriteAllText(save, JsonUtility.ToJson(new SaveData { layoutId = "cafe_13py", nickname = "테스트", created = true, tutorialDone = true, player = new PlayerSave { level = level, gold = gold, gems = 20 } }));

        IEnumerator Wait(float s) { for (float t = Time.time + s; Time.time < t;) yield return null; }

        [UnityTest, Timeout(200000)] public IEnumerator 단골_후보가_책_이야기를_하고_틀리면_비교_카드와_노트에_남는다()
        {
            yield return Open();
            var shop = game.Customers; var view = game.Hud.Quiz;
            var who = QuizData.FindCandidate(18); // 송지호: 추리를 좋아한다
            Customer c = null;
            yield return Until(() => c ? c : c = shop.SpawnCandidate(who), 30);
            Assert.IsTrue(c.IsCandidate); Assert.AreEqual("추리", QuizData.GenreOf(c.Question.want));
            yield return Until(() => c.State == CustomerState.Waiting, 40);
            shop.Tap(c);
            yield return Until(() => view.Visible, 30);
            yield return null; // 손님 멈춤은 다음 프레임에 GameRoot가 켠다
            Assert.IsTrue(shop.Paused, "문제 창이 열린 동안 손님은 기다린다");
            Assert.AreEqual(4, view.Options.Count); CollectionAssert.Contains(view.Options, c.Question.want);
            StringAssert.StartsWith("Bestseller 메모:", view.Memo);
            StringAssert.DoesNotContain(c.Question.want, view.Talk, "손님은 제목을 말하지 않는다");
            yield return Shot("1_question");

            string want = c.Question.want, wrong = view.Options.First(x => x != want);
            int gold = game.Profile.Gold;
            view.OptionButton(wrong).onClick.Invoke();
            Assert.IsTrue(view.ResultOpen); Assert.IsTrue(view.CompareOpen);
            Assert.AreEqual(gold, game.Profile.Gold, "틀리면 보상이 없다");
            var mem = shop.Quiz.Agent.books.Find(b => b.title == want);
            Assert.AreEqual(1, mem.confused.Find(x => x.title == wrong).count);
            Assert.IsFalse(shop.Quiz.Agent.log[0].ok); Assert.AreEqual("result", shop.Quiz.Agent.log[0].type);
            yield return Shot("2_compare");

            view.DoneButton.onClick.Invoke();
            Assert.IsFalse(view.Visible);
            yield return Until(() => c.State == CustomerState.ToSeat || c.State == CustomerState.Sitting, 60); // 이어서 음료를 주문하고 점장이 가져다준다

            game.Hud.NoteButton.onClick.Invoke();
            Assert.IsTrue(game.Hud.Note.Visible);
            var text = game.Hud.Note.AllText;
            StringAssert.Contains("[틀림]", text); StringAssert.Contains("[문제]", text); // [보냄]은 저절로 올 때 남는다 (여기서는 직접 불렀다)
            StringAssert.Contains($"「{want}」", text); StringAssert.Contains("헷갈린 책", text);
            yield return Shot("3_note");
            game.Hud.Note.CloseButton.onClick.Invoke();

            // 다시 와서 맞히면 코인과 하트가 늘고, 에이전트는 틀린 책을 곧 다시 묻는다
            yield return Until(() => c.State == CustomerState.Paying, 60); shop.Tap(c);
            yield return Until(() => !c || c.State == CustomerState.Leaving, 40);
            Customer again = null;
            yield return Until(() => again ? again : again = shop.SpawnCandidate(who), 40);
            yield return Until(() => again.State == CustomerState.Waiting, 40);
            shop.Tap(again);
            yield return Until(() => view.Visible, 30);
            gold = game.Profile.Gold;
            view.OptionButton(again.Question.want).onClick.Invoke();
            Assert.IsTrue(view.Last.Value.ok); Assert.Greater(game.Profile.Gold, gold); Assert.AreEqual(1, shop.Quiz.Find(who.id).hits);
            Assert.IsFalse(view.CompareOpen);
            yield return Shot("4_right");
            view.DoneButton.onClick.Invoke();

            game.Save();
            var back = new SaveService(save).Load();
            Assert.AreEqual(4, back.agent.log.Count, "문제 2 + 결과 2 (직접 불러서 [보냄]은 없다)"); Assert.AreEqual(1, back.courtship.Find(x => x.id == who.id).hits);
        }

        [UnityTest, Timeout(200000)] public IEnumerator 고용한_직원이_점장_대신_주문부터_계산까지_한다()
        {
            Level(3, 1000);
            yield return Open(true);
            var shop = game.Customers;
            Assert.IsFalse(shop.Hire(1, "s2"), "2번 자리는 Lv.5에 열린다");
            game.Hud.StaffButton.onClick.Invoke();
            yield return Shot("5_staff_view");
            Assert.IsTrue(game.Hud.Staff.HireButton(0, "s2").interactable);
            game.Hud.Staff.HireButton(0, "s2").onClick.Invoke();
            Assert.AreEqual(600, game.Profile.Gold); Assert.AreEqual(1, shop.StaffAvatars.Count());
            StringAssert.Contains("준호", game.Hud.Staff.RowText(0));
            yield return Shot("6_staff_hired");
            game.Hud.Staff.CloseButton.onClick.Invoke();

            Customer c = null;
            yield return Until(() => c ? c : c = shop.Spawn(null, false), 30);
            yield return Until(() => c.State == CustomerState.Preparing, 60); // 점장은 아무것도 누르지 않는다
            Assert.AreEqual(0, shop.JobCount); Assert.AreEqual("준호", shop.StaffFor(c));
            yield return Until(() => c.Progress > .4f, 40);
            yield return Shot("7_staff_making", shop.StaffAvatars.First().transform.position, 100);
            yield return Until(() => c.State == CustomerState.ToSeat || c.State == CustomerState.Sitting, 60);
            int gold = game.Profile.Gold;
            yield return Until(() => !c || c.State == CustomerState.Leaving, 90); // 계산도 직원이
            Assert.Greater(game.Profile.Gold, gold);
            Assert.AreEqual(0, shop.JobCount);

            game.Save();
            Assert.AreEqual("s2", new SaveService(save).Load().staff[0].id);
            shop.Fire(0);
            Assert.AreEqual(0, shop.StaffAvatars.Count()); Assert.AreEqual(0, shop.Hired.Count);
        }

        [UnityTest, Timeout(120000)] public IEnumerator 직원은_단골_후보의_이야기를_대신_듣지_않는다()
        {
            Level(3, 1000);
            yield return Open();
            var shop = game.Customers;
            Assert.IsTrue(shop.Hire(0, "s1"));
            Customer c = null;
            yield return Until(() => c ? c : c = shop.SpawnCandidate(QuizData.FindCandidate(1)), 30);
            yield return Until(() => c.State == CustomerState.Waiting, 40);
            yield return Wait(4);
            Assert.IsFalse(c.Called); Assert.IsFalse(game.Hud.Quiz.Visible);
        }
    }
}
