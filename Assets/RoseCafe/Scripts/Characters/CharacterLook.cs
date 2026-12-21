using System;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>
    /// 내 캐릭터(Pip)의 생김새. 번호는 Pip_Master.blend의 '00 PIP • LOOK' 직접 조합(Look 6)과 같다.
    /// </summary>
    [Serializable]
    public class CharacterLook
    {
        public int outfit, hair, eyes, mouth;

        public static readonly string[] Outfits = { "오리 멜빵", "야구 점퍼", "리본 가디건", "데이지" };
        public static readonly string[] Hairs = { "땋은 머리", "댄디 컷", "양갈래", "단발" };
        public static readonly string[] Eyes = { "기본", "반짝임", "웃는 눈", "곁눈질" };
        public static readonly string[] Mouths = { "기본", "미소", "웃음", "고양이 입" };
        public static string[][] Options => new[] { Outfits, Hairs, Eyes, Mouths };
        public static readonly string[] Categories = { "옷", "머리", "눈", "입" };

        public int this[int category]
        {
            get => category == 0 ? outfit : category == 1 ? hair : category == 2 ? eyes : mouth;
            set { int v = Mathf.Clamp(value, 0, Options[category].Length - 1); if (category == 0) outfit = v; else if (category == 1) hair = v; else if (category == 2) eyes = v; else mouth = v; }
        }

        public CharacterLook Copy() => new CharacterLook { outfit = outfit, hair = hair, eyes = eyes, mouth = mouth };
        public CharacterLook Clamped() { var c = new CharacterLook(); for (int i = 0; i < 4; i++) c[i] = this[i]; return c; }
        public string Key => $"{outfit}{hair}{eyes}{mouth}";

        /// <summary>책 속 표정: 눈과 입만 잠깐 바꾼다</summary>
        public CharacterLook WithFace(string face)
        {
            var c = Copy();
            switch (face)
            {
                case "talk": c.mouth = 2; break;
                case "happy": c.eyes = 2; c.mouth = 1; break;
                case "worried": case "angry": c.eyes = 3; c.mouth = 0; break;
            }
            return c;
        }

        public static CharacterLook Random(System.Random rnd) => new CharacterLook { outfit = rnd.Next(4), hair = rnd.Next(4), eyes = rnd.Next(4), mouth = rnd.Next(4) };
    }
}
