using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>
    /// 책 속 그림 모음. 북카페 타이쿤의 그림을 Tools/export_story_art.sh로 뽑은 것이다.
    /// 배경은 800:420 비율, 사람 인물은 표정마다 한 장(idle, talk, happy, worried, angry), 나머지는 한 장.
    /// </summary>
    [CreateAssetMenu(menuName = "Rose Cafe/Story Art")]
    public class StoryArt : ScriptableObject
    {
        [Serializable] public class Entry { public string id; public Sprite sprite; }
        public const float StageAspect = 800f / 420f;

        public List<Entry> backgrounds = new List<Entry>();
        [Tooltip("cast id, 또는 cast id_표정")] public List<Entry> cast = new List<Entry>();

        public Sprite Background(string id) => backgrounds.Find(e => e.id == id)?.sprite;

        /// <summary>표정 그림이 있으면 그것, 없으면 기본 그림</summary>
        public Sprite Figure(string id, string face)
        {
            Sprite Get(string key) => cast.Find(e => e.id == key)?.sprite;
            return (!string.IsNullOrEmpty(face) ? Get(id + "_" + face) : null) ?? Get(id + "_idle") ?? Get(id);
        }
    }
}
