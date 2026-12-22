using System;
using System.Collections.Generic;
using System.Linq;
using RoseCafe.Quiz;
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
    /// 손님을 들이고 보낸다. 카운터와 커피머신, 빈 의자가 있어야 손님이 온다. 의자가 다 차면 더 오지 않는다.
    /// 손님: 출입구(의자를 하나 맡는다) → 카운터 앞(주문) → 의자 → 마시기 → 계산 → 출입구.
    /// 점장(PlayerAvatar)이 직접 움직인다: [주문 받기] → 손님에게 가서 주문 → 커피머신에서 만들기 → 가져다주기, [계산하기] → 자리로 가서 돈 받기.
    /// 부른 순서대로 하나씩 한다 (jobs).
    /// 누가 올지는 비율로 정한다(기본: 토끼 80%, 단골 다섯 4%씩). 단골은 [이야기 듣기]로 고민과 기분을 듣고 책과 음료를 추천받는다.
    /// 단골의 기록과 친밀도는 RegularBook이 맡는다.
    /// 튜토리얼이 끝나면(Lv.1부터) 일반 손님 중 일부는 단골 후보로 와서 찾는 책 이야기를 한다. 누가 오고 무엇을 물을지는 Bestseller 에이전트가 정한다 (QuizDesk).
    /// 직원(StaffRules)은 점장처럼 직접 걸어 다니며 일반 손님의 주문과 모든 손님의 계산을 알아서 맡는다.
    /// 꾸미는 동안과 책을 읽는 동안에는 모두 멈춘다 (Paused).
    /// </summary>
    public class CustomerManager : MonoBehaviour
    {
        [SerializeField] CafeRoom room;
        [SerializeField] DecorateController decorate;
        [SerializeField, Tooltip("기본 손님 목록이 비었을 때 쓰는 모습")] GameObject pipPrefab;
        [SerializeField, Tooltip("기본 손님의 모습과 나올 비율")] List<CustomerVariant> guests = new List<CustomerVariant>();
        [SerializeField, Tooltip("다음 손님이 오기까지 (초)")] Vector2 spawnSeconds = new Vector2(6, 11);
        [SerializeField, Min(1), Tooltip("한꺼번에 있을 수 있는 손님 수. 보통은 의자 수가 먼저 막는다.")] int maxCustomers = 8;
        [SerializeField, Tooltip("커피머신 앞에서 음료를 만드는 시간 (초)")] float prepareSeconds = 2.5f;
        [SerializeField, Tooltip("주문을 받거나 돈을 받을 때 손님 앞에 머무는 시간 (초)")] float talkSeconds = .5f;
        [SerializeField, Min(0), Tooltip("일반 손님의 계산을 마칠 때 받는 경험치")] int guestExperience = 10;
        [SerializeField, Min(1), Tooltip("단골 후보(책 추천 문제)가 오기 시작하는 레벨")] int quizLevel = 1;
        [SerializeField, Range(0, 1), Tooltip("일반 손님이 단골 후보로 올 확률")] float candidateChance = .3f;
        [SerializeField] Vector2 sitSeconds = new Vector2(10, 16);
        [SerializeField] float scale = 1.25f, speed = .7f, animationSpeed = .32f;

        /// <summary>Furn_Chair 방석 윗면 높이 (m)</summary>
        const float SeatTop = .51f;

        readonly List<Customer> customers = new List<Customer>();
        readonly Dictionary<GameObject, Stack<CustomerBody>> pool = new Dictionary<GameObject, Stack<CustomerBody>>();
        GameRoot game;
        System.Random rnd = new System.Random();
        System.Random quizRnd = new System.Random();
        float nextSpawn;
        int spawned;

        public IReadOnlyList<CustomerVariant> Guests => guests;
        public IReadOnlyList<Customer> Customers => customers;
        public RegularBook Regulars { get; private set; }
        /// <summary>단골 후보와 Bestseller 에이전트의 기록</summary>
        public QuizDesk Quiz { get; private set; }
        /// <summary>단골 후보가 오는가 (레벨이 되고 튜토리얼을 마쳤다)</summary>
        public bool CandidatesOpen => game != null && game.Profile.Level >= quizLevel && game.TutorialDone;
        public int QuizLevel => quizLevel;
        /// <summary>일반 손님이 단골 후보로 올 확률 (테스트에서 바꾼다)</summary>
        public float CandidateChance { get => candidateChance; set => candidateChance = Mathf.Clamp01(value); }
        /// <summary>음료를 낸 손님 수</summary>
        public int Served { get; private set; }
        /// <summary>다른 화면(책, 추천 창)이 열려 있으면 GameRoot가 켠다</summary>
        public bool Hold { get; set; }
        /// <summary>시간이 되면 저절로 손님이 온다 (테스트에서 끈다)</summary>
        public bool AutoSpawn { get; set; } = true;
        public bool Paused => Hold || (decorate && decorate.IsEditing);
        /// <summary>단골이 [이야기 듣기]를 눌렀다 → 추천 창을 연다</summary>
        public event Action<Customer> Talk;
        /// <summary>단골 후보에게 갔다 → 책 추천 문제 창을 연다</summary>
        public event Action<Customer> BookTalk;
        /// <summary>돈을 받았다 (손님, 받은 돈)</summary>
        public event Action<Customer, int> Paid;
        /// <summary>손님이 말한다 (손님, 대사, 함께 보여 줄 그림 또는 null)</summary>
        public event Action<Customer, string, Sprite> Said;
        /// <summary>단골의 친밀도가 변했다</summary>
        public event Action<Customer, AffinityChange> AffinityChanged;
        /// <summary>저장할 것이 바뀌었다</summary>
        public event Action Changed;

        public void Initialize(GameRoot root, SaveData data, int seed = 0)
        {
            game = root;
            if (seed != 0) { rnd = new System.Random(seed); quizRnd = new System.Random(seed * 31 + 7); }
            if (data != null) Served = Mathf.Max(0, data.served);
            Regulars = new RegularBook(game.Catalog.regularSettings, game.Catalog.regulars, data);
            Quiz = new QuizDesk(data?.agent, data?.courtship, data?.quizRegulars, quizRnd.NextDouble);
            player = new Worker { me = game.Avatar };
            game.Avatar.Taken = cell => customers.Exists(c => c.Occupies(cell));
            foreach (var s in StaffRules.Clean(data?.staff)) AddStaff(s);
            room.Changed += OnRoomChanged;
            room.LayoutChanged += OnRoomChanged;
            nextSpawn = Time.time + 3;
        }

        void OnDestroy() { if (room) { room.Changed -= OnRoomChanged; room.LayoutChanged -= OnRoomChanged; } }

        public RegularSave RecordOf(RegularCustomerData r) => Regulars.Record(r);
        public void Export(SaveData data)
        {
            data.served = Served;
            data.player.gold += customers.Sum(c => c.Owed); // 계산 전에 게임을 꺼도 돈을 잃지 않게
            data.regulars = Regulars.Export();
            Quiz.Export(out data.agent, out data.courtship, out data.quizRegulars);
            data.staff = hired.Select(s => new StaffSave { slot = s.slot, id = s.id }).ToList();
        }

        // ---- 매장 준비 ----
        PlacedFurniture FirstOf(FurnitureCategory c) => room.Placed.FirstOrDefault(p => p.Definition.category == c);
        public bool Ready => FirstOf(FurnitureCategory.Counter) && FirstOf(FurnitureCategory.Machine) && FreeOrderCell().HasValue;
        /// <summary>손님이 오지 않는 이유 (준비됐으면 빈 문자열)</summary>
        public string ReadyHint =>
            !FirstOf(FurnitureCategory.Counter) || !FirstOf(FurnitureCategory.Machine) ? "카운터와 커피머신을 놓으면 손님이 찾아와요" :
            !FreeOrderCell(null, false).HasValue ? "카운터 앞에 손님이 설 자리를 비워 주세요" :
            !HasSeat ? "의자를 놓으면 손님이 앉을 수 있어요" : "";

        Vector2Int Door => room.Grid.Entrances.Count > 0 ? room.Grid.Entrances[0] : Vector2Int.zero;

        /// <summary>카운터 옆의 빈 칸 중 아직 아무도 서 있지 않은 곳 (출입구에서 갈 수 있는 곳)</summary>
        Vector2Int? FreeOrderCell(Customer except = null, bool countCustomers = true)
        {
            var counter = FirstOf(FurnitureCategory.Counter);
            if (!counter) return null;
            // 매장 안쪽(가운데에 가까운 쪽)부터: 카운터 뒤에 서지 않게
            var middle = room.Grid.FloorBounds.center;
            var machine = FirstOf(FurnitureCategory.Machine); // 커피머신 앞은 점장이 쓰므로 마지막에
            var front = machine ? new HashSet<Vector2Int>(Around(machine.Area)) : new HashSet<Vector2Int>();
            foreach (var c in Around(counter.Area).OrderBy(c => front.Contains(c)).ThenBy(c => (c + Vector2.one * .5f - middle).sqrMagnitude))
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

        /// <summary>손님이 앉을 수 있는 의자가 매장에 있는가 (지금 누가 맡았는지는 보지 않는다)</summary>
        bool HasSeat => FindSeat(Door, _ => true).HasValue;
        /// <summary>아무도 맡지 않은 의자가 있는가</summary>
        public bool SeatLeft => FindSeat(Door, f => !customers.Exists(x => x.seat == f)).HasValue;

        /// <summary>손님이 맡은 의자가 없어졌거나 옮겨졌으면 다른 빈 의자를 맡는다. 없으면 false.</summary>
        bool KeepSeat(Customer c)
        {
            if (c.seat && room.Placed.Contains(c.seat) && Center(c.seat) == c.seatAt) return true;
            c.seat = null;
            var s = FindSeat(c.Cell, f => !customers.Exists(x => x.seat == f));
            if (!s.HasValue) return false;
            c.seat = s.Value.chair; c.seatAt = Center(c.seat);
            return true;
        }

        /// <summary>조건에 맞는 의자(테이블 옆자리부터), 그리고 의자 옆에서 걸어 들어갈 칸</summary>
        (PlacedFurniture chair, Vector2Int stand)? FindSeat(Vector2Int from, Func<PlacedFurniture, bool> ok)
        {
            bool AtTable(PlacedFurniture chair) => Around(chair.Area).Any(c => room.Placed.Any(p => p.Definition.category == FurnitureCategory.Table && p.Area.Contains(c)));
            foreach (var chair in room.Placed.Where(f => f.Definition.category == FurnitureCategory.Seat && ok(f)).OrderByDescending(AtTable))
                foreach (var c in Around(chair.Area))
                    if (room.Grid.IsWalkable(c) && room.Grid.FindPath(from, c) != null) return (chair, c);
            return null;
        }

        Vector3 Center(PlacedFurniture f) => room.transform.TransformPoint(room.Grid.AreaCenter(f.Area));

        // ---- 손님 오기 ----
        /// <summary>손님 한 명을 들인다. 빈 의자가 없거나 설 자리가 없으면 null. regular를 주면 그 단골이 온다 (이미 와 있으면 null). asRegular가 false면 일반 손님만 온다.</summary>
        /// 직접 부를 때는 단골 후보가 오지 않는다 (단골 후보는 시간이 되어 저절로 올 때만 섞인다. SpawnCandidate로 따로 부른다).
        public Customer Spawn(RegularCustomerData regular = null, bool? asRegular = null) => Spawn(regular, asRegular, null, false);

        /// <summary>단골 후보를 들인다 (테스트와 시연용). 이미 와 있거나 단골이 되었으면 null.</summary>
        public Customer SpawnCandidate(Candidate who)
        {
            if (who == null || Quiz.IsJoined(who.id) || customers.Exists(x => x.Candidate?.id == who.id)) return null;
            return Spawn(null, false, who, false);
        }

        Customer Spawn(RegularCustomerData regular, bool? asRegular, Candidate candidate, bool mayBeCandidate)
        {
            if (!Ready || customers.Count >= maxCustomers || customers.Exists(x => x.Occupies(Door))) return null; // 문 앞이 비어야 들어온다
            if (regular != null && Visiting(regular)) return null;
            if (!SeatLeft) return null; // 의자가 다 차면 더 오지 않는다
            spawned++;
            if (regular == null && asRegular != false) regular = Regulars.Pick(rnd.NextDouble(), CanVisit);
            // 단골이 아닌 손님 중 일부는 단골 후보로 온다. 누구를 보낼지는 에이전트가 정한다.
            if (mayBeCandidate && regular == null && candidate == null && CandidatesOpen && quizRnd.NextDouble() < candidateChance)
                candidate = Quiz.Choose(customers.Where(x => x.IsCandidate).Select(x => x.Candidate.id).ToList());

            var go = new GameObject(regular != null ? "Regular " + regular.characterName : candidate != null ? "Candidate " + candidate.name : "Customer " + spawned);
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
                c.Ask = RegularTalk.Make(regular, RecordOf(regular), game.Shelf.Books, game.Shelf.Record, rnd, Unlocks.Menu(game.Catalog, game.Profile.Level), Quiz?.Agent);
                c.DrinkId = c.Ask.drinkId;
            }
            else { var menu = Unlocks.Menu(game.Catalog, game.Profile.Level); c.DrinkId = menu[rnd.Next(menu.Count)].id; c.orderLine = rnd.Next(OrderLines.Length); }
            if (candidate != null)
            {
                c.Candidate = candidate;
                c.Question = Quiz.Ask(candidate, out c.questionT); // 어떤 책을, 어떤 단서로, 어떤 보기와 함께 물을지 에이전트가 정한다
            }
            c.taken = cell => customers.Exists(x => x != c && x.Occupies(cell)) || AnyWorkerOn(cell);
            KeepSeat(c); // 들어오면서 의자를 맡는다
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
        /// <summary>말풍선을 눌렀다. 점장이 차례가 되면 손님에게 간다: 주문(단골은 이야기)을 받거나 계산을 한다.</summary>
        public void Tap(Customer c)
        {
            if (Paused || c == null || c.Called) return;
            if (c.State == CustomerState.Waiting) Call(player, c, Step.Order);
            else if (c.State == CustomerState.Paying) Call(player, c, Step.Pay);
        }

        // ---- 점장이 하는 일 ----
        enum Step { Order, Listen, Machine, Make, Serve, Pay }
        class Job { public Customer c; public Step step; public float stay; }
        /// <summary>일하는 사람: 점장(who == null) 또는 직원. 맡은 일을 순서대로 한다.</summary>
        class Worker
        {
            public PlayerAvatar me; public StaffProfile who; public int slot;
            public readonly List<Job> jobs = new List<Job>();
            public float Speed => who?.speed ?? 1;
        }
        Worker player;
        readonly List<Worker> staff = new List<Worker>();
        readonly List<StaffSave> hired = new List<StaffSave>();
        IEnumerable<Worker> Workers { get { if (player != null) yield return player; foreach (var w in staff) yield return w; } }
        bool AnyWorkerOn(Vector2Int cell) { foreach (var w in Workers) if (w.me && w.me.Occupies(cell)) return true; return false; }

        /// <summary>점장이 기다리는 일의 수 (지금 하는 일 포함)</summary>
        public int JobCount => player?.jobs.Count ?? 0;
        /// <summary>누군가(점장이나 직원) 지금 이 손님의 일을 하는 중인가</summary>
        public bool Attending(Customer c) => Workers.Any(w => w.jobs.Count > 0 && w.jobs[0].c == c);
        /// <summary>이 손님의 일을 맡은 직원 이름 (점장이 맡았거나 아무도 안 맡았으면 null)</summary>
        public string StaffFor(Customer c) => staff.FirstOrDefault(w => w.jobs.Exists(j => j.c == c))?.who.name;

        void Call(Worker w, Customer c, Step step) { c.Called = true; w.jobs.Add(new Job { c = c, step = step }); }

        // ---- 직원 ----
        public IReadOnlyList<StaffSave> Hired => hired;
        /// <summary>직원들의 캐릭터 (테스트에서 본다)</summary>
        public IEnumerable<PlayerAvatar> StaffAvatars => staff.Select(w => w.me);
        public bool CanHire(int slot, string id) =>
            StaffRules.Open(slot, game.Profile.Level) && !hired.Exists(h => h.slot == slot || h.id == id) && StaffRules.Find(id) != null && game.Profile.Gold >= StaffRules.Slots[slot].coins;

        /// <summary>직원을 고용한다: 코인을 내고 바로 출입구 옆에서 일을 시작한다</summary>
        public bool Hire(int slot, string id)
        {
            if (!CanHire(slot, id) || !game.Profile.TrySpendGold(StaffRules.Slots[slot].coins)) return false;
            AddStaff(new StaffSave { slot = slot, id = id });
            Changed?.Invoke();
            return true;
        }

        /// <summary>직원을 내보낸다 (고용 비용은 돌려받지 못한다). 맡던 손님은 다시 부를 수 있게 된다.</summary>
        public void Fire(int slot)
        {
            var w = staff.Find(x => x.slot == slot);
            if (w == null) return;
            // 주문·계산은 다시 부를 수 있게, 만들던 음료는 점장이 이어서 만든다
            foreach (var j in w.jobs)
                if (!j.c) continue;
                else if (j.step == Step.Order || j.step == Step.Listen || j.step == Step.Pay) j.c.Called = false;
                else player.jobs.Add(new Job { c = j.c, step = Step.Machine });
            staff.Remove(w); hired.RemoveAll(h => h.slot == slot);
            if (w.me) Destroy(w.me.gameObject);
            Changed?.Invoke();
        }

        void AddStaff(StaffSave s)
        {
            var who = StaffRules.Find(s.id);
            // 점장 캐릭터를 본떠 만든다 (같은 길 찾기, 같은 걸음). 생김새는 직원마다 정해져 있다.
            var me = Instantiate(game.Avatar, game.Avatar.transform.parent);
            me.name = "Staff " + who.name;
            me.ClearHand();
            me.Initialize(CharacterLook.Random(new System.Random(who.seed)), who.seed);
            me.Taken = cell => customers.Exists(c => c.Occupies(cell));
            hired.Add(s);
            staff.Add(new Worker { me = me, who = who, slot = s.slot });
        }

        /// <summary>쉬고 있는 직원이 다음 일을 고른다: 기다리는 일반 손님의 주문, 그다음 계산</summary>
        void FindWork(Worker w)
        {
            if (w.jobs.Count > 0) return;
            var c = customers.FirstOrDefault(x => x.State == CustomerState.Waiting && !x.Called && !x.IsRegular && !x.IsCandidate);
            if (c) { Call(w, c, Step.Order); return; }
            c = customers.FirstOrDefault(x => x.State == CustomerState.Paying && !x.Called);
            if (c) Call(w, c, Step.Pay);
        }

        /// <summary>손님 곁에 설 수 있는 칸. 앉은 손님은 의자 둘레에서, 손님이 내려설 칸은 되도록 비워 둔다.</summary>
        List<Vector2Int> Beside(Customer c)
        {
            bool seated = c.State == CustomerState.Paying && c.seat;
            var list = Around(seated ? c.seat.Area : new RectInt(c.Cell, Vector2Int.one)).Where(room.Grid.IsWalkable).ToList();
            if (seated && list.Count > 1) list.Remove(c.Cell);
            return list;
        }

        void Work(float dt)
        {
            foreach (var w in staff) FindWork(w);
            foreach (var w in Workers.ToList()) WorkFor(w, dt);
        }

        void WorkFor(Worker w, float dt)
        {
            var me = w.me; var jobs = w.jobs;
            if (!me) return;
            var first = jobs.Count > 0 ? jobs[0] : null;
            jobs.RemoveAll(j => !j.c || j.c.State == CustomerState.Leaving);
            if (first != null && !jobs.Contains(first)) me.Carry(null); // 음료를 받을 손님이 나갔다
            if (jobs.Count == 0) { me.Release(); return; }
            var job = jobs[0]; var c = job.c;
            switch (job.step)
            {
                case Step.Order:
                    if (!Stay(me, job, Beside(c), c.transform.position, dt)) return;
                    c.Face(me.transform.position);
                    if (c.IsRegular) { job.step = Step.Listen; Talk?.Invoke(c); return; }
                    if (c.IsCandidate && !c.QuizDone) { job.step = Step.Listen; BookTalk?.Invoke(c); return; }
                    SayOrder(c); Prepare(c); job.step = Step.Machine;
                    break;
                case Step.Listen: // 추천 창(책 문제 창)이 닫힌 뒤에 온다. 추천하지 않고 닫았으면 다시 기다린다.
                    if (c.State == CustomerState.Preparing) job.step = Step.Machine;
                    else { c.Called = false; jobs.Remove(job); }
                    break;
                case Step.Machine:
                    var machine = FirstOf(FurnitureCategory.Machine);
                    if (!machine) { if (jobs.Count > 1) { jobs.RemoveAt(0); jobs.Add(job); } return; } // 치웠으면 다시 놓을 때까지 다른 일부터
                    if (me.Approach(Around(machine.Area).Where(room.Grid.IsWalkable).ToList(), Center(machine))) job.step = Step.Make;
                    break;
                case Step.Make:
                    c.Progress += dt * w.Speed / prepareSeconds;
                    if (c.Progress < 1) return;
                    c.Progress = 1; job.step = Step.Serve;
                    me.Carry(game.Catalog.FindDrink(c.DrinkId)?.model);
                    break;
                case Step.Serve:
                    if (!me.Approach(Beside(c), c.transform.position)) return;
                    me.Carry(null); jobs.Remove(job);
                    c.Face(me.transform.position);
                    Serve(c);
                    break;
                case Step.Pay:
                    if (!Stay(me, job, Beside(c), c.transform.position, dt)) return;
                    jobs.Remove(job);
                    if (c.IsRegular) Say(c, c.Regular.dialogue.leave);
                    else game.Profile.AddExperience(guestExperience); // 단골의 경험치는 추천할 때 준다
                    Leave(c);
                    break;
            }
        }

        /// <summary>손님 앞까지 가서 잠깐 머문다</summary>
        bool Stay(PlayerAvatar me, Job job, List<Vector2Int> cells, Vector3 look, float dt) => me.Approach(cells, look) && (job.stay += dt) >= talkSeconds;

        void Prepare(Customer c)
        {
            c.Called = true; c.State = CustomerState.Preparing; c.Progress = 0;
        }

        /// <summary>손님이 낼 돈을 받는다</summary>
        void Collect(Customer c)
        {
            if (c.Owed <= 0) return;
            int coins = c.Owed; c.Owed = 0;
            game.Profile.AddGold(coins);
            Paid?.Invoke(c, coins);
            Changed?.Invoke();
        }

        /// <summary>
        /// 단골에게 책(null이면 "아직 맞는 책이 없어요")과 음료를 추천한다. 경험치와 친밀도는 바로, 돈은 계산할 때 받는다.
        /// 책과 음료가 모두 빗나가면 주문 실패다. 한 방문에서 두 번 불러도 처음 한 번만 센다.
        /// </summary>
        public RecommendResult Recommend(Customer c, string book, string drink)
        {
            if (c == null || !c.IsRegular || c.settled || c.State != CustomerState.Waiting) return default;
            var res = RegularTalk.Judge(c.Ask, book, drink, game.Shelf.Find, id => game.Shelf.Level(game.Shelf.Find(id)), game.Profile.ExperienceToNext);
            RegularTalk.Tell(Quiz?.Agent, c.Ask, c.Regular, game.Shelf.Find, book, res.BookOk);
            var rec = RecordOf(c.Regular);
            if (res.BookOk) rec.books++;
            if (res.drink) rec.drinks++;
            if (!rec.tasted.Contains(drink)) rec.tasted.Add(drink);
            if (c.Ask.special && res.drink) res.coins += c.Regular.dialogue.specialOrder.bonusCoins;
            res.coins += Mathf.RoundToInt(res.coins * Regulars.LevelInfo(c.Regular).coinBonus);
            res.favorite = drink == c.Regular.favoriteMenu;
            res.failed = res.book == RecommendKind.Miss && !res.drink;
            c.DrinkId = drink;
            c.Owed = res.coins;
            if (res.xp > 0) game.Profile.AddExperience(res.xp);
            res.affinity = Settle(c, res.failed ? VisitOutcome.Failed : VisitOutcome.Done, res.favorite, res.BookOk && res.drink);
            c.unhappy = res.failed;
            var d = c.Regular.dialogue;
            c.afterServe = res.failed ? d.sad : res.favorite ? d.favorite : d.happy;
            Prepare(c);
            if (!player.jobs.Exists(j => j.c == c)) Call(player, c, Step.Machine);
            Changed?.Invoke();
            return res;
        }

        /// <summary>
        /// 단골 후보에게 책을 추천한다 (책 문제의 답). 에이전트에 결과를 알리고, 맞히면 코인·경험치(단골이 되면 보석도)를 바로 받는다.
        /// 한 방문에 한 번만 답할 수 있다. 음료 주문은 문제 창을 닫을 때(FinishBookTalk) 받는다.
        /// </summary>
        public QuizResult AnswerBook(Customer c, string title)
        {
            if (c == null || !c.IsCandidate || c.QuizDone || c.State != CustomerState.Waiting) return default;
            var res = Quiz.Answer(c.Candidate, c.Question, c.questionT, title, game.Profile.Level);
            c.QuizDone = true; c.QuizOk = res.ok;
            if (res.coins > 0) game.Profile.AddGold(res.coins);
            if (res.gems > 0) game.Profile.AddGems(res.gems);
            if (res.xp > 0) game.Profile.AddExperience(res.xp);
            c.afterServe = res.joined ? "앞으로 자주 올게요!" : res.ok ? "추천해 주신 책, 꼭 읽어 볼게요." : "음료는 맛있게 마실게요.";
            Changed?.Invoke();
            return res;
        }

        /// <summary>책 문제 창을 닫았다. 답했으면 이어서 음료를 주문하고 점장이 만들러 간다. 답하지 않았으면 다시 기다린다.</summary>
        public void FinishBookTalk(Customer c)
        {
            if (c == null || !c.IsCandidate || !c.QuizDone || c.State != CustomerState.Waiting) return;
            SayOrder(c);
            Prepare(c);
            if (!player.jobs.Exists(j => j.c == c)) Call(player, c, Step.Machine);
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
                Spawn(null, null, null, true);
            }
            for (int i = customers.Count - 1; i >= 0; i--) Tick(customers[i], Time.deltaTime);
            Work(Time.deltaTime);
        }

        void Tick(Customer c, float dt)
        {
            if (c.State <= CustomerState.Preparing && !KeepSeat(c)) { Leave(c); return; } // 맡은 의자를 치웠고 다른 자리도 없다
            switch (c.State)
            {
                case CustomerState.Entering:
                    if (c.Step(dt)) { c.State = CustomerState.Waiting; c.Appearance.SetWaiting(true); c.Appearance.Act(CustomerAct.Order); c.Waited = 0; if (c.IsRegular) Say(c, Regulars.Greeting(c.Regular, rnd)); else if (c.IsCandidate) Say(c, $"{c.Candidate.name}이에요. 찾는 책이 있는데 제목이 생각이 안 나요…"); else SayOrder(c); }
                    break;
                case CustomerState.Waiting:
                    if (!c.Called) c.Waited += dt; // 점장이 오는 중이면 더 지치지 않는다
                    if (c.Patience > 0 && c.Waited >= c.Patience) GiveUp(c);
                    break;
                case CustomerState.ToSeat:
                    if (c.Step(dt)) { c.State = CustomerState.Sitting; c.Appearance.Sit(room.transform.position.y + SeatTop); c.timer = Mathf.Lerp(sitSeconds.x, sitSeconds.y, (float)rnd.NextDouble()); }
                    break;
                case CustomerState.Sitting:
                    c.timer -= dt;
                    if (c.timer <= 0) { c.State = CustomerState.Paying; c.Called = false; }
                    break;
                case CustomerState.Leaving:
                    if (c.Step(dt)) Remove(c);
                    break;
            }
        }

        void Serve(Customer c)
        {
            if (!c.IsRegular) c.Owed = CafeMenu.FindDrink(c.DrinkId)?.price ?? 0;
            Served++;
            c.Appearance.SetWaiting(false);
            c.ActThenWalk(c.unhappy ? CustomerAct.Disappointed : CustomerAct.Happy);
            Say(c, c.afterServe);
            Changed?.Invoke();
            var seat = FindSeat(c.Cell, f => f == c.seat);
            if (seat == null) { Leave(c); return; } // 의자로 가는 길이 막혔으면 들고 간다
            var (chair, stand) = seat.Value;
            c.seat = chair; c.seatAt = Center(chair);
            c.State = CustomerState.ToSeat;
            var onto = Center(chair);
            if (!c.GoTo(stand, onto, chair.transform.rotation * Vector3.back, room.transform.position.y + SeatTop)) { c.seat = null; Leave(c); }
        }

        void Say(Customer c, string line) { if (!string.IsNullOrEmpty(line)) Said?.Invoke(c, line, null); }

        static readonly string[] OrderLines = { "{0} 한 잔 주세요!", "따뜻한 {0} 부탁해요.", "저는 {0}로 할게요!", "오늘은 {0}가 마시고 싶어요." };
        /// <summary>일반 손님이 음료 그림과 함께 주문을 말한다</summary>
        public void SayOrder(Customer c)
        {
            var drink = CafeMenu.FindDrink(c.DrinkId);
            if (drink != null) Said?.Invoke(c, string.Format(OrderLines[c.orderLine], drink.name), game.Catalog.DrinkIcon(drink.id));
        }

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
            Collect(c); // 계산하러 갔거나, 앉을 자리가 없어져 바로 내고 간다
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
                if (!room.Grid.IsWalkable(c.Cell)) { Collect(c); Remove(c); continue; }
                if (c.State > CustomerState.Preparing && c.seat && (!room.Placed.Contains(c.seat) || Center(c.seat) != c.seatAt)) { Leave(c); continue; }
                if (c.State <= CustomerState.Preparing && !room.Grid.IsWalkable(c.orderCell)) { if (c.State == CustomerState.Entering || c.State == CustomerState.Waiting) GoOrder(c); continue; }
                if (!c.Repath()) { if (c.State == CustomerState.Leaving) Remove(c); else Leave(c); }
            }
        }
    }
}
