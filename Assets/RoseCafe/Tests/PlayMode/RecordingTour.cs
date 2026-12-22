using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RoseCafe.Quiz;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RoseCafe.Tests
{
    /// <summary>
    /// 발표 영상용 녹화. 게임을 직접 조작하며(가짜 커서가 버튼을 누른다) 1920x1080, 30fps 프레임을 장면별 폴더에 JPEG로 남긴다.
    /// Time.captureFramerate로 게임 시간을 프레임에 묶어, 컴퓨터가 느려도 영상 속 속도는 실제와 같다.
    /// 평소 테스트에서는 빠진다 (Explicit). 실행: -runTests -testPlatform PlayMode -testFilter RoseCafe.Tests.RecordingTour
    /// 프레임: Logs/Recording/<장면>/000000.jpg …
    /// </summary>
    [Explicit("발표 영상 녹화용")]
    public class RecordingTour : RabbitScene
    {
        const int W = 1920, H = 1080, Fps = 30;
        RenderTexture rt; Texture2D frame; Canvas canvas; Camera cam;
        string folder; int index; bool recording;
        RectTransform cursor, ripple;
        string outRoot;

        IEnumerator Hold(float s) { for (int i = 0; i < Mathf.RoundToInt(s * Fps); i++) yield return null; }
        IEnumerator UntilR(System.Func<bool> done, float s) { for (int i = 0; i < s * Fps && !done(); i++) yield return null; Assert.IsTrue(done(), "녹화 중 기다리다 시간이 지났다"); }

        void Begin(string clip)
        {
            folder = Path.Combine(outRoot, clip); if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.CreateDirectory(folder);
            index = 0; recording = true;
        }
        void End() => recording = false;

        IEnumerator Capture()
        {
            // batchmode에서는 WaitForEndOfFrame이 오지 않으므로, 매 프레임 끝(LateUpdate 뒤)에 카메라를 직접 그린다
            while (true)
            {
                yield return null;
                if (!recording) continue;
                Canvas.ForceUpdateCanvases(); cam.Render();
                RenderTexture.active = rt; frame.ReadPixels(new Rect(0, 0, W, H), 0, 0); frame.Apply(false); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, $"{index++:000000}.jpg"), frame.EncodeToJPG(92));
            }
        }

        static Sprite Disc(int size, float inner)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size / 2f;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01((1 - d) * size / 2) * (inner > 0 ? Mathf.Clamp01((d - inner) * size / 2) : 1);
                t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
        }

        void Setup()
        {
            Time.captureFramerate = Fps;
            cam = game.CameraRig.Camera; canvas = game.Hud.GetComponent<Canvas>();
            rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; frame = new Texture2D(W, H, TextureFormat.RGB24, false);
            cam.targetTexture = rt; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
            var safe = (RectTransform)canvas.transform.GetChild(0);
            safe.GetComponent<SafeArea>().enabled = false; safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one; safe.offsetMin = safe.offsetMax = Vector2.zero;
            // 가짜 커서: 갈색 테두리의 흰 점, 누르면 퍼지는 고리
            var layer = new GameObject("Recording Cursor", typeof(RectTransform), typeof(Canvas)).GetComponent<RectTransform>();
            layer.SetParent(canvas.transform, false); layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one; layer.offsetMin = layer.offsetMax = Vector2.zero;
            var lc = layer.GetComponent<Canvas>(); lc.overrideSorting = true; lc.sortingOrder = 999;
            ripple = Make(layer, "Ripple", Disc(128, .82f), new Color(.40f, .27f, .21f, 0), 90);
            var edge = Make(layer, "Cursor", Disc(64, 0), new Color(.40f, .27f, .21f, .95f), 40);
            cursor = edge; Make(edge, "Dot", Disc(64, 0), Color.white, 28);
            cursor.anchoredPosition = new Vector2(W * .5f, H * .4f);
            outRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Recording")); Directory.CreateDirectory(outRoot);
            game.StartCoroutine(Capture());
        }

        static RectTransform Make(RectTransform parent, string name, Sprite s, Color c, float size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = Vector2.zero; r.sizeDelta = new Vector2(size, size);
            var i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false;
            return r;
        }

        /// <summary>캔버스 위 한 점(1920x1080 기준 좌표)</summary>
        Vector2 Local(Vector3 world) { var p = canvas.transform.InverseTransformPoint(world); var size = ((RectTransform)canvas.transform).rect.size; return new Vector2(p.x + size.x / 2, p.y + size.y / 2) * (W / size.x); }
        Vector2 OfUI(RectTransform r) => Local(r.TransformPoint(r.rect.center));
        Vector2 OfWorld(Vector3 p) { var s = cam.WorldToScreenPoint(p); return new Vector2(s.x / cam.pixelWidth * W, s.y / cam.pixelHeight * H); }

        IEnumerator MoveTo(Vector2 to, float seconds = .6f)
        {
            Vector2 from = cursor.anchoredPosition; int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Fps));
            for (int i = 1; i <= n; i++) { float t = i / (float)n; t = t * t * (3 - 2 * t); cursor.anchoredPosition = Vector2.Lerp(from, to, t); yield return null; }
        }

        IEnumerator Press()
        {
            ripple.anchoredPosition = cursor.anchoredPosition; var img = ripple.GetComponent<Image>();
            for (int i = 0; i < 10; i++) { float t = i / 9f; ripple.localScale = Vector3.one * (.4f + t * .9f); img.color = new Color(.40f, .27f, .21f, .7f * (1 - t)); cursor.localScale = Vector3.one * (i < 4 ? .85f : 1); yield return null; }
            img.color = new Color(0, 0, 0, 0);
        }

        IEnumerator Click(Button b, float after = .5f)
        {
            Assert.IsTrue(b && b.isActiveAndEnabled && b.interactable, b ? b.name : "버튼 없음");
            yield return MoveTo(OfUI((RectTransform)b.transform));
            yield return Press(); b.onClick.Invoke();
            yield return Hold(after);
        }

        /// <summary>손님 머리 위 말풍선을 누른다</summary>
        IEnumerator ClickBubble(Customer c, float after = .5f)
        {
            Button b = null;
            yield return UntilR(() => (b = game.Hud.Bubbles.ButtonOf(c)) && b.interactable, 10);
            yield return Click(b, after);
        }

        Customer Rabbit() => game.Customers.Spawn(null, false);

        IEnumerator Candidate(System.Action<Customer> got)
        {
            var shop = game.Customers; Customer c = null;
            // 누구를 보낼지 에이전트가 고른다 (저절로 올 때와 같은 경로)
            for (int i = 0; i < 20 * Fps && !c; i++)
            {
                if (shop.SeatLeft) { var who = shop.Quiz.Choose(shop.Customers.Where(x => x.IsCandidate).Select(x => x.Candidate.id).ToList()); c = shop.SpawnCandidate(who); }
                if (!c) yield return null;
            }
            Assert.NotNull(c);
            got(c);
        }

        [UnityTest, Timeout(3600000)] public IEnumerator 녹화()
        {
            File.WriteAllText(save, JsonUtility.ToJson(new SaveData { layoutId = "cafe_13py", nickname = "채원", created = true, tutorialDone = true, player = new PlayerSave { level = 3, gold = 1200, gems = 20, experience = 40 } }));
            yield return Open(true);
            Setup();
            var shop = game.Customers; var quiz = game.Hud.Quiz;

            // 1. 카페: 토끼 손님이 와서 주문하고, 점장이 직접 만들어 가져다준다
            Begin("01_cafe");
            yield return Hold(2);
            Customer a = null; yield return UntilR(() => a ? a : a = Rabbit(), 10);
            yield return UntilR(() => a.State == CustomerState.Waiting, 30); yield return Hold(1.5f);
            yield return ClickBubble(a);
            yield return UntilR(() => a.State == CustomerState.ToSeat, 40); yield return Hold(2);
            End();

            // 2. 단골 후보: 에이전트가 고른 후보가 찾는 책 이야기를 한다 → 틀리게 답해 비교 카드
            Begin("02_candidate_wrong");
            Customer c1 = null; yield return Candidate(x => c1 = x);
            yield return UntilR(() => c1.State == CustomerState.Waiting, 30); yield return Hold(2.5f);
            yield return ClickBubble(c1);
            yield return UntilR(() => quiz.Visible, 30); yield return Hold(7);
            string want1 = c1.Question.want, wrong1 = quiz.Options.First(x => x != want1);
            yield return MoveTo(OfUI((RectTransform)quiz.OptionButton(want1).transform)); yield return Hold(1); // 잠깐 망설이다
            yield return Click(quiz.OptionButton(wrong1), 9);
            yield return Click(quiz.DoneButton, 1);
            yield return UntilR(() => c1.State == CustomerState.ToSeat || c1.State == CustomerState.Sitting, 40); yield return Hold(1);
            End();

            // 3. 다른 후보: 새 책 → 맞힘
            Begin("03_candidate_right");
            Customer c2 = null; yield return Candidate(x => c2 = x);
            yield return UntilR(() => c2.State == CustomerState.Waiting, 30); yield return Hold(1.5f);
            yield return ClickBubble(c2);
            yield return UntilR(() => quiz.Visible, 30); yield return Hold(6);
            yield return Click(quiz.OptionButton(c2.Question.want), 6);
            yield return Click(quiz.DoneButton, 1);
            End();

            // 손님 정리: 다 마신 손님의 계산 (녹화하지 않음)
            foreach (var x in new[] { a, c1, c2 }) { yield return UntilR(() => !x || x.State == CustomerState.Paying || x.State == CustomerState.Leaving, 60); if (x && x.State == CustomerState.Paying) shop.Tap(x); }
            yield return UntilR(() => shop.Customers.Count == 0, 60);

            // 4. 복습: 틀린 책이 다른 단서로 다시 나오고, 헷갈린 책이 보기에 들어간다
            Begin("04_review");
            Customer c3 = null; yield return Candidate(x => c3 = x);
            Assert.AreEqual(want1, c3.Question.want, "에이전트가 틀린 책을 복습으로 다시 내야 한다: " + c3.Question.why);
            yield return UntilR(() => c3.State == CustomerState.Waiting, 30); yield return Hold(1.5f);
            yield return ClickBubble(c3);
            yield return UntilR(() => quiz.Visible, 30); yield return Hold(10);
            yield return MoveTo(OfUI((RectTransform)quiz.OptionButton(wrong1).transform)); yield return Hold(1.5f);
            yield return Click(quiz.OptionButton(want1), 7);
            yield return Click(quiz.DoneButton, 1);
            End();

            // 5. Bestseller 노트
            Begin("05_note");
            yield return Click(game.Hud.NoteButton, 6);
            var scroll = game.Hud.Note.GetComponentInChildren<ScrollRect>();
            yield return MoveTo(OfUI((RectTransform)scroll.transform), .5f);
            for (int i = 0; i <= 4 * Fps; i++) { scroll.verticalNormalizedPosition = 1 - Mathf.SmoothStep(0, 1, i / (4f * Fps)); yield return null; }
            yield return Hold(3);
            for (int i = 0; i <= 2 * Fps; i++) { scroll.verticalNormalizedPosition = Mathf.SmoothStep(0, 1, i / (2f * Fps)); yield return null; }
            yield return Hold(2);
            yield return Click(game.Hud.Note.CloseButton, 1);
            End();

            yield return UntilR(() => c3.State == CustomerState.Paying || c3.State == CustomerState.Leaving, 60); if (c3.State == CustomerState.Paying) shop.Tap(c3);
            yield return UntilR(() => shop.Customers.Count == 0, 60);

            // 6. 직원: 고용하면 점장 대신 일반 손님의 주문부터 계산까지
            Begin("06_staff");
            yield return Click(game.Hud.StaffButton, 4);
            yield return Click(game.Hud.Staff.HireButton(0, "s2"), 3);
            yield return Click(game.Hud.Staff.CloseButton, 1);
            yield return MoveTo(new Vector2(W * .5f, H * .12f), .8f);
            Customer r1 = null, r2 = null;
            yield return UntilR(() => r1 ? r1 : r1 = Rabbit(), 10);
            yield return Hold(3);
            yield return UntilR(() => r2 ? r2 : r2 = Rabbit(), 20);
            yield return UntilR(() => r1.State == CustomerState.ToSeat || r1.State == CustomerState.Sitting, 60);
            yield return UntilR(() => r2.State == CustomerState.ToSeat || r2.State == CustomerState.Sitting, 60);
            yield return UntilR(() => !r1 || r1.State == CustomerState.Leaving, 90);
            yield return Hold(3);
            End();

            Time.captureFramerate = 0;
            File.WriteAllText(Path.Combine(outRoot, "agent_log.txt"), string.Join("\n", shop.Quiz.Agent.log.AsEnumerable().Reverse().Select(e => $"#{e.t} [{e.type}] {e.text}")));
        }
            /// <summary>후보 한 명의 방문: 말풍선 → 이야기 → 답 → 결과 → 음료 주문</summary>
        IEnumerator Visit(Customer c, bool right, float think, float result)
        {
            var quiz = game.Hud.Quiz;
            yield return UntilR(() => c.State == CustomerState.Waiting, 30); yield return Hold(.8f);
            yield return ClickBubble(c);
            yield return UntilR(() => quiz.Visible, 30); yield return Hold(think);
            string want = c.Question.want, pick = right ? want : quiz.Options.First(x => x != want);
            yield return Click(quiz.OptionButton(pick), result);
            yield return Click(quiz.DoneButton, .8f);
        }

        [UnityTest, Explicit, Timeout(3600000)] public IEnumerator 녹화_추가()
        {
            var join = QuizData.FindCandidate(2); // 이서윤(SF): 이미 두 권을 맞힌 후보
            File.WriteAllText(save, JsonUtility.ToJson(new SaveData
            {
                layoutId = "cafe_13py", nickname = "채원", created = true, tutorialDone = true,
                player = new PlayerSave { level = 3, gold = 2000, gems = 20, experience = 120 },
                staff = new System.Collections.Generic.List<StaffSave> { new StaffSave { slot = 0, id = "s2" } },
                courtship = new System.Collections.Generic.List<Court> { new Court { id = join.id, hits = 2, books = new System.Collections.Generic.List<string> { "코스모스", "타임머신" } } },
            }));
            yield return Open(true);
            Setup();
            var shop = game.Customers; var quiz = game.Hud.Quiz;

            // 7. 여러 후보가 이어서 온다: 에이전트가 매번 누구를, 어떤 책을 고르는지
            Begin("07_session");
            yield return Hold(1.5f);
            bool[] plan = { true, false, true, true, true };
            foreach (var right in plan)
            {
                Customer c = null; yield return Candidate(x => c = x);
                yield return Visit(c, right, 4.5f, right ? 3.5f : 6f);
            }
            yield return Hold(1);
            yield return Click(game.Hud.NoteButton, 4);
            var scroll = game.Hud.Note.GetComponentInChildren<ScrollRect>();
            yield return MoveTo(OfUI((RectTransform)scroll.transform), .5f);
            for (int i = 0; i <= 5 * Fps; i++) { scroll.verticalNormalizedPosition = 1 - Mathf.SmoothStep(0, 1, i / (5f * Fps)); yield return null; }
            yield return Hold(2.5f);
            yield return Click(game.Hud.Note.CloseButton, 1);
            End();
            yield return UntilR(() => shop.Customers.Count(x => x.IsCandidate) <= 1, 90);

            Time.captureFramerate = 0;
            File.WriteAllText(Path.Combine(outRoot, "agent_log2.txt"), string.Join("\n", shop.Quiz.Agent.log.AsEnumerable().Reverse().Select(e => $"#{e.t} [{e.type}] {e.text}")));
        }

        [UnityTest, Explicit, Timeout(3600000)] public IEnumerator 녹화_기능()
        {
            File.WriteAllText(save, JsonUtility.ToJson(new SaveData
            {
                layoutId = "cafe_13py", nickname = "채원", created = true, tutorialDone = true,
                player = new PlayerSave { level = 3, gold = 2000, gems = 20, experience = 120 },
                // 책 두 권을 이미 모았다 (동물 단골에게 권할 책)
                books = { new BookRecord { bookId = "unsu", level = 1, runs = 1, scenes = { "s1" } }, new BookRecord { bookId = "oz", level = 1, runs = 1 } },
            }));
            yield return Open(true);
            Setup();
            var shop = game.Customers; shop.AutoSpawn = false; // 부른 손님만
            yield return Hold(1);

            // 9. 동물 단골: 이야기를 듣고 책과 음료를 골라 추천, 친밀도와 도감
            Begin("09_animal");
            var who = game.Catalog.regulars[2]; Customer a = null;
            yield return UntilR(() => a ? a : a = shop.Spawn(who), 10);
            yield return UntilR(() => a.State == CustomerState.Waiting, 40); yield return Hold(1);
            yield return ClickBubble(a);
            var rec = game.Hud.Recommend; yield return UntilR(() => rec.Visible, 30); yield return Hold(6);
            yield return Click(rec.BookButton(a.Ask.wantBookId), 1.5f);
            yield return Click(rec.DrinkButton(a.Ask.drinkId), 1.5f);
            yield return Click(rec.SubmitButton, 6);
            yield return Click(rec.CloseButton, 2);
            yield return UntilR(() => a.State == CustomerState.Sitting, 40); yield return Hold(2);
            yield return Click(game.Hud.AlbumButton, 6);
            yield return Click(game.Hud.Album.CloseButton, 1);
            End();

            // 10. 책 읽기: 서가 → 이야기 속으로 → 고르기
            Begin("10_book");
            var books = game.Hud.Books; var shelf = game.Shelf;
            yield return Click(game.Hud.BooksButton, 3);
            yield return Click(books.EnterButton(shelf.Find("unsu")), 3);
            if (books.NoticeOpen) yield return Click(books.NoticeEnter, 1.5f);
            for (int i = 0; i < 12 && books.NextButton.gameObject.activeSelf; i++) yield return Click(books.NextButton, 2.2f);
            var choice = books.VisibleChoices.FirstOrDefault(b => b.interactable);
            if (choice) { yield return Hold(2); yield return Click(choice, 2.5f); }
            for (int i = 0; i < 4 && books.NextButton.gameObject.activeSelf; i++) yield return Click(books.NextButton, 2.2f);
            yield return Click(books.LeaveButton, 2);
            if (books.AnyOpen) { books.CloseAll(); yield return Hold(1); }
            End();

            // 11. 상점과 레벨업
            Begin("11_store_level");
            yield return Click(game.Hud.StoreButton, 4);
            var buy = game.Hud.Store.BuyButton("table");
            if (buy && buy.interactable) yield return Click(buy, 3);
            yield return Click(game.Hud.Store.CloseButton, 1.5f);
            game.Profile.AddExperience(game.Profile.ExperienceToNext - game.Profile.Experience);
            yield return UntilR(() => game.Hud.LevelUp.Visible, 30); yield return Hold(6);
            End();

            Time.captureFramerate = 0;
        }
    }
}
