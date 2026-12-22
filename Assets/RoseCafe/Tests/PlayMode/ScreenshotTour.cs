using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RoseCafe.Tests
{
    /// <summary>
    /// 실제 Main 씬을 여러 화면 비율로 찍는다. HUD도 같이 찍히도록 잠깐 카메라 기준 캔버스로 바꾼다.
    /// 실행: -testFilter RoseCafe.Tests.ScreenshotTour  (결과는 프로젝트의 Logs/Screenshots)
    /// </summary>
    [Category("Screenshots"), Explicit("스크린샷용")]
    public class ScreenshotTour
    {
        static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Screenshots"));
        string save;
        GameRoot game;

        [SetUp] public void SetUp()
        {
            Directory.CreateDirectory(Folder);
            save = Path.Combine(Path.GetTempPath(), "rosecafe_shots.json");
            if (File.Exists(save)) File.Delete(save);
            SaveService.PathOverride = save;
        }
        [TearDown] public void TearDown() { SaveService.PathOverride = null; if (File.Exists(save)) File.Delete(save); }

        IEnumerator Open()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null; yield return null;
            game = Object.FindAnyObjectByType<GameRoot>();
        }

        IEnumerator Shot(string name, int w, int h)
        {
            var cam = game.CameraRig.Camera;
            var canvas = game.Hud.GetComponent<Canvas>();
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
            var safe = canvas.transform.GetChild(0) as RectTransform; // SafeArea는 실제 화면 기준이라 촬영 중에는 전체로 둔다
            safe.GetComponent<SafeArea>().enabled = false; safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one; safe.offsetMin = safe.offsetMax = Vector2.zero;
            yield return null; yield return null;
            game.CameraRig.SendMessage("LateUpdate");
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            cam.targetTexture = null; rt.Release(); Object.Destroy(rt);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            safe.GetComponent<SafeArea>().enabled = true;
            yield return null;
        }

        FurnitureDefinition Def(string id) => game.Catalog.FindFurniture(id);

        [UnityTest] public IEnumerator 화면_모음()
        {
            yield return Open();
            // 처음: 가입 → 캐릭터 만들기 → 튜토리얼 첫 카드
            var ob = game.Hud.Onboarding;
            Assert.IsTrue(ob.SignupOpen);
            ob.NameField.text = "채원"; yield return null;
            yield return Shot("00a_signup", 1920, 1080);
            ob.NextButton.onClick.Invoke(); yield return null;
            yield return Shot("00b0_creator_outfit", 1920, 1080);
            ob.Tab(2).onClick.Invoke(); yield return null;
            yield return Shot("00b2_creator_eyes", 1920, 1080);
            ob.Tab(3).onClick.Invoke(); yield return null;
            yield return Shot("00b3_creator_mouth", 1920, 1080);
            ob.Tab(1).onClick.Invoke(); ob.Option(3).onClick.Invoke(); yield return null; yield return null;
            yield return Shot("00b_creator", 1920, 1080);
            ob.DoneButton.onClick.Invoke(); yield return null;
            yield return Shot("00c_tutorial_welcome", 1920, 1080);
            game.Hud.Tutorial.NextButton.onClick.Invoke(); yield return null;
            game.Hud.Tutorial.Advance(); game.Hud.Tutorial.Advance(); yield return null; yield return null;
            yield return Shot("00d_tutorial_decorate", 1920, 1080);
            game.Hud.Tutorial.SkipButton.onClick.Invoke(); yield return null;
            for (int i = 0; i < 90; i++) yield return null; // 캐릭터가 조금 걷게
            Assert.AreEqual(0, game.Room.Placed.Count);
            yield return Shot("01_start_16x9", 1920, 1080);

            // 꾸미기: 놓을 수 있는 자리(초록)
            game.Hud.DecorateButton.onClick.Invoke();
            game.Hud.Cards.First(c => c.Definition.id == "counter").Button.onClick.Invoke();
            game.Decorate.MoveHeldTo(new Vector2Int(1, 7)); yield return null;
            yield return Shot("02_decorate_valid", 1920, 1080);
            game.Hud.ConfirmButton.onClick.Invoke();
            game.Room.Place(Def("coffee_machine"), new GridPose(new Vector2Int(4, 7), 0));

            // 겹치는 자리(빨강)
            game.Hud.Cards.First(c => c.Definition.id == "chair").Button.onClick.Invoke();
            game.Decorate.MoveHeldTo(new Vector2Int(2, 7)); yield return null;
            Assert.AreEqual(PlacementResult.Occupied, game.Decorate.HeldResult);
            yield return Shot("03_decorate_invalid", 1920, 1080);
            game.Decorate.MoveHeldTo(new Vector2Int(9, 4)); yield return null;
            Assert.AreEqual(PlacementResult.BlocksEntrance, game.Decorate.HeldResult);
            yield return Shot("04_decorate_entrance", 1920, 1080);
            game.Hud.CancelButton.onClick.Invoke();

            foreach (var (x, y) in new[] { (5, 3) }) // 의자 2에 테이블 하나를 더해 본다
            {
                game.Room.SetOwned("table", 1); game.Room.Place(Def("table"), new GridPose(new Vector2Int(x, y + 1), 0));
                game.Room.Place(Def("chair"), new GridPose(new Vector2Int(x - 1, y + 1), 3));
                game.Room.Place(Def("chair"), new GridPose(new Vector2Int(x + 1, y + 1), 1));
            }
            game.Hud.DoneButton.onClick.Invoke(); yield return null;
            int count = game.Room.Placed.Count;
            yield return Shot("05_furnished", 1920, 1080);

            // 다시 켜도 그대로
            yield return Open();
            Assert.AreEqual(count, game.Room.Placed.Count);
            yield return Shot("06_after_restart", 1920, 1080);

            // 휴대폰과 태블릿 비율
            yield return Shot("07_phone_20x9", 2400, 1080);
            game.Hud.DecorateButton.onClick.Invoke(); yield return null;
            yield return Shot("08_phone_20x9_decorate", 2400, 1080);
            yield return Shot("09_tablet_4x3_decorate", 2048, 1536);
            game.Hud.DoneButton.onClick.Invoke();

            // 가장 멀리 / 가장 가까이
            game.CameraRig.ZoomAt(.01f, new Vector2(Screen.width, Screen.height) * .5f);
            game.CameraRig.MoveFocus(new Vector3(1.5f, 0, 0f));
            yield return Shot("10_zoom_out", 1920, 1080);
            game.CameraRig.ZoomAt(100f, new Vector2(Screen.width, Screen.height) * .5f);
            game.CameraRig.MoveFocus(new Vector3(3.45f, 0, -3.1f));
            yield return Shot("11_zoom_in", 1920, 1080);

            // 책 모으기: 서가 → 들어가기 전 안내 → 책 속 → 선택 → 찢어진 페이지 → 결과
            var books = game.Hud.Books; var shelf = game.Shelf; var unsu = shelf.Find("unsu");
            game.Hud.BooksButton.onClick.Invoke(); yield return null;
            yield return Shot("12_shelf", 1920, 1080);
            books.EnterButton(unsu).onClick.Invoke(); yield return null;
            yield return Shot("13_before_entering", 1920, 1080);
            books.NoticeEnter.onClick.Invoke(); yield return null;
            books.NextButton.onClick.Invoke(); yield return null;
            yield return Shot("14_story_line", 1920, 1080);
            while (books.NextButton.gameObject.activeSelf) { books.NextButton.onClick.Invoke(); yield return null; }
            yield return Shot("15_story_choices", 1920, 1080);
            int brk = shelf.RunBook.Scene(shelf.Run.node).choices.FindIndex(c => c.Kind == ChoiceKind.Break);
            books.Choice(brk).onClick.Invoke(); yield return null;
            yield return Shot("16_story_torn", 1920, 1080);
            for (int guard = 0; !books.ResultOpen && guard < 300; guard++)
            {
                if (books.NextButton.gameObject.activeSelf) books.NextButton.onClick.Invoke();
                else books.VisibleChoices.First(b => b.interactable).onClick.Invoke();
                if (shelf.Run != null && shelf.Run.node == "s7" && StoryEngine.Now(shelf.RunBook, shelf.Run).choosing && !shelf.Run.hasAside)
                { yield return null; yield return Shot("17_story_emotion", 1920, 1080); }
                yield return null;
            }
            yield return Shot("18_result", 1920, 1080);
            yield return Shot("19_result_phone_20x9", 2400, 1080);
            books.ResultClose.onClick.Invoke(); yield return null;
            yield return Shot("20_shelf_after", 1920, 1080);

            // 오즈: 장소를 눌러 고르는 장면과 4:3 태블릿
            var oz = shelf.Find("oz");
            books.EnterButton(oz).onClick.Invoke(); yield return null;
            if (books.NoticeOpen) { books.NoticeEnter.onClick.Invoke(); yield return null; }
            Assert.IsTrue(books.StoryOpen);
            while (books.NextButton.gameObject.activeSelf) { books.NextButton.onClick.Invoke(); yield return null; }
            yield return Shot("21_oz_choices", 1920, 1080);
            yield return Shot("22_oz_tablet_4x3", 2048, 1536);
            yield return Shot("23_oz_phone_20x9", 2400, 1080);
            books.LeaveButton.onClick.Invoke(); yield return null;

            // Bookstair에서 새로 넣은 다섯 권: 첫 선택 장면
            foreach (var id in new[] { "alice", "pride", "holmes", "frank", "socrates" })
            {
                game.Hud.BooksButton.onClick.Invoke(); yield return null;
                books.EnterButton(shelf.Find(id)).onClick.Invoke(); yield return null;
                for (int g = 0; books.NoticeOpen && g < 3; g++) { books.NoticeEnter.onClick.Invoke(); yield return null; }
                Assert.IsTrue(books.StoryOpen, id);
                while (books.NextButton.gameObject.activeSelf) { books.NextButton.onClick.Invoke(); yield return null; }
                yield return Shot("23_book_" + id, 1920, 1080);
                books.LeaveButton.onClick.Invoke(); yield return null;
            }

            // 손님: 주문 말풍선 → 단골 이야기 → 추천 → 자리에 앉음
            yield return Open();
            var shop = game.Customers; shop.AutoSpawn = false;
            Customer guest = null, regular = null;
            for (float until = Time.time + 30; guest == null && Time.time < until;) { guest = shop.Spawn(null, false); yield return null; }
            Assert.NotNull(guest);
            for (float until = Time.time + 60; guest.State != CustomerState.Waiting && Time.time < until;) yield return null;
            for (float until = Time.time + 30; regular == null && Time.time < until;) { regular = shop.Spawn(game.Catalog.regulars[2]); yield return null; }
            Assert.NotNull(regular);
            for (float until = Time.time + 60; regular.State != CustomerState.Waiting && Time.time < until;) yield return null;
            yield return Shot("24_customers", 1920, 1080);
            game.CameraRig.ZoomAt(100f, new Vector2(Screen.width, Screen.height) * .5f); game.CameraRig.MoveFocus(guest.transform.position);
            shop.SayOrder(guest); yield return null; yield return Shot("24b_order_picture", 1920, 1080);
            shop.Tap(guest); shop.Tap(regular);
            var rec = game.Hud.Recommend;
            for (float until = Time.time + 60; !rec.Visible && Time.time < until;) yield return null;
            Assert.IsTrue(rec.Visible); yield return null;
            yield return Shot("25_regular_talk", 1920, 1080);
            rec.PickBook(regular.Ask.wantBookId); rec.PickDrink(regular.Ask.drinkId); yield return null;
            yield return Shot("26_regular_picked", 1920, 1080);
            yield return Shot("27_regular_phone_20x9", 2400, 1080);
            yield return Shot("28_regular_tablet_4x3", 2048, 1536);
            rec.SubmitButton.onClick.Invoke(); yield return null;
            yield return Shot("29_regular_result", 1920, 1080);
            rec.CloseButton.onClick.Invoke();
            for (float until = Time.time + 60; regular.State != CustomerState.Sitting && Time.time < until;) yield return null;
            game.CameraRig.ZoomAt(100f, new Vector2(Screen.width, Screen.height) * .5f);
            game.CameraRig.MoveFocus(regular.transform.position);
            yield return Shot("30_regular_sitting", 1920, 1080);

            // 레벨업 알림과 상점 (레벨 1의 상점은 새 게임 값으로)
            game.Hud.StoreButton.onClick.Invoke(); yield return null; yield return Shot("31_store", 1920, 1080);
            yield return Shot("32_store_phone_20x9", 2400, 1080); yield return Shot("33_store_tablet_4x3", 2048, 1536);
            game.Hud.Store.Close();
            game.Profile.AddExperience(game.Profile.ExperienceToNext - game.Profile.Experience);
            for (float until = Time.time + 30; !game.Hud.LevelUp.Visible && Time.time < until;) yield return null;
            Assert.IsTrue(game.Hud.LevelUp.Visible); yield return Shot("34_level_up", 1920, 1080);
        }
    }
}
