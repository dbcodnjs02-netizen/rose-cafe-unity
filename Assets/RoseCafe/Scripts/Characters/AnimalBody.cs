using UnityEngine;

namespace RoseCafe
{
    /// <summary>
    /// 동물 손님의 몸. 토끼 셋은 메시(Rabbit.fbx)를 함께 쓰고 털 재질만 다르다. 단골 다섯은 저마다 메시가 있고, 같은 Animator에 클립만 바꿔 끼운다.
    /// 동작: Idle, Walk, Wait, Sit은 상태로, Order, Happy, Leave, Disappointed, Trait(고유 동작)은 한 번씩 재생한다 (Tools/animal_motion.py).
    /// </summary>
    public class AnimalBody : CustomerBody
    {
        static readonly int Walking = Animator.StringToHash("Walking"), Waiting = Animator.StringToHash("Waiting"), Seated = Animator.StringToHash("Sitting");
        static readonly int[] Acts = { Animator.StringToHash("Order"), Animator.StringToHash("Happy"), Animator.StringToHash("Leave"), Animator.StringToHash("Disappointed") };
        static readonly int Trait = Animator.StringToHash("Trait"), WaitState = Animator.StringToHash("Wait");

        [SerializeField] Animator animator;
        [SerializeField] Transform model;
        [SerializeField] SkinnedMeshRenderer body;
        [SerializeField, Tooltip("말풍선과 별을 띄울 자리. 귀 높이가 달라 캐릭터마다 다르다.")] Transform uiAnchor;
        [SerializeField, Tooltip("걷기 동작에서 발이 바닥을 미는 속력 (m/s)")] float walkSpeed = .39f;
        [SerializeField, Tooltip("Order, Happy, Leave, Disappointed의 길이 (초)")] float[] actSeconds = { 1.5f, 1.2f, .9f, 1.8f };
        [SerializeField, Tooltip("기다리는 동안 고유 동작을 하는 간격 (초). 0이면 하지 않는다.")] Vector2 traitEvery;
        [SerializeField, Tooltip("의자에 앉을 때 앞으로 당기는 거리: 꼬리가 등받이에 닿지 않게 (m)")] float seatForward = .1f;
        [SerializeField, Tooltip("의자에 뛰어오르는 높이 (m)")] float hop = .1f;

        public Animator Animator => animator;
        public SkinnedMeshRenderer Body => body;
        public override float HeadHeight => transform.InverseTransformPoint(uiAnchor.position).y;
        public Transform UIAnchor => uiAnchor;
        public override float WalkSpeed => walkSpeed;

        public override void SetWalking(bool walking, float speed = 1)
        {
            animator.SetBool(Walking, walking);
            animator.speed = walking ? speed : 1;
        }

        float nextTrait;
        bool waitingNow;
        public override void SetWaiting(bool waiting)
        {
            waitingNow = waiting; nextTrait = Time.time + 2.5f; // 주문하는 동작이 끝난 뒤부터
            animator.SetBool(Waiting, waiting);
        }

        void Update()
        {
            if (!waitingNow || traitEvery.y <= 0 || Time.time < nextTrait || animator.GetCurrentAnimatorStateInfo(0).shortNameHash != WaitState) return;
            nextTrait = Time.time + Random.Range(traitEvery.x, traitEvery.y);
            animator.SetTrigger(Trait);
        }

        public override void ResetBody()
        {
            Sitting = false; waitingNow = false; model.localPosition = Vector3.zero;
            animator.Rebind(); animator.speed = 1;
        }

        public override float Act(CustomerAct act)
        {
            animator.speed = 1;
            animator.SetBool(Walking, false);
            animator.SetTrigger(Acts[(int)act]);
            return actSeconds[(int)act];
        }

        public override void Sit(float? seatTop)
        {
            Sitting = seatTop.HasValue;
            animator.SetBool(Seated, Sitting);
            if (Sitting) Climb(1, seatTop.Value);
        }

        public override void Climb(float amount, float seatTop)
        {
            float t = Mathf.SmoothStep(0, 1, amount), k = Mathf.Max(.01f, transform.lossyScale.y);
            model.localPosition = new Vector3(0, (seatTop - transform.position.y) / k * t + hop * Mathf.Sin(Mathf.PI * Mathf.Clamp01(amount)), seatForward * t);
        }
    }
}
