using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>
    /// 매장 안을 돌아다니는 내 캐릭터. 빈 바닥 칸 중 하나를 골라 걸어가고, 잠시 쉬었다가 또 걷는다.
    /// 가구가 길을 막으면 다시 길을 찾는다. 꾸미는 동안에는 그 자리에 서 있는다.
    /// 손님을 맞을 때는 CustomerManager가 Approach로 부르고, 일이 끝나면 Release로 놓아준다.
    /// </summary>
    public class PlayerAvatar : MonoBehaviour
    {
        [SerializeField] CafeRoom room;
        [SerializeField] DecorateController decorate;
        [SerializeField] PipAppearance appearance;
        [SerializeField, Tooltip("매장에서의 크기 (프리팹 키 0.95m 기준). 귀엽게 보이도록 가구보다 조금 크게")] float scale = 1.35f;
        [SerializeField, Tooltip("걷는 속도 (m/초)")] float speed = .7f;
        [SerializeField, Tooltip("크기 1에서 걷기 동작이 1배로 재생되는 속도 (발이 미끄러지지 않게)")] float animationSpeed = .32f;
        [SerializeField, Tooltip("손님에게 가거나 음료를 나를 때 걷는 속도 (m/초)")] float workSpeed = 1.25f;
        [SerializeField, Tooltip("음료를 드는 자리")] Transform hand;
        [SerializeField] Vector2 restSeconds = new Vector2(1.5f, 4f);

        readonly List<Vector2Int> path = new List<Vector2Int>();
        Vector2Int cell;
        float restUntil;
        System.Random rnd = new System.Random();

        public PipAppearance Appearance => appearance;
        public Vector2Int Cell => cell;
        public bool Walking => path.Count > 0;
        /// <summary>손님이 서 있거나 들어서는 칸인가 (CustomerManager가 정한다)</summary>
        public System.Func<Vector2Int, bool> Taken { get; set; }
        bool stepping; // path[0]으로 발을 뗐다
        bool working, squeeze; // 일하는 중 / 길이 막혀 비집고 지나간다
        float blocked;
        /// <summary>이만큼 길이 막히면 손님 사이를 비집고 간다 (일이 영영 멈추지 않게)</summary>
        const float MaxBlocked = 3;
        public bool Working => working;
        public bool Carrying => held;
        GameObject held;
        public bool Occupies(Vector2Int c) => isActiveAndEnabled && (cell == c || (stepping && path.Count > 0 && path[0] == c));

        public void Initialize(CharacterLook look, int seed = 0)
        {
            if (seed != 0) rnd = new System.Random(seed);
            transform.localScale = Vector3.one * scale;
            appearance.Apply(look);
            room.Changed += Repath;
            room.LayoutChanged += Repath;
            Spawn();
        }

        /// <summary>
        /// goals 중 가장 가까운 칸으로 일하러 간다. 매 프레임 부르고, 도착해 lookAt을 바라보면 true.
        /// 갈 수 있는 칸이 하나도 없으면(가구로 막힘) 그 자리에서 한 것으로 친다.
        /// </summary>
        public bool Approach(List<Vector2Int> goals, Vector3 lookAt)
        {
            working = true;
            if (path.Count > 0 && goals.Contains(path[path.Count - 1])) return false;
            if (goals.Contains(cell))
            {
                var off = World(cell) - transform.position; off.y = 0;
                if (off.sqrMagnitude > .0025f) { path.Clear(); path.Add(cell); stepping = false; return false; }
                path.Clear(); stepping = false; blocked = 0; squeeze = false;
                return Face(lookAt);
            }
            List<Vector2Int> best = Shortest(goals, Taken);
            if (best == null)
            {
                blocked += Time.deltaTime;
                if (path.Count > 0) return false; // 가던 걸음은 마저 걷는다
                if (blocked < MaxBlocked) return false;
                best = Shortest(goals, null); squeeze = true;
                if (best == null) { blocked = 0; squeeze = false; return Face(lookAt); }
            }
            blocked = 0;
            best.RemoveAt(0); path.Clear(); stepping = false; path.AddRange(best);
            return false;
        }

        List<Vector2Int> Shortest(List<Vector2Int> goals, System.Func<Vector2Int, bool> avoid)
        {
            List<Vector2Int> best = null;
            foreach (var g in goals)
            {
                if (avoid != null && avoid(g)) continue;
                var p = room.Grid.FindPath(cell, g, avoid);
                if (p != null && p.Count > 1 && (best == null || p.Count < best.Count)) best = p;
            }
            return best;
        }

        bool Face(Vector3 point)
        {
            var d = point - transform.position; d.y = 0;
            if (d.sqrMagnitude < 1e-4f) return true;
            var look = Quaternion.LookRotation(d);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 540 * Time.deltaTime);
            return Quaternion.Angle(transform.rotation, look) < 2;
        }

        /// <summary>일이 끝났다. 다시 매장을 돌아다닌다.</summary>
        public void Release()
        {
            if (!working) return;
            working = squeeze = false; blocked = 0; path.Clear(); stepping = false;
            restUntil = Time.time + 1; Carry(null);
        }

        /// <summary>음료 모형을 손에 든다. null이면 내려놓는다.</summary>
        public void Carry(GameObject model)
        {
            if (held) Destroy(held);
            held = model ? Instantiate(model, hand, false) : null;
        }

        /// <summary>손에 든 것을 모두 치운다 (이 캐릭터를 본떠 직원을 만들 때)</summary>
        public void ClearHand()
        {
            held = null;
            if (hand) for (int i = hand.childCount - 1; i >= 0; i--) Destroy(hand.GetChild(i).gameObject);
        }

        void OnDestroy()
        {
            if (room) { room.Changed -= Repath; room.LayoutChanged -= Repath; }
        }

        public void SetLook(CharacterLook look) => appearance.Apply(look);

        List<Vector2Int> FreeFloor()
        {
            var list = new List<Vector2Int>();
            foreach (var z in room.Grid.Zones) if (z.Value == GridZone.Floor && room.Grid.IsWalkable(z.Key)) list.Add(z.Key);
            return list;
        }

        Vector3 World(Vector2Int c) => room.transform.TransformPoint(room.Grid.CellCenter(c));

        void Spawn()
        {
            var free = FreeFloor();
            if (free.Count == 0) { gameObject.SetActive(false); return; }
            // 출입구 바로 안쪽에서 시작
            var door = room.Grid.Entrances.Count > 0 ? room.Grid.Entrances[0] : free[0];
            free.Sort((a, b) => (a - door).sqrMagnitude.CompareTo((b - door).sqrMagnitude));
            cell = free[0];
            transform.position = World(cell);
            transform.rotation = Quaternion.LookRotation(room.transform.TransformDirection(Vector3.left));
            path.Clear(); stepping = false;
            restUntil = Time.time + 1;
        }

        /// <summary>가구가 바뀌면 지금 칸과 남은 길을 확인한다</summary>
        void Repath()
        {
            if (!gameObject.activeInHierarchy && FreeFloor().Count > 0) gameObject.SetActive(true);
            if (!room.Grid.IsWalkable(cell)) { Spawn(); return; }
            if (path.Count > 0 && path.Exists(c => !room.Grid.IsWalkable(c))) GoTo(path[path.Count - 1]);
        }

        public bool GoTo(Vector2Int target)
        {
            path.Clear(); stepping = false;
            var p = room.Grid.FindPath(cell, target);
            if (p == null) return false;
            p.RemoveAt(0);
            path.AddRange(p);
            return true;
        }

        void Update()
        {
            if (room == null || room.Grid == null) return;
            bool editing = decorate && decorate.IsEditing;
            if (path.Count == 0 || editing)
            {
                appearance.SetWalking(false);
                if (!editing && !working && Time.time >= restUntil)
                {
                    var free = FreeFloor();
                    free.Remove(cell);
                    if (free.Count > 0) GoTo(free[rnd.Next(free.Count)]);
                    restUntil = Time.time + Mathf.Lerp(restSeconds.x, restSeconds.y, (float)rnd.NextDouble());
                }
                return;
            }
            if (!stepping && !squeeze && Taken != null && Taken(path[0]))
            {
                // 일하러 갈 때는 손님을 돌아가고, 산책 중이면 손님이 지나가게 멈췄다가 다른 곳으로 간다
                var around = !working ? null : room.Grid.FindPath(cell, path[path.Count - 1], Taken);
                path.Clear();
                if (around == null) { appearance.SetWalking(false); restUntil = Time.time + .6f; return; }
                around.RemoveAt(0); path.AddRange(around);
            }
            stepping = true;
            float pace = working ? workSpeed : speed;
            appearance.SetWalking(true, pace / (animationSpeed * scale));
            var target = World(path[0]);
            var to = target - transform.position; to.y = 0;
            float step = pace * Time.deltaTime;
            if (to.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1 - Mathf.Exp(-12 * Time.deltaTime));
            if (to.magnitude <= step)
            {
                transform.position = target;
                cell = path[0];
                path.RemoveAt(0); stepping = false;
                if (path.Count == 0) restUntil = Time.time + Mathf.Lerp(restSeconds.x, restSeconds.y, (float)rnd.NextDouble());
            }
            else transform.position += to.normalized * step;
        }
    }
}
