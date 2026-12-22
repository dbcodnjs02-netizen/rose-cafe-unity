using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RoseCafe.Tests
{
    /// <summary>북카페 타이쿤 story.test.cjs를 옮긴 것. 같은 규칙이 Unity에서도 지켜지는지 본다.</summary>
    public class StoryTests
    {
        static BookDefinition Load(string id)
        {
            var b = ScriptableObject.CreateInstance<BookDefinition>();
            JsonUtility.FromJsonOverwrite(File.ReadAllText(Path.Combine(Application.dataPath, "RoseCafe/Data/Books", id + ".json")), b);
            return b;
        }
        static readonly string[] Ids = { "unsu", "oz", "alice", "pride", "holmes", "frank", "socrates" };
        BookDefinition unsu, oz;
        List<BookDefinition> all;
        IEnumerable<BookDefinition> Books => all;
        [SetUp] public void SetUp() { all = Ids.Select(Load).ToList(); unsu = all[0]; oz = all[1]; }

        static StoryRun Copy(StoryRun r) => JsonUtility.FromJson<StoryRun>(JsonUtility.ToJson(r));
        /// <summary>선택할 때까지 글을 넘긴다</summary>
        static StoryRun Read(BookDefinition b, StoryRun run)
        {
            for (int guard = 0; !run.IsOver && !StoryEngine.Now(b, run).choosing; guard++) { Assert.Less(guard, 500); StoryEngine.Next(b, run); }
            return run;
        }
        /// <summary>이탈과 퍼즐의 틀린 답을 빼고 갈 수 있는 모든 길</summary>
        static List<(StoryRun run, int picks)> AllPaths(BookDefinition b)
        {
            var done = new List<(StoryRun, int)>();
            void Walk(StoryRun run, int picks)
            {
                Read(b, run);
                if (run.IsOver) { done.Add((run, picks)); return; }
                Assert.Less(picks, 20, "끝나지 않는 길");
                var cs = b.Scene(run.node).choices;
                for (int i = 0; i < cs.Count; i++)
                    if (cs[i].Kind == ChoiceKind.Path || cs[i].Kind == ChoiceKind.Emotion) { var c = Copy(run); StoryEngine.Choose(b, c, i); Walk(c, picks + 1); }
            }
            Walk(StoryEngine.Create(b), 0);
            return done;
        }
        static StoryRun Play(BookDefinition b, Dictionary<string, int> picks = null)
        {
            var run = StoryEngine.Create(b);
            while (!Read(b, run).IsOver) StoryEngine.Choose(b, run, picks != null && picks.TryGetValue(run.node, out var i) ? i : 0);
            return run;
        }

        [Test] public void 모든_길이_원작의_결말까지_이어지고_모든_장면에_갈_수_있다()
        {
            foreach (var b in Books)
            {
                var paths = AllPaths(b);
                var reached = new HashSet<string>(paths.SelectMany(p => p.run.seen));
                CollectionAssert.IsEmpty(b.scenes.Select(s => s.id).Where(id => !reached.Contains(id)), b.title);
                Assert.IsTrue(paths.All(p => p.run.over == "done"));
                Assert.AreEqual(1, paths.Select(p => p.run.node).Distinct().Count(), "결말은 하나");
            }
            Assert.IsTrue(AllPaths(unsu).All(p => p.run.money == 290), "어느 길로 가도 이 원 구십 전");
        }

        [Test] public void 책_한_권은_선택_순간_5개_숨은_장면은_1에서_2개()
        {
            foreach (var b in Books)
            {
                Assert.IsTrue(AllPaths(b).All(p => p.picks == 5), b.title);
                int hidden = b.scenes.Count(s => s.hidden);
                Assert.That(hidden, Is.InRange(1, 2));
                foreach (var s in b.scenes) foreach (var l in s.lines) Assert.LessOrEqual(l.text.Length, 62, l.text);
            }
        }

        [Test] public void 감정_조각_세_개를_한_번에_모을_수는_없다()
        {
            foreach (var b in Books) Assert.IsTrue(AllPaths(b).All(p => p.run.emotions.Count < b.emotions.Count));
        }

        [Test] public void 글을_다_읽기_전에는_고를_수_없고_고를_때는_넘어가지_않는다()
        {
            var run = StoryEngine.Create(unsu);
            StoryEngine.Choose(unsu, run, 0);
            Assert.AreEqual("s1", run.node);
            Read(unsu, run);
            int line = run.line;
            StoryEngine.Next(unsu, run);
            Assert.AreEqual(("s1", line), (run.node, run.line));
        }

        [Test] public void 원작을_벗어나면_페이지가_찢어지고_모두_찢어지면_책을_얻지_못한다()
        {
            foreach (var b in Books)
            {
                var run = Read(b, StoryEngine.Create(b));
                var first = run.node;
                int At() => b.Scene(run.node).choices.FindIndex(c => c.Kind == ChoiceKind.Break && !run.torn.Contains($"{run.node}:{b.Scene(run.node).choices.IndexOf(c)}"));
                int i = At();
                StoryEngine.Choose(b, run, i);
                Assert.AreEqual((2, first, "break"), (run.pages, run.node, run.asideKind));
                Read(b, run);
                StoryEngine.Choose(b, run, i); // 같은 이탈은 다시 찢어지지 않는다
                Assert.AreEqual(2, run.pages);
                while (!Read(b, run).IsOver) StoryEngine.Choose(b, run, Mathf.Max(0, At()));
                Assert.AreEqual("torn", run.over);
                var r = StoryEngine.Settle(b, run, null);
                Assert.IsFalse(r.gained);
                Assert.AreEqual(0, r.record.level);
                Assert.Greater(r.record.scenes.Count, 1, "본 장면은 남는다");
            }
        }

        [Test] public void 오즈_지혜_퍼즐은_틀려도_찢어지지_않고_힌트를_준다()
        {
            var run = StoryEngine.Create(oz);
            while (Read(oz, run).node != "o5") StoryEngine.Choose(oz, run, 0);
            foreach (var i in new[] { 1, 2 })
            {
                StoryEngine.Choose(oz, run, i);
                Assert.AreEqual(("o5", 3, "try"), (run.node, run.pages, run.asideKind));
                Read(oz, run);
            }
            StoryEngine.Choose(oz, run, 0);
            Assert.AreEqual("o6", run.node);
        }

        [Test] public void 끝까지_겪으면_별1_다시_들어가면_놓친_장면과_조각이_더해진다()
        {
            var cases = new[] {
                (unsu, new Dictionary<string, int> { ["s1"] = 1, ["s4"] = 1, ["s7"] = 2, ["s8"] = 2 }),
                (oz, new Dictionary<string, int> { ["o1"] = 1, ["o4"] = 1, ["o3"] = 2, ["o7"] = 2 }) };
            foreach (var (b, again) in cases)
            {
                var first = StoryEngine.Settle(b, Play(b), null);
                Assert.IsTrue(first.gained); Assert.AreEqual(1, first.record.level);
                var second = StoryEngine.Settle(b, Play(b, again), first.record);
                Assert.IsFalse(second.gained);
                CollectionAssert.AreEquivalent(StoryEngine.HiddenScenes(b), second.newScenes.Where(id => b.Scene(id).hidden));
                Assert.AreEqual(1, second.newEmotions.Count);
            }
        }

        [Test] public void 읽던_줄을_저장했다가_이어_읽고_깨진_기록은_버린다()
        {
            var run = Read(oz, StoryEngine.Create(oz));
            StoryEngine.Choose(oz, run, 2);
            Assert.AreEqual(JsonUtility.ToJson(run), JsonUtility.ToJson(StoryEngine.Normalize(oz, Copy(run))));
            StoryEngine.Next(oz, run); StoryEngine.Choose(oz, run, 1); StoryEngine.Next(oz, run);
            Assert.AreEqual(JsonUtility.ToJson(run), JsonUtility.ToJson(StoryEngine.Normalize(oz, Copy(run))));
            Assert.IsNull(StoryEngine.Normalize(oz, null));
            Assert.IsNull(StoryEngine.Normalize(oz, new StoryRun()));
            Assert.IsNull(StoryEngine.Normalize(oz, new StoryRun { node = "없음" }));
            Assert.AreEqual(oz.Scene("o1").lines.Count - 1, StoryEngine.Normalize(oz, new StoryRun { node = "o1", line = 999, pages = 99 }).line);
            var forged = new StoryRun { node = "o1", torn = new List<string> { "o1:0", "o1:2", "없음:1", "o1:2" } };
            Assert.AreEqual(oz.pages - 1, StoryEngine.Normalize(oz, forged).pages, "이탈 선택지만, 한 번씩만 센다");
        }

        [Test] public void 오즈는_은_구두를_쓰고_영화의_요소를_쓰지_않는다()
        {
            var all = JsonUtility.ToJson(oz);
            StringAssert.Contains("은 구두", all);
            foreach (var word in new[] { "루비", "빨간 구두", "무지개", "Ruby", "rainbow" }) StringAssert.DoesNotContain(word, all);
        }

        [Test] public void 운수_좋은_날의_손찌검은_선택지가_아니라_서술이다()
        {
            Assert.IsFalse(string.IsNullOrEmpty(unsu.notice), "들어가기 전 안내");
            foreach (var s in unsu.scenes) foreach (var c in s.choices) foreach (var w in new[] { "때리", "때린", "손찌검", "주먹", "발길" }) StringAssert.DoesNotContain(w, c.label + c.text);
        }

        [Test] public void 서가는_정산하고_경험치를_주고_세이브로_이어진다()
        {
            var profile = new PlayerProfile(ScriptableObject.CreateInstance<PlayerStartData>(), null);
            var shelf = new BookShelf(new List<BookDefinition> { unsu, oz }, profile, null);
            shelf.Enter(unsu);
            Read(unsu, shelf.Run);
            shelf.Choose(0);
            var save = new SaveData(); shelf.Export(save);
            var json = JsonUtility.ToJson(save);

            var again = new BookShelf(new List<BookDefinition> { unsu, oz }, profile, JsonUtility.FromJson<SaveData>(json));
            Assert.AreEqual(JsonUtility.ToJson(shelf.Run), JsonUtility.ToJson(again.Run), "읽던 곳에서 이어 읽는다");
            while (!Read(unsu, again.Run).IsOver) again.Choose(0);
            int before = profile.Experience + profile.Level * 100000;
            var f = again.Finish().Value;
            Assert.IsTrue(f.done); Assert.IsTrue(f.result.gained); Assert.Greater(f.xp, 0);
            Assert.Greater(profile.Experience + profile.Level * 100000, before);
            Assert.IsNull(again.Run);
            Assert.AreEqual(1, again.Level(unsu));
            Assert.AreEqual(1, again.CollectedCount);
            Assert.IsNull(again.Finish(), "두 번 정산하지 않는다");
        }

        [Test] public void 목록에_책_일곱_권이_들어_있다()
        {
            var c = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/RoseCafe/Data/GameCatalog.asset");
            CollectionAssert.AreEqual(Ids, c.books.Select(b => b.id));
            Assert.AreEqual(9, c.books[0].scenes.Count); Assert.AreEqual(12, c.books[1].scenes.Count);
            foreach (var b in c.books.Skip(2)) Assert.AreEqual(7, b.scenes.Count, b.title);
            Assert.AreEqual("BC 399", c.books[6].YearLabel); Assert.AreEqual("1924", c.books[0].YearLabel);
        }

        [Test] public void 새로_넣은_다섯_권은_모두_단골_후보_퀴즈에_나오는_책이다()
        {
            foreach (var b in all.Skip(2))
            {
                Assert.IsTrue(Quiz.QuizData.Books.Any(q => q.title == b.title), b.title);
                Assert.AreEqual(3, b.emotionAsks.Count, b.title);
                Assert.IsTrue(b.scenes.Count(s => !string.IsNullOrEmpty(s.ask)) >= 5, b.title);
            }
        }

        [Test] public void 모든_장면에_배경과_인물_그림이_있고_고르는_대상이_무대에_있다()
        {
            var c = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/RoseCafe/Data/GameCatalog.asset");
            Assert.NotNull(c.storyArt);
            foreach (var b in c.books) foreach (var s in b.scenes)
            {
                Assert.NotNull(c.storyArt.Background(s.bg), $"{b.id}/{s.id} 배경 {s.bg}");
                foreach (var m in s.stage) Assert.NotNull(c.storyArt.Figure(m.id, m.face), $"{b.id}/{s.id} 인물 {m.id}");
                foreach (var ch in s.choices) if (!string.IsNullOrEmpty(ch.target))
                    Assert.IsTrue(s.stage.Any(m => m.id == ch.target) || s.spots.Any(p => p.id == ch.target), $"{b.id}/{s.id} 대상 {ch.target}");
            }
            Assert.NotNull(c.storyArt.Figure("me", "talk"), "내 캐릭터의 말하는 얼굴");
        }
    }
}
