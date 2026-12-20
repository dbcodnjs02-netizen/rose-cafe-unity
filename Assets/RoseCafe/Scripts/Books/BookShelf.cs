using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    public struct FinishResult { public SettleResult result; public int xp; public bool done; }

    /// <summary>모은 책과 지금 읽는 중인 책. 경험치 계산은 북카페 타이쿤과 같다 (다음 레벨까지의 비율).</summary>
    public class BookShelf
    {
        /// <summary>북카페 타이쿤 bar.js의 XP: 처음 끝까지 겪으면 1.5레벨분, 새로 찾은 숨은 장면·감정 조각마다 0.25레벨분</summary>
        public const float XpFinish = 1.5f, XpFind = .25f;

        readonly Dictionary<string, BookRecord> records = new Dictionary<string, BookRecord>();
        readonly List<BookDefinition> books;
        readonly PlayerProfile profile;

        public StoryRun Run { get; private set; }
        public BookDefinition RunBook => Run == null ? null : Find(Run.bookId);
        public IReadOnlyList<BookDefinition> Books => books;
        public event Action Changed;

        public BookShelf(List<BookDefinition> books, PlayerProfile profile, SaveData save)
        {
            this.books = books;
            this.profile = profile;
            if (save == null) return;
            foreach (var r in save.books) if (r != null && Find(r.bookId)) records[r.bookId] = r;
            if (save.hasRun) Run = StoryEngine.Normalize(Find(save.run.bookId), save.run);
            if (Run != null && Run.IsOver) Run = null;
        }

        public BookDefinition Find(string id) => books.Find(b => b && b.id == id);
        public BookRecord Record(BookDefinition b) => records.TryGetValue(b.id, out var r) ? r : null;
        public int Level(BookDefinition b) => Record(b)?.level ?? 0;
        public int CollectedCount { get { int n = 0; foreach (var r in records.Values) if (r.level > 0) n++; return n; } }

        /// <summary>책에 들어간다. 읽던 책이 있으면 그 책을 이어서 읽는다.</summary>
        public StoryRun Enter(BookDefinition book)
        {
            if (Run == null || Run.bookId != book.id) Run = StoryEngine.Create(book);
            Changed?.Invoke();
            return Run;
        }

        public void Next() { if (Run == null) return; StoryEngine.Next(RunBook, Run); Changed?.Invoke(); }
        public void Choose(int i) { if (Run == null) return; StoryEngine.Choose(RunBook, Run, i); Changed?.Invoke(); }

        /// <summary>책을 잠시 덮는다. 진행은 그대로 저장된다.</summary>
        public void Leave() => Changed?.Invoke();

        /// <summary>끝난 이야기를 정산한다. 끝나지 않았으면 null.</summary>
        public FinishResult? Finish()
        {
            if (Run == null || !Run.IsOver) return null;
            var book = RunBook;
            var res = StoryEngine.Settle(book, Run, Record(book));
            records[book.id] = res.record;
            var over = Run.over;
            int hidden = res.newScenes.FindAll(id => book.Scene(id).hidden).Count;
            float share = (res.gained ? XpFinish : 0) + (hidden + res.newEmotions.Count) * XpFind;
            int xp = share > 0 ? Mathf.Max(1, Mathf.RoundToInt(share * profile.ExperienceToNext)) : 0;
            Run = null;
            if (xp > 0) profile.AddExperience(xp);
            Changed?.Invoke();
            return new FinishResult { result = res, xp = xp, done = over == "done" };
        }

        public void Export(SaveData data)
        {
            data.books = new List<BookRecord>(records.Values);
            data.hasRun = Run != null;
            data.run = Run ?? new StoryRun();
        }
    }
}
