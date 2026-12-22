using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    public enum ChoiceKind { Path, Emotion, Break, Try }

    [Serializable] public class StoryLine { public string who; [TextArea] public string text; }
    [Serializable] public class StoryChoice { public string kind; public string emotion; public string label;
        [Tooltip("무대에서 눌러 고르는 대상: 인물 id 또는 spots의 id")] public string target; public string tag; public string to; [TextArea] public string text;
        public ChoiceKind Kind => kind == "emotion" ? ChoiceKind.Emotion : kind == "break" ? ChoiceKind.Break : kind == "try" ? ChoiceKind.Try : ChoiceKind.Path; }
    /// <summary>무대 위 인물 하나. x는 가운데의 가로 위치(%), bottom은 바닥에서의 높이(%), size는 무대 너비에 대한 폭(%)</summary>
    [Serializable] public class StageCast { public string id; public float x, bottom = 5, size = 19; public string face; }
    /// <summary>무대에서 눌러 고르는 곳 (왼쪽 위 기준 %, 무대 크기 대비)</summary>
    [Serializable] public class StageSpot { public string id; public float x, y, w, h; }

    [Serializable] public class StoryScene
    {
        public string id, title;
        public bool hidden;
        public string prompt, memory, ask, next;
        public int money, step;
        public List<string> party = new List<string>();
        [Tooltip("배경 그림 id (UI/Story/bg_<id>.png)")] public string bg;
        [Tooltip("rain, rain-door, wind, glow")] public string fx;
        public List<StageCast> stage = new List<StageCast>();
        public List<StageSpot> spots = new List<StageSpot>();
        [Tooltip("장면에 나오는 인물 (me는 플레이어)")] public List<string> onStage = new List<string>();
        public List<StoryLine> lines = new List<StoryLine>();
        public List<StoryChoice> choices = new List<StoryChoice>();
        public bool HasChoices => choices != null && choices.Count > 0;
    }
    [Serializable] public class NamedText { public string name, detail; }
    [Serializable] public class PairLine { public string pair, line; }
    [Serializable] public class CastName { public string id, name; }

    /// <summary>
    /// 책 한 권. 북카페 타이쿤의 books.js를 Tools/export_books.cjs로 옮긴 데이터다.
    /// 장면 글은 퍼블릭 도메인 원작의 줄거리를 바탕으로 새로 쓴 것이다.
    /// </summary>
    [CreateAssetMenu(menuName = "Rose Cafe/Book")]
    public class BookDefinition : ScriptableObject
    {
        public string id, title, author;
        public int year;
        [Tooltip("표지와 목록에 보일 연도 (기원전 책 등). 비면 year")] public string yearText;
        public string YearLabel => string.IsNullOrEmpty(yearText) ? year.ToString() : yearText;
        public string play, role;
        [Tooltip("표지 색 (#rrggbb)")] public string color = "#888888";
        public Color Tint => ColorUtility.TryParseHtmlString(color, out var c) ? c : Color.gray;
        [TextArea] public string intro;
        [TextArea, Tooltip("들어가기 전에 보여 줄 내용 안내")] public string notice;
        [Min(1)] public int pages = 3;
        [Tooltip("day: 시간이 흐르는 책, map: 장소를 옮기는 책")] public string hud;
        public List<string> steps = new List<string>();
        public List<string> emotions = new List<string>();
        public List<NamedText> themes = new List<NamedText>();
        [TextArea] public string mood;
        public string start;
        public List<PairLine> emotionAsks = new List<PairLine>();
        public List<CastName> cast = new List<CastName>();
        public List<StoryScene> scenes = new List<StoryScene>();

        Dictionary<string, StoryScene> byId;
        public StoryScene Scene(string sceneId)
        {
            if (byId == null || byId.Count != scenes.Count) { byId = new Dictionary<string, StoryScene>(); foreach (var s in scenes) byId[s.id] = s; }
            return sceneId != null && byId.TryGetValue(sceneId, out var sc) ? sc : null;
        }
        public string CastNameOf(string who) => cast.Find(c => c.id == who)?.name ?? who;
        void OnValidate() => byId = null;
    }
}
