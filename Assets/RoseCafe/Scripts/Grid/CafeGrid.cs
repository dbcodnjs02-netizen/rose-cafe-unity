using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    public enum PlacementResult { Ok, OutsideFloor, HitsWall, BlocksEntrance, Occupied, BlocksPath }

    /// <summary>가구가 놓인 자리. cell은 회전한 뒤 차지하는 영역의 왼쪽 아래 칸이다.</summary>
    public struct GridPose
    {
        public Vector2Int cell;
        public int rotation; // 0~3, 시계 방향 90도씩
        public GridPose(Vector2Int cell, int rotation) { this.cell = cell; this.rotation = ((rotation % 4) + 4) % 4; }
        public static Vector2Int Rotated(Vector2Int size, int rotation) => rotation % 2 == 0 ? size : new Vector2Int(size.y, size.x);
    }

    /// <summary>
    /// 칸 영역, 점유, 배치 규칙, 길 찾기. 화면과 무관한 순수 C#이라 나중에 손님·직원 이동도 그대로 쓴다.
    /// 좌표는 모두 CafeRoom 기준의 지역 좌표다.
    /// </summary>
    public class CafeGrid
    {
        sealed class Entry { public RectInt area; public bool needsAccess; }

        static readonly Vector2Int[] Sides = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        readonly Dictionary<Vector2Int, GridZone> zones = new Dictionary<Vector2Int, GridZone>();
        readonly Dictionary<Vector2Int, int> occupied = new Dictionary<Vector2Int, int>();
        readonly Dictionary<int, Entry> entries = new Dictionary<int, Entry>();
        readonly List<Vector2Int> entrances = new List<Vector2Int>();

        public float CellSize { get; }
        public Vector3 Origin { get; }
        public RectInt FloorBounds { get; }
        public IEnumerable<KeyValuePair<Vector2Int, GridZone>> Zones => zones;
        public IReadOnlyList<Vector2Int> Entrances => entrances;

        public CafeGrid(CafeLayoutDefinition layout)
        {
            CellSize = layout.cellSize;
            Origin = layout.origin;
            foreach (var z in layout.zones)
                foreach (var c in z.cells.allPositionsWithin) zones[c] = z.zone;
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            foreach (var kv in zones)
            {
                if (kv.Value == GridZone.Entrance) entrances.Add(kv.Key);
                if (!IsIndoor(kv.Value)) continue;
                x0 = Mathf.Min(x0, kv.Key.x); y0 = Mathf.Min(y0, kv.Key.y);
                x1 = Mathf.Max(x1, kv.Key.x); y1 = Mathf.Max(y1, kv.Key.y);
            }
            FloorBounds = x1 < x0 ? new RectInt() : new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        static bool IsIndoor(GridZone z) => z == GridZone.Floor || z == GridZone.Entrance;

        public GridZone ZoneAt(Vector2Int c) => zones.TryGetValue(c, out var z) ? z : GridZone.Outside;
        public bool IsOccupied(Vector2Int c) => occupied.ContainsKey(c);
        public bool IsWalkable(Vector2Int c) => IsIndoor(ZoneAt(c)) && !occupied.ContainsKey(c);
        public int OccupantAt(Vector2Int c) => occupied.TryGetValue(c, out var id) ? id : 0;

        // ---- 좌표 변환 ----
        public Vector2Int LocalToCell(Vector3 p) => new Vector2Int(
            Mathf.FloorToInt((p.x - Origin.x) / CellSize), Mathf.FloorToInt((p.z - Origin.z) / CellSize));

        public Vector3 CellCenter(Vector2Int c) => AreaCenter(new RectInt(c, Vector2Int.one));

        public Vector3 AreaCenter(RectInt a) => Origin + new Vector3((a.x + a.width * .5f) * CellSize, 0, (a.y + a.height * .5f) * CellSize);

        /// <summary>가구의 가운데가 p에 가장 가깝게 오는 자리.</summary>
        public Vector2Int SnapCell(Vector3 p, Vector2Int size, int rotation)
        {
            var s = GridPose.Rotated(size, rotation);
            return new Vector2Int(
                Mathf.RoundToInt((p.x - Origin.x) / CellSize - s.x * .5f),
                Mathf.RoundToInt((p.z - Origin.z) / CellSize - s.y * .5f));
        }

        public static RectInt Area(Vector2Int size, GridPose pose) => new RectInt(pose.cell, GridPose.Rotated(size, pose.rotation));

        // ---- 배치 ----
        /// <param name="ignoreId">옮기는 중인 가구 자신의 번호. 없으면 0.</param>
        public PlacementResult Evaluate(Vector2Int size, GridPose pose, bool needsAccess, int ignoreId = 0)
        {
            var area = Area(size, pose);
            var worst = PlacementResult.Ok;
            foreach (var c in area.allPositionsWithin)
            {
                var z = ZoneAt(c);
                if (z == GridZone.Wall) return PlacementResult.HitsWall;
                if (!IsIndoor(z)) worst = PlacementResult.OutsideFloor;
                else if (worst == PlacementResult.Ok && z == GridZone.Entrance) worst = PlacementResult.BlocksEntrance;
                else if (worst == PlacementResult.Ok && occupied.TryGetValue(c, out var who) && who != ignoreId) worst = PlacementResult.Occupied;
            }
            if (worst != PlacementResult.Ok) return worst;
            return KeepsPathsOpen(area, needsAccess, ignoreId) ? PlacementResult.Ok : PlacementResult.BlocksPath;
        }

        public void Add(int id, Vector2Int size, GridPose pose, bool needsAccess)
        {
            Remove(id);
            var area = Area(size, pose);
            entries[id] = new Entry { area = area, needsAccess = needsAccess };
            foreach (var c in area.allPositionsWithin) occupied[c] = id;
        }

        public void Remove(int id)
        {
            if (!entries.TryGetValue(id, out var e)) return;
            foreach (var c in e.area.allPositionsWithin)
                if (occupied.TryGetValue(c, out var who) && who == id) occupied.Remove(c);
            entries.Remove(id);
        }

        /// <summary>
        /// 출입구에서 걸어 들어올 수 있고, 손이 닿아야 하는 가구마다 옆 칸 하나 이상에 설 수 있는지 본다.
        /// </summary>
        bool KeepsPathsOpen(RectInt candidate, bool needsAccess, int ignoreId)
        {
            if (entrances.Count == 0) return true;
            bool Free(Vector2Int c) => IsIndoor(ZoneAt(c)) && !candidate.Contains(c)
                && (!occupied.TryGetValue(c, out var who) || who == ignoreId);

            var reached = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            foreach (var e in entrances) if (Free(e) && reached.Add(e)) queue.Enqueue(e);
            bool indoors = false;
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                indoors |= ZoneAt(c) == GridZone.Floor;
                foreach (var d in Sides)
                    if (Free(c + d) && reached.Add(c + d)) queue.Enqueue(c + d);
            }
            if (!indoors) return false;
            if (needsAccess && !Touches(candidate, reached)) return false;
            foreach (var kv in entries)
                if (kv.Key != ignoreId && kv.Value.needsAccess && !Touches(kv.Value.area, reached)) return false;
            return true;
        }

        static bool Touches(RectInt area, HashSet<Vector2Int> cells)
        {
            for (int x = area.xMin; x < area.xMax; x++)
                if (cells.Contains(new Vector2Int(x, area.yMin - 1)) || cells.Contains(new Vector2Int(x, area.yMax))) return true;
            for (int y = area.yMin; y < area.yMax; y++)
                if (cells.Contains(new Vector2Int(area.xMin - 1, y)) || cells.Contains(new Vector2Int(area.xMax, y))) return true;
            return false;
        }

        // ---- 길 찾기 (손님·직원용) ----
        /// <summary>from에서 to까지 빈 칸만 지나는 가장 짧은 길. 없으면 null.</summary>
        public List<Vector2Int> FindPath(Vector2Int from, Vector2Int to, System.Func<Vector2Int, bool> avoid = null)
        {
            if (!IsWalkable(from) || !IsWalkable(to)) return null;
            var came = new Dictionary<Vector2Int, Vector2Int> { [from] = from };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (c == to)
                {
                    var path = new List<Vector2Int> { c };
                    while (c != from) { c = came[c]; path.Add(c); }
                    path.Reverse();
                    return path;
                }
                foreach (var d in Sides)
                {
                    var n = c + d;
                    if (came.ContainsKey(n) || !IsWalkable(n) || (avoid != null && avoid(n))) continue;
                    came[n] = c;
                    queue.Enqueue(n);
                }
            }
            return null;
        }
    }
}
