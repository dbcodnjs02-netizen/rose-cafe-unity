using UnityEngine;

namespace RoseCafe
{
    /// <summary>손님이 한 번씩 하는 몸짓</summary>
    public enum CustomerAct { Order, Happy, Leave, Disappointed }

    /// <summary>
    /// 손님의 몸. Customer는 이 클래스만 알고, 모습(Pip, 토끼)마다 동작을 채운다.
    /// 길이는 모두 크기를 곱하기 전 값(m)이다.
    /// </summary>
    public abstract class CustomerBody : MonoBehaviour
    {
        public bool Sitting { get; protected set; }
        /// <summary>발바닥에서 말풍선을 띄울 자리까지</summary>
        public abstract float HeadHeight { get; }
        /// <summary>걷기 동작 그대로일 때의 속력 (m/s). 0이면 CustomerManager의 값을 쓴다.</summary>
        public virtual float WalkSpeed => 0;

        public abstract void SetWalking(bool walking, float speed = 1);
        /// <summary>좌판 높이(월드 m)에 앉는다. null이면 일어선다.</summary>
        public abstract void Sit(float? seatTop);
        /// <summary>주문을 기다리는 중인가</summary>
        public virtual void SetWaiting(bool waiting) { }
        /// <summary>몸짓을 하고 걸리는 시간(초)을 돌려준다. 그 몸짓이 없으면 0.</summary>
        public virtual float Act(CustomerAct act) => 0;
        /// <summary>풀에서 다시 꺼낼 때 처음 모습으로 돌린다</summary>
        public virtual void ResetBody() { Sit(null); SetWalking(false); }
        /// <summary>의자에 오르내리는 중: amount 0(바닥)~1(좌판 위)</summary>
        public virtual void Climb(float amount, float seatTop) { }
    }
}
