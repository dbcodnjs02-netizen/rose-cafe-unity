using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    public enum CustomerState { Entering, Waiting, Preparing, ToSeat, Sitting, Paying, Leaving }

    /// <summary>
    /// 매장 손님 한 명. 움직임만 맡고, 언제 어디로 갈지는 CustomerManager가 정한다.
    /// 일반 손님은 음료만 주문한다. 단골은 이야기를 털어놓고 책과 음료를 추천받는다.
    /// 단골 후보는 찾는 책 이야기를 한 뒤(책 추천 문제) 음료를 주문한다.
    /// </summary>
    public class Customer : MonoBehaviour
    {
        public CustomerBody Appearance { get; private set; }
        /// <summary>단골이면 그 설정, 일반 손님이면 null</summary>
        public RegularCustomerData Regular { get; private set; }
        public bool IsRegular => Regular != null;
        public string DrinkId { get; internal set; }
        public RegularAsk Ask { get; internal set; }
        /// <summary>책 이야기를 하러 온 단골 후보면 그 후보, 아니면 null (모습은 일반 손님과 같다)</summary>
        public Quiz.Candidate Candidate { get; internal set; }
        public bool IsCandidate => Candidate != null;
        /// <summary>에이전트가 낸 문제와 그 문제 번호</summary>
        public Quiz.Question Question { get; internal set; }
        internal int questionT;
        /// <summary>책 추천에 답했다 / 맞혔다</summary>
        public bool QuizDone { get; internal set; }
        public bool QuizOk { get; internal set; }
        public CustomerState State { get; internal set; }
        /// <summary>음료 준비 진행 (0~1)</summary>
        public float Progress { get; internal set; }
        public Vector2Int Cell { get; private set; }
        public bool Walking => path.Count > 0 || final.HasValue;
        /// <summary>말풍선을 띄울 자리</summary>
        public Vector3 Head => transform.position + Vector3.up * (Appearance.HeadHeight * transform.localScale.y);

        /// <summary>기다린 시간과 기다려 줄 수 있는 시간 (초). patience가 0이면 끝없이 기다린다.</summary>
        public float Waited { get; internal set; }
        public float Patience { get; internal set; }
        /// <summary>남은 인내심 (0~1)</summary>
        public float PatienceLeft => Patience > 0 ? Mathf.Clamp01(1 - Waited / Patience) : 1;
        /// <summary>이번 방문의 친밀도를 이미 셌다</summary>
        internal bool settled;
        internal bool unhappy;
        internal string afterServe;
        internal int orderLine;
        /// <summary>점장을 불렀다: 말풍선을 눌러 차례를 기다리는 중</summary>
        public bool Called { get; internal set; }
        /// <summary>계산할 돈</summary>
        public int Owed { get; internal set; }
        internal GameObject source; // 몸을 만든 프리팹 (풀의 열쇠)

        internal Vector2Int orderCell;
        /// <summary>들어올 때 맡은 의자</summary>
        internal PlacedFurniture seat;
        public PlacedFurniture Seat => seat;
        internal Vector3 seatAt;
        internal float timer;
        internal Vector2Int destination;

        readonly List<Vector2Int> path = new List<Vector2Int>();
        Vector3? final;
        Vector3 finalLook;
        CafeRoom room;
        float speed, animationSpeed;

        // 몸짓: 걷기 전에 줄 선 몸짓을 먼저 한다. 그 몸짓이 없는 모습(Pip)은 바로 걷는다.
        readonly Queue<CustomerAct> acts = new Queue<CustomerAct>();
        CustomerAct act;
        float acting;
        // 의자 오르내리기: lift 0(바닥)~1(좌판 위)
        float lift, liftFrom, liftTop, climbLength;
        float? seatTop;

        // 비켜 가기: 다음 칸을 먼저 맡고 들어선다
        internal Func<Vector2Int, bool> taken;
        Vector2Int? claim;
        float blocked, retry;
        /// <summary>이만큼 기다려도 길이 나지 않으면 그냥 지나간다 (서로 영영 막히지 않게)</summary>
        const float MaxBlocked = 5;

        /// <summary>이 칸에 서 있거나 들어서는 중인가 (의자 위에 있으면 옆 칸은 비어 있다)</summary>
        public bool Occupies(Vector2Int c) => (Cell == c && lift <= 0) || claim == c;

        internal void ActThenWalk(CustomerAct a) => acts.Enqueue(a);

        public void Setup(CafeRoom cafe, CustomerBody appearance, RegularCustomerData regular, Vector2Int cell, float scale, float walkSpeed, float animSpeed)
        {
            room = cafe; Appearance = appearance; Regular = regular;
            speed = walkSpeed; animationSpeed = appearance.WalkSpeed > 0 ? appearance.WalkSpeed : animSpeed;
            transform.localScale = Vector3.one * scale;
            Cell = cell;
            transform.position = World(cell);
        }

        Vector3 World(Vector2Int c) => room.transform.TransformPoint(room.Grid.CellCenter(c));

        /// <summary>
        /// to까지 길을 찾는다. 다 걸은 뒤 onto(의자 위처럼 막힌 칸)로 한 걸음 더 가고 look 쪽을 본다.
        /// top을 주면 그 한 걸음 동안 좌판 높이까지 오른다. 의자 위에 있었다면 옆 칸으로 먼저 내려선다.
        /// </summary>
        public bool GoTo(Vector2Int to, Vector3? onto = null, Vector3? look = null, float? top = null)
        {
            path.Clear(); final = null; claim = null;
            destination = to;
            var p = room.Grid.FindPath(Cell, to);
            if (p == null) return false;
            if (lift <= 0) p.RemoveAt(0);
            path.AddRange(p);
            final = onto; finalLook = look ?? Vector3.zero;
            seatTop = top; liftFrom = lift; climbLength = 0;
            return true;
        }

        /// <summary>남은 길이 막혔으면 다시 찾는다. 못 찾으면 false.</summary>
        public bool Repath()
        {
            if (path.Count == 0 || !path.Exists(c => !room.Grid.IsWalkable(c))) return true;
            return GoTo(destination, final, finalLook, seatTop);
        }

        /// <summary>한 프레임 걷는다. 다 왔으면 true.</summary>
        public bool Step(float dt)
        {
            if (lift <= 0 && ActStep(dt)) return false;
            if (!Walking) { Appearance.SetWalking(false); return true; }
            if (!MayEnter(dt)) { Appearance.SetWalking(false); return false; }
            Appearance.SetWalking(true, speed / (animationSpeed * transform.localScale.x));
            var target = Next;
            var to = target - transform.position; to.y = 0;
            float step = speed * dt;
            Climb(to.magnitude);
            if (to.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1 - Mathf.Exp(-12 * dt));
            if (to.magnitude <= step)
            {
                transform.position = new Vector3(target.x, transform.position.y, target.z);
                Climb(0); climbLength = 0;
                if (path.Count > 0) { Cell = path[0]; path.RemoveAt(0); claim = null; }
                else
                {
                    final = null;
                    if (finalLook.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(new Vector3(finalLook.x, 0, finalLook.z));
                }
                if (!Walking && acts.Count == 0) { Appearance.SetWalking(false); return true; }
            }
            else transform.position += to.normalized * step;
            return false;
        }

        /// <summary>다음 칸을 맡는다. 누가 있으면 돌아갈 길을 찾고, 없으면 기다린다 (false).</summary>
        bool MayEnter(float dt)
        {
            if (path.Count == 0 || claim == path[0]) return true;
            if (taken != null && taken(path[0]) && blocked < MaxBlocked)
            {
                blocked += dt;
                if ((retry -= dt) > 0) return false;
                retry = .25f;
                var around = lift <= 0 ? room.Grid.FindPath(Cell, destination, taken) : null;
                if (around == null || around.Count < 2) return false;
                around.RemoveAt(0); path.Clear(); path.AddRange(around);
                retry = UnityEngine.Random.Range(.2f, 1f); // 마주 선 둘이 같은 쪽으로 동시에 비키기를 되풀이하지 않게
            }
            blocked = 0;
            claim = path[0];
            return true;
        }

        Vector3 Next => path.Count > 0 ? World(path[0]) : final.Value;

        /// <summary>줄 선 몸짓을 한다. 하는 중이면 true. Leave 동안에는 나갈 쪽으로 돌아선다.</summary>
        bool ActStep(float dt)
        {
            while (acting <= 0 && acts.Count > 0) { act = acts.Dequeue(); acting = Appearance.Act(act); }
            if (acting <= 0) return false;
            acting -= dt;
            if (act == CustomerAct.Leave && Walking)
            {
                var to = Next - transform.position; to.y = 0;
                var look = to.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(to) : transform.rotation;
                float left = Quaternion.Angle(transform.rotation, look);
                if (acting < TurnSeconds) transform.rotation = Quaternion.RotateTowards(transform.rotation, look, acting <= 0 ? left : left * Mathf.Clamp01(dt / (acting + dt)));
            }
            return true;
        }
        /// <summary>인사한 뒤 돌아서는 데 쓰는 시간 (Leave의 뒷부분)</summary>
        const float TurnSeconds = .6f;

        void Climb(float left)
        {
            bool up = path.Count == 0 && seatTop.HasValue;
            if (!up && lift <= 0) return;
            if (climbLength <= 0) climbLength = Mathf.Max(left, .01f);
            float t = 1 - Mathf.Clamp01(left / climbLength);
            if (up) liftTop = seatTop.Value;
            lift = up ? Mathf.Lerp(liftFrom, 1, t) : Mathf.Lerp(liftFrom, 0, t);
            Appearance.Climb(lift, liftTop);
            if (lift <= 0) liftFrom = 0;
        }

        /// <summary>제자리에서 어느 쪽을 본다</summary>
        public void Face(Vector3 worldPoint)
        {
            var d = worldPoint - transform.position; d.y = 0;
            if (d.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(d);
        }
    }
}
