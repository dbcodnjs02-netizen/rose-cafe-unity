using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>편집할 때만 보이는 칸 표시. 구역 색 + 칸 선, 그리고 가구가 놓일 자리(초록/빨강)를 그린다.</summary>
    public class GridView : MonoBehaviour
    {
        [SerializeField] MeshFilter gridMesh;
        [SerializeField] MeshFilter footprintMesh;
        [SerializeField] Color floorColor = new Color(1f, .99f, .95f, .38f);
        [SerializeField] Color entranceColor = new Color(1f, .72f, .25f, .80f);
        [SerializeField] Color lineColor = new Color(.42f, .29f, .21f, .88f);
        [SerializeField] Color validColor = new Color(.22f, .80f, .38f, .85f);
        [SerializeField] Color invalidColor = new Color(.95f, .22f, .22f, .85f);

        const float Lift = .012f, FootprintLift = .022f, LineWidth = .04f;
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> tris = new List<int>();

        public bool IsVisible => gridMesh.gameObject.activeSelf;

        public void Show(bool visible)
        {
            gridMesh.gameObject.SetActive(visible);
            if (!visible) HideFootprint();
        }

        public void HideFootprint() => footprintMesh.gameObject.SetActive(false);

        public void Build(CafeGrid grid)
        {
            Clear();
            float s = grid.CellSize, h = LineWidth * .5f;
            foreach (var kv in grid.Zones)
            {
                if (kv.Value != GridZone.Floor && kv.Value != GridZone.Entrance) continue;
                var c = grid.CellCenter(kv.Key);
                Quad(c.x - s / 2 + h, c.z - s / 2 + h, c.x + s / 2 - h, c.z + s / 2 - h, Lift,
                    kv.Value == GridZone.Entrance ? entranceColor : floorColor);
            }
            var b = grid.FloorBounds;
            var o = grid.Origin;
            for (int x = 0; x <= b.width; x++)
                Quad(o.x + (b.x + x) * s - h, o.z + b.yMin * s, o.x + (b.x + x) * s + h, o.z + b.yMax * s, Lift, lineColor);
            for (int y = 0; y <= b.height; y++)
                Quad(o.x + b.xMin * s, o.z + (b.y + y) * s - h, o.x + b.xMax * s, o.z + (b.y + y) * s + h, Lift, lineColor);
            Apply(gridMesh);
        }

        public void ShowFootprint(CafeGrid grid, RectInt area, bool valid)
        {
            Clear();
            foreach (var cell in area.allPositionsWithin)
            {
                var c = grid.CellCenter(cell);
                float h = grid.CellSize * .5f - .02f;
                Quad(c.x - h, c.z - h, c.x + h, c.z + h, FootprintLift, valid ? validColor : invalidColor);
            }
            Apply(footprintMesh);
            footprintMesh.gameObject.SetActive(true);
        }

        void Clear() { verts.Clear(); colors.Clear(); tris.Clear(); }

        void Quad(float x0, float z0, float x1, float z1, float y, Color color)
        {
            int i = verts.Count;
            verts.Add(new Vector3(x0, y, z0)); verts.Add(new Vector3(x0, y, z1));
            verts.Add(new Vector3(x1, y, z1)); verts.Add(new Vector3(x1, y, z0));
            for (int k = 0; k < 4; k++) colors.Add(color);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        void Apply(MeshFilter target)
        {
            var mesh = target.sharedMesh;
            if (!mesh || !mesh.name.StartsWith("Runtime"))
                target.sharedMesh = mesh = new Mesh { name = "Runtime " + target.name, hideFlags = HideFlags.DontSave };
            mesh.Clear();
            mesh.SetVertices(verts); mesh.SetColors(colors); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        void OnDestroy()
        {
            foreach (var f in new[] { gridMesh, footprintMesh })
                if (f && f.sharedMesh && f.sharedMesh.name.StartsWith("Runtime")) Destroy(f.sharedMesh);
        }
    }
}
