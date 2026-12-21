using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RoseCafe.Tests
{
    /// <summary>내 캐릭터 Pip: 생김새마다 맞는 파츠만 보이는지</summary>
    public class CharacterTests
    {
        static readonly string[] Groups = { "hair", "outfit", "eyes", "mouth" };

        [Test] public void 모든_조합에서_머리_옷_눈_입이_하나씩만_보인다()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RoseCafe/Prefabs/Characters/Pip.prefab");
            Assert.NotNull(prefab);
            var go = Object.Instantiate(prefab);
            try
            {
                var pip = go.GetComponent<PipAppearance>();
                Assert.AreEqual(47, pip.Parts.Count, "Pip.fbx의 파츠 수");
                Assert.NotNull(pip.Animator.runtimeAnimatorController);
                for (int o = 0; o < 4; o++) for (int h = 0; h < 4; h++) for (int e = 0; e < 4; e++) for (int m = 0; m < 4; m++)
                {
                    var look = new CharacterLook { outfit = o, hair = h, eyes = e, mouth = m };
                    pip.Apply(look);
                    var on = pip.Parts.Where(r => r.enabled).Select(r => r.name).ToList();
                    Assert.AreEqual(1, new[] { on.Any(n => n.StartsWith("04 |")), on.Any(n => n.StartsWith("Hair_06")), on.Any(n => n.StartsWith("Hair_11")), on.Any(n => n.StartsWith("Hair_14")) }.Count(x => x), look.Key);
                    Assert.AreEqual(1, new[] { on.Any(n => n.StartsWith("07 |")), on.Any(n => n.StartsWith("O02")), on.Any(n => n.StartsWith("O03")), on.Any(n => n.StartsWith("O18")) }.Count(x => x), look.Key);
                    Assert.AreEqual(1, on.Count(n => n.StartsWith("E00") || n.StartsWith("Eyes_")), look.Key);
                    Assert.AreEqual(1, on.Count(n => n.StartsWith("M00") || n.StartsWith("Mouth_")), look.Key);
                    Assert.IsTrue(on.Any(n => n.StartsWith("01 |")) && on.Any(n => n.StartsWith("Face |")), "몸과 얼굴은 늘 보인다");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void 기본_조합은_블렌더의_기본_캐릭터와_같다()
        {
            // Pip_Master.blend의 Look 0 (오리 멜빵바지): 원래 보이던 파츠만
            string[] visible = { "01 |", "02 |", "04 |", "05 |", "06 |", "07 |", "08 |", "09 |", "10 |", "11 |", "12 |", "13 |", "14 |", "15 |", "16 |", "17 |", "18 |", "E00", "M00", "Face |" };
            var look = new CharacterLook();
            foreach (var name in new[] { "Hair_06_dandy_cut", "O02 | Body", "Eyes_02_Sparkle", "Mouth_01_Smile", "Fit | leg" }) Assert.IsFalse(PipAppearance.Shows(name, look), name);
            foreach (var p in visible) Assert.IsTrue(PipAppearance.Shows(p + " x", look), p);
        }

        [Test] public void 생김새는_범위를_넘지_않고_표정은_눈과_입만_바꾼다()
        {
            var l = new CharacterLook { outfit = 9, hair = -2, eyes = 1, mouth = 3 }.Clamped();
            Assert.AreEqual("3013", l.Key);
            var talk = l.WithFace("talk");
            Assert.AreEqual((3, 0, 1, 2), (talk.outfit, talk.hair, talk.eyes, talk.mouth));
            Assert.AreEqual("3013", l.Key, "원래 생김새는 그대로");
            Assert.IsTrue(OnboardingView.ValidName(" 채원 "));
            Assert.IsFalse(OnboardingView.ValidName("   "));
            Assert.IsFalse(OnboardingView.ValidName("열한글자가넘는긴이름요"));
        }
    }
}
