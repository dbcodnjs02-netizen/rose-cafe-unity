using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>
    /// 단골이 오늘 털어놓는 이야기. 고민(책 단서)과 기분(음료 단서)을 함께 말한다.
    /// wantBookId가 null이면 내 서가에 맞는 책이 없는 고민이다. "아직 맞는 책이 없어요"가 정답이다.
    /// </summary>
    [Serializable]
    public class RegularAsk
    {
        public string regularId;
        public string wantBookId;
        /// <summary>단서가 나온 책 (서가에 없는 책일 수도 있다)</summary>
        public string sourceBookId;
        /// <summary>scene: 장면을 손님의 말로 / emotion: 감정 조각 두 개를 손님의 처지로</summary>
        public string clueKind;
        public string sceneId;
        public string clue;
        public string drinkId;
        public string moodLine;
        /// <summary>친한 단골의 특별 주문 (맞히면 돈을 더 준다)</summary>
        public bool special;
        /// <summary>Bestseller 에이전트가 이 이야기를 고른 이유 (에이전트 없이 만들면 빈칸)</summary>
        public string why = "", agentKind = "";
        /// <summary>고를 수 있는 책 (내 서가에서 ★1 이상)</summary>
        public List<string> options = new List<string>();
    }

    public enum RecommendKind { Match, Honest, Partial, Miss }

    public struct RecommendResult
    {
        public RecommendKind book;
        public bool drink;
        public int coins, xp;
        /// <summary>선호 메뉴를 냈다 / 책과 음료가 모두 빗나갔다</summary>
        public bool favorite, failed;
        public AffinityChange affinity;
        public bool BookOk => book == RecommendKind.Match || book == RecommendKind.Honest;
    }

    /// <summary>
    /// 단골 응대 규칙 (북카페 타이쿤 bar.js의 밤 추천을 낮 카페로 옮김).
    /// 책: 맞히면 100 × 책 레벨 배수, 정직한 거절 30, 감정이 겹치는 다른 책 30. 음료: 기분에 맞으면 +30.
    /// 경험치는 다음 레벨까지 필요한 양에 대한 비율: 책 0.6(정직한 거절 0.3), 음료 0.1.
    /// </summary>
    public static class RegularTalk
    {
        public const int BookPay = 100, Partial = 30, Honest = 30, DrinkBonus = 30;
        public const float XpMatch = .6f, XpHonest = .3f, XpDrink = .1f;
        /// <summary>서가에 책이 있어도 가끔 서가에 없는 책을 찾는다 (정직하게 거절할 기회)</summary>
        public const float StrangerChance = .2f;
        static readonly float[] LevelRate = { 0, 1, 1.5f, 2 };

        static T Any<T>(IList<T> list, System.Random r) => list[r.Next(list.Count)];

        /// <summary>오늘의 이야기를 만든다. level(book)은 내 서가의 ★ 수, record(book)은 본 장면과 얻은 감정, menu는 지금 만들 수 있는 음료.</summary>
        public static RegularAsk Make(RegularCustomerData who, RegularSave played, IReadOnlyList<BookDefinition> books, Func<BookDefinition, BookRecord> record, System.Random r, IReadOnlyList<Drink> menu = null, Quiz.AgentState agent = null)
        {
            var ask = MakeAll(who, played, books, record, r, menu, agent);
            Trim(ask, books, agent, r);
            return ask;
        }

        /// <summary>추천 화면에 한 번에 보이는 책 보기 수 ("아직 맞는 책이 없어요" 버튼은 따로)</summary>
        public const int MaxOptions = 3;

        /// <summary>
        /// 서가의 책이 많으면 보기를 MaxOptions권으로 줄인다. 정답 책은 꼭 넣고, 에이전트가 기억하는 '이 책과 헷갈렸던 책'을 먼저,
        /// 나머지는 무작위로 채운다. 보기 순서는 서가 순서라서 정답 자리로 답을 알 수 없다.
        /// </summary>
        static void Trim(RegularAsk ask, IReadOnlyList<BookDefinition> books, Quiz.AgentState agent, System.Random r)
        {
            if (ask.options.Count <= MaxOptions) return;
            var keep = new List<string>();
            if (!string.IsNullOrEmpty(ask.wantBookId) && ask.options.Contains(ask.wantBookId)) keep.Add(ask.wantBookId);
            var mem = agent?.regulars?.Find(m => m.key == (ask.wantBookId ?? Quiz.RegularAgent.None));
            if (mem != null)
                foreach (var c in mem.confused.OrderByDescending(c => c.count))
                {
                    var b = books.FirstOrDefault(x => x && $"『{x.title}』" == c.title);
                    if (b && ask.options.Contains(b.id) && !keep.Contains(b.id) && keep.Count < MaxOptions) keep.Add(b.id);
                }
            var rest = ask.options.Where(id => !keep.Contains(id)).ToList();
            while (keep.Count < MaxOptions && rest.Count > 0) { int i = r.Next(rest.Count); keep.Add(rest[i]); rest.RemoveAt(i); }
            ask.options = ask.options.Where(keep.Contains).ToList();
        }

        static RegularAsk MakeAll(RegularCustomerData who, RegularSave played, IReadOnlyList<BookDefinition> books, Func<BookDefinition, BookRecord> record, System.Random r, IReadOnlyList<Drink> menu, Quiz.AgentState agent)
        {
            var owned = new List<BookDefinition>();
            var unowned = new List<BookDefinition>();
            foreach (var b in books) if (b) ((record(b)?.level ?? 0) > 0 ? owned : unowned).Add(b);

            var ask = new RegularAsk { regularId = who.customerId };
            foreach (var b in owned) ask.options.Add(b.id);
            var drink = PickDrink(who, played, r, menu ??= CafeMenu.Drinks);
            ask.drinkId = drink.id;
            ask.moodLine = Any(drink.moods, r);
            var order = who.dialogue.specialOrder;
            if (played.events.Contains(RegularBook.SpecialOrderEvent) && !string.IsNullOrEmpty(order.line) && menu.Contains(CafeMenu.FindDrink(who.favoriteMenu)) && r.NextDouble() < order.chance)
            { ask.special = true; ask.drinkId = who.favoriteMenu; ask.moodLine = order.line; }

            if (agent != null && Agentic(ask, who, owned, unowned, record, agent, r)) return ask;

            bool stranger = owned.Count == 0 || (unowned.Count > 0 && r.NextDouble() < StrangerChance);
            if (stranger && unowned.Count > 0)
            {
                var b = Any(unowned, r);
                ask.wantBookId = null; ask.sourceBookId = b.id;
                // 읽지 않은 책은 숨은 장면을 빼고 아무 장면이나
                var scenes = b.scenes.FindAll(s => !s.hidden && !string.IsNullOrEmpty(s.ask));
                var sc = Any(scenes, r);
                ask.clueKind = "scene"; ask.sceneId = sc.id; ask.clue = sc.ask;
                return ask;
            }

            var want = Any(owned, r);
            var rec = record(want);
            ask.wantBookId = want.id; ask.sourceBookId = want.id;
            // 직접 본 장면과 직접 얻은 감정 조각에서만 단서를 낸다
            var seen = want.scenes.FindAll(s => !string.IsNullOrEmpty(s.ask) && rec != null && rec.scenes.Contains(s.id));
            var felt = want.emotionAsks.FindAll(p => Felt(p, rec));
            if (seen.Count == 0) seen = want.scenes.FindAll(s => !s.hidden && !string.IsNullOrEmpty(s.ask));
            if (felt.Count > 0 && (seen.Count == 0 || r.Next(2) == 0))
            {
                var p = Any(felt, r);
                ask.clueKind = "emotion"; ask.clue = p.line;
            }
            else
            {
                var sc = Any(seen, r);
                ask.clueKind = "scene"; ask.sceneId = sc.id; ask.clue = sc.ask;
            }
            return ask;
        }

        /// <summary>책 하나에서 플레이어가 받을 수 있는 단서: 서가의 책은 직접 본 장면과 얻은 감정, 없는 책은 숨은 장면을 뺀 장면</summary>
        static Quiz.ShelfChoice Choice(BookDefinition b, BookRecord rec, bool owned)
        {
            var c = new Quiz.ShelfChoice { key = owned ? b.id : Quiz.RegularAgent.None, title = b.title };
            if (!owned) { c.scenes = b.scenes.FindAll(s => !s.hidden && !string.IsNullOrEmpty(s.ask)).ConvertAll(s => s.id); return c; }
            var seen = b.scenes.FindAll(s => !string.IsNullOrEmpty(s.ask) && rec != null && rec.scenes.Contains(s.id));
            if (seen.Count == 0) seen = b.scenes.FindAll(s => !s.hidden && !string.IsNullOrEmpty(s.ask));
            c.scenes = seen.ConvertAll(s => s.id);
            c.feels = b.emotionAsks.FindAll(p => Felt(p, rec)).ConvertAll(p => p.line);
            return c;
        }

        /// <summary>Bestseller 에이전트가 책과 단서를 정한다. 서가에 없는 책은 하나를 골라 '없는 책' 한 항목으로 본다.</summary>
        static bool Agentic(RegularAsk ask, RegularCustomerData who, List<BookDefinition> owned, List<BookDefinition> unowned, Func<BookDefinition, BookRecord> record, Quiz.AgentState agent, System.Random r)
        {
            var choices = owned.ConvertAll(b => Choice(b, record(b), true));
            BookDefinition stranger = unowned.Count > 0 ? Any(unowned, r) : null;
            if (stranger) choices.Add(Choice(stranger, null, false));
            var plan = Quiz.RegularAgent.Plan(agent, who.characterName + "님", choices, r.NextDouble);
            if (plan == null) return false;
            var book = plan.key == Quiz.RegularAgent.None ? stranger : owned.Find(b => b.id == plan.key);
            ask.wantBookId = plan.key == Quiz.RegularAgent.None ? null : book.id;
            ask.sourceBookId = book.id;
            ask.clueKind = plan.clueKind;
            if (plan.clueKind == "scene") { var sc = book.scenes.Find(s => s.id == plan.clue); ask.sceneId = sc.id; ask.clue = sc.ask; }
            else ask.clue = plan.clue;
            ask.why = plan.why; ask.agentKind = plan.kind;
            return true;
        }

        /// <summary>추천 결과를 에이전트에게 알린다</summary>
        public static void Tell(Quiz.AgentState agent, RegularAsk ask, RegularCustomerData who, Func<string, BookDefinition> find, string pickedBook, bool ok)
        {
            if (agent == null || string.IsNullOrEmpty(ask.why)) return;
            var src = find(ask.sourceBookId);
            var plan = new Quiz.RegularPlan { key = ask.wantBookId ?? Quiz.RegularAgent.None, title = src ? src.title : ask.sourceBookId, clueKind = ask.clueKind, clue = ask.clueKind == "scene" ? ask.sceneId : ask.clue, kind = ask.agentKind, why = ask.why };
            var picked = pickedBook == null ? null : find(pickedBook);
            Quiz.RegularAgent.Observe(agent, plan, picked ? $"『{picked.title}』" : null, ok, who.characterName + "님");
        }

        /// <summary>오늘 마시고 싶은 음료: 새 메뉴를 좋아하면 안 마셔 본 것부터, 아니면 favoriteChance만큼 선호 메뉴</summary>
        static Drink PickDrink(RegularCustomerData who, RegularSave rec, System.Random r, IReadOnlyList<Drink> menu)
        {
            var all = new List<Drink>(menu);
            if (who.lovesNewMenu)
            {
                var fresh = all.FindAll(d => !rec.tasted.Contains(d.id));
                if (fresh.Count > 0) return Any(fresh, r);
            }
            var fav = CafeMenu.FindDrink(who.favoriteMenu);
            return all.Contains(fav) && r.NextDouble() < who.favoriteChance ? fav : Any(all, r);
        }

        static bool Felt(PairLine p, BookRecord rec)
        {
            if (rec == null || string.IsNullOrEmpty(p.pair)) return false;
            foreach (var e in p.pair.Split('+')) if (!rec.emotions.Contains(e)) return false;
            return true;
        }

        /// <summary>추천을 판정한다. pickedBook이 null이면 "아직 맞는 책이 없어요".</summary>
        public static RecommendResult Judge(RegularAsk ask, string pickedBook, string pickedDrink, Func<string, BookDefinition> find, Func<string, int> level, int xpToNext)
        {
            var res = new RecommendResult();
            float xp = 0;
            if (ask.wantBookId == null)
            {
                res.book = pickedBook == null ? RecommendKind.Honest : RecommendKind.Miss;
                if (res.book == RecommendKind.Honest) { res.coins += Honest; xp += XpHonest; }
            }
            else if (pickedBook == ask.wantBookId)
            {
                res.book = RecommendKind.Match;
                res.coins += Mathf.RoundToInt(BookPay * LevelRate[Mathf.Clamp(level(pickedBook), 1, 3)]);
                xp += XpMatch;
            }
            else if (pickedBook != null && Overlap(find(pickedBook), find(ask.wantBookId)))
            {
                res.book = RecommendKind.Partial; res.coins += Partial;
            }
            else res.book = RecommendKind.Miss;

            var drink = CafeMenu.FindDrink(pickedDrink);
            res.drink = pickedDrink == ask.drinkId;
            res.coins += drink != null ? drink.price : 0;
            if (res.drink) { res.coins += DrinkBonus; xp += XpDrink; }
            res.xp = xp > 0 ? Mathf.Max(1, Mathf.RoundToInt(xp * xpToNext)) : 0;
            return res;
        }

        static bool Overlap(BookDefinition a, BookDefinition b)
        {
            if (!a || !b) return false;
            foreach (var e in a.emotions) if (b.emotions.Contains(e)) return true;
            return false;
        }
    }
}
