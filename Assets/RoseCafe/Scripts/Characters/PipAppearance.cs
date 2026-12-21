using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>
    /// Pip 모델의 파츠를 생김새에 맞게 켜고 끈다. 모든 파츠가 한 뼈대에 붙어 있어 동작은 그대로 따라간다.
    /// 규칙은 Pip_Master.blend의 드라이버(hide_render)를 옮긴 것이다.
    /// </summary>
    public class PipAppearance : CustomerBody
    {
        [SerializeField] Animator animator;
        readonly List<Renderer> parts = new List<Renderer>();
        public CharacterLook Look { get; private set; } = new CharacterLook();
        public Animator Animator => animator;
        public IReadOnlyList<Renderer> Parts { get { Collect(); return parts; } }

        void Collect()
        {
            if (parts.Count == 0) parts.AddRange(GetComponentsInChildren<Renderer>(true));
            if (!animator) animator = GetComponentInChildren<Animator>();
        }

        // ---- 앉기: 걷기와 Idle만 있는 모델이라, 다리 뼈를 직접 접는다 ----
        readonly List<(Transform bone, Quaternion local)> sitPose = new List<(Transform, Quaternion)>();
        Transform model;
        Vector3 modelHome;
        float hip;
        /// <summary>허벅지 뼈에서 엉덩이 아래까지 (키 0.95m 기준)</summary>
        const float HipToSeat = .06f;
        public override float HeadHeight => Sitting ? 1.2f : 1f;

        /// <summary>좌판 높이(월드 m)에 앉는다. null이면 일어선다.</summary>
        public override void Sit(float? seatTop)
        {
            Collect();
            if (sitPose.Count == 0) BuildSitPose();
            Sitting = seatTop.HasValue;
            float k = Mathf.Max(.01f, transform.lossyScale.y);
            model.localPosition = modelHome + (Sitting ? Vector3.up * (seatTop.Value / k + HipToSeat - hip) : Vector3.zero);
        }

        void BuildSitPose()
        {
            var bones = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            model = animator.transform; modelHome = model.localPosition;
            hip = transform.InverseTransformPoint(bones["Thigh.L"].position).y;
            foreach (var side in new[] { ".L", ".R" })
            {
                Transform thigh = bones["Thigh" + side], shin = bones["Shin" + side];
                Quaternion thighWas = thigh.localRotation, shinWas = shin.localRotation;
                var leg = (shin.position - thigh.position).normalized;
                thigh.rotation = Quaternion.FromToRotation(leg, (transform.forward - transform.up * .08f).normalized) * thigh.rotation;
                var bent = (bones["Foot" + side].position - shin.position).normalized;
                shin.rotation = Quaternion.FromToRotation(bent, (-transform.up + transform.forward * .25f).normalized) * shin.rotation;
                sitPose.Add((thigh, thigh.localRotation)); sitPose.Add((shin, shin.localRotation));
                thigh.localRotation = thighWas; shin.localRotation = shinWas;
            }
        }

        void LateUpdate() { if (Sitting) foreach (var (bone, local) in sitPose) bone.localRotation = local; }

        public void Apply(CharacterLook look)
        {
            Collect();
            Look = look.Clamped();
            foreach (var r in parts) r.enabled = Shows(r.name, Look);
        }

        /// <summary>이 이름의 파츠가 이 생김새에서 보이는가</summary>
        public static bool Shows(string part, CharacterLook l)
        {
            int Num() => part.Length >= 2 && char.IsDigit(part[0]) && char.IsDigit(part[1]) ? int.Parse(part.Substring(0, 2)) : -1;
            // 머리
            if (part.StartsWith("04 |") || part.StartsWith("05 |") || part.StartsWith("06 |")) return l.hair == 0;
            if (part.StartsWith("Hair_06")) return l.hair == 1;
            if (part.StartsWith("Hair_11")) return l.hair == 2;
            if (part.StartsWith("Hair_14")) return l.hair == 3;
            // 옷 (기본 오리 멜빵은 07~18번 중 몸 파츠를 뺀 것)
            int n = Num();
            if (n >= 7 && n <= 18 && n != 9) return l.outfit == 0;
            if (part.StartsWith("O02")) return l.outfit == 1;
            if (part.StartsWith("O03")) return l.outfit == 2;
            if (part.StartsWith("O18")) return l.outfit == 3;
            if (part.StartsWith("Fit | leg") || part.StartsWith("Fitting | neck")) return l.outfit != 0;
            // 눈과 입
            if (part.StartsWith("E00")) return l.eyes == 0;
            if (part.StartsWith("Eyes_02")) return l.eyes == 1;
            if (part.StartsWith("Eyes_04")) return l.eyes == 2;
            if (part.StartsWith("Eyes_05")) return l.eyes == 3;
            if (part.StartsWith("M00")) return l.mouth == 0;
            if (part.StartsWith("Mouth_01")) return l.mouth == 1;
            if (part.StartsWith("Mouth_02")) return l.mouth == 2;
            if (part.StartsWith("Mouth_03")) return l.mouth == 3;
            return true; // 얼굴, 귀, 손 같은 몸
        }

        public override void SetWalking(bool walking, float speed = 1)
        {
            Collect();
            if (!animator) return;
            animator.SetBool("Walking", walking);
            animator.speed = walking ? speed : 1;
        }
    }
}
