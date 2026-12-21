using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>기본 손님의 모습 하나와 나올 비율</summary>
    [Serializable]
    public class CustomerVariant
    {
        public string name;
        public GameObject prefab;
        [Range(0, 10), Tooltip("나올 비율. 셋이 같으면 똑같이 나오고, 0이면 나오지 않는다.")] public float weight = 1;

        /// <summary>roll(0~1)이 가리키는 모습. 나올 수 있는 것이 없으면 null.</summary>
        public static CustomerVariant Pick(IReadOnlyList<CustomerVariant> list, double roll)
        {
            float total = 0; CustomerVariant last = null;
            foreach (var v in list) if (v.prefab && v.weight > 0) total += v.weight;
            double at = roll * total;
            foreach (var v in list)
            {
                if (!v.prefab || v.weight <= 0) continue;
                last = v;
                if ((at -= v.weight) < 0) return v;
            }
            return last;
        }
    }

    /// <summary>
    /// 손님을 들이고 보낸다. 카운터와 커피머신이 놓여 있어야 손님이 온다.
    /// 손님: 출입구 → 카운터 앞(주문) → [플레이어가 주문 받기] → 음료 준비 → 테이블 옆 의자 → 잠시 머묾 → 출입구.
    /// 누가 올지는 비율로 정한다(기본: 토끼 80%, 단골 다섯 4%씩). 단골은 [이야기 듣기]로 고민과 기분을 듣고 책과 음료를 추천받는다.
    /// 단골의 기록과 친밀도는 RegularBook이 맡는다.
    /// 꾸미는 동안과 책을 읽는 동안에는 모두 멈춘다 (Paused).
    /// </summary>
    public class CustomerManager : MonoBehaviour
    {
        [SerializeField] CafeRoom room;
        [SerializeField] DecorateController decorate;
        [SerializeField, Tooltip("기본 손님 목록이 비었을 때 쓰는 모습")] GameObject pipPrefab;
        [SerializeField, Tooltip("기본 손님의 모습과 나올 비율")] List<CustomerVariant> guests = new List<CustomerVariant>();
        [SerializeField, Tooltip("다음 손님이 오기까지 (초)")] Vector2 spawnSeconds = new Vector2(6, 11);
        [SerializeField, Min(1)] int maxCustomers = 3;
        [SerializeField] float prepareSeconds = 2.5f;
        [SerializeField] Vector2 sitSeconds = new Vector2(10, 16);
        [SerializeField] float scale = 1.25f, speed = .7f, animationSpeed = .32f;

        /// <summary>Furn_Chair 방석 윗면 높이 (m)</summary>
        const float SeatTop = .51f;

        readonly List<Customer> customers = new List<Customer>();
        readonly Dictionary<GameObject, Stack<CustomerBody>> pool = new Dictionary<GameObject, Stack<CustomerBody>>();
        GameRoot game;
        System.Random rnd = new System.Random();
        float nextSpawn;
        int spawned;

        public IReadOnlyList<CustomerVariant> Guests => guests;
        public IReadOnlyList<Customer> Customers => customers;
        public RegularBook Regulars { get; private set; }
        /// <summary>음료를 낸 손님 수</summary>
        public int Served { get; private set; }
        /// <summary>다른 화면(책, 추천 창)이 열려 있으면 GameRoot가 켠다</summary>
        public bool Hold { get; set; }
        /// <summary>시간이 되면 저절로 손님이 온다 (테스트에서 끈다)</summary>
        public bool AutoSpawn { get; set; } = true;
        public bool Paused => Hold || (decorate && decorate.IsEditing);
        /// <summary>단골이 [이야기 듣기]를 눌렀다 → 추천 창을 연다</summary>
        public event Action<Customer> Talk;
        /// <summary>돈을 받았다 (손님, 받은 돈)</summary>
        public event Action<Customer, int> Paid;
        /// <summary>손님이 말한다 (손님, 대사)</summary>
        public event Action<Customer, string> Said;
        /// <summary>단골의 친밀도가 변했다</summary>
        public event Action<Customer, AffinityChange> AffinityChanged;
        /// <summary>저장할 것이 바뀌었다</summary>
        public event Action Changed;

        public void Initialize(GameRoot root, SaveData data, int seed = 0)
        {
            game = root;
            if (seed != 0) rnd = new System.Random(seed);
            if (data != null) Served = Mathf.Max(0, data.served);
            Regulars = new RegularBook(game.Catalog.regularSettings, game.Catalog.regulars, data);
            game.Avatar.Taken = cell => customers.Exists(c => c.Occupies(cell));
            room.Changed += OnRoomChanged;
            room.LayoutChanged += OnRoomChanged;
            nextSpawn = Time.time + 3;
        }

        void OnDestroy() { if (room) { room.Changed -= OnRoomChanged; room.LayoutChanged -= OnRoomChanged; } }

        public RegularSave RecordOf(RegularCustomerData r) => Regulars.Record(r);
        public void Export(SaveData data)
        {
            data.served = Served;
            data.regulars = Regulars.Export();
        }

        // ---- 매장 준비 ----
        PlacedFurniture FirstOf(FurnitureCategory c) => room.Placed.FirstOrDefault(p => p.Definition.category == c);
        public bool Ready => FirstOf(FurnitureCategory.Counter) && FirstOf(FurnitureCategory.Machine) && FreeOrderCell().HasValue;
        /// <summary>손님이 오지 않는 이유 (준비됐으면 빈 문자열)</summary>
        public string ReadyHint =>
            !FirstOf(FurnitureCategory.Counter) || !FirstOf(FurnitureCategory.Machine) ? "카운터와 커피머신을 놓으면 손님이 찾아와요" :
            !FreeOrderCell(null, false).HasValue ? "카운터 앞에 손님이 설 자리를 비워 주세요" : "";

        Vector2Int Door => room.Grid.Entrances.Count > 0 ? room.Grid.Entrances[0] : Vector2Int.zero;

        /// <summary>카운터 옆의 빈 칸 중 아직 아무도 서 있지 않은 곳 (출입구에서 갈 수 있는 곳)</summary>
        Vector2Int? FreeOrderCell(Customer except = null, bool countCustomers = true)
        {
            var counter = FirstOf(FurnitureCategory.Counter);
            if (!counter) return null;
            // 매장 안쪽(가운데에 가까운 쪽)부터: 카운터 뒤에 서지 않게
            var middle = room.Grid.FloorBounds.center;
            foreach (var c in Around(counter.Area).OrderBy(c => (c + Vector2.one * .5f - middle).sqrMagnitude))
            {
                if (!room.Grid.IsWalkable(c) || room.Grid.ZoneAt(c) != GridZone.Floor) continue;
                if (countCustomers && customers.Exists(x => x != except && x.orderCell == c && x.State <= CustomerState.Preparing)) continue;
                if (room.Grid.FindPath(Door, c) == null) continue;
                return c;
            }
            return null;
        }

        static IEnumerable<Vector2Int> Around(RectInt a)
        {
            for (int x = a.xMin; x < a.xMax; x++) { yield return new Vector2Int(x, a.yMin - 1); yield return new Vector2Int(x, a.yMax); }
            for (int y = a.yMin; y < a.yMax; y++) { yield return new Vector2Int(a.xMin - 1, y); yield return new Vector2Int(a.xMax, y); }
        }

        /// <summary>테이블 옆에 있고 비어 있는 의자, 그리고 의자 옆에서 걸어 들어갈 칸</summary>
        (PlacedFurniture chair, Vector2Int stand)? FreeSeat(Customer who)
        {
            foreach (var chair in room.Placed)
            {
                if (chair.Definition.category != FurnitureCategory.Seat || customers.Exists(x => x.seat == chair)) continue;
                PlacedFurniture table = null;
                foreach (var c in Around(chair.Area))
                {
                    var t = room.Placed.FirstOrDefault(p => p.Definition.category == FurnitureCategory.Table && p.Area.Contains(c));
                    if (t) { table = t; break; }
                }
                if (!table) continue;
                foreach (var c in Around(chair.Area))
                    if (room.Grid.IsWalkable(c) && room.Grid.FindPath(who.Cell, c) != null) return (chair, c);
            }
            return null;
        }

        Vector3 Center(PlacedFurniture f) => room.transform.TransformPoint(room.Grid.AreaCenter(f.Area));

        // ---- 손님 오기 ----
        /// <summary>손님 한 명을 들인다. 자리가 없으면 null. regular를 주면 그 단골이 온다 (이미 와 있으면 null). asRegular가 false면 일반 손님만 온다.</summary>
        public Customer Spawn(RegularCustomerData regular = null, bool? asRegular = null)
        {
            if (!Ready || customers.Count >= maxCustomers || customers.Exists(x => x.Occupies(Door))) return null; // 문 앞이 비어야 들어온다
            if (regular != null && Visiting(regular)) return null;
            spawned++;
            if (regular == null && asRegular != false) regular = Regulars.Pick(rnd.NextDouble(), CanVisit);

            var go = new GameObject(regular != null ? "Regular " + regular.characterName : "Customer " + spawned);
            go.transform.SetParent(transform, false);
            var guest = regular == null ? CustomerVariant.Pick(guests, rnd.NextDouble()) : null;
            var body = TakeBody(regular ? regular.characterPrefab : guest != null ? guest.prefab : pipPrefab, go.transform, out var source);
            if (body is PipAppearance pip) pip.Apply(NewFace());
            var c = go.AddComponent<Customer>();
            c.Setup(room, body, regular, Door, scale, speed * (regular ? regular.moveSpeedMultiplier : 1), animationSpeed);
            c.source = source;
            var rules = Regulars.Settings;
            c.Patience = regular ? rules.regularPatience * regular.patienceMultiplier : rules.normalPatience;
            c.Face(room.transform.TransformPoint(room.Grid.CellCenter(Door + Vector2Int.right)));
            if (regular != null)
            {
                Regulars.Arrive(regular);
                c.Ask = RegularTalk.Make(regular, RecordOf(regular), game.Shelf.Books, game.Shelf.Record, rnd);
                c.DrinkId = c.Ask.drinkId;
            }
            else c.DrinkId = CafeMenu.Drinks[rnd.Next(CafeMenu.Drinks.Count)].id;
            c.taken = cell => customers.Exists(x => x != c && x.Occupies(cell)) || game.Avatar.Occupies(cell);
            customers.Add(c);
            GoOrder(c);
            Changed?.Invoke();
            return c;
        }

        /// <summary>내 캐릭터, 지금 있는 손님과 옷·머리가 겹치지 않는 생김새</summary>
        CharacterLook NewFace()
        {
            var look = CharacterLook.Random(rnd);
            bool Same(CharacterLook o) => o.outfit == look.outfit && o.hair == look.hair;
            for (int i = 0; i < 60 && (Same(game.Look) || customers.Exists(c => c.Appearance is PipAppearance p && Same(p.Look))); i++)
                look = CharacterLook.Random(rnd);
            return look;
        }

        bool Visiting(RegularCustomerData r) => customers.Exists(c => c.Regular == r);
        bool CanVisit(RegularCustomerData r) => !Visiting(r) && Regulars.CanVisit(r, game.Profile.Level, Served);

        /// <summary>같은 프리팹으로 만든 몸이 쉬고 있으면 다시 쓴다</summary>
        CustomerBody TakeBody(GameObject prefab, Transform parent, out GameObject source)
        {
            source = prefab;
            if (!pool.TryGetValue(prefab, out var idle) || idle.Count == 0) return Instantiate(prefab, parent, false).GetComponent<CustomerBody>();
            var body = idle.Pop();
            body.transform.SetParent(parent, false);
            body.gameObject.SetActive(true);
            body.ResetBody();
            return body;
        }

        void GoOrder(Customer c)
        {
            var cell = FreeOrderCell(c);
            if (!cell.HasValue) { Leave(c); return; }
            c.orderCell = cell.Value;
            c.State = CustomerState.Entering;
            c.Appearance.SetWaiting(false);
            var counter = FirstOf(FurnitureCategory.Counter);
            if (!c.GoTo(cell.Value, null, Center(counter) - room.transform.TransformPoint(room.Grid.CellCenter(cell.Value)))) Leave(c);
        }

        // ---- 플레이어가 하는 일 ----
        /// <summary>말풍선을 눌렀다. 일반 손님은 주문을 받고, 단골은 이야기를 듣는다.</summary>
        public void Tap(Customer c)
        {
            if (Paused || c == null || c.State != CustomerState.Waiting) return;
            if (c.IsRegular) { if (!c.settled) Talk?.Invoke(c); return; }
            c.State = CustomerState.Preparing; c.Progress = 0;
        }

        /// <summary>
        /// 단골에게 책(null이면 "아직 맞는 책이 없어요")과 음료를 추천한다. 돈, 경험치, 친밀도는 바로 받는다.
        /// 책과 음료가 모두 빗나가면 주문 실패다. 한 방문에서 두 번 불러도 처음 한 번만 센다.
        /// </summary>
        public RecommendResult Recommend(Customer c, string book, string drink)
        {
            if (c == null || !c.IsRegular || c.settled || c.State != CustomerState.Waiting) return default;
            var res = RegularTalk.Judge(c.Ask, book, drink, game.Shelf.Find, id => game.Shelf.Level(game.Shelf.Find(id)), game.Profile.ExperienceToNext);
            var rec = RecordOf(c.Regular);
            if (res.BookOk) rec.books++;
            if (res.drink) rec.drinks++;
            if (!rec.tasted.Contains(drink)) rec.tasted.Add(drink);
            if (c.Ask.special && res.drink) res.coins += c.Regular.dialogue.specialOrder.bonusCoins;
            res.coins += Mathf.RoundToInt(res.coins * Regulars.LevelInfo(c.Regular).coinBonus);
            res.favorite = drink == c.Regular.favoriteMenu;
            res.failed = res.book == RecommendKind.Miss && !res.drink;
            c.DrinkId = drink;
            game.Profile.AddGold(res.coins);
            if (res.xp > 0) game.Profile.AddExperience(res.xp);
            Paid?.Invoke(c, res.coins);
            res.affinity = Settle(c, res.failed ? VisitOutcome.Failed : VisitOutcome.Done, res.favorite, res.BookOk && res.drink);
            c.unhappy = res.failed;
            var d = c.Regular.dialogue;
            c.afterServe = res.failed ? d.sad : res.favorite ? d.favorite : d.happy;
            c.State = CustomerState.Preparing; c.Progress = 0;
            Changed?.Invoke();
            return res;
        }

        /// <summary>이번 방문의 친밀도를 한 번만 센다. 새 단계의 선물도 바로 준다.</summary>
        AffinityChange Settle(Customer c, VisitOutcome outcome, bool favorite = false, bool satisfied = false)
        {
            if (c.settled) return default;
            c.settled = true;
            var change = Regulars.Settle(c.Regular, outcome, favorite, satisfied);
            game.Profile.AddGold(change.Gold);
            game.Profile.AddGems(change.Gems);
            AffinityChanged?.Invoke(c, change);
            return change;
        }

        // ---- 시간 흐름 ----
        void Update()
        {
            if (game == null || Paused) { foreach (var c in customers) c.Appearance.SetWalking(false); return; }
            if (AutoSpawn && Time.time >= nextSpawn)
            {
                nextSpawn = Time.time + Mathf.Lerp(spawnSeconds.x, spawnSeconds.y, (float)rnd.NextDouble());
                Spawn();
            }
            for (int i = customers.Count - 1; i >= 0; i--) Tick(customers[i], Time.deltaTime);
        }

        void Tick(Customer c, float dt)
        {
            switch (c.State)
            {
                case CustomerState.Entering:
                    if (c.Step(dt)) { c.State = CustomerState.Waiting; c.Appearance.SetWaiting(true); c.Appearance.Act(CustomerAct.Order); c.Waited = 0; if (c.IsRegular) Say(c, Regulars.Greeting(c.Regular, rnd)); }
                    break;
                case CustomerState.Waiting:
                    c.Waited += dt;
                    if (c.Patience > 0 && c.Waited >= c.Patience) GiveUp(c);
                    break;
                case CustomerState.Preparing:
                    c.Progress += dt / prepareSeconds;
                    if (c.Progress >= 1) Serve(c);
                    break;
                case CustomerState.ToSeat:
                    if (c.Step(dt)) { c.State = CustomerState.Sitting; c.Appearance.Sit(room.transform.position.y + SeatTop); c.timer = Mathf.Lerp(sitSeconds.x, sitSeconds.y, (float)rnd.NextDouble()); }
                    break;
                case CustomerState.Sitting:
                    c.timer -= dt;
                    if (c.timer <= 0) { if (c.IsRegular) Say(c, c.Regular.dialogue.leave); Leave(c); }
                    break;
                case CustomerState.Leaving:
                    if (c.Step(dt)) Remove(c);
                    break;
            }
        }

        void Serve(Customer c)
        {
            c.Progress = 1;
            if (!c.IsRegular)
            {
                int pay = CafeMenu.FindDrink(c.DrinkId)?.price ?? 0;
                game.Profile.AddGold(pay);
                Paid?.Invoke(c, pay);
            }
            Served++;
            c.Appearance.SetWaiting(false);
            c.ActThenWalk(c.unhappy ? CustomerAct.Disappointed : CustomerAct.Happy);
            Say(c, c.afterServe);
            Changed?.Invoke();
            var seat = FreeSeat(c);
            if (seat == null) { Leave(c); return; } // 앉을 자리가 없으면 들고 간다
            var (chair, stand) = seat.Value;
            c.seat = chair; c.seatAt = Center(chair);
            c.State = CustomerState.ToSeat;
            var onto = Center(chair);
            if (!c.GoTo(stand, onto, chair.transform.rotation * Vector3.back, room.transform.position.y + SeatTop)) { c.seat = null; Leave(c); }
        }

        void Say(Customer c, string line) { if (!string.IsNullOrEmpty(line)) Said?.Invoke(c, line); }

        /// <summary>너무 오래 기다려 실망하고 나간다</summary>
        void GiveUp(Customer c)
        {
            if (c.IsRegular) { Settle(c, VisitOutcome.TimedOut); Say(c, c.Regular.dialogue.timeout); }
            c.ActThenWalk(CustomerAct.Disappointed);
            Leave(c);
            Changed?.Invoke();
        }

        void Leave(Customer c)
        {
            c.seat = null;
            c.Appearance.Sit(null);
            c.Appearance.SetWaiting(false);
            c.State = CustomerState.Leaving;
            c.ActThenWalk(CustomerAct.Leave);
            if (!c.GoTo(Door)) Remove(c);
        }

        void Remove(Customer c)
        {
            customers.Remove(c);
            if (!c) return;
            if (c.IsRegular) { Regulars.Depart(c.Regular); Changed?.Invoke(); }
            // 몸은 풀에 두었다가 같은 손님이 올 때 다시 쓴다
            var body = c.Appearance;
            body.gameObject.SetActive(false);
            body.transform.SetParent(transform, false);
            if (!pool.TryGetValue(c.source, out var idle)) pool[c.source] = idle = new Stack<CustomerBody>();
            idle.Push(body);
            Destroy(c.gameObject);
        }

        /// <summary>가구가 바뀌면: 막힌 길은 다시 찾고, 서 있던 칸이나 자리가 없어진 손님은 내보낸다</summary>
        void OnRoomChanged()
        {
            for (int i = customers.Count - 1; i >= 0; i--)
            {
                var c = customers[i];
                if (!room.Grid.IsWalkable(c.Cell)) { Remove(c); continue; }
                if (c.seat && (!room.Placed.Contains(c.seat) || Center(c.seat) != c.seatAt)) { Leave(c); continue; }
                if (c.State <= CustomerState.Preparing && !room.Grid.IsWalkable(c.orderCell)) { if (c.State == CustomerState.Entering || c.State == CustomerState.Waiting) GoOrder(c); continue; }
                if (!c.Repath()) { if (c.State == CustomerState.Leaving) Remove(c); else Leave(c); }
            }
        }
    }
}
