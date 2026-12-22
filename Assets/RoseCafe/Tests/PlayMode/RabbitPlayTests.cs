using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RoseCafe.Tests
{
    public abstract class RabbitScene
    {
        protected string save;
        protected GameRoot game;

        [SetUp] public void SetUp()
        {
            save = Path.Combine(Path.GetTempPath(), "rosecafe_rabbit.json");
            File.WriteAllText(save, JsonUtility.ToJson(new SaveData { layoutId = "cafe_13py", nickname = "테스트", created = true, tutorialDone = true, player = new PlayerSave { level = 1, gold = 1000, gems = 20 } }));
            SaveService.PathOverride = save;
        }
        [TearDown] public void TearDown() { Time.timeScale = 1; SaveService.PathOverride = null; if (File.Exists(save)) File.Delete(save); }

        /// <summary>다 마신 손님에게는 바로 계산하러 간다</summary>
        protected void PayAll() { foreach (var c in game.Customers.Customers.ToList()) if (c.State == CustomerState.Paying) game.Customers.Tap(c); }

        /// <param name="moreSeats">손님 셋이 함께 있을 수 있게 테이블과 의자 둘을 더 놓는다</param>
        protected IEnumerator Open(bool moreSeats = false)
        {
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null; yield return null;
            game = Object.FindAnyObjectByType<GameRoot>();
            game.Customers.AutoSpawn = false; // 부른 손님만
            if (game.Room.OwnedCount(game.Catalog.FindFurniture("table")) == 0) game.Room.SetOwned("table", 1);
            if (game.Room.Placed.Count == 0) // 다시 켰을 때는 저장된 배치 그대로
            foreach (var (id, x, y, r) in new[] { ("counter", 1, 7, 0), ("coffee_machine", 4, 7, 0), ("table", 5, 4, 0), ("chair", 4, 4, 3), ("chair", 6, 4, 1) })
                Assert.NotNull(game.Room.Place(game.Catalog.FindFurniture(id), new GridPose(new Vector2Int(x, y), r)), id);
            if (moreSeats && game.Room.Placed.Count == 5)
            {
                game.Room.SetOwned("table", 2); game.Room.SetOwned("chair", 4);
                foreach (var (id, x, y, r) in new[] { ("table", 5, 1, 0), ("chair", 4, 1, 3), ("chair", 6, 1, 1) })
                    Assert.NotNull(game.Room.Place(game.Catalog.FindFurniture(id), new GridPose(new Vector2Int(x, y), r)), id + " 2");
            }
            yield return null;
        }

        /// <summary>실제로 그려지는 정점의 가장 낮은 높이 (매장 바닥 기준)</summary>
        protected float Lowest(AnimalBody b)
        {
            var mesh = new Mesh(); b.Body.BakeMesh(mesh, true);
            float low = float.MaxValue; var m = b.Body.transform.localToWorldMatrix;
            foreach (var v in mesh.vertices) low = Mathf.Min(low, m.MultiplyPoint3x4(v).y);
            Object.Destroy(mesh);
            return low - game.Room.transform.position.y;
        }

        protected virtual string Prefix => "rabbit_";
        protected IEnumerator Shot(string name, Vector3? look = null, float zoom = 0)
        {
            const int w = 1920, h = 1080;
            var cam = game.CameraRig.Camera; var canvas = game.Hud.GetComponent<Canvas>();
            if (zoom > 0) game.CameraRig.ZoomAt(zoom, new Vector2(Screen.width, Screen.height) * .5f);
            if (look.HasValue) game.CameraRig.MoveFocus(look.Value);
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
            var safe = (RectTransform)canvas.transform.GetChild(0);
            safe.GetComponent<SafeArea>().enabled = false; safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one; safe.offsetMin = safe.offsetMax = Vector2.zero;
            yield return null; yield return null;
            game.CameraRig.SendMessage("LateUpdate"); Canvas.ForceUpdateCanvases(); cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/Screenshots")); Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, Prefix + name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex); cam.targetTexture = null; rt.Release(); Object.Destroy(rt);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; safe.GetComponent<SafeArea>().enabled = true;
            yield return null;
        }

        protected IEnumerator Until(System.Func<bool> done, float seconds) { for (float t = Time.time + seconds; !done() && Time.time < t;) yield return null; if (!done()) Assert.Fail("시간 안에 끝나지 않았다: " + State()); }
        string State() => $"점장 {game.Avatar.Cell} 할 일 {game.Customers.JobCount} 멈춤 {game.Customers.Paused} 빈자리 {game.Customers.SeatLeft} | " + string.Join(" | ", game.Customers.Customers.Select(c => $"{(c.IsRegular ? c.Regular.customerId : "토끼")} {c.State} {c.Cell} 기다림 {c.Waited:0}/{c.Patience:0}"));
    }

    /// <summary>토끼 손님이 들어와서 나갈 때까지: 동작 순서, 바닥, 겹침</summary>
    public class RabbitPlayTests : RabbitScene
    {
        [UnityTest, Timeout(170000)] public IEnumerator 토끼_셋이_들어와_주문하고_앉았다가_나간다()
        {
            yield return Open();
            var shop = game.Customers;
            Assert.AreEqual(new[] { "Chestnut", "Pebble", "Vanilla" }, shop.Guests.Select(g => g.name).ToArray());
            Assert.AreEqual(1, shop.Guests.Select(g => g.weight).Distinct().Count(), "처음 비율은 모두 같다");
            Time.timeScale = 2;
            var all = new List<Customer>(); var seen = new Dictionary<Customer, HashSet<string>>(); var states = new Dictionary<Customer, HashSet<CustomerState>>();
            float low = 9, still = 9, moving = 9, me = 9, sitLow = 9; int frame = 0;
            var names = new[] { "Idle", "Walk", "Wait", "Sit", "Order", "Happy", "Leave" };
            for (float until = Time.time + 260; Time.time < until;)
            {
                // 세 종류를 하나씩: 다른 종류의 비율을 0으로 두고 부른다 (Inspector에서 하는 것과 같다)
                if (all.Count < 3 && (all.Count == 0 || all[all.Count - 1].State >= CustomerState.Waiting))
                {
                    for (int i = 0; i < 3; i++) shop.Guests[i].weight = i == all.Count ? 1 : 0;
                    var c = shop.Spawn(null, false);
                    if (c) { StringAssert.Contains(shop.Guests[all.Count].name, c.Appearance.name); all.Add(c); seen[c] = new HashSet<string>(); states[c] = new HashSet<CustomerState>(); }
                }
                var live = all.Where(c => c).ToList();
                foreach (var c in live)
                {
                    states[c].Add(c.State);
                    var body = (AnimalBody)c.Appearance; var info = body.Animator.GetCurrentAnimatorStateInfo(0);
                    foreach (var n in names) if (info.IsName(n)) seen[c].Add(n);
                    if (c.State == CustomerState.Paying || (c.State == CustomerState.Waiting && seen[c].Contains("Wait"))) shop.Tap(c);
                    if (frame % 3 == 0) { float y = Lowest(body); if (c.Appearance.Sitting) sitLow = Mathf.Min(sitLow, y); else low = Mathf.Min(low, y); }
                }
                for (int i = 0; i < live.Count; i++) for (int j = i + 1; j < live.Count; j++)
                {
                    var d = live[i].transform.position - live[j].transform.position; d.y = 0;
                    if (live[i].Walking || live[j].Walking) moving = Mathf.Min(moving, d.magnitude); else still = Mathf.Min(still, d.magnitude);
                }
                foreach (var c in live) { var d = c.transform.position - game.Avatar.transform.position; d.y = 0; me = Mathf.Min(me, d.magnitude); }
                frame++;
                Assert.LessOrEqual(live.Count(c => c.Seat), 2, "의자 수보다 많이 오지 않는다");
                if (all.Count == 3 && live.Count == 0) break;
                yield return null;
            }
            Debug.Log($"[Rabbit] 바닥 {low:F3}m, 앉은 발 {sitLow:F3}m, 멈춘 손님 사이 {still:F2}m, 걷는 손님 사이 {moving:F2}m, 내 캐릭터와 {me:F2}m, 화면 {frame}장");
            Assert.IsTrue(all.Count == 3 && all.All(c => !c), "모두 나갔다");
            foreach (var kv in seen) CollectionAssert.IsSupersetOf(kv.Value, new[] { "Walk", "Order", "Wait", "Happy", "Leave" });
            foreach (var kv in states) CollectionAssert.IsSupersetOf(kv.Value, new[] { CustomerState.Entering, CustomerState.Waiting, CustomerState.Preparing, CustomerState.Leaving });
            Assert.GreaterOrEqual(seen.Values.Count(s => s.Contains("Sit")), 2, "의자 두 개에 앉는다");
            Assert.Greater(low, -.01f, "바닥에 파묻히지 않는다");
            if (still < 9) Assert.Greater(still, .62f, "멈춰 있을 때 겹치지 않는다");
            Assert.Greater(moving, .45f, "걸을 때도 서로 통과하지 않는다"); Assert.Greater(me, .45f, "내 캐릭터와도 통과하지 않는다");
            Assert.AreEqual(3, game.Customers.Served);
        }
    }

    /// <summary>토끼 손님 화면. 실행: -testFilter RoseCafe.Tests.RabbitTour (결과는 Logs/Screenshots/rabbit_*)</summary>
    [Category("Screenshots"), Explicit("스크린샷용")]
    public class RabbitTour : RabbitScene
    {
        [UnityTest, Timeout(170000)] public IEnumerator 촬영()
        {
            yield return Open(true);
            var shop = game.Customers; var c = new Customer[3];
            for (int i = 0; i < 3; i++)
            {
                for (int k = 0; k < 3; k++) shop.Guests[k].weight = k == i ? 1 : 0;
                yield return Until(() => c[i] ? c[i] : c[i] = shop.Spawn(null, false), 30);
                if (i == 0) { for (float t = Time.time + 1.2f; Time.time < t;) yield return null; yield return Shot("1_enter"); }
                yield return Until(() => c[i].State == CustomerState.Waiting, 40);
                if (i == 0) { for (float t = Time.time + .55f; Time.time < t;) yield return null; yield return Shot("2_order", c[0].transform.position, 100); }
            }
            for (float t = Time.time + 1.6f; Time.time < t;) yield return null;
            game.CameraRig.ResetView();
            yield return Shot("3_waiting");
            yield return Shot("4_waiting_close", c[1].transform.position, 100);
            shop.Tap(c[0]); shop.Tap(c[1]);
            yield return Until(() => c[0].Progress > .5f, 30); yield return Shot("9_making", game.Avatar.transform.position, 100);
            yield return Until(() => game.Avatar.Carrying, 30); Time.timeScale = .2f;
            yield return Shot("10_carry", game.Avatar.transform.position, 100); Time.timeScale = 1;
            yield return Until(() => c[0].State == CustomerState.ToSeat, 30);
            for (float t = Time.time + .4f; Time.time < t;) yield return null;
            yield return Shot("5_happy");
            yield return Until(() => c[0].Appearance.Sitting && c[1].Appearance.Sitting, 40);
            yield return Shot("6_sitting", c[0].transform.position, 100);
            shop.Tap(c[2]);
            yield return Until(() => c[0].State == CustomerState.Paying, 60); yield return null; yield return Shot("11_pay", c[0].transform.position, 100);
            yield return Until(() => c[2].State == CustomerState.Paying, 60);
            shop.Tap(c[2]);
            yield return Until(() => c[2].State == CustomerState.Leaving, 20);
            for (float t = Time.time + 1.75f; Time.time < t;) yield return null;
            yield return Shot("7_leave", c[2].transform.position, 100);
            for (float t = Time.time + 1.2f; Time.time < t;) yield return null;
            yield return Shot("8_leave_walk", c[2].transform.position, 100);
        }
    }
}
