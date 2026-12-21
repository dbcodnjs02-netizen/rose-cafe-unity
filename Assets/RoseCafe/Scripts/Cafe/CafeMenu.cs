using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>음료 한 가지. moods는 단골이 이 음료가 맞는 기분을 말할 때 쓰는 말이다 (음료마다 겹치지 않게 썼다).</summary>
    public class Drink
    {
        public string id, name;
        public int price;
        public Color color;
        public string[] moods;
    }

    /// <summary>음료 메뉴. 단골은 데이터 에셋(RegularCustomerData)에 있다. 일반 손님은 음료만 주문하고, 책과 음료 추천은 단골에게만 한다.</summary>
    public static class CafeMenu
    {
        static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.gray;

        public static readonly IReadOnlyList<Drink> Drinks = new[]
        {
            new Drink { id = "americano", name = "아메리카노", price = 40, color = Hex("#6b4330"), moods = new[] {
                "밤새 일했더니 정신이 하나도 없어요. 번쩍 깨는 게 필요해요.",
                "오늘 할 일이 산더미예요. 머리가 맑아지는 걸로 부탁해요." } },
            new Drink { id = "latte", name = "카페라떼", price = 45, color = Hex("#caa27c"), moods = new[] {
                "그냥 포근한 게 마시고 싶어요. 부드러운 걸로요.",
                "오늘은 쓴 건 싫고, 우유처럼 순한 게 좋겠어요." } },
            new Drink { id = "yuja", name = "유자차", price = 40, color = Hex("#f0b429"), moods = new[] {
                "목이 칼칼하고 기운이 하나도 없어요. 상큼한 게 당겨요.",
                "몸이 으슬으슬해요. 새콤하면서 따뜻한 걸로요." } },
            new Drink { id = "cocoa", name = "핫초코", price = 45, color = Hex("#7a4a2c"), moods = new[] {
                "속상한 일이 있었어요. 달달한 게 위로가 될 것 같아요.",
                "오늘은 저한테 상을 주고 싶어요. 아주 달콤한 걸로요." } },
            new Drink { id = "chamomile", name = "캐모마일차", price = 40, color = Hex("#e3cf7a"), moods = new[] {
                "요즘 통 잠이 안 와요. 마음이 가라앉는 걸로 주세요.",
                "가슴이 자꾸 두근거려서 진정이 안 돼요." } },
            new Drink { id = "barley", name = "보리차", price = 30, color = Hex("#b98b4e"), moods = new[] {
                "고향 집 생각이 나요. 어릴 때 마시던 구수한 거 있잖아요.",
                "자극적인 건 싫고, 담백하고 따뜻한 거면 돼요." } },
        };

        public static Drink FindDrink(string id) { foreach (var d in Drinks) if (d.id == id) return d; return null; }
    }
}
