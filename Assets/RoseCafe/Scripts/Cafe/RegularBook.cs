using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>한 번의 방문이 어떻게 끝났는가</summary>
    public enum VisitOutcome { Done, Failed, TimedOut }

    public struct AffinityChange
    {
        public int before, after, levelBefore, levelAfter;
        /// <summary>새로 받은 선물</summary>
        public List<AffinityLevel> rewards;
        public int Delta => after - before;
        public bool LevelUp => levelAfter > levelBefore;
        public int Gold => rewards?.Sum(r => r.gold) ?? 0;
        public int Gems => rewards?.Sum(r => r.gems) ?? 0;
    }

    /// <summary>
    /// 단골 명부. 설정(에셋)과 플레이 기록(세이브)을 이어 누가 올지, 친밀도가 얼마나 변하는지 정한다.
    /// 화면과 씬을 모르므로 테스트에서 그대로 쓸 수 있다.
    /// </summary>
    public class RegularBook
    {
        public const int MaxAffinity = 100;
        public const string FavoriteEvent = "favorite", SpecialOrderEvent = "special_order";

        readonly List<RegularCustomerData> all;
        readonly Dictionary<string, RegularSave> records = new Dictionary<string, RegularSave>();
        public RegularSettings Settings { get; }
        public IReadOnlyList<RegularCustomerData> All => all;
        /// <summary>지금 시각 (유닉스 초). 테스트에서 바꾼다.</summary>
        public Func<long> Now = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public RegularBook(RegularSettings settings, IEnumerable<RegularCustomerData> regulars, SaveData data)
        {
            Settings = settings;
            all = regulars.Where(r => r && !string.IsNullOrEmpty(r.customerId)).ToList();
            // 목록에 없는 예전 단골의 기록도 지우지 않고 그대로 둔다
            if (data != null) foreach (var r in data.regulars) if (r != null && !string.IsNullOrEmpty(r.id)) records[r.id] = r;
        }

        public RegularCustomerData Find(string id) => all.Find(r => r.customerId == id);
        public RegularSave Record(RegularCustomerData r)
        {
            if (!records.TryGetValue(r.customerId, out var s)) records[r.customerId] = s = new RegularSave { id = r.customerId };
            return s;
        }
        public List<RegularSave> Export() => records.Values.Where(r => r.visits > 0).ToList();
        public bool Met(RegularCustomerData r) => Record(r).visits > 0;
        public int Level(RegularCustomerData r) => Settings.LevelOf(Record(r).affinity);
        public AffinityLevel LevelInfo(RegularCustomerData r) => Settings.Info(Level(r));

        // ---- 등장 ----
        public float Weight(RegularCustomerData r) => r.spawnWeight * (1 + r.friendVisitBonus * Record(r).affinity / MaxAffinity);

        public bool CanVisit(RegularCustomerData r, int playerLevel, int served)
        {
            if (!r.characterPrefab || r.spawnWeight <= 0) return false;
            var rec = Record(r);
            // 이미 만난 단골은 조건이 바뀌어도 계속 온다
            if (rec.visits == 0 && (playerLevel < r.unlockCondition.playerLevel || served < r.unlockCondition.served)) return false;
            long gone = Now() - rec.lastVisit;
            return rec.visits == 0 || gone >= r.visitCooldown || gone < 0; // 기기 시계를 되돌렸으면 기다리게 하지 않는다
        }

        /// <summary>
        /// roll(0~1)로 다음 손님을 정한다. 단골이면 그 단골, 일반 손님이면 null.
        /// 뽑힌 단골이 올 수 없으면(방문 중, 쿨타임, 해금 전) 일반 손님이 온다. 그래서 다른 단골의 확률은 변하지 않는다.
        /// </summary>
        public RegularCustomerData Pick(double roll, Func<RegularCustomerData, bool> canVisit)
        {
            double total = Settings.normalWeight + all.Sum(r => (double)r.spawnWeight);
            bool nobodyElse = Settings.normalWeight <= 0;
            double at = roll * (nobodyElse ? all.Sum(r => (double)Weight(r)) : total);
            foreach (var r in all) if ((at -= Weight(r)) < 0) return canVisit(r) ? r : null;
            return null;
        }

        /// <summary>들어왔다</summary>
        public void Arrive(RegularCustomerData r)
        {
            var rec = Record(r);
            rec.visits++; rec.lastVisit = Now();
            Unlock(r, rec, Level(r));
        }
        /// <summary>나갔다. 쿨타임은 이때부터 센다.</summary>
        public void Depart(RegularCustomerData r) => Record(r).lastVisit = Now();

        // ---- 친밀도 ----
        /// <summary>방문의 결과를 친밀도에 반영한다. 방문 하나에 한 번만 부른다 (CustomerManager가 지킨다).</summary>
        public AffinityChange Settle(RegularCustomerData r, VisitOutcome outcome, bool favorite = false, bool satisfied = false)
        {
            var rec = Record(r); var s = Settings;
            int delta;
            if (outcome == VisitOutcome.TimedOut) delta = s.timedOut;
            else if (outcome == VisitOutcome.Failed) delta = s.orderFailed;
            else
            {
                delta = s.orderDone + (favorite ? s.favoriteBonus : 0) + (satisfied ? s.satisfiedBonus : 0);
                delta = (int)Math.Round(delta * r.affinityMultiplier, MidpointRounding.AwayFromZero);
                rec.orders++;
            }
            var change = new AffinityChange { before = rec.affinity, levelBefore = Level(r), rewards = new List<AffinityLevel>() };
            rec.affinity = Mathf.Clamp(rec.affinity + delta, 0, MaxAffinity);
            change.after = rec.affinity; change.levelAfter = Level(r);
            Unlock(r, rec, change.levelAfter);
            for (int l = 2; l <= change.levelAfter; l++)
            {
                if (rec.rewards.Contains(l)) continue; // 내려갔다 다시 올라도 선물은 한 번
                rec.rewards.Add(l);
                change.rewards.Add(s.Info(l));
            }
            return change;
        }

        void Unlock(RegularCustomerData r, RegularSave rec, int level)
        {
            foreach (var l in r.dialogue.greetings.Concat(r.dialogue.specials)) if (l.minLevel <= level && !rec.lines.Contains(l.id)) rec.lines.Add(l.id);
            foreach (var st in r.dialogue.stories) if (st.minLevel <= level && !rec.events.Contains(st.id)) rec.events.Add(st.id);
            if (level >= Settings.favoriteRevealLevel && !rec.events.Contains(FavoriteEvent)) rec.events.Add(FavoriteEvent);
            if (level >= r.dialogue.specialOrder.minLevel && !rec.events.Contains(SpecialOrderEvent)) rec.events.Add(SpecialOrderEvent);
        }

        /// <summary>오늘의 인사: 해금된 것 중 가장 높은 단계의 인사, 가끔 특별 대사 (rnd가 null이면 특별 대사는 하지 않는다)</summary>
        public string Greeting(RegularCustomerData r, System.Random rnd)
        {
            var rec = Record(r);
            var special = r.dialogue.specials.Where(l => rec.lines.Contains(l.id)).ToList();
            if (rnd != null && special.Count > 0 && rnd.NextDouble() < Settings.specialLineChance) return special[rnd.Next(special.Count)].text;
            return r.dialogue.greetings.Where(l => rec.lines.Contains(l.id)).OrderBy(l => l.minLevel).LastOrDefault()?.text ?? "";
        }
    }
}
