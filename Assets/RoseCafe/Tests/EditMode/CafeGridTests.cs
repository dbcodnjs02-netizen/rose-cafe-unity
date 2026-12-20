using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RoseCafe.Tests
{
    public class CafeGridTests
    {
        static readonly Vector2Int One = Vector2Int.one, Counter = new Vector2Int(3, 1);
        CafeLayoutDefinition layout;
        CafeGrid grid;

        [SetUp] public void SetUp()
        {
            layout = AssetDatabase.LoadAssetAtPath<CafeLayoutDefinition>("Assets/RoseCafe/Data/Cafe_13py.asset");
            grid = new CafeGrid(layout);
        }
        PlacementResult Try(Vector2Int size, int x, int y, int r = 0, int ignore = 0) => grid.Evaluate(size, new GridPose(new Vector2Int(x, y), r), true, ignore);
        void Put(int id, Vector2Int size, int x, int y, int r = 0) => grid.Add(id, size, new GridPose(new Vector2Int(x, y), r), true);

        [Test] public void 바닥은_10x9칸이고_한칸은_068m다()
        {
            Assert.AreEqual(new RectInt(0, 0, 10, 9), grid.FloorBounds);
            Assert.AreEqual(.68f, grid.CellSize, 1e-5f);
            Assert.AreEqual(90, grid.Zones.Count(z => z.Value == GridZone.Floor || z.Value == GridZone.Entrance));
        }

        [Test] public void 칸은_모델_바닥의_테두리_안쪽에_들어간다()
        {
            var floor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RoseCafe/Models/Cafe/Cafe_Floor.fbx").GetComponentInChildren<MeshRenderer>().bounds;
            Assert.AreEqual(13f, floor.size.x * floor.size.z * .3025f, .01f, "바닥 면적(평)");
            var min = grid.Origin; var max = grid.Origin + new Vector3(6.8f, 0, 6.12f);
            Assert.AreEqual(min.x - floor.min.x, floor.max.x - max.x, .002f);
            Assert.AreEqual(min.z - floor.min.z, floor.max.z - max.z, .002f);
            Assert.Greater(min.x - floor.min.x, .04f);
        }

        [Test] public void 구역이_나뉘어_있다()
        {
            Assert.AreEqual(GridZone.Wall, grid.ZoneAt(new Vector2Int(-1, 4)));
            Assert.AreEqual(GridZone.Wall, grid.ZoneAt(new Vector2Int(4, 9)));
            Assert.AreEqual(GridZone.Entrance, grid.ZoneAt(new Vector2Int(9, 4)));
            Assert.AreEqual(GridZone.Stairs, grid.ZoneAt(new Vector2Int(12, 5)));
            Assert.AreEqual(GridZone.Terrace, grid.ZoneAt(new Vector2Int(4, -1)));
            Assert.AreEqual(GridZone.Outside, grid.ZoneAt(new Vector2Int(50, 50)));
        }

        [Test] public void 칸과_좌표가_서로_맞는다()
        {
            foreach (var c in grid.FloorBounds.allPositionsWithin) Assert.AreEqual(c, grid.LocalToCell(grid.CellCenter(c)));
            for (int r = 0; r < 4; r++)
            {
                var pose = new GridPose(new Vector2Int(3, 4), r);
                Assert.AreEqual(pose.cell, grid.SnapCell(grid.AreaCenter(CafeGrid.Area(Counter, pose)), Counter, r));
            }
        }

        [Test] public void 벽_바깥_출입구에는_놓을_수_없다()
        {
            Assert.AreEqual(PlacementResult.Ok, Try(One, 0, 0));
            Assert.AreEqual(PlacementResult.HitsWall, Try(One, -1, 3));
            Assert.AreEqual(PlacementResult.HitsWall, Try(Counter, 4, 8, 1));
            Assert.AreEqual(PlacementResult.OutsideFloor, Try(One, 3, -1));
            Assert.AreEqual(PlacementResult.OutsideFloor, Try(Counter, 8, 0));
            Assert.AreEqual(PlacementResult.BlocksEntrance, Try(One, 9, 4));
            Assert.AreEqual(PlacementResult.BlocksEntrance, Try(Counter, 7, 5));
        }

        [Test] public void 겹치면_막고_자기_자신과는_겹치지_않는다()
        {
            Put(1, Counter, 2, 3);
            Assert.AreEqual(PlacementResult.Occupied, Try(One, 4, 3));
            Assert.AreEqual(PlacementResult.Ok, Try(Counter, 3, 3, 0, ignore: 1));
            grid.Remove(1);
            Assert.AreEqual(PlacementResult.Ok, Try(One, 4, 3));
        }

        [Test] public void 회전하면_차지하는_칸이_바뀐다()
        {
            Assert.AreEqual(new RectInt(2, 2, 1, 3), CafeGrid.Area(Counter, new GridPose(new Vector2Int(2, 2), 1)));
            Assert.AreEqual(new RectInt(2, 2, 3, 1), CafeGrid.Area(Counter, new GridPose(new Vector2Int(2, 2), 2)));
            Assert.AreEqual(3, new GridPose(Vector2Int.zero, -1).rotation);
        }

        [Test] public void 출입구_앞을_모두_막을_수_없다()
        {
            Put(1, One, 8, 4); // (8,5)가 열려 있음
            Put(2, One, 9, 3); Put(3, One, 9, 6);
            Assert.AreEqual(PlacementResult.BlocksPath, Try(One, 8, 5));
        }

        [Test] public void 이미_놓인_가구를_가두는_배치를_막는다()
        {
            Put(1, One, 0, 0);
            Put(2, One, 1, 0);
            Assert.AreEqual(PlacementResult.BlocksPath, Try(One, 0, 1), "구석 가구의 마지막 옆 칸");
        }

        [Test] public void 길은_가구를_돌아간다()
        {
            for (int y = 0; y < 8; y++) Put(y + 1, One, 5, y);
            var path = grid.FindPath(new Vector2Int(9, 4), new Vector2Int(0, 0));
            Assert.NotNull(path);
            Assert.IsTrue(path.All(grid.IsWalkable));
            Assert.Contains(new Vector2Int(5, 8), path);
            Put(9, One, 5, 8);
            Assert.IsNull(grid.FindPath(new Vector2Int(9, 4), new Vector2Int(0, 0)));
        }
    }
}
