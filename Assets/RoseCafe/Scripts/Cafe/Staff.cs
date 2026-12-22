using System;
using System.Collections.Generic;

namespace RoseCafe
{
    /// <summary>직원 한 명 (북카페 타이쿤의 알바 6명을 그대로). speed는 걷기·음료 만들기 속도 배수.</summary>
    public class StaffProfile
    {
        public string id, name, line;
        public float speed;
        public int seed; // 생김새를 정하는 값
    }

    /// <summary>직원 자리: 레벨이 되면 열리고, 고용할 때 코인을 낸다</summary>
    public struct StaffSlot { public int level, coins; }

    [Serializable] public class StaffSave { public int slot; public string id; }

    /// <summary>
    /// 직원 규칙. 웹은 Lv.5/10/50/100에 한 자리씩(최대 4명)이었지만, Unity는 레벨 단계가 짧아 Lv.3/5/6에 한 자리씩(최대 3명) 연다.
    /// 직원은 일반 손님의 주문 받기 → 음료 만들기 → 가져다주기와 모든 손님의 계산을 알아서 한다.
    /// 단골과 단골 후보의 이야기(책 추천)는 점장만 들을 수 있다.
    /// </summary>
    public static class StaffRules
    {
        public static readonly StaffSlot[] Slots =
        {
            new StaffSlot { level = 3, coins = 400 },
            new StaffSlot { level = 5, coins = 900 },
            new StaffSlot { level = 6, coins = 1600 },
        };

        public static readonly StaffProfile[] Pool =
        {
            new StaffProfile { id = "s1", name = "민지", speed = 1.0f, line = "책 정리는 맡겨 주세요!", seed = 11 },
            new StaffProfile { id = "s2", name = "준호", speed = 1.2f, line = "배달 알바 3년 차, 발이 빨라요.", seed = 23 },
            new StaffProfile { id = "s3", name = "예린", speed = .95f, line = "라떼아트 예선 통과했어요.", seed = 37 },
            new StaffProfile { id = "s4", name = "태양", speed = 1.1f, line = "박자 맞춰 일하면 하나도 안 힘들어요!", seed = 41 },
            new StaffProfile { id = "s5", name = "소라", speed = .9f, line = "손님 얼굴은 한 번 보면 안 잊어요.", seed = 53 },
            new StaffProfile { id = "s6", name = "하늘", speed = 1.3f, line = "카페 경력 5년! 뭐든 빨라요.", seed = 67 },
        };

        public static StaffProfile Find(string id) => Array.Find(Pool, p => p.id == id);
        public static bool Open(int slot, int level) => slot >= 0 && slot < Slots.Length && level >= Slots[slot].level;

        /// <summary>세이브의 직원 목록을 고친다: 없는 자리·없는 사람·같은 사람 두 번은 뺀다</summary>
        public static List<StaffSave> Clean(List<StaffSave> list)
        {
            var outList = new List<StaffSave>();
            if (list == null) return outList;
            foreach (var s in list)
                if (s != null && s.slot >= 0 && s.slot < Slots.Length && Find(s.id) != null && !outList.Exists(x => x.slot == s.slot || x.id == s.id))
                    outList.Add(new StaffSave { slot = s.slot, id = s.id });
            return outList;
        }
    }
}
