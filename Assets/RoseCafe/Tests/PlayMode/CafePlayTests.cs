using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RoseCafe.Tests
{
    /// <summary>Main 씬을 실제로 켜고 가상 마우스와 터치로 조작한다. 세이브는 임시 파일을 쓴다.</summary>
    public class CafePlayTests : InputTestFixture
    {
        GameRoot game;
        Mouse mouse;
        string save;

        public override void Setup()
        {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
            save = Path.Combine(Path.GetTempPath(), "rosecafe_play_test.json");
            Time.timeScale = 1; if (File.Exists(save)) File.Delete(save);
            SaveService.PathOverride = save;
            if (!TestContext.CurrentContext.Test.Name.Contains("가입")) WriteReadySave(save);
        }

        /// <summary>가입과 튜토리얼을 마친 빈 매장 세이브 (다른 기능 테스트의 시작점)</summary>
        public static void WriteReadySave(string path) =>
            File.WriteAllText(path, JsonUtility.ToJson(new SaveData { layoutId = "cafe_13py", nickname = "테스트", created = true, tutorialDone = true,
                player = new PlayerSave { level = 1, gold = 1000, gems = 20 } }));

        public override void TearDown()
        {
            if (File.Exists(save)) File.Delete(save);
            SaveService.PathOverride = null;
            base.TearDown();
        }

        IEnumerator Open()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null; yield return null;
            game = Object.FindAnyObjectByType<GameRoot>();
        }

        FurnitureDefinition Def(string id) => game.Catalog.FindFurniture(id);
        Vector2 ScreenOf(Vector2Int cell) => game.CameraRig.Camera.WorldToScreenPoint(game.Room.transform.TransformPoint(game.Room.Grid.CellCenter(cell)));
        IEnumerator DragMouse(Vector2 a, Vector2 b)
        {
            Set(mouse.position, a); yield return null;
            Press(mouse.leftButton); yield return null;
            for (int i = 1; i <= 8; i++) { Set(mouse.position, Vector2.Lerp(a, b, i / 8f)); yield return null; }
            Release(mouse.leftButton); yield return null;
        }
        IEnumerator Tap(Vector2 p)
        {
            Set(mouse.position, p); yield return null;
            Press(mouse.leftButton); yield return null;
            Release(mouse.leftButton); yield return null; yield return null;
        }
        IEnumerator Click(Button b) { Assert.IsTrue(b.isActiveAndEnabled && b.interactable, b.name); yield return Tap(RectTransformUtility.WorldToScreenPoint(null, b.transform.TransformPoint(((RectTransform)b.transform).rect.center))); }

        [UnityTest] public IEnumerator 첫_실행은_빈_매장이고_그리드가_숨겨져_있다()
        {
            yield return Open();
            Assert.AreEqual(0, game.Room.Placed.Count);
            Assert.IsFalse(Object.FindAnyObjectByType<GridView>().IsVisible);
            Assert.IsTrue(game.CameraRig.Camera.orthographic);
            var center = game.CameraRig.Camera.WorldToViewportPoint(new Vector3(3.45f, 0, -3.1f));
            Assert.AreEqual(.5f, center.x, .02f); Assert.AreEqual(.5f, center.y, .02f);
            Assert.IsNull(GameObject.Find("Belvedere")); Assert.IsNull(GameObject.Find("Pier"));
            Assert.AreEqual(1, Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Count(t => t.name == "Yacht"));
        }

        [UnityTest] public IEnumerator 마우스로_화면을_옮기고_확대하며_범위를_벗어나지_않는다()
        {
            yield return Open();
            var rig = game.CameraRig; var c = new Vector2(Screen.width, Screen.height) * .5f;
            var before = rig.Focus; var rotation = rig.Camera.transform.rotation;
            var grabbed = rig.ScreenToGround(c);
            yield return DragMouse(c, c + new Vector2(Screen.width * .1f, 0));
            Assert.Greater((rig.Focus - before).magnitude, .5f);
            Assert.Less((rig.ScreenToGround(c + new Vector2(Screen.width * .1f, 0)) - grabbed).magnitude, .05f, "잡은 곳이 손가락을 따라와야 한다");
            for (int i = 0; i < 12; i++) yield return DragMouse(c, c + new Vector2(Screen.width * .4f, 0));
            var b = rig.Bounds;
            Assert.IsTrue(rig.Focus.x >= b.xMin - .01f && rig.Focus.x <= b.xMax + .01f && rig.Focus.z >= b.yMin - .01f && rig.Focus.z <= b.yMax + .01f);
            for (int i = 0; i < 30; i++) { Set(mouse.scroll, new Vector2(0, 1)); yield return null; Set(mouse.scroll, Vector2.zero); yield return null; }
            Assert.AreEqual(rig.MinSize, rig.Size, .001f);
            for (int i = 0; i < 40; i++) { Set(mouse.scroll, new Vector2(0, -1)); yield return null; Set(mouse.scroll, Vector2.zero); yield return null; }
            Assert.AreEqual(rig.MaxSize, rig.Size, .001f);
            yield return null;
            var tower = GameObject.Find("TowerHill").GetComponentInChildren<Renderer>().bounds;
            var top = rig.Camera.WorldToViewportPoint(new Vector3(tower.center.x, tower.max.y, tower.center.z));
            Assert.IsTrue(top.y > 0 && top.y < 1 && top.x > 0 && top.x < 1, "가장 멀리 축소하면 타워 꼭대기까지 보여야 한다: " + top);
            var cafe = rig.Camera.WorldToViewportPoint(new Vector3(3.45f, 0, -3.1f));
            Assert.IsTrue(cafe.y > 0 && cafe.y < 1, "매장도 화면 안에 있어야 한다: " + cafe);
            Assert.AreEqual(rotation, rig.Camera.transform.rotation);
        }

        [UnityTest] public IEnumerator 터치로_끌고_두_손가락으로_확대한다()
        {
            var touch = InputSystem.AddDevice<Touchscreen>();
            yield return Open();
            var rig = game.CameraRig; var c = new Vector2(Screen.width, Screen.height) * .5f; float u = Screen.height * .1f;
            var before = rig.Focus;
            BeginTouch(1, c, screen: touch); yield return null;
            for (int i = 1; i <= 5; i++) { MoveTouch(1, c + new Vector2(u * i * .4f, 0), screen: touch); yield return null; }
            EndTouch(1, c + new Vector2(u * 2, 0), screen: touch); yield return null; yield return null;
            Assert.Greater((rig.Focus - before).magnitude, .5f, "한 손가락 이동");
            float size = rig.Size;
            BeginTouch(2, c - new Vector2(u, 0), screen: touch); BeginTouch(3, c + new Vector2(u, 0), screen: touch); yield return null;
            for (int i = 1; i <= 5; i++)
            {
                MoveTouch(2, c - new Vector2(u * (1 + i * .1f), 0), screen: touch); MoveTouch(3, c + new Vector2(u * (1 + i * .1f), 0), screen: touch); yield return null;
            }
            Assert.AreEqual(size / 1.5f, rig.Size, .05f, "벌린 만큼 확대");
            EndTouch(3, c, screen: touch); yield return null;
            var focus = rig.Focus;
            MoveTouch(2, c + new Vector2(u * 3, 0), screen: touch); yield return null;
            Assert.Less((rig.Focus - focus).magnitude, .001f, "한 손가락만 남았을 때 튀지 않는다");
            EndTouch(2, c, screen: touch); yield return null;
        }

        [UnityTest] public IEnumerator 버튼과_끌기로_놓고_돌리고_옮기고_보관하면_재실행_뒤에도_남는다()
        {
            yield return Open();
            game.Room.SetOwned("table", 1);
            var hud = game.Hud; var edit = game.Decorate;
            yield return Click(hud.DecorateButton);
            Assert.IsTrue(edit.IsEditing);
            Assert.IsTrue(Object.FindAnyObjectByType<GridView>().IsVisible);

            // 카운터를 골라 끌어 옮기고, 돌리고, 놓는다
            yield return Click(hud.Cards.First(x => x.Definition.id == "counter").Button);
            Assert.AreEqual("counter", edit.HeldDefinition.id);
            var focus = game.CameraRig.Focus;
            var from = edit.HeldPose.cell + new Vector2Int(1, 0);
            yield return DragMouse(ScreenOf(from), ScreenOf(new Vector2Int(3, 6)));
            Assert.AreEqual(new Vector2Int(2, 6), edit.HeldPose.cell);
            Assert.AreEqual(focus, game.CameraRig.Focus, "가구를 끄는 동안 화면은 멈춰 있다");
            yield return Click(hud.RotateButton);
            Assert.AreEqual(1, edit.HeldPose.rotation);
            Assert.AreEqual(new Vector2Int(3, 5), edit.HeldPose.cell);
            yield return Click(hud.ConfirmButton);
            Assert.AreEqual(1, game.Room.Placed.Count);
            Assert.IsFalse(edit.IsHolding);

            // 겹치는 자리에는 놓을 수 없다
            yield return Click(hud.Cards.First(x => x.Definition.id == "table").Button);
            edit.MoveHeldTo(new Vector2Int(3, 6)); yield return null;
            Assert.AreEqual(PlacementResult.Occupied, edit.HeldResult);
            Assert.IsFalse(hud.ConfirmButton.interactable);
            Assert.IsFalse(edit.Confirm());
            edit.MoveHeldTo(new Vector2Int(6, 2)); yield return null;
            yield return Click(hud.ConfirmButton);
            Assert.AreEqual(2, game.Room.Placed.Count);

            // 놓인 테이블을 바로 끌어 옮긴다
            yield return DragMouse(ScreenOf(new Vector2Int(6, 2)), ScreenOf(new Vector2Int(8, 1)));
            Assert.IsTrue(edit.IsMovingExisting);
            Assert.AreEqual(new Vector2Int(8, 1), edit.HeldPose.cell);
            yield return Click(hud.ConfirmButton);
            Assert.AreEqual(new Vector2Int(8, 1), game.Room.Placed.First(p => p.Definition.id == "table").Pose.cell);

            // 의자를 놓았다가 보관한다
            yield return Click(hud.Cards.First(x => x.Definition.id == "chair").Button);
            yield return Click(hud.ConfirmButton);
            int stored = game.Room.StoredCount(Def("chair"));
            edit.BeginMove(game.Room.Placed.First(p => p.Definition.id == "chair")); yield return null;
            yield return Click(hud.StashButton);
            Assert.AreEqual(stored + 1, game.Room.StoredCount(Def("chair")));
            Assert.AreEqual(2, game.Room.Placed.Count);

            yield return Click(hud.DoneButton);
            Assert.IsFalse(edit.IsEditing);

            // 씬을 다시 열어 세이브에서 복원되는지 본다
            yield return Open();
            Assert.AreEqual(2, game.Room.Placed.Count);
            var counter = game.Room.Placed.First(p => p.Definition.id == "counter");
            Assert.AreEqual(new Vector2Int(3, 5), counter.Pose.cell);
            Assert.AreEqual(1, counter.Pose.rotation);
            Assert.AreEqual(new Vector2Int(8, 1), game.Room.Placed.First(p => p.Definition.id == "table").Pose.cell);
        }

        [UnityTest] public IEnumerator 옮기다_취소하면_원래_자리에_남는다()
        {
            yield return Open();
            game.Room.SetOwned("table", 1);
            var item = game.Room.Place(Def("table"), new GridPose(new Vector2Int(2, 2), 0));
            game.Decorate.SetEditing(true);
            game.Decorate.BeginMove(item);
            game.Decorate.MoveHeldTo(new Vector2Int(5, 5)); yield return null;
            game.Decorate.SetEditing(false); yield return null;
            Assert.IsTrue(item.gameObject.activeInHierarchy);
            Assert.AreEqual(new Vector2Int(2, 2), item.Pose.cell);
            Assert.AreEqual(1, game.Room.Placed.Count);
        }

        [UnityTest] public IEnumerator 상점_건물을_바꾸고_매장을_넓혀도_가구가_남는다()
        {
            yield return Open();
            var lot = game.World.HomeBlock.Lots[0]; var other = game.Catalog.FindShop("florist");
            var old = lot.Building;
            lot.SetShop(other); yield return null;
            Assert.IsTrue(old == null); Assert.AreEqual(other, lot.Definition); Assert.NotNull(lot.Building);

            game.Room.Place(Def("chair"), new GridPose(new Vector2Int(1, 1), 2));
            var bigger = Object.Instantiate(game.Room.Layout);
            bigger.id = "cafe_test_big"; bigger.shellPrefab = null;
            bigger.zones.Add(new ZoneRect(GridZone.Floor, 0, -2, 10, 2));
            game.Room.ApplyLayout(bigger); yield return null;
            Assert.AreEqual(11, game.Room.Grid.FloorBounds.height);
            Assert.AreEqual(new Vector2Int(1, 1), game.Room.Placed.Single().Pose.cell);
            Assert.AreEqual(PlacementResult.Ok, game.Room.Evaluate(Def("chair"), new GridPose(new Vector2Int(0, -2), 0)));
        }

        [UnityTest] public IEnumerator 서가에서_책에_들어가_끝까지_겪으면_별1이_되고_재실행_뒤에도_남는다()
        {
            yield return Open();
            var hud = game.Hud; var books = hud.Books; var unsu = game.Shelf.Find("unsu");
            Assert.IsFalse(books.AnyOpen);
            yield return Click(hud.BooksButton);
            Assert.IsTrue(books.ShelfOpen);
            yield return Click(books.EnterButton(unsu));
            Assert.IsTrue(books.NoticeOpen, "들어가기 전 안내");
            yield return Click(books.NoticeEnter);
            Assert.IsTrue(books.StoryOpen);
            Assert.NotNull(books.StageBackground, "배경 그림");
            yield return null;
            Assert.AreEqual(unsu.Scene("s1").stage.Count, books.FiguresOnStage, "장면의 인물이 모두 무대에 있다");

            // 첫 장면 중간에 책을 덮었다가 다시 켜면 그 줄부터 이어 읽는다
            yield return Click(books.NextButton);
            var line = books.LineText;
            yield return Click(books.LeaveButton);
            yield return Open();
            hud = game.Hud; books = hud.Books;
            int xpBefore = game.Profile.Level * 100000 + game.Profile.Experience;
            Assert.AreEqual("unsu", game.Shelf.Run.bookId);
            yield return Click(hud.BooksButton);
            yield return Click(books.EnterButton(unsu));
            Assert.IsFalse(books.NoticeOpen, "이어 읽을 때는 안내를 다시 띄우지 않는다");
            Assert.AreEqual(line, books.LineText);

            // 첫 번째 이탈을 골라 페이지 하나를 찢고, 그다음엔 원작대로 끝까지
            bool tore = false;
            for (int guard = 0; !books.ResultOpen; guard++)
            {
                Assert.Less(guard, 300, "끝나지 않는다");
                if (books.NextButton.gameObject.activeSelf) { yield return Click(books.NextButton); continue; }
                var run = game.Shelf.Run; var sc = game.Shelf.RunBook.Scene(run.node);
                int pick = !tore ? sc.choices.FindIndex(c => c.Kind == ChoiceKind.Break) : -1;
                if (pick >= 0) tore = true; else pick = 0;
                bool broke = sc.choices[pick].Kind == ChoiceKind.Break;
                yield return Click(books.Choice(pick));
                if (broke) { Assert.AreEqual(unsu.pages - 1, game.Shelf.Run.pages); StringAssert.Contains("원작에 없는 장면", books.WhoText); }
            }
            Assert.IsTrue(tore);
            StringAssert.Contains("서가에 꽂았어요", books.ResultTitle);
            Assert.AreEqual(1, game.Shelf.Level(unsu));
            Assert.Greater(game.Profile.Level * 100000 + game.Profile.Experience, xpBefore, "경험치를 받는다");
            yield return Click(books.ResultClose);
            Assert.IsTrue(books.ShelfOpen);

            yield return Open();
            Assert.AreEqual(1, game.Shelf.Level(unsu));
            Assert.IsNull(game.Shelf.Run);
            Assert.AreEqual(1, game.Shelf.CollectedCount);
        }

        [UnityTest] public IEnumerator 처음_실행하면_가입하고_캐릭터를_만들고_튜토리얼을_따라간다()
        {
            yield return Open();
            var hud = game.Hud; var ob = hud.Onboarding; var tut = hud.Tutorial;
            Assert.IsTrue(ob.SignupOpen, "첫 화면은 가입");
            Assert.IsFalse(ob.NextButton.interactable, "이름이 없으면 넘어갈 수 없다");
            ob.NameField.text = "열한글자가넘는긴이름이에요"; yield return null;
            Assert.IsFalse(ob.NextButton.interactable);
            ob.NameField.text = "  채원 "; yield return null;
            yield return Click(ob.NextButton);
            Assert.IsTrue(ob.CreatorOpen);
            Assert.NotNull(game.Studio.Live, "미리보기");
            yield return Click(ob.Tab(0)); yield return Click(ob.Option(2));   // 리본 가디건
            yield return Click(ob.Tab(1)); yield return Click(ob.Option(3));   // 단발
            yield return Click(ob.Tab(2)); yield return Click(ob.Option(1));   // 반짝이는 눈
            Assert.AreEqual("2310", ob.Look.Key);
            yield return Click(ob.DoneButton);
            Assert.IsFalse(ob.Visible);
            Assert.AreEqual("채원", game.Nickname);
            Assert.AreEqual("2310", game.Avatar.Appearance.Look.Key, "매장의 캐릭터가 고른 모습");
            Assert.IsTrue(game.Avatar.Appearance.Parts.Where(r => r.enabled).Any(r => r.name.StartsWith("Hair_14")));
            Assert.IsFalse(game.Avatar.Appearance.Parts.Where(r => r.enabled).Any(r => r.name.StartsWith("04 |")));

            // 튜토리얼: 실제로 해 보면 넘어간다
            Assert.IsTrue(tut.Running); Assert.AreEqual(0, tut.Index);
            StringAssert.Contains("채원 점장님", tut.Text);
            yield return Click(tut.NextButton);
            var c = new Vector2(Screen.width, Screen.height) * .5f;
            yield return DragMouse(c, c + new Vector2(Screen.width * .2f, Screen.height * .1f));
            Assert.AreEqual(2, tut.Index, "끌면 다음");
            for (int i = 0; i < 30 && tut.Index == 2; i++) { Set(mouse.scroll, new Vector2(0, 120)); yield return null; Set(mouse.scroll, Vector2.zero); yield return null; }
            Assert.AreEqual(3, tut.Index, "확대하면 다음");
            yield return null;
            Assert.IsTrue(tut.RingVisible, "꾸미기 버튼에 빛");
            yield return Click(hud.DecorateButton);
            yield return null;
            Assert.AreEqual(4, tut.Index);
            yield return Click(hud.Cards.First(x => x.Definition.id == "chair").Button);
            yield return null;
            Assert.AreEqual(5, tut.Index);
            if (!hud.ConfirmButton.interactable) game.Decorate.MoveHeldTo(new Vector2Int(4, 3));
            yield return Click(hud.ConfirmButton);
            yield return null;
            Assert.AreEqual(6, tut.Index);
            yield return Click(hud.DoneButton); yield return null;
            Assert.AreEqual(7, tut.Index);
            yield return Click(hud.BooksButton); yield return null;
            Assert.AreEqual(8, tut.Index);
            yield return Click(hud.Books.EnterButton(game.Shelf.Find("unsu")));
            if (hud.Books.NoticeOpen) yield return Click(hud.Books.NoticeEnter);
            yield return null;
            Assert.AreEqual(9, tut.Index);
            Assert.NotNull(game.Studio.Snapshot(), "책 속에 세울 내 캐릭터 그림");

            // 중간에 껐다 켜도 이어진다
            yield return Open();
            Assert.IsFalse(game.Hud.Onboarding.Visible, "다시 가입하지 않는다");
            Assert.AreEqual("2310", game.Look.Key);
            Assert.IsTrue(game.Hud.Tutorial.Running); Assert.AreEqual(9, game.Hud.Tutorial.Index);
            yield return Click(game.Hud.Tutorial.NextButton);
            yield return Click(game.Hud.Tutorial.NextButton);
            Assert.IsFalse(game.Hud.Tutorial.Running);
            yield return Open();
            Assert.IsFalse(game.Hud.Tutorial.Running, "끝낸 튜토리얼은 다시 나오지 않는다");
            Assert.AreEqual(1, game.Room.Placed.Count);
        }

        [UnityTest] public IEnumerator 캐릭터가_매장_바닥을_걸어_다니고_가구를_피한다()
        {
            yield return Open();
            var a = game.Avatar;
            Assert.AreEqual(GridZone.Floor, game.Room.Grid.ZoneAt(a.Cell));
            var start = a.transform.position;
            Assert.IsTrue(a.GoTo(new Vector2Int(1, 1)));
            for (float until = Time.time + 40; a.Walking && Time.time < until;) yield return null; // 0.55 m/초라 몇 초 걸린다
            Assert.AreEqual(new Vector2Int(1, 1), a.Cell, $"walking {a.Walking} t {Time.time:0.0} pos {a.transform.position} active {a.isActiveAndEnabled}");
            Assert.Greater((a.transform.position - start).magnitude, .5f);
            // 서 있는 칸에 가구를 놓으면 비어 있는 칸으로 옮겨 간다
            game.Room.SetOwned("table", 1);
            var placed = game.Room.Place(Def("table"), new GridPose(new Vector2Int(1, 1), 0));
            Assert.NotNull(placed);
            yield return null;
            Assert.IsTrue(game.Room.Grid.IsWalkable(a.Cell));
        }

        [UnityTest] public IEnumerator 카운터와_커피머신을_놓으면_손님이_와서_음료를_사고_앉는다()
        {
            yield return Open();
            var shop = game.Customers; var bubbles = game.Hud.Bubbles;
            Assert.AreEqual(new[] { 0, 2, 1, 1 }, new[] { "table", "chair", "counter", "coffee_machine" }.Select(id => game.Room.OwnedCount(Def(id))).ToArray());
            shop.AutoSpawn = false; // 부른 손님만
            Assert.IsNull(shop.Spawn(), "카운터가 없으면 오지 않는다");
            Assert.IsTrue(bubbles.HintVisible);
            Furnish();
            yield return null; yield return null;
            Assert.IsFalse(bubbles.HintVisible);

            var c = shop.Spawn(null, false);
            Assert.NotNull(c); Assert.IsFalse(c.IsRegular); Assert.IsNull(c.Ask);
            yield return Until(() => c.State == CustomerState.Waiting, 40);
            Assert.Less(c.Cell.y, 7, "카운터 앞(매장 안쪽)에서 주문한다");
            yield return null;
            var drink = CafeMenu.FindDrink(c.DrinkId); Assert.AreEqual(1, game.Catalog.DrinkLevel(drink.id), "열린 음료만 주문한다");
            StringAssert.Contains(drink.name, bubbles.SpeechOf(c)); Assert.AreEqual(game.Catalog.DrinkIcon(drink.id), bubbles.PictureOf(c), "말과 함께 음료 그림");
            int gold = game.Profile.Gold, xp = game.Profile.Experience;
            yield return Click(bubbles.ButtonOf(c));
            // 점장이 손님에게 가야 주문이 들어가고, 커피머신 앞에서만 음료가 만들어진다
            var me = game.Avatar; float Gap(Vector3 a) { a -= me.transform.position; a.y = 0; return a.magnitude; }
            Assert.AreEqual(CustomerState.Waiting, c.State); Assert.IsTrue(c.Called); yield return null;
            Assert.IsFalse(bubbles.ButtonOf(c).interactable, "가는 동안 또 누를 수 없다");
            yield return Until(() => c.State == CustomerState.Preparing, 30);
            Assert.Less(Gap(c.transform.position), .75f, "손님 옆에서 주문을 받는다"); Assert.AreEqual(0, c.Progress);
            Assert.IsFalse(game.Hud.Recommend.Visible, "일반 손님에게는 추천하지 않는다");
            yield return Until(() => c.Progress > 0, 30);
            var machine = game.Room.Placed.First(p => p.Definition.id == "coffee_machine");
            Assert.Less(Gap(machine.transform.position), 1.1f, "커피머신 앞에서 만든다"); Assert.IsFalse(me.Carrying);
            yield return Until(() => c.Progress >= 1, 10);
            Assert.IsTrue(me.Carrying, "음료를 들고 간다"); Assert.AreEqual(CustomerState.Preparing, c.State);
            yield return Until(() => c.State > CustomerState.Preparing, 30);
            Assert.Less(Gap(c.transform.position), .75f, "손님에게 직접 건넨다"); Assert.IsFalse(me.Carrying);
            Assert.AreEqual(gold, game.Profile.Gold, "돈은 아직 받지 않았다");
            yield return Until(() => c.State == CustomerState.Sitting, 40);

            // 다 마시면 계산하러 가야 돈을 받고, 그때까지 손님은 앉아서 기다린다
            Time.timeScale = 4;
            yield return Until(() => c.State == CustomerState.Paying, 30);
            for (float t = Time.time + 6; Time.time < t;) yield return null;
            Assert.AreEqual(CustomerState.Paying, c.State); Assert.AreEqual(gold, game.Profile.Gold); Assert.IsTrue(c.Appearance.Sitting);
            Time.timeScale = 1; yield return null;
            StringAssert.Contains("계산하기", bubbles.TextOf(c));
            int price = CafeMenu.FindDrink(c.DrinkId).price;
            yield return Click(bubbles.ButtonOf(c));
            Assert.AreEqual(gold, game.Profile.Gold);
            yield return Until(() => c.State == CustomerState.Leaving, 30);
            Assert.AreEqual(gold + price, game.Profile.Gold); Assert.Less(Gap(c.transform.position), 1.1f, "자리로 가서 돈을 받는다"); Assert.Greater(game.Profile.Experience, xp, "계산하면 경험치도 오른다");
            yield return Until(() => c == null, 40);

            // 다음 손님: 앉아 있을 때
            c = shop.Spawn(null, false); yield return Until(() => c.State == CustomerState.Waiting, 40);
            shop.Tap(c); yield return Until(() => c.State == CustomerState.Sitting, 60); gold = game.Profile.Gold;

            Assert.IsTrue(c.Appearance.Sitting);
            // 앉은 의자를 치우면 허공에 남지 않고 나간다
            foreach (var chair in game.Room.Placed.Where(p => p.Definition.id == "chair").ToList()) game.Room.Store(chair);
            Assert.AreEqual(CustomerState.Leaving, c.State); Assert.IsFalse(c.Appearance.Sitting);
            Assert.Greater(game.Profile.Gold, gold, "이미 마신 음료 값은 내고 간다");
            yield return Until(() => c == null, 40);
            Assert.IsNull(shop.Spawn(), "의자가 없으면 오지 않는다"); yield return null; yield return null;
            StringAssert.Contains("의자", bubbles.HintText);
        }

        [UnityTest] public IEnumerator 의자가_다_차면_손님이_더_오지_않고_자리가_나면_다시_온다()
        {
            yield return Open(); Furnish();
            var shop = game.Customers; shop.AutoSpawn = false; Time.timeScale = 3;
            Customer a = null, b = null;
            yield return Until(() => a ? a : a = shop.Spawn(null, false), 30);
            yield return Until(() => b ? b : b = shop.Spawn(null, false), 30);
            Assert.AreNotEqual(a.Seat, b.Seat, "들어올 때 서로 다른 의자를 맡는다"); Assert.IsFalse(shop.SeatLeft);
            yield return Until(() => a.State == CustomerState.Waiting && b.State == CustomerState.Waiting, 40);
            Assert.IsNull(shop.Spawn()); Assert.IsNull(shop.Spawn(shop.Regulars.All[0]), "단골도 자리가 없으면 오지 않는다");
            shop.AutoSpawn = true;
            for (float t = Time.time + 25; Time.time < t;) { Assert.AreEqual(2, shop.Customers.Count); yield return null; }
            shop.AutoSpawn = false;
            // 부른 순서대로 한 명씩
            shop.Tap(b); shop.Tap(a); Assert.AreEqual(2, shop.JobCount);
            yield return Until(() => b.State > CustomerState.Preparing, 40); Assert.LessOrEqual(a.State, CustomerState.Preparing);
            yield return Until(() => a.State > CustomerState.Preparing, 40);
            yield return Until(() => b.State == CustomerState.Paying, 40); Assert.IsNull(shop.Spawn(), "계산하기 전에는 자리가 비지 않는다");
            // 계산 전에 게임을 꺼도 돈은 남는다
            int gold = game.Profile.Gold, owed = shop.Customers.Sum(c => c.Owed); Assert.Greater(owed, 0); game.Save();
            Assert.AreEqual(gold + owed, JsonUtility.FromJson<SaveData>(File.ReadAllText(save)).player.gold);
            shop.Tap(b); yield return Until(() => b.State == CustomerState.Leaving, 40);
            Assert.IsTrue(shop.SeatLeft); Customer next = null;
            yield return Until(() => next ? next : next = shop.Spawn(null, false), 40);
            Time.timeScale = 1;
        }

        [UnityTest] public IEnumerator 단골에게만_책과_음료를_추천하고_기록이_남는다()
        {
            File.WriteAllText(save, JsonUtility.ToJson(new SaveData { layoutId = "cafe_13py", nickname = "테스트", created = true, tutorialDone = true,
                player = new PlayerSave { level = 1, gold = 1000, gems = 20 },
                books = { new BookRecord { bookId = "unsu", level = 1, runs = 1, scenes = { "s1" } }, new BookRecord { bookId = "oz", level = 1, runs = 1 } } }));
            yield return Open();
            Furnish();
            var shop = game.Customers; var rec = game.Hud.Recommend; var who = game.Catalog.regulars[2];
            var c = shop.Spawn(who);
            Assert.NotNull(c); Assert.IsTrue(c.IsRegular);
            yield return Until(() => c.State == CustomerState.Waiting, 40);
            yield return null;
            Assert.IsNull(game.Hud.Bubbles.PictureOf(c), "추천하기 전에 답을 보여 주지 않는다");
            yield return Click(game.Hud.Bubbles.ButtonOf(c));
            Assert.IsFalse(rec.Visible, "점장이 가야 이야기를 듣는다");
            yield return Until(() => rec.Visible, 30); yield return null;
            Assert.AreEqual(2, rec.BookCount);
            StringAssert.Contains(c.Ask.clue, rec.Talk); StringAssert.Contains(c.Ask.moodLine, rec.Talk);
            Assert.IsFalse(rec.DrinkButton("cocoa").interactable, "아직 열리지 않은 음료");
            Assert.IsFalse(rec.SubmitButton.interactable, "책과 음료를 모두 골라야 한다");
            yield return Click(c.Ask.wantBookId == null ? rec.HonestButton : rec.BookButton(c.Ask.wantBookId));
            Assert.IsFalse(rec.SubmitButton.interactable);
            yield return Click(rec.DrinkButton(c.Ask.drinkId));
            int gold = game.Profile.Gold;
            yield return Click(rec.SubmitButton);
            Assert.IsTrue(rec.ResultOpen); Assert.AreEqual(RecommendKind.Match, rec.Last.Value.book); Assert.IsTrue(rec.Last.Value.drink);
            Assert.AreEqual(100 + 30 + CafeMenu.FindDrink(c.Ask.drinkId).price, c.Owed); Assert.AreEqual(gold, game.Profile.Gold, "돈은 계산할 때 받는다");
            StringAssert.Contains("친밀도", rec.AffinityText); Assert.GreaterOrEqual(rec.Last.Value.affinity.Delta, 4);
            yield return Click(rec.CloseButton);
            Assert.IsFalse(rec.Visible);
            Time.timeScale = 3; yield return Until(() => c.State == CustomerState.Paying, 80); Assert.AreEqual(gold, game.Profile.Gold);
            shop.Tap(c); yield return Until(() => c.State == CustomerState.Leaving, 40); Time.timeScale = 1;
            Assert.AreEqual(gold + rec.Last.Value.coins, game.Profile.Gold, "한 번만 받는다");

            yield return Open();
            var saved = game.Customers.RecordOf(who);
            Assert.AreEqual((1, 1, 1), (saved.visits, saved.books, saved.drinks));
            Assert.AreEqual(1, game.Customers.Served);
            Assert.GreaterOrEqual(saved.affinity, 4);
        }

        [UnityTest] public IEnumerator 레벨이_오르면_열린_것을_알리고_상점에서_산_가구가_남는다()
        {
            yield return Open();
            var hud = game.Hud; var store = hud.Store; var table = Def("table"); var chair = Def("chair");
            game.Customers.AutoSpawn = false;
            yield return Click(hud.StoreButton); Assert.IsTrue(store.Visible);
            Assert.IsFalse(store.BuyButton("table").interactable); StringAssert.Contains("Lv.2", store.BuyText("table"));
            Assert.IsFalse(store.BuyButton("chair").interactable, "레벨 1은 의자 둘까지"); Assert.IsFalse(game.Buy(chair)); Assert.IsFalse(game.Buy(table));
            yield return Click(store.CloseButton); Assert.IsFalse(store.Visible);

            game.Profile.AddExperience(100); yield return null; yield return null;
            Assert.AreEqual(2, game.Profile.Level); Assert.IsTrue(hud.LevelUp.Visible);
            foreach (var word in new[] { "레벨 2", "보리차", "테이블", "의자 +1" }) StringAssert.Contains(word, hud.LevelUp.Text);

            yield return Click(hud.StoreButton); int gold = game.Profile.Gold;
            yield return Click(store.BuyButton("table")); yield return Click(store.BuyButton("chair"));
            Assert.AreEqual(gold - table.price - chair.price, game.Profile.Gold);
            Assert.AreEqual((1, 3), (game.Room.OwnedCount(table), game.Room.OwnedCount(chair)));
            Assert.IsFalse(store.BuyButton("chair").interactable, "한도까지 샀다");
            game.Profile.AddGold(-game.Profile.Gold); game.Profile.AddExperience(150); yield return null;
            Assert.AreEqual(3, game.Profile.Level); Assert.IsFalse(store.BuyButton("chair").interactable, "돈이 없으면 살 수 없다");

            yield return Open();
            Assert.AreEqual((3, 1, 3), (game.Profile.Level, game.Room.OwnedCount(table), game.Room.OwnedCount(chair)));
        }

        void Furnish()
        {
            foreach (var (id, x, y, r) in new[] { ("counter", 1, 7, 0), ("coffee_machine", 4, 7, 0), ("chair", 4, 4, 3), ("chair", 6, 4, 1) })
                Assert.NotNull(game.Room.Place(Def(id), new GridPose(new Vector2Int(x, y), r)), id);
        }

        IEnumerator Until(System.Func<bool> done, float seconds)
        {
            for (float until = Time.time + seconds; !done() && Time.time < until;) yield return null;
            Assert.IsTrue(done(), "시간 안에 끝나지 않았다");
        }
    }
}
